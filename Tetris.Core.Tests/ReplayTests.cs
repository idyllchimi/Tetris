namespace Tetris.Core.Tests
{
    public class ReplayTests
    {
        [Fact]
        public void Replay_AppliesClearBoardInRecordedFrame()
        {
            var replay = new GameReplay
            {
                Seed = 99,
                Actions =
                [
                    new() { FrameNumber = 0, Action = PlayerAction.HardDrop },
                    new() { FrameNumber = 1, Action = PlayerAction.ClearBoard }
                ]
            };
            var player = new ReplayPlayer(replay);
            var cells = player.Engine.GetBoard().GetGrid().Cast<TetrominoType?>();
            player.Advance();
            Assert.Contains(cells, cell => cell.HasValue);
            player.Advance();
            Assert.All(cells, cell => Assert.Null(cell));
        }

        [Fact]
        public void ReplayJson_RoundTrips()
        {
            var replay = new GameReplay
            {
                Seed = 123,
                TickIntervalMs = 500,
                Actions = new List<ReplayFrame>
                {
                    new() { FrameNumber = 0, Action = PlayerAction.MoveLeft },
                    new() { FrameNumber = 3, Action = PlayerAction.Rotate },
                    new() { FrameNumber = 9, Action = PlayerAction.HardDrop }
                }
            };

            string path = Path.Combine(Path.GetTempPath(), $"tetris-replay-{Guid.NewGuid():N}.json");
            try
            {
                Assert.True(replay.TrySaveToFile(path, out var saveError), saveError);

                GameReplay? loaded = GameReplay.TryLoadFromFile(path, out var loadError);

                Assert.NotNull(loaded);
                Assert.Null(loadError);
                Assert.Equal(replay.Seed, loaded!.Seed);
                Assert.Equal(replay.Actions.Count, loaded.Actions.Count);
                Assert.Equal(replay.Actions[1].FrameNumber, loaded.Actions[1].FrameNumber);
                Assert.Equal(replay.Actions[1].Action, loaded.Actions[1].Action);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void CorruptFile_ReturnsError_WithoutThrowing()
        {
            string path = Path.Combine(Path.GetTempPath(), $"tetris-replay-{Guid.NewGuid():N}.json");
            try
            {
                File.WriteAllText(path, "{ this is not valid json");

                GameReplay? loaded = GameReplay.TryLoadFromFile(path, out var error);

                Assert.Null(loaded);
                Assert.False(string.IsNullOrWhiteSpace(error));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void MissingFile_ReturnsError()
        {
            string path = Path.Combine(Path.GetTempPath(), $"tetris-missing-{Guid.NewGuid():N}.json");

            GameReplay? loaded = GameReplay.TryLoadFromFile(path, out var error);

            Assert.Null(loaded);
            Assert.False(string.IsNullOrWhiteSpace(error));
        }

        [Fact]
        public void Recorder_RecordsSeedFrameAndAction()
        {
            var engine = new GameEngine(99);
            engine.StartGame();
            var recorder = new ReplayRecorder(engine);

            engine.MoveLeft();
            recorder.Record(PlayerAction.MoveLeft);
            engine.Tick();
            engine.MoveRight();
            recorder.Record(PlayerAction.MoveRight);

            Assert.Equal(99, recorder.CurrentReplay.Seed);
            Assert.Equal(2, recorder.CurrentReplay.Actions.Count);
            Assert.Equal(0, recorder.CurrentReplay.Actions[0].FrameNumber);
            Assert.Equal(PlayerAction.MoveLeft, recorder.CurrentReplay.Actions[0].Action);
            Assert.Equal(1, recorder.CurrentReplay.Actions[1].FrameNumber);
            Assert.Equal(PlayerAction.MoveRight, recorder.CurrentReplay.Actions[1].Action);
        }

        [Fact]
        public void Recorder_WithNoPlayerActions_SavesFinalFrame()
        {
            var engine = new GameEngine(123);
            engine.StartGame();
            var recorder = new ReplayRecorder(engine);

            engine.Tick();
            int finalFrame = engine.CurrentFrame;

            string path = Path.Combine(Path.GetTempPath(), $"tetris-empty-replay-{Guid.NewGuid():N}.json");
            try
            {
                Assert.True(recorder.TrySaveToFile(path, out var saveError), saveError);

                GameReplay? loaded = GameReplay.TryLoadFromFile(path, out var loadError);

                Assert.NotNull(loaded);
                Assert.Null(loadError);
                Assert.Empty(loaded!.Actions);
                Assert.Equal(finalFrame, loaded.FinalFrame);
                Assert.Equal(engine.Score, loaded.FinalScore);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void Player_AppliesActionsAndPauseStopsFrame()
        {
            var replay = new GameReplay
            {
                Seed = 1,
                TickIntervalMs = 500,
                Actions = new List<ReplayFrame>
                {
                    new() { FrameNumber = 0, Action = PlayerAction.MoveLeft }
                }
            };

            var player = new ReplayPlayer(replay);
            int startFrame = player.CurrentFrame;

            player.IsPaused = true;
            player.Advance();
            Assert.Equal(startFrame, player.CurrentFrame);

            player.IsPaused = false;
            player.Advance();
            Assert.Equal(startFrame + 1, player.CurrentFrame);

            player.Speed = 2.0;
            Assert.Equal(250, player.TickIntervalMs);
            Assert.False(player.IsFinished);
        }

        [Fact]
        public void RecordedGame_ReplaysToSameFinalState()
        {
            const int seed = 20261203;
            const int maxFrames = 400;

            var engine = new GameEngine(seed);
            engine.StartGame();
            var recorder = new ReplayRecorder(engine);

            // 固定脚本：不依赖真实时间，只按帧号输入，保证每次运行一致。
            for (int frame = 0; frame < maxFrames && !engine.IsGameOver; frame++)
            {
                switch (frame % 13)
                {
                    case 0:
                        engine.MoveLeft();
                        recorder.Record(PlayerAction.MoveLeft);
                        break;
                    case 1:
                        engine.MoveRight();
                        recorder.Record(PlayerAction.MoveRight);
                        break;
                    case 2:
                        engine.RotatePiece();
                        recorder.Record(PlayerAction.Rotate);
                        break;
                    case 5:
                        engine.SoftDrop();
                        recorder.Record(PlayerAction.SoftDrop);
                        break;
                    case 8:
                        engine.HardDrop();
                        recorder.Record(PlayerAction.HardDrop);
                        break;
                }

                engine.Tick();
            }

            string originalState = Snapshot(engine);
            int originalScore = engine.Score;
            int originalFrame = engine.CurrentFrame;
            Assert.NotEmpty(recorder.CurrentReplay.Actions);

            string path = Path.Combine(Path.GetTempPath(), $"tetris-determinism-{Guid.NewGuid():N}.json");
            try
            {
                Assert.True(recorder.TrySaveToFile(path, out var saveError), saveError);

                GameReplay? replay = GameReplay.TryLoadFromFile(path, out var loadError);
                Assert.NotNull(replay);
                Assert.Null(loadError);
                Assert.Equal(originalScore, replay!.FinalScore);
                Assert.Equal(originalFrame, replay.FinalFrame);

                var player = new ReplayPlayer(replay);
                int safety = 0;
                while (!player.IsFinished &&
                       player.CurrentFrame < originalFrame &&
                       safety++ < 100_000)
                {
                    player.Advance();
                }

                Assert.True(player.IsFinished || player.CurrentFrame == originalFrame);
                Assert.Equal(originalState, Snapshot(player.Engine));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static string Snapshot(GameEngine engine)
        {
            var current = engine.GetCurrentPiece();
            var next = engine.GetNextPiece();
            var grid = engine.GetBoard().GetGrid();

            var parts = new List<string>
            {
                engine.Score.ToString(),
                engine.ScoreHex,
                engine.Lines.ToString(),
                engine.Level.ToString(),
                engine.CurrentFrame.ToString(),
                engine.IsGameOver.ToString(),
                current.Type.ToString(),
                current.X.ToString(),
                current.Y.ToString(),
                ShapeToString(current.Shape),
                next.Type.ToString(),
                ShapeToString(next.Shape),
                GridToString(grid)
            };

            return string.Join("|", parts);
        }

        private static string ShapeToString(int[,] shape)
        {
            var cells = new List<string>();
            for (int row = 0; row < shape.GetLength(0); row++)
                for (int column = 0; column < shape.GetLength(1); column++)
                    cells.Add(shape[row, column].ToString());
            return string.Join(",", cells);
        }

        private static string GridToString(TetrominoType?[,] grid)
        {
            var cells = new List<string>();
            for (int row = 0; row < grid.GetLength(0); row++)
                for (int column = 0; column < grid.GetLength(1); column++)
                    cells.Add(grid[row, column]?.ToString() ?? ".");
            return string.Join(",", cells);
        }
    }
}

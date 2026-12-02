namespace Tetris.Core.Tests
{
    public class ReplayTests
    {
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

        // TODO（整局确定性回放）：等 Board 的 CheckCollision/LockPiece/ClearFullLines
        // 实现后，补一条端到端测试：
        //   1. 脚本化输入并录制一局；
        //   2. 保存回放并重新读取；
        //   3. 用 ReplayPlayer 播完；
        //   4. 比较 Score、FinalFrame、棋盘哈希和下一个方块类型，确认与原局一致。
    }
}

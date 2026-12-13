namespace Tetris.Core.Tests
{
    public class GameRulesTests
    {
        [Fact]
        public void LevelForLines_IncreasesEveryTenLines()
        {
            Assert.Equal(1, GameRules.LevelForLines(0));
            Assert.Equal(1, GameRules.LevelForLines(9));
            Assert.Equal(2, GameRules.LevelForLines(10));
            Assert.Equal(2, GameRules.LevelForLines(19));
            Assert.Equal(3, GameRules.LevelForLines(20));
            Assert.Equal(1, GameRules.LevelForLines(-5));
        }

        [Fact]
        public void FallInterval_DecreasesWithLevelAndStopsAtMinimum()
        {
            Assert.Equal(500, GameRules.FallIntervalMsForLevel(1));
            Assert.Equal(460, GameRules.FallIntervalMsForLevel(2));
            Assert.Equal(100, GameRules.FallIntervalMsForLevel(99));
            Assert.Equal(500, GameRules.FallIntervalMsForLevel(0));
        }

        [Fact]
        public void ClearBoard_MultipliesScoreWithoutConsumingPiecesOrChangingLines()
        {
            var engine = new GameEngine(42);
            engine.StartGame();
            var grid = engine.GetBoard().GetGrid();
            for (int x = 0; x < global::Board.Width; x++)
                grid[global::Board.Height - 1, x] = TetrominoType.I;
            engine.HardDrop();
            Assert.Equal(100, engine.Score);
            var current = engine.GetCurrentPiece();
            var next = engine.GetNextPiece();
            int events = 0;
            engine.OnBoardCleared += () => events++;
            engine.ClearBoard();
            Assert.Equal(1, events);
            Assert.Equal(1000, engine.Score);
            Assert.Equal(1, engine.Lines);
            Assert.Same(current, engine.GetCurrentPiece());
            Assert.Same(next, engine.GetNextPiece());
            Assert.All(grid.Cast<TetrominoType?>(), cell => Assert.Null(cell));
            for (int i = 0; i < 8; i++) engine.ClearBoard();
            Assert.Equal(int.MaxValue, engine.Score);
        }

        [Fact]
        public void PieceLocked_OnlyFiresOnLanding()
        {
            var engine = new GameEngine(42);
            var locks = new List<int>();
            engine.OnPieceLocked += locks.Add;
            engine.StartGame();
            engine.MoveLeft();
            engine.RotatePiece();
            engine.SoftDrop();
            Assert.Empty(locks);

            for (int frame = 0; frame <= global::Board.Height && locks.Count == 0; frame++)
                engine.Tick();
            Assert.Equal(new[] { 0 }, locks);

            engine.HardDrop();
            Assert.Equal(new[] { 0, 0 }, locks);
        }

        [Fact]
        public void Engine_TracksLinesScoreHexAndResetsOnStartGame()
        {
            // 选一个首块为 O 的种子，便于用一次硬降清掉底部两行。
            int seed = Enumerable.Range(0, 100)
                .First(s => new PieceFactory(s).GetNextPiece().Type == TetrominoType.O);

            var engine = new GameEngine(seed);
            engine.StartGame();
            var current = engine.GetCurrentPiece();
            var grid = engine.GetBoard().GetGrid();

            for (int row = global::Board.Height - 2; row < global::Board.Height; row++)
            {
                for (int column = 0; column < global::Board.Width; column++)
                {
                    if (column != current.X && column != current.X + 1)
                        grid[row, column] = TetrominoType.I;
                }
            }

            var linesEvents = new List<int>();
            var locks = new List<int>();
            engine.OnPieceLocked += locks.Add;
            var levelEvents = new List<int>();
            engine.OnLinesChanged += linesEvents.Add;
            engine.OnLevelChanged += levelEvents.Add;

            engine.HardDrop();

            Assert.Equal(2, engine.Lines);
            Assert.Equal(1, engine.Level);
            Assert.Equal(200, engine.Score);
            Assert.Equal("C8", engine.ScoreHex);
            Assert.Equal(500, engine.FallIntervalMs);
            Assert.Equal(new[] { 2 }, linesEvents);
            Assert.Empty(levelEvents);

            engine.StartGame();

            Assert.Equal(0, engine.Lines);
            Assert.Equal(1, engine.Level);
            Assert.Equal(0, engine.Score);
            Assert.Equal("0", engine.ScoreHex);
            Assert.Equal(500, engine.FallIntervalMs);
            Assert.Equal(new[] { 2, 0 }, linesEvents);
            Assert.Equal(new[] { 2 }, locks);
            Assert.Equal(new[] { 1 }, levelEvents);
        }
    }
}

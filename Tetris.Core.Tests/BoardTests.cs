namespace Tetris.Core.Tests
{
    public class BoardTests
    {
        [Fact]
        public void Test1()
        {
            // 小棋盘便于构造连续满行。global::Board 指向核心库，避开本文件的同名类型。
            var board = new global::Board(4, 4);
            var square = new StandardPiece(TetrominoType.O, new int[,] { { 1, 1 }, { 1, 1 } })
            {
                X = 0,
                Y = 2
            };
            Assert.False(board.CheckCollision(square, square.X, square.Y));
            Assert.True(board.CheckCollision(square, -1, 2));
            Assert.True(board.CheckCollision(square, 3, 2));
            Assert.True(board.CheckCollision(square, 0, -1));
            Assert.True(board.CheckCollision(square, 0, 3));
            board.LockPiece(square);
            Assert.True(board.CheckCollision(square, 1, 2));
            Assert.Throws<ArgumentException>(() => board.LockPiece(square));
            Assert.Null(board.GetGrid()[2, 2]);

            square.X = 2;
            board.LockPiece(square);
            // 在满行上方放一个标记格，用它验证消除两行后上方格子下移了两格。
            board.GetGrid()[1, 1] = TetrominoType.T;
            Assert.Equal(2, board.ClearFullLines());
            Assert.Equal<TetrominoType?>(TetrominoType.T, board.GetGrid()[3, 1]);
            Assert.Null(board.GetGrid()[0, 1]);
            Assert.Equal(0, board.ClearFullLines());

            // 选出首块为 O 型的种子，便于用一次硬降填补底部两行的缺口。
            int squareSeed = Enumerable.Range(0, 100)
                .First(seed => new PieceFactory(seed).GetNextPiece().Type == TetrominoType.O);
            var engine = new GameEngine(squareSeed);
            var scoreEvents = new List<int>();
            int gameOverEvents = 0;
            engine.OnScoreChanged += scoreEvents.Add;
            engine.OnGameOver += () => gameOverEvents++;
            engine.StartGame();

            var current = engine.GetCurrentPiece();
            var next = engine.GetNextPiece();
            int initialX = current.X;
            engine.MoveLeft();
            Assert.Equal(initialX - 1, current.X);
            engine.MoveRight();
            Assert.Equal(initialX, current.X);
            engine.Tick();
            Assert.Equal(1, current.Y);
            Assert.Equal(1, engine.CurrentFrame);

            var grid = engine.GetBoard().GetGrid();
            for (int row = global::Board.Height - 2; row < global::Board.Height; row++)
            {
                for (int column = 0; column < global::Board.Width; column++)
                {
                    if (column != current.X && column != current.X + 1)
                        grid[row, column] = TetrominoType.I;
                }
            }

            engine.HardDrop();
            Assert.Equal(global::Board.Height - 2, current.Y);
            Assert.Same(next, engine.GetCurrentPiece());
            Assert.Equal(200, engine.Score);
            Assert.Equal(new[] { 200 }, scoreEvents);
            Assert.All(grid.Cast<TetrominoType?>(), cell => Assert.Null(cell));

            engine.StartGame();
            Assert.Equal(0, engine.CurrentFrame);
            Assert.Equal(0, engine.Score);
            Assert.Equal(TetrominoType.O, engine.GetCurrentPiece().Type);
            Assert.Equal(new[] { 200, 0 }, scoreEvents);

            current = engine.GetCurrentPiece();
            next = engine.GetNextPiece();
            for (int step = 0; step < global::Board.Width; step++)
                engine.MoveLeft();
            Assert.Equal(0, current.X);
            // 当前块已移到最左侧，只堵住预告块的出生格，验证软降锁定后的判负。
            var (spawnX, spawnY) = next.GetOccupiedCells()[0];
            grid[spawnY, spawnX] = TetrominoType.J;
            for (int step = 0; step < global::Board.Height; step++)
                engine.SoftDrop();
            Assert.True(engine.IsGameOver);
            Assert.Equal(1, gameOverEvents);
            Assert.Same(next, engine.GetCurrentPiece());
            Assert.Equal<TetrominoType?>(TetrominoType.O, grid[global::Board.Height - 1, 0]);
            engine.Tick();
            Assert.Equal(0, engine.CurrentFrame);

            int barSeed = Enumerable.Range(0, 100)
                .First(seed => new PieceFactory(seed).GetNextPiece().Type == TetrominoType.I);
            var rotationEngine = new GameEngine(barSeed);
            rotationEngine.StartGame();
            var bar = rotationEngine.GetCurrentPiece();
            var originalCells = bar.GetOccupiedCells().ToArray();
            var rotationBoard = rotationEngine.GetBoard();
            var rotationGrid = rotationBoard.GetGrid();
            // 只留出横向 I 型已经占用的格子，使原地旋转和所有踢墙位置都受阻。
            for (int row = 0; row < global::Board.Height; row++)
            {
                for (int column = 0; column < global::Board.Width; column++)
                {
                    if (!originalCells.Contains((column, row)))
                        rotationGrid[row, column] = TetrominoType.Z;
                }
            }

            rotationEngine.RotatePiece();
            Assert.Equal(originalCells, bar.GetOccupiedCells().ToArray());
            rotationBoard.Reset();
            rotationEngine.RotatePiece();
            Assert.Single(bar.GetOccupiedCells().Select(cell => cell.x).Distinct());
        }
    }
    public class Board
    {
        // 面板自身信息：列数 × 行数，创建时确定
        private readonly int _columns;
        private readonly int _rows;

        // 构造时建立，默认 12 列 16 行
        public Board(int columns = 12, int rows = 16)
        {
            _columns = columns;
            _rows = rows;
        }

        // 展示当前表格信息（参数待定）
        public void DisplayInfo(/* 待定参数 */)
        {
            // TODO: 输出面板信息，例如列数、行数、格子内容
            Console.WriteLine($"面板大小：{_columns} 列 × {_rows} 行");
        }
    }
}

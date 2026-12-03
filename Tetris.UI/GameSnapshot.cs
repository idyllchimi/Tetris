namespace Tetris.UI
{
    // 游戏状态的只读快照，用来解耦「逻辑」与「渲染」。
    //
    // 1. 它只是纯数据，不引用 Form、Control、Graphics 或 Timer，可以脱离界面 new 出来；
    // 2. Capture 把 GameEngine 当场复制成快照，之后引擎继续变化也不影响它；
    // 3. Clone 可以再复制一份，暂停、回放结束等场景靠它冻结画面；
    internal sealed class GameSnapshot
    {
        // 棋盘列数。
        public int Columns { get; private set; }

        // 棋盘行数。
        public int Rows { get; private set; }

        // 已锁定的格子，索引方式为 [行, 列]，null 表示空格。
        public TetrominoType?[,] Cells { get; private set; } = new TetrominoType?[0, 0];

        // 当前方块的占用格（棋盘坐标）。
        public List<(int X, int Y)> CurrentCells { get; private set; } = new();

        // 当前方块类型，没有活动方块时为 null。
        public TetrominoType? CurrentType { get; private set; }

        // 幽灵方块（硬降落点）的占用格；方块已经落地时为空。
        public List<(int X, int Y)> GhostCells { get; private set; } = new();

        // 预告方块类型。
        public TetrominoType? NextType { get; private set; }

        // 预告方块的形状矩阵。
        public int[,] NextShape { get; private set; } = new int[0, 0];

        public int Score { get; private set; }
        public int Lines { get; private set; }
        public int Level { get; private set; } = 1;
        public int CurrentFrame { get; private set; }
        public int Seed { get; private set; }
        public bool IsGameOver { get; private set; }

        // 快照产生时是否处于暂停状态，由调用方给出（暂停是 UI 概念）。
        public bool IsPaused { get; private set; }

        // 十六进制分数，大写、不带 0x 前缀，与 GameEngine.ScoreHex 一致。
        public string ScoreHex => Score.ToString("X");

        // 把一个运行中的引擎复制成快照。调用后引擎继续变化不会影响快照。
        public static GameSnapshot Capture(GameEngine engine, bool isPaused)
        {
            ArgumentNullException.ThrowIfNull(engine);

            Board board = engine.GetBoard();
            TetrominoType?[,] grid = board.GetGrid();
            int rows = grid.GetLength(0);
            int columns = grid.GetLength(1);

            var snapshot = new GameSnapshot
            {
                Rows = rows,
                Columns = columns,
                Cells = new TetrominoType?[rows, columns],
                Score = engine.Score,
                Lines = engine.Lines,
                Level = engine.Level,
                CurrentFrame = engine.CurrentFrame,
                Seed = engine.Seed,
                IsGameOver = engine.IsGameOver,
                IsPaused = isPaused
            };

            // 只复制数据，不保留对 Board 的引用，快照才是真正独立的。
            Array.Copy(grid, snapshot.Cells, grid.Length);

            Piece? current = engine.GetCurrentPiece();
            if (current is not null && current.Shape.Length > 0)
            {
                snapshot.CurrentType = current.Type;
                snapshot.CurrentCells.AddRange(current.GetOccupiedCells());
                snapshot.GhostCells.AddRange(FindGhostCells(snapshot.Cells, snapshot.CurrentCells));
            }

            Piece? next = engine.GetNextPiece();
            if (next is not null && next.Shape.Length > 0)
            {
                snapshot.NextType = next.Type;
                snapshot.NextShape = (int[,])next.Shape.Clone();
            }

            return snapshot;
        }

        // 复制一份快照，两份互不影响。
        public GameSnapshot Clone()
        {
            return new GameSnapshot
            {
                Columns = Columns,
                Rows = Rows,
                Cells = (TetrominoType?[,])Cells.Clone(),
                CurrentCells = new List<(int X, int Y)>(CurrentCells),
                CurrentType = CurrentType,
                GhostCells = new List<(int X, int Y)>(GhostCells),
                NextType = NextType,
                NextShape = (int[,])NextShape.Clone(),
                Score = Score,
                Lines = Lines,
                Level = Level,
                CurrentFrame = CurrentFrame,
                Seed = Seed,
                IsGameOver = IsGameOver,
                IsPaused = IsPaused
            };
        }

        // 创建一个空格子快照，方便在没有引擎时也能构造/渲染棋盘。
        public static GameSnapshot Empty(int columns = Board.Width, int rows = Board.Height)
        {
            return new GameSnapshot
            {
                Columns = columns,
                Rows = rows,
                Cells = new TetrominoType?[rows, columns]
            };
        }

        // 按快照自身的格子数据算出硬降落点，不依赖引擎，便于脱离界面测试。
        private static List<(int X, int Y)> FindGhostCells(
            TetrominoType?[,] cells,
            List<(int X, int Y)> currentCells)
        {
            var ghost = new List<(int X, int Y)>();
            if (currentCells.Count == 0)
                return ghost;

            int offset = 0;
            while (!Collides(cells, currentCells, 0, offset + 1))
                offset++;

            if (offset == 0)
                return ghost;

            foreach (var (x, y) in currentCells)
                ghost.Add((x, y + offset));

            return ghost;
        }

        private static bool Collides(
            TetrominoType?[,] cells,
            List<(int X, int Y)> shape,
            int deltaX,
            int deltaY)
        {
            int rows = cells.GetLength(0);
            int columns = cells.GetLength(1);

            foreach (var (x, y) in shape)
            {
                int targetX = x + deltaX;
                int targetY = y + deltaY;

                if (targetX < 0 || targetX >= columns || targetY < 0 || targetY >= rows)
                    return true;

                if (cells[targetY, targetX].HasValue)
                    return true;
            }

            return false;
        }
    }
}

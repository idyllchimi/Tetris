public class Board
{
    // 默认尺寸。使用带参构造函数时，以实例的实际行列数为准。
    public const int Width = 12;
    public const int Height = 16;

    // 按 [行, 列] 即 [y, x] 索引，只保存已锁定的格子。null 表示空格。
    private readonly TetrominoType?[,] _grid;
    private readonly int _columns;
    private readonly int _rows;

    public Board() : this(Width, Height)
    {
    }

    public Board(int columns = Width, int rows = Height)
    {
        if (columns <= 0)
            throw new ArgumentOutOfRangeException(nameof(columns), "棋盘列数必须大于零。");
        if (rows <= 0)
            throw new ArgumentOutOfRangeException(nameof(rows), "棋盘行数必须大于零。");

        _columns = columns;
        _rows = rows;
        _grid = new TetrominoType?[rows, columns];
    }

    public void Reset()
    {
        // 将网格全部置为 null
        Array.Clear(_grid, 0, _grid.Length);
    }

    // targetX、targetY 是形状矩阵在棋盘上的左上角，试探时无需修改方块坐标。
    public bool CheckCollision(Piece piece, int targetX, int targetY)
    {
        for (int row = 0; row < piece.Shape.GetLength(0); row++)
        {
            for (int column = 0; column < piece.Shape.GetLength(1); column++)
            {
                // 形状矩阵的空白格可以伸出边界，碰撞只由实际占用格决定。
                if (piece.Shape[row, column] != 1) continue;

                int x = targetX + column;
                int y = targetY + row;
                if (x < 0 || x >= _columns || y < 0 || y >= _rows || _grid[y, x].HasValue)
                    return true;
            }
        }
        return false;
    }

    // 先校验整个方块，再写入网格，避免非法位置留下部分锁定格。
    public void LockPiece(Piece piece)
    {
        if (CheckCollision(piece, piece.X, piece.Y))
            throw new ArgumentException("方块越界或与棋盘上的方块重叠，无法锁定。", nameof(piece));

        foreach (var (x, y) in piece.GetOccupiedCells())
            _grid[y, x] = piece.Type;
    }

    // 展示棋盘尺寸和已锁定的格子
    public void DisplayInfo()
    {
        Console.WriteLine($"面板大小：{_columns} 列 × {_rows} 行");
        for (int row = 0; row < _rows; row++)
        {
            for (int column = 0; column < _columns; column++)
                Console.Write(_grid[row, column]?.ToString() ?? ".");
            Console.WriteLine();
        }
    }


    // 判断新生成的方块是否直接碰撞
    public bool IsGameOver(Piece newPiece)
    {
        return CheckCollision(newPiece, newPiece.X, newPiece.Y);
    }

    // 返回网格本身供界面读取。直接写入会影响后续的碰撞检测和消行。
    public TetrominoType?[,] GetGrid()
    {
        return _grid;
    }

    // 检查并消除满行，返回消除的行数（用于计分）
    public int ClearFullLines()
    {
        int linesCleared = 0;
        int row = _rows - 1;
        while (row >= 0)
        {
            if (IsRowFull(row))
            {
                RemoveRow(row);
                linesCleared++;
                // 上方一行已下移到当前索引，复查这一行才能处理相邻的满行。
            }
            else
            {
                row--;
            }
        }
        return linesCleared;
    }

    private bool IsRowFull(int row)
    {
        for (int x = 0; x < _columns; x++)
        {
            if (_grid[row, x] == null) return false;
        }
        return true;
    }

    private void RemoveRow(int row)
    {
        // 将 row 以上的所有行向下移动一行
        for (int y = row; y > 0; y--)
        {
            for (int x = 0; x < _columns; x++)
            {
                _grid[y, x] = _grid[y - 1, x];
            }
        }
        // 清空最顶行
        for (int x = 0; x < _columns; x++)
        {
            _grid[0, x] = null;
        }
    }
}

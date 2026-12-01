public class Board
{
    public const int Width = 12;  // 12列
    public const int Height = 16; // 16行

    // 存储已锁定方块的网格。null代表空格
    private TetrominoType?[,] _grid;

    public Board()
    {
        _grid = new TetrominoType?[Height, Width];
        Reset();
    }

    public void Reset()
    {
        // 将网格全部置为 null
        Array.Clear(_grid, 0, _grid.Length);
    }
    // 检查某个方块在指定坐标是否会碰撞（越界或碰到已固定方块）
    public bool CheckCollision(Piece piece, int targetX, int targetY)
    {
       //
        return false;
    }

    // 将方块永久固定在棋盘上
    public void LockPiece(Piece piece)
    {

    }

    // 判断新生成的方块是否直接碰撞
    public bool IsGameOver(Piece newPiece)
    {
        return CheckCollision(newPiece, newPiece.X, newPiece.Y);
    }

    // 返回棋盘的只读副本或直接暴露数组（为了性能可以直接返回引用，UI层只读即可）
    public TetrominoType?[,] GetGrid()
    {
        return _grid;
    }

    // 检查并消除满行，返回消除的行数（用于计分）
    public int ClearFullLines()
    {
        int linesCleared = 0;

        return linesCleared;
    }

    private bool IsRowFull(int row)
    {
        for (int x = 0; x < Width; x++)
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
            for (int x = 0; x < Width; x++)
            {
                _grid[y, x] = _grid[y - 1, x];
            }
        }
        // 清空最顶行
        for (int x = 0; x < Width; x++)
        {
            _grid[0, x] = null;
        }
    }
}

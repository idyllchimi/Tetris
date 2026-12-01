// 1. 定义7种方块类型（供UI和逻辑层识别颜色）
public enum TetrominoType { I, J, L, O, S, T, Z }

// 2. 抽象类：定义所有方块的通用属性和方法
public abstract class Piece
{
    // 当前坐标（左上角在棋盘中的位置）
    public int X { get; set; }
    public int Y { get; set; }

    // 方块类型（UI层根据这个去拿颜色）
    public TetrominoType Type { get; protected set; }

    // 形状矩阵 (1代表有砖块，0代表空)
    public int[,] Shape { get; protected set; }

    // 虚方法：旋转。默认实现顺时针旋转矩阵
    public virtual void Rotate()
    {
        int rows = Shape.GetLength(0);
        int cols = Shape.GetLength(1);
        int[,] newShape = new int[cols, rows];
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
                newShape[j, rows - 1 - i] = Shape[i, j];
        Shape = newShape;
    }

    // 虚方法：获取当前占据的格子位置（方便 Board 做碰撞检测）
    public virtual List<(int x, int y)> GetOccupiedCells()
    {
        var cells = new List<(int, int)>();
        for (int i = 0; i < Shape.GetLength(0); i++)
            for (int j = 0; j < Shape.GetLength(1); j++)
                if (Shape[i, j] == 1)
                    cells.Add((X + j, Y + i));
        return cells;
    }
}

// 3. 具体的标准方块（直接处理除了O和I以外的方块，或者全部用配置生成）
public class StandardPiece : Piece
{
    public StandardPiece(TetrominoType type, int[,] shape)
    {
        Type = type;
        Shape = shape;
        X = 3; // 初始出场位置
        Y = 0;
    }

    // 可以在这里重写 Rotate 对 O 和 I 做特殊处理
    public override void Rotate()
    {
        if (Type == TetrominoType.O) return; // O型不旋转
        base.Rotate();
    }
}

// 4. 外接的随机生成器（强烈推荐 7-Bag 算法）
public class PieceFactory
{
    private Queue<Piece> _bag = new Queue<Piece>();
    private Random _random = new Random();

    public Piece GetNextPiece()
    {
        if (_bag.Count == 0) FillBag();
        return _bag.Dequeue();
    }

    private void FillBag()
    {
        var types = Enum.GetValues<TetrominoType>().ToList();
        // 洗牌算法
        for (int i = types.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (types[i], types[j]) = (types[j], types[i]);
        }

        foreach (var type in types)
        {
            // 根据类型拿到对应的形状矩阵（这里简化成方法，实际中可放静态字典）
            var shape = GetShapeByType(type);
            _bag.Enqueue(new StandardPiece(type, shape));
        }
    }

    // ... 实现 GetShapeByType 返回对应的 int[,] 矩阵
}
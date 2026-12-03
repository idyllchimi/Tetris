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
    // internal set：GameEngine 与 Piece 在同一程序集，旋转失败回滚时需要恢复形状
    public int[,] Shape { get; internal set; } = new int[0, 0];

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

// 3. 具体的标准方块
public class StandardPiece : Piece
{
    public StandardPiece(TetrominoType type, int[,] shape)
    {
        Type = type;
        Shape = shape;
        X = 3; // 默认出场位置，工厂会按棋盘宽度重新设置
        Y = 0;
    }

    // O 型不旋转；其余交给基类的矩阵旋转
    public override void Rotate()
    {
        if (Type == TetrominoType.O) return;
        base.Rotate();
    }
}

// 4. 方块工厂：形状表 + 7-Bag 发牌 + 出生位置
public class PieceFactory
{
    // 形状表只在类型初始化时创建一次；对外返回克隆，避免旋转污染静态定义
    private static readonly IReadOnlyDictionary<TetrominoType, int[,]> ShapeTable = BuildShapeTable();

    private readonly Queue<Piece> _bag = new();
    private readonly Random _random;
    private readonly int _boardWidth;

    // 记录种子，回放时用同一个种子即可复现方块序列
    public int Seed { get; }

    public PieceFactory(int seed, int boardWidth = 12)
    {
        if (boardWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(boardWidth));

        Seed = seed;
        _boardWidth = boardWidth;
        _random = new Random(seed);
    }

    public Piece GetNextPiece()
    {
        if (_bag.Count == 0) FillBag();
        return _bag.Dequeue();
    }

    // 7-Bag：每袋包含 7 种方块各一次，洗牌后依次取出
    private void FillBag()
    {
        var types = Enum.GetValues<TetrominoType>().ToList();

        // Fisher-Yates 洗牌
        for (int i = types.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (types[i], types[j]) = (types[j], types[i]);
        }

        foreach (var type in types)
            _bag.Enqueue(CreatePiece(type));
    }

    private Piece CreatePiece(TetrominoType type)
    {
        int[,] shape = GetShapeByType(type);
        return new StandardPiece(type, shape)
        {
            // 水平居中；12 列时 I 的 X=4，O 的 X=5，3 格宽的 X=4
            X = (_boardWidth - shape.GetLength(1)) / 2,
            Y = 0
        };
    }

    // 返回克隆，保证每个 Piece 拿到独立的形状数组
    private static int[,] GetShapeByType(TetrominoType type)
    {
        if (!ShapeTable.TryGetValue(type, out int[,]? shape))
            throw new ArgumentOutOfRangeException(nameof(type), type, "未知的方块类型");

        return (int[,])shape!.Clone();
    }

    private static IReadOnlyDictionary<TetrominoType, int[,]> BuildShapeTable()
    {
        return new Dictionary<TetrominoType, int[,]>
        {
            // I：4×4，横条在第 2 行
            [TetrominoType.I] = new int[,]
            {
                { 0, 0, 0, 0 },
                { 1, 1, 1, 1 },
                { 0, 0, 0, 0 },
                { 0, 0, 0, 0 }
            },

            // J
            [TetrominoType.J] = new int[,]
            {
                { 1, 0, 0 },
                { 1, 1, 1 },
                { 0, 0, 0 }
            },

            // L
            [TetrominoType.L] = new int[,]
            {
                { 0, 0, 1 },
                { 1, 1, 1 },
                { 0, 0, 0 }
            },

            // O：2×2，不旋转
            [TetrominoType.O] = new int[,]
            {
                { 1, 1 },
                { 1, 1 }
            },

            // S
            [TetrominoType.S] = new int[,]
            {
                { 0, 1, 1 },
                { 1, 1, 0 },
                { 0, 0, 0 }
            },

            // T
            [TetrominoType.T] = new int[,]
            {
                { 0, 1, 0 },
                { 1, 1, 1 },
                { 0, 0, 0 }
            },

            // Z
            [TetrominoType.Z] = new int[,]
            {
                { 1, 1, 0 },
                { 0, 1, 1 },
                { 0, 0, 0 }
            }
        };
    }
}

// 定义玩家操作枚举
public enum PlayerAction { MoveLeft, MoveRight, Rotate, SoftDrop, HardDrop }

// 定义一个记录条目
public struct ReplayFrame
{
    public long FrameNumber; // 当前是游戏的第几帧（或毫秒数）
    public PlayerAction Action; // 玩家做了什么操作
}

// 回放管理类
public class GameReplay
{
    public int Seed { get; set; } // 核心：保存种子！
    public List<ReplayFrame> Actions { get; set; } = new List<ReplayFrame>();

    // 保存到文件...
    // 从文件读取...
}
public class GameState
{
    public int[,] BoardGrid { get; set; } // 当前棋盘的固定砖块
    public TetrominoType CurrentPieceType { get; set; }
    public int[,] CurrentPieceShape { get; set; }
    public int CurrentPieceX { get; set; }
    public int CurrentPieceY { get; set; }
    public int Seed { get; set; } // 种子依然要存，为了生成后面的方块
    public int Score { get; set; }
    // ...
}

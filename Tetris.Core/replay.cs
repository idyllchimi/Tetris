// 定义玩家操作枚举
public enum PlayerAction { MoveLeft, MoveRight, Rotate, SoftDrop, HardDrop,tick }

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
public class ReplayRecorder
{
    private GameReplay _currentReplay;
    private GameEngine _engine;

    public ReplayRecorder(GameEngine engine)
    {
        _engine = engine;
        // 初始化你的录像带，存下种子
      
    }

    // 每次玩家操作或时钟流逝时调用
    public void Record(PlayerAction action)
    {
        // 我们借用引擎的当前帧数作为时间戳
        _currentReplay.Actions.Add(new ReplayFrame
        {
            FrameNumber = _engine.CurrentFrame, // 假设引擎里有个 CurrentFrame 计数
            Action = action
        });
    }

    // 游戏结束时，保存你的 GameReplay 对象（序列化为JSON等）
    public void SaveToFile(string path)
    {
        // 这里用你的保存逻辑...
    }
}
//上面是录制种子的过程，下面做一个新的类，把种子播放。随时间正常流逝的帧数变化我写在gameengine中，不要重新写。
public class GameEngine
{
    // 核心组件
    private Board _board;
    private PieceFactory _pieceFactory;
    private Piece _currentPiece;
    private Piece _nextPiece;

    // 游戏状态
    public int Score { get; private set; }
    public bool IsGameOver { get; private set; }

    // 本局随机种子，回放时用同一个种子重建方块序列
    public int Seed { get; }

    // 事件通知（UI层订阅这些事件来刷新画面）
    public event Action OnBoardUpdated;      // 棋盘或方块发生变化，需要重绘
    public event Action OnGameOver;          // 游戏结束
    public event Action<int> OnScoreChanged; // 分数变化

    public GameEngine(int seed) // 传入种子，方便回放
    {
        _board = new Board();
        _pieceFactory = new PieceFactory(seed);
        Seed = seed;
        Score = 0;
        IsGameOver = false;
    }

    public void StartGame()
    {
        _currentPiece = _pieceFactory.GetNextPiece();
        _nextPiece = _pieceFactory.GetNextPiece();

        if (_board.CheckCollision(_currentPiece, _currentPiece.X, _currentPiece.Y))
        {
            TriggerGameOver();
        }
        OnBoardUpdated?.Invoke();
    }

    // UI 层可以获取当前状态的方法
    public Board GetBoard() => _board;
    public Piece GetCurrentPiece() => _currentPiece;
    public Piece GetNextPiece() => _nextPiece;

    // 左移
    public void MoveLeft()
    {
    }

    // 右移
    public void MoveRight()
    {
        
    }

    // 软降（加速下落）
    public void SoftDrop()
    {
        //注意触发新方块生成
    }

    // 硬降（瞬间到底）
    public void HardDrop()
    {
        //注意触发新方块生成
    }
    //踢墙逻辑
    public void RotatePiece()
    {
        if (IsGameOver) return;

        // 1. 记录旋转前的状态
        var oldShape = (int[,])_currentPiece.Shape.Clone();

        // 2. 尝试旋转方块
        _currentPiece.Rotate();

        // 3. 如果旋转后没碰撞，直接成功
        if (!_board.CheckCollision(_currentPiece, _currentPiece.X, _currentPiece.Y))
        {
            OnBoardUpdated?.Invoke();
            return;
        }

        // 4. 踢墙尝试（Wall Kick）：尝试左移1格、右移1格、上移1格（或更多）
        int[] kickOffsetsX = { -1, 1, -2, 2 }; // 尝试左右移动
        int[] kickOffsetsY = { 0, -1 };       // 尝试向上抬升

        foreach (int offsetY in kickOffsetsY)
        {
            foreach (int offsetX in kickOffsetsX)
            {
                int kickX = _currentPiece.X + offsetX;
                int kickY = _currentPiece.Y + offsetY;

                if (!_board.CheckCollision(_currentPiece, kickX, kickY))
                {
                    // 找到合适的偏移位置，应用踢墙
                    _currentPiece.X = kickX;
                    _currentPiece.Y = kickY;
                    OnBoardUpdated?.Invoke();
                    return;
                }
            }
        }

        // 5. 所有尝试都失败，回退旋转状态
        _currentPiece.Shape = oldShape;
    }
    // 回放帧号：只由 Tick() 自增，UI 不要手动修改
    public int CurrentFrame { get; set; }
    // 由 UI 层的 Timer 定时调用（例如每 500ms 调用一次），实现自动下落
    public void Tick()
    {
        if (IsGameOver) return;
        SoftDrop(); // 自动下落本质上就是一次软降
        CurrentFrame++; // 每个处理完的逻辑帧自增一次，供回放时间戳使用
    }

    private void LockAndSpawnNext()
    {
        // 1. 把当前方块固定到棋盘上

        // 2. 检查并消除满行
        
        // 3. 生成新方块
       
        // 4. 检查新方块出生是否直接碰撞（Game Over）
       
    }

    private void UpdateScore(int lines)
    {
        // 经典计分：1行100，2行300，3行500，4行800
       
    }

    private void TriggerGameOver()
    {
        IsGameOver = true;
        OnGameOver?.Invoke();
    }
}
public class GameEngine
{
    // 核心组件
    private readonly Board _board;
    private PieceFactory _pieceFactory;
    // StartGame 发出首块和预告块后，这两个字段才有值。
    private Piece _currentPiece = null!;
    private Piece _nextPiece = null!;

    // 游戏状态
    public int Score { get; private set; }
    public int Lines { get; private set; }
    public int Level { get; private set; } = 1;
    public bool IsGameOver { get; private set; }

    // 界面显示用的十六进制分数（不带 0x 前缀）
    public string ScoreHex => Score.ToString("X");

    // 当前等级对应的自动下落间隔，UI 可据此设置 Timer.Interval
    public int FallIntervalMs => GameRules.FallIntervalMsForLevel(Level);

    // 本局随机种子，回放时用同一个种子重建方块序列
    public int Seed { get; }

    // 界面订阅这些事件，按需刷新棋盘、分数或处理游戏结束。
    public event Action? OnBoardUpdated;      // 棋盘或方块发生变化，需要重绘
    public event Action? OnGameOver;          // 游戏结束
    public event Action<int>? OnPieceLocked; // 每次落定一次，参数为本次消行数
    public event Action? OnBoardCleared;
    public event Action<int>? OnScoreChanged; // 分数变化
    public event Action<int>? OnLinesChanged; // 已消行数变化
    public event Action<int>? OnLevelChanged; // 等级变化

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
        // 重开时用原种子重建方块序列，避免从上一局已经用过的袋子继续取块。
        if (_currentPiece != null)
            _pieceFactory = new PieceFactory(Seed);

        bool statsChanged = Score != 0 || Lines != 0 || Level != 1;
        _board.Reset();
        Score = 0;
        Lines = 0;
        Level = 1;
        CurrentFrame = 0;
        IsGameOver = false;
        _currentPiece = _pieceFactory.GetNextPiece();
        _nextPiece = _pieceFactory.GetNextPiece();

        if (statsChanged)
        {
            OnScoreChanged?.Invoke(Score);
            OnLinesChanged?.Invoke(Lines);
            OnLevelChanged?.Invoke(Level);
        }

        if (_board.IsGameOver(_currentPiece))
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
        if (IsGameOver || _currentPiece == null) return;

        int targetX = _currentPiece.X - 1;
        if (_board.CheckCollision(_currentPiece, targetX, _currentPiece.Y)) return;

        _currentPiece.X = targetX;
        OnBoardUpdated?.Invoke();
    }

    // 右移
    public void MoveRight()
    {
        if (IsGameOver || _currentPiece == null) return;

        int targetX = _currentPiece.X + 1;
        if (_board.CheckCollision(_currentPiece, targetX, _currentPiece.Y)) return;

        _currentPiece.X = targetX;
        OnBoardUpdated?.Invoke();
    }

    // 玩家软降和自动下落共用一步下落逻辑，下一格被挡住时就地锁定。
    public void SoftDrop()
    {
        if (IsGameOver || _currentPiece == null) return;

        int targetY = _currentPiece.Y + 1;
        if (_board.CheckCollision(_currentPiece, _currentPiece.X, targetY))
        {
            LockAndSpawnNext();
            return;
        }

        _currentPiece.Y = targetY;
        OnBoardUpdated?.Invoke();
    }

    // 逐格试探最低可达位置，确保硬降不会穿过已经锁定的方块。
    public void HardDrop()
    {
        if (IsGameOver || _currentPiece == null) return;

        while (!_board.CheckCollision(_currentPiece, _currentPiece.X, _currentPiece.Y + 1))
            _currentPiece.Y++;

        LockAndSpawnNext();
    }

    // 优先原地旋转，受阻时再试有限的踢墙偏移。
    public void RotatePiece()
    {
        if (IsGameOver || _currentPiece == null) return;

        // Rotate 会更新形状。保留原形状，以便所有候选位置都受阻时回退。
        var oldShape = (int[,])_currentPiece.Shape.Clone();

        _currentPiece.Rotate();

        if (!_board.CheckCollision(_currentPiece, _currentPiece.X, _currentPiece.Y))
        {
            OnBoardUpdated?.Invoke();
            return;
        }

        // 外层先试同一高度，再试上抬一格。原地位置已检查过，搜索时跳过。
        int[] kickOffsetsX = { 0, -1, 1, -2, 2 };
        int[] kickOffsetsY = { 0, -1 };

        foreach (int offsetY in kickOffsetsY)
        {
            foreach (int offsetX in kickOffsetsX)
            {
                if (offsetX == 0 && offsetY == 0) continue;
                int kickX = _currentPiece.X + offsetX;
                int kickY = _currentPiece.Y + offsetY;

                if (!_board.CheckCollision(_currentPiece, kickX, kickY))
                {
                    _currentPiece.X = kickX;
                    _currentPiece.Y = kickY;
                    OnBoardUpdated?.Invoke();
                    return;
                }
            }
        }

        // 只有找到可用位置才会提交坐标，所以失败时仅需恢复形状。
        _currentPiece.Shape = oldShape;
    }

    // 回放帧号。StartGame 归零，Tick 负责推进，界面只读取。
    public int CurrentFrame { get; set; }

    // 界面的定时器或回放播放器调用此方法，每次推进一个逻辑帧。
    public void Tick()
    {
        if (IsGameOver || _currentPiece == null) return;
        SoftDrop();
        CurrentFrame++; // 即使本次下落导致游戏结束，这个已执行的逻辑帧也要计入。
    }

    private void LockAndSpawnNext()
    {
        _board.LockPiece(_currentPiece);
        int linesCleared = _board.ClearFullLines();
        // 上一次展示的预告块直接成为活动块，再从工厂补一个预告块。
        _currentPiece = _nextPiece;
        _nextPiece = _pieceFactory.GetNextPiece();

        UpdateScore(linesCleared);
        OnPieceLocked?.Invoke(linesCleared);
        // 根据消行后的网格检查新活动块的出生位置，避免已移除的格子导致误判。
        if (_board.IsGameOver(_currentPiece))
            TriggerGameOver();

        OnBoardUpdated?.Invoke();
    }

    // 清屏保留活动块、预告块和消行进度，连续使用时防止分数溢出。
    public void ClearBoard()
    {
        if (IsGameOver || _currentPiece == null) return;
        _board.Reset();
        Score = (int)Math.Min(int.MaxValue, Score * 10L);
        OnScoreChanged?.Invoke(Score);
        OnBoardCleared?.Invoke();
        OnBoardUpdated?.Invoke();
    }

    private void UpdateScore(int lines)
    {
        if (lines <= 0) return;

        // 课程规定每消一行得 100 分，事件传给订阅者的是累计分数。
        Score = (int)Math.Min(int.MaxValue, Score + 100L * lines);
        Lines += lines;

        int newLevel = GameRules.LevelForLines(Lines);
        bool levelChanged = newLevel != Level;
        Level = newLevel;

        OnScoreChanged?.Invoke(Score);
        OnLinesChanged?.Invoke(Lines);
        if (levelChanged)
            OnLevelChanged?.Invoke(Level);
    }

    private void TriggerGameOver()
    {
        IsGameOver = true;
        OnGameOver?.Invoke();
    }
}

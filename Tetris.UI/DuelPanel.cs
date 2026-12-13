using Timer = System.Windows.Forms.Timer;

namespace Tetris.UI;

// 两块棋盘共用一个时钟，各自按等级计算下一次下落时间。
internal sealed class DuelPanel : Control
{
    private sealed class Side
    {
        public readonly BoardPanel Board = new();
        public readonly DirectionCode Code = new();
        public GameEngine Engine = null!;
        public int Elapsed;
    }

    private readonly Side[] _sides = [new(), new()];
    private readonly Timer _timer = new() { Interval = 16 };
    private readonly Dictionary<Keys, long> _held = new();
    private long _lastTick;
    private bool _paused;
    private string? _result;
    public event Action<string>? Finished;
    public bool IsFinished => _result != null;
    public bool IsPaused => _paused;

    public DuelPanel()
    {
        DoubleBuffered = ResizeRedraw = true;
        foreach (var side in _sides) Controls.Add(side.Board);
        _timer.Tick += (_, _) => Advance();
        Disposed += (_, _) => _timer.Dispose();
    }

    public void Start(GameAudio audio)
    {
        Stop();
        _result = null;
        _paused = false;
        int seed = Random.Shared.Next(1, int.MaxValue);
        foreach (var side in _sides)
        {
            side.Elapsed = 0;
            side.Engine = new GameEngine(seed);
            side.Engine.OnBoardUpdated += () => RefreshSide(side);
            side.Engine.OnBoardCleared += side.Board.Celebrate;
            side.Engine.StartGame();
        }
        audio.Start(_sides[0].Engine, _sides[1].Engine);
        _lastTick = Environment.TickCount64;
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
        ReleaseKeys();
        foreach (var side in _sides) side.Board.ResetEffects();
    }

    public void TogglePause()
    {
        if (IsFinished) return;
        _paused = !_paused;
        ReleaseKeys();
        _lastTick = Environment.TickCount64;
        _timer.Enabled = !_paused;
        foreach (var side in _sides) RefreshSide(side);
    }

    public void ReleaseKeys()
    {
        _held.Clear();
        foreach (var side in _sides) side.Code.Reset();
    }

    public void Release(Keys key) => _held.Remove(key);

    public void Press(Keys key)
    {
        if (IsFinished || _paused || _held.ContainsKey(key)) return;
        int index = key switch
        {
            Keys.A or Keys.D or Keys.W or Keys.S or Keys.Space => 0,
            Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Enter => 1,
            _ => -1
        };
        if (index < 0) return;
        var side = _sides[index];
        bool soft = key is Keys.S or Keys.Down;
        bool repeat = soft || key is Keys.A or Keys.D or Keys.Left or Keys.Right;
        _held[key] = repeat ? Environment.TickCount64 + (soft ? 110 : 170) : long.MaxValue;
        if (side.Code.Push(key, wasd: index == 0)) side.Engine.ClearBoard();
        else Apply(key);
        CheckResult();
    }

    private void Apply(Keys key)
    {
        var left = _sides[0].Engine;
        var right = _sides[1].Engine;
        switch (key)
        {
            case Keys.A: left.MoveLeft(); break;
            case Keys.D: left.MoveRight(); break;
            case Keys.W: left.RotatePiece(); break;
            case Keys.S: left.SoftDrop(); break;
            case Keys.Space: left.HardDrop(); break;
            case Keys.Left: right.MoveLeft(); break;
            case Keys.Right: right.MoveRight(); break;
            case Keys.Up: right.RotatePiece(); break;
            case Keys.Down: right.SoftDrop(); break;
            case Keys.Enter: right.HardDrop(); break;
        }
    }

    private void Advance()
    {
        long now = Environment.TickCount64;
        int delta = (int)Math.Min(250, now - _lastTick);
        _lastTick = now;
        foreach (var side in _sides)
        {
            side.Elapsed += delta;
            while (side.Elapsed >= side.Engine.FallIntervalMs && !side.Engine.IsGameOver)
            {
                side.Elapsed -= side.Engine.FallIntervalMs;
                side.Engine.Tick();
            }
        }
        foreach (var key in _held.Keys.ToArray())
        {
            if (now < _held[key]) continue;
            Apply(key);
            _held[key] = now + (key is Keys.S or Keys.Down ? 45 : 55);
        }
        CheckResult();
    }

    private void CheckResult()
    {
        bool left = _sides[0].Engine.IsGameOver, right = _sides[1].Engine.IsGameOver;
        if (!left && !right) return;
        _result = left && right ? "平局" : left ? "玩家二获胜" : "玩家一获胜";
        Stop();
        Invalidate();
        Finished?.Invoke(_result);
    }

    private void RefreshSide(Side side)
    {
        side.Board.Snapshot = GameSnapshot.Capture(side.Engine, _paused);
        Invalidate(new Rectangle(0, 0, Width, 74));
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        for (int i = 0; i < 2; i++)
            _sides[i].Board.SetBounds(i * Width / 2 + 6, 74, Math.Max(1, Width / 2 - 12), Math.Max(1, Height - 108));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        using var title = new Font("Microsoft YaHei UI", 19, FontStyle.Bold, GraphicsUnit.Pixel);
        using var small = new Font("Microsoft YaHei UI", 14, FontStyle.Regular, GraphicsUnit.Pixel);
        for (int i = 0; i < 2; i++)
        {
            var board = _sides[i].Board;
            if (board.Snapshot is not { } snapshot) continue;
            int x = board.Left + 10;
            var accent = i == 0 ? Color.Turquoise : Color.FromArgb(255, 174, 106);
            string name = i == 0 ? "玩家一" : "玩家二";
            string keys = i == 0 ? "A / D 移动   W 旋转   S 软降   空格 硬降" : "← / → 移动   ↑ 旋转   ↓ 软降   回车 硬降";
            if (_result != null)
                name += _result == "平局" ? " · 平局" : snapshot.IsGameOver ? " · 落败" : " · 获胜";
            TextRenderer.DrawText(g, name, title, new Point(x, 6), accent);
            TextRenderer.DrawText(g, $"得分 {ScoreDisplay.Format(snapshot.Score)}    消行 {snapshot.Lines}    等级 {snapshot.Level}",
                small, new Point(x, 40), Theme.TextPrimary);
            BoardRenderer.DrawNextPiece(g, new Rectangle(board.Right - 85, 2, 80, 64), snapshot);
            TextRenderer.DrawText(g, keys, small, new Rectangle(board.Left, board.Bottom, board.Width, 34),
                accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}

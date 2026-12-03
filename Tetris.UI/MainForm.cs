using System;
using System.Windows.Forms;

namespace Tetris.UI
{
    public partial class MainForm : Form
    {
        private readonly HighScoreStore _highScoreStore = new();
        private HighScoreData _highScore = new();
        private Label _statusLabel = null!;
        private string? _highScoreError;

        private GameEngine _engine = null!;
        private System.Windows.Forms.Timer _gameTimer = null!;
        private System.Windows.Forms.Timer _inputTimer = null!;

        public MainForm()
        {
            InitializeComponent();
            DoubleBuffered = true; // 开启双缓冲，减少重绘闪烁
            KeyPreview = true;     // 确保窗体优先接收键盘事件

            _statusLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 32,
                Padding = new Padding(8, 0, 0, 0)
            };
            Controls.Add(_statusLabel);

            InitGame();
        }

        private void InitGame()
        {
            // 启动时自动读取高分 XML；文件缺失/损坏/被占用时退回 0 分并保留错误信息。
            HighScoreLoadResult highScore = _highScoreStore.Load();
            _highScore = highScore.Data;
            _highScoreError = highScore.ErrorMessage;

            // 暂时使用随机种子；接入回放后可由读入的 replay.Seed 创建
            _engine = new GameEngine(new Random().Next());

            _engine.OnBoardUpdated += () =>
            {
                Invalidate();
                UpdateStatus();
            };
            _engine.OnScoreChanged += _ => UpdateStatus();
            _engine.OnLinesChanged += _ => UpdateStatus();
            _engine.OnLevelChanged += _ =>
            {
                _gameTimer.Interval = _engine.FallIntervalMs;
                UpdateStatus();
            };
            _engine.OnGameOver += () =>
            {
                _gameTimer.Stop();
                _inputTimer.Stop();
                SaveHighScore();
                UpdateStatus();
                MessageBox.Show("Game Over!");
            };

            // 游戏主定时器：控制自动下落；一次 Tick 记一个逻辑帧
            _gameTimer = new System.Windows.Forms.Timer { Interval = _engine.FallIntervalMs };
            _gameTimer.Tick += (_, _) =>
            {
                _engine.Tick();
                _gameTimer.Interval = _engine.FallIntervalMs;
            };
            _gameTimer.Start();

            // 输入检测定时器：后续用于长按连续移动
            _inputTimer = new System.Windows.Forms.Timer { Interval = 80 };
            _inputTimer.Tick += InputTimer_Tick;
            _inputTimer.Start();

            _engine.StartGame();
            _gameTimer.Interval = _engine.FallIntervalMs;
            UpdateStatus();
        }

        private void InputTimer_Tick(object? sender, EventArgs e)
        {
            // TODO: 维护按键状态并调用 engine.MoveLeft()/MoveRight()/SoftDrop()，
            // 同时把操作同步给 ReplayRecorder。当前只保留骨架，确保 UI 工程能编译。
        }

        private void UpdateStatus()
        {
            string text = $"Score 0x{_engine.ScoreHex}   Level {_engine.Level}   Lines {_engine.Lines}   High 0x{_highScore.Score:X}";
            if (!string.IsNullOrWhiteSpace(_highScoreError))
                text += $"   [{_highScoreError}]";

            _statusLabel.Text = text;
        }

        private void SaveHighScore()
        {
            if (!_highScoreStore.TryUpdateIfHigher(
                    _engine.Score,
                    _engine.Lines,
                    _engine.Level,
                    out bool updated,
                    out string? error))
            {
                _highScoreError = error;
                return;
            }

            _highScoreError = error;
            if (updated)
                _highScore = _highScoreStore.Load().Data;
        }
    }
}

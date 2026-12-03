using System;
using System.Windows.Forms;

namespace Tetris.UI
{
    public partial class MainForm : Form
    {
        private GameEngine _engine = null!;
        private System.Windows.Forms.Timer _gameTimer = null!;
        private System.Windows.Forms.Timer _inputTimer = null!;

        public MainForm()
        {
            InitializeComponent();
            DoubleBuffered = true; // 开启双缓冲，减少重绘闪烁
            KeyPreview = true;     // 确保窗体优先接收键盘事件

            InitGame();
        }

        private void InitGame()
        {
            // 暂时使用随机种子；接入回放后可由读入的 replay.Seed 创建
            _engine = new GameEngine(new Random().Next());

            _engine.OnBoardUpdated += () => Invalidate();
            _engine.OnGameOver += () =>
            {
                _gameTimer.Stop();
                _inputTimer.Stop();
                MessageBox.Show("Game Over!");
            };

            // 游戏主定时器：控制自动下落；一次 Tick 记一个逻辑帧
            _gameTimer = new System.Windows.Forms.Timer { Interval = 500 };
            _gameTimer.Tick += (_, _) => _engine.Tick();
            _gameTimer.Start();

            // 输入检测定时器：后续用于长按连续移动
            _inputTimer = new System.Windows.Forms.Timer { Interval = 80 };
            _inputTimer.Tick += InputTimer_Tick;
            _inputTimer.Start();

            _engine.StartGame();
        }

        private void InputTimer_Tick(object? sender, EventArgs e)
        {
            // TODO: 维护按键状态并调用 engine.MoveLeft()/MoveRight()/SoftDrop()，
            // 同时把操作同步给 ReplayRecorder。当前只保留骨架，确保 UI 工程能编译。
        }
    }
}

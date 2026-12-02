using System;
using System.Drawing;
using System.Windows.Forms;
using Tetris.Core; // 引入你的核心层命名空间

namespace Tetris.UI
{
    public partial class MainForm : Form
    {
        private GameEngine _engine;
        private Timer _gameTimer; // 控制下落和重绘
        private Timer _inputTimer; // 控制长按移动

        // 记录按键状态
        private bool _isLeftPressed;
        private bool _isRightPressed;
        private bool _isDownPressed;

        public MainForm()
        {
            InitializeComponent();
            this.DoubleBuffered = true; // 开启双缓冲，解决画面闪烁问题（重点！）
            this.KeyPreview = true;     // 确保窗体优先接收键盘事件

            InitGame();
        }

        private void InitGame()
        {
            // 初始化引擎（这里暂时用随机种子，后续可以改成从Replay读取）
            _engine = new GameEngine(new Random().Next());

            // 绑定事件
            _engine.OnBoardUpdated += () => this.Invalidate(); // 触发重绘
            _engine.OnGameOver += () => {
                _gameTimer.Stop();
                _inputTimer.Stop();
                MessageBox.Show("Game Over!");
            };

            // 游戏主定时器 (控制自动下落，例如 500ms 降一格)
            _gameTimer = new Timer { Interval = 500 };
            _gameTimer.Tick += (s, e) => _engine.Tick();
            _gameTimer.Start();

            // 输入检测定时器 (长按连续移动，例如 80ms 移一格)
            _inputTimer = new Timer { Interval = 80 };
            _inputTimer.Tick += InputTimer_Tick;
            _inputTimer.Start();

            _engine.StartGame();
        }
    }
}
//捕获键盘输入，返回核心层，让他们传回新的输入，完成vac

//做长按逻辑（避免用户一直按直接按到底，界面出现瞬移）

//做绘制界面，这方面我没什么经验不敢直接ai，只给你们做补充，已经固定的方块从board获取，正在移动的方块在piece中，每个砖块有单独枚举，做区分的话可以用枚举定义颜色

//还要做下一个方块的预告和分数面板，输入全部在game engine 中，上面的代码是我对过核心层计时器后你们可能要用的声明，觉得要添加的可以告诉我之后直接往上写
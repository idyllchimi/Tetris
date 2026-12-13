using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace Tetris.UI
{
    // 主窗体：把 Core 的 GameEngine 与界面连接起来。
    // 职责分工：
    // - 输入 → 转发给 GameEngine，并同步写进 ReplayRecorder；
    // - 渲染 → 每次变化都把引擎复制成 GameSnapshot，再交给面板绘制（界面从不修改引擎状态）；
    // - 高分、暂停、回放（保存/读取/暂停/倍速）也都在这一层编排。
    public partial class MainForm : Form
    {
        // 长按重复：首次延迟后按固定间隔重复，避免系统自动重复导致的节奏抖动。
        private const int HorizontalDelayMs = 170;
        private const int HorizontalRepeatMs = 55;
        private const int SoftDropDelayMs = 110;
        private const int SoftDropRepeatMs = 45;

        private const int SideMinWidth = 236;
        private const int SideMaxWidth = 360;
        private const int MinReplayLimit = 10;
        private const int MaxReplayLimit = 50;
        private const int DefaultReplayLimit = 20;

        private readonly HighScoreStore _highScoreStore = new();
        private readonly GameAudio _audio = new();
        private HighScoreData _highScore = new();
        private string? _highScoreError;

        private GameEngine? _engine;
        private ReplayRecorder? _recorder;
        private ReplayPlayer? _player;
        private GameSnapshot? _snapshot;
        private int _boardRevision;
        private string? _lastReplayPath;

        private readonly Timer _gameTimer = new();
        private readonly Timer _repeatTimer = new();
        private readonly Timer _replayTimer = new();

        private bool _isPlaying;
        private bool _isPaused;
        private bool _isReplayMode;
        private bool _autoReplaySaveAttempted;
        private int _replayLimit = DefaultReplayLimit;
        private int _replayStopFrame;
        private bool _replayHasPendingAtStop;

        private readonly HashSet<Keys> _heldKeys = new();
        private Keys _lastHorizontalKey = Keys.None;
        private long _nextHorizontalMs;
        private long _nextSoftDropMs;

        private string? _notice;
        private bool _noticeIsError;

        private BoardPanel _boardPanel = null!;
        private NextPiecePanel _nextPanel = null!;
        private StatsPanel _statsPanel = null!;
        private StatusStrip _statusStrip = null!;
        private ToolStripStatusLabel _statusLabel = null!;
        private Button _btnNewGame = null!;
        private Button _btnPause = null!;
        private Button _btnOpenReplay = null!;
        private Button _btnStopReplay = null!;
        private Button _btnSaveReplay = null!;
        private Button _btnSpeed1 = null!;
        private Button _btnSpeed2 = null!;
        private Button _btnSpeed4 = null!;
        private Button _btnReplayLimit = null!;

        public MainForm()
        {
            InitializeComponent();
            Disposed += (_, _) =>
            {
                _gameTimer.Dispose();
                _repeatTimer.Dispose();
                _replayTimer.Dispose();
                _audio.Dispose();
            };
            DoubleBuffered = true;
            KeyPreview = true;

            BuildUi();
            BuildNavigation();
            LayoutUi();
            WireTimers();
            LoadHighScore();
            ShowHome();
        }

        // ---------------------------------------------------------------- 界面搭建

        private void BuildUi()
        {
            _boardPanel = new BoardPanel();
            _nextPanel = new NextPiecePanel();
            _statsPanel = new StatsPanel();

            _btnNewGame = CreateButton("新开一局 (R)");
            _btnPause = CreateButton("暂停 (P)");
            _btnOpenReplay = CreateButton("打开回放 (O)");
            _btnSaveReplay = CreateButton("保存回放 (S)");
            _btnStopReplay = CreateButton("退出回放 (Esc)");
            _btnSpeed1 = CreateButton("1×");
            _btnSpeed2 = CreateButton("2×");
            _btnSpeed4 = CreateButton("4×");
            _btnReplayLimit = CreateButton($"上限{_replayLimit}");

            _btnNewGame.Click += (_, _) => RestartMatch();
            _btnPause.Click += (_, _) => TogglePause();
            _btnOpenReplay.Click += (_, _) => OpenReplayDialog();
            _btnSaveReplay.Click += (_, _) => SaveReplayDialog();
            _btnStopReplay.Click += (_, _) => StopReplay(finished: false);
            _btnSpeed1.Click += (_, _) => SetReplaySpeed(1.0);
            _btnSpeed2.Click += (_, _) => SetReplaySpeed(2.0);
            _btnSpeed4.Click += (_, _) => SetReplaySpeed(4.0);
            _btnReplayLimit.Click += (_, _) => ConfigureReplayLimit();

            _statusLabel = new ToolStripStatusLabel
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Theme.TextMuted
            };

            _statusStrip = new StatusStrip
            {
                SizingGrip = false,
                BackColor = Theme.PanelBack,
                ForeColor = Theme.TextMuted,
                RenderMode = ToolStripRenderMode.System
            };
            _statusStrip.Items.Add(_statusLabel);

            Controls.Add(_boardPanel);
            Controls.Add(_statsPanel);
            Controls.Add(_nextPanel);
            Controls.Add(_btnNewGame);
            Controls.Add(_btnPause);
            Controls.Add(_btnOpenReplay);
            Controls.Add(_btnSaveReplay);
            Controls.Add(_btnStopReplay);
            Controls.Add(_btnSpeed1);
            Controls.Add(_btnSpeed2);
            Controls.Add(_btnSpeed4);
            Controls.Add(_btnReplayLimit);
            Controls.Add(_statusStrip);
        }

        private static Button CreateButton(string text)
        {
            var button = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.ButtonBack,
                ForeColor = Theme.TextPrimary,
                TabStop = false,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                Font = new Font("Microsoft YaHei UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel)
            };

            button.FlatAppearance.BorderColor = Theme.PanelBorder;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(44, 51, 70);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(28, 33, 47);
            return button;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutUi();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            LayoutUi();
        }

        private void LayoutUi()
        {
            if (_btnMute is null || ClientSize.Width < 100)
                return;

            int margin = Math.Max(10, ClientSize.Width / 60);
            int statusHeight = _statusStrip is null ? 0 : _statusStrip.Height;
            int top = margin + 44;
            LayoutNavigation(margin, top, statusHeight);
            if (_screen != ScreenMode.Solo) return;
            int contentHeight = ClientSize.Height - statusHeight - margin - top;
            if (contentHeight < 120)
                contentHeight = Math.Max(60, ClientSize.Height - statusHeight - margin);

            int sideWidth = Math.Clamp((int)(ClientSize.Width * 0.26f), SideMinWidth, SideMaxWidth);
            int boardWidth = ClientSize.Width - sideWidth - margin * 3;
            if (boardWidth < 200)
                boardWidth = Math.Max(120, ClientSize.Width - sideWidth - margin * 2);

            _boardPanel.SetBounds(margin, top, boardWidth, contentHeight);

            int sideX = margin + boardWidth + margin;
            int gap = contentHeight < 560 ? 5 : 8;
            int buttonHeight = Math.Clamp(contentHeight / 18, 26, 44);
            int speedHeight = Math.Clamp(buttonHeight - 10, 24, 34);
            int free = contentHeight - (buttonHeight + gap) * 5 - speedHeight - 10;
            int statsHeight = Math.Clamp((int)(free * .59f), 142, 236);
            int nextHeight = Math.Clamp(free - statsHeight, 72, 170);

            _statsPanel.SetBounds(sideX, top, sideWidth, statsHeight);
            _nextPanel.SetBounds(sideX, top + statsHeight + 10, sideWidth, nextHeight);

            int y = top + statsHeight + nextHeight + 20;

            PlaceButton(_btnNewGame, sideX, sideWidth, ref y, buttonHeight);
            PlaceButton(_btnPause, sideX, sideWidth, ref y, buttonHeight);
            PlaceButton(_btnOpenReplay, sideX, sideWidth, ref y, buttonHeight);
            PlaceButton(_btnSaveReplay, sideX, sideWidth, ref y, buttonHeight - 4);
            PlaceButton(_btnStopReplay, sideX, sideWidth, ref y, buttonHeight - 4);

            y += 2;
            int speedGap = 6;
            int speedWidth = Math.Max(28, (sideWidth - speedGap * 3 - 76) / 3);

            _btnSpeed1.SetBounds(sideX, y, speedWidth, speedHeight);
            _btnSpeed2.SetBounds(sideX + speedWidth + speedGap, y, speedWidth, speedHeight);
            _btnSpeed4.SetBounds(sideX + (speedWidth + speedGap) * 2, y, speedWidth, speedHeight);
            int limitOffset = (speedWidth + speedGap) * 3;
            _btnReplayLimit.SetBounds(sideX + limitOffset, y, sideWidth - limitOffset, speedHeight);

            void PlaceButton(Button button, int x, int width, ref int top, int height)
            {
                button.SetBounds(x, top, width, height);
                top += height + gap;
            }
        }

        // ---------------------------------------------------------------- 定时器

        private void WireTimers()
        {
            _gameTimer.Interval = GameRules.BaseFallIntervalMs;
            _gameTimer.Tick += GameTimer_Tick;

            _repeatTimer.Interval = 30;
            _repeatTimer.Tick += RepeatTimer_Tick;

            _replayTimer.Interval = GameRules.BaseFallIntervalMs;
            _replayTimer.Tick += ReplayTimer_Tick;
        }

        private void GameTimer_Tick(object? sender, EventArgs e)
        {
            if (!_isPlaying || _isPaused || _engine is null || _engine.IsGameOver)
                return;

            // 一次 Timer 只推进一个逻辑帧；帧号由引擎自己维护。
            _engine.Tick();

            int interval = _engine.FallIntervalMs;
            if (_gameTimer.Interval != interval)
                _gameTimer.Interval = interval;
        }

        private void RepeatTimer_Tick(object? sender, EventArgs e)
        {
            if (!_isPlaying || _isPaused || _engine is null || _engine.IsGameOver)
                return;

            long now = Environment.TickCount64;

            if (_lastHorizontalKey != Keys.None && _heldKeys.Contains(_lastHorizontalKey) && now >= _nextHorizontalMs)
            {
                PerformAction(_lastHorizontalKey == Keys.Left ? PlayerAction.MoveLeft : PlayerAction.MoveRight);
                _nextHorizontalMs = now + HorizontalRepeatMs;
            }

            if (_heldKeys.Contains(Keys.Down) && now >= _nextSoftDropMs)
            {
                PerformAction(PlayerAction.SoftDrop);
                _nextSoftDropMs = now + SoftDropRepeatMs;
            }
        }

        private void ReplayTimer_Tick(object? sender, EventArgs e)
        {
            if (_player is null || _player.IsPaused)
                return;

            // 回放时只调用 Advance()，不要再单独调用 engine.Tick()。
            _player.Advance();
            RefreshFromEngine();

            // 结束判定：录制时间轴的最后一段操作发生在 FinalFrame 上，
            // Advance 会先应用「本帧操作」再 Tick，所以要给它多一帧把最后几步走完。
            bool reachedEnd = _player.CurrentFrame > _replayStopFrame
                              || (_player.CurrentFrame == _replayStopFrame && !_replayHasPendingAtStop);

            if (_player.IsFinished || reachedEnd)
                StopReplay(finished: true);
        }

        // ---------------------------------------------------------------- 开局与引擎事件

        private void StartNewGame()
        {
            ChangeScreen(ScreenMode.Solo);
            _player = null;
            _isReplayMode = false;
            _isPaused = false;
            _isPlaying = true;
            _heldKeys.Clear();
            _lastHorizontalKey = Keys.None;

            int seed = Random.Shared.Next(1, int.MaxValue);
            var engine = new GameEngine(seed);

            engine.OnBoardUpdated += OnEngineBoardUpdated;
            engine.OnBoardCleared += _boardPanel.Celebrate;
            engine.OnGameOver += OnEngineGameOver;
            engine.OnScoreChanged += _ => SyncChrome();
            engine.OnLinesChanged += _ => SyncChrome();
            engine.OnLevelChanged += _ =>
            {
                if (_gameTimer.Interval != engine.FallIntervalMs)
                    _gameTimer.Interval = engine.FallIntervalMs;
                SyncChrome();
            };

            _engine = engine;
            _recorder = new ReplayRecorder(engine);
            _autoReplaySaveAttempted = false;
            _boardRevision = 0;

            engine.StartGame();

            if (!engine.IsGameOver)
            {
                _audio.Start(engine);
                _gameTimer.Interval = engine.FallIntervalMs;
                _gameTimer.Start();
                _repeatTimer.Start();
            }

            SetNotice($"新的一局 · 种子 {seed} · 回放会记下这个种子", error: false);
            RefreshFromEngine();
            SyncChrome();
        }

        private void OnEngineBoardUpdated()
        {
            _boardRevision++;
            RefreshFromEngine();
        }

        private void OnEngineGameOver()
        {
            _audio.StopMusic();
            _isPlaying = false;
            _gameTimer.Stop();
            _repeatTimer.Stop();
            _heldKeys.Clear();
            _lastHorizontalKey = Keys.None;

            if (!_isReplayMode)
            {
                SaveHighScore();
                AutoSaveReplay();
            }

            RefreshFromEngine();
            SyncChrome();
        }

        private void StopAllTimers()
        {
            _gameTimer.Stop();
            _repeatTimer.Stop();
            _replayTimer.Stop();
        }

        // ---------------------------------------------------------------- 输入

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if ((keyData & (Keys.Control | Keys.Alt)) != 0 || key == Keys.None)
                return base.ProcessCmdKey(ref msg, keyData);

            bool repeated = (msg.LParam.ToInt64() & (1L << 30)) != 0;
            if (HandleNavigation(key, repeated) || HandleGameKey(key))
                return true;

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private bool HandleGameKey(Keys key)
        {
            if (_isReplayMode)
                return HandleReplayKey(key);

            switch (key)
            {
                case Keys.O:
                    OpenReplayDialog();
                    return true;
                case Keys.S:
                    SaveReplayDialog();
                    return true;
            }

            if (!_isPlaying || _isPaused)
                return false;

            switch (key)
            {
                case Keys.Left:
                    BeginHorizontalHold(Keys.Left);
                    return true;
                case Keys.Right:
                    BeginHorizontalHold(Keys.Right);
                    return true;
                case Keys.Down:
                    BeginSoftDropHold();
                    return true;
                case Keys.Up:
                case Keys.X:
                    PerformAction(PlayerAction.Rotate);
                    return true;
                case Keys.Space:
                case Keys.Enter:
                    PerformAction(PlayerAction.HardDrop);
                    return true;
            }

            return false;
        }

        private bool HandleReplayKey(Keys key)
        {
            switch (key)
            {
                case Keys.Space:
                    TogglePause();
                    return true;
                case Keys.D1:
                case Keys.NumPad1:
                    SetReplaySpeed(1.0);
                    return true;
                case Keys.D2:
                case Keys.NumPad2:
                    SetReplaySpeed(2.0);
                    return true;
                case Keys.D4:
                case Keys.NumPad4:
                    SetReplaySpeed(4.0);
                    return true;
                case Keys.O:
                    OpenReplayDialog();
                    return true;
            }

            return false;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            _duel.Release(e.KeyCode);

            if (!_heldKeys.Remove(e.KeyCode))
                return;

            if (e.KeyCode == _lastHorizontalKey)
            {
                _lastHorizontalKey = _heldKeys.Contains(Keys.Left) ? Keys.Left
                    : _heldKeys.Contains(Keys.Right) ? Keys.Right
                    : Keys.None;
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            _duel.ReleaseKeys();
            _code.Reset();

            // 切出窗口后松开按键收不到 KeyUp，这里统一清空，避免回来时一直移动。
            _heldKeys.Clear();
            _lastHorizontalKey = Keys.None;
        }

        private void BeginHorizontalHold(Keys key)
        {
            // 系统自动重复会反复触发 KeyDown，这里只接受第一次，后面交给重复定时器。
            if (!_heldKeys.Add(key))
                return;

            _lastHorizontalKey = key;
            PerformAction(key == Keys.Left ? PlayerAction.MoveLeft : PlayerAction.MoveRight);
            _nextHorizontalMs = Environment.TickCount64 + HorizontalDelayMs;
        }

        private void BeginSoftDropHold()
        {
            if (!_heldKeys.Add(Keys.Down))
                return;

            PerformAction(PlayerAction.SoftDrop);
            _nextSoftDropMs = Environment.TickCount64 + SoftDropDelayMs;
        }

        // 执行一次玩家操作，并把真正改变了棋面的操作写进录像。
        private void PerformAction(PlayerAction action)
        {
            if (_engine is null || !_isPlaying || _isPaused || _engine.IsGameOver)
                return;

            int before = _boardRevision;

            switch (action)
            {
                case PlayerAction.MoveLeft:
                    _engine.MoveLeft();
                    break;
                case PlayerAction.MoveRight:
                    _engine.MoveRight();
                    break;
                case PlayerAction.Rotate:
                    _engine.RotatePiece();
                    break;
                case PlayerAction.SoftDrop:
                    _engine.SoftDrop();
                    break;
                case PlayerAction.HardDrop:
                    _engine.HardDrop();
                    break;
                case PlayerAction.ClearBoard:
                    _engine.ClearBoard();
                    break;
            }

            // 无效操作（撞墙、旋转失败）不写入录像，回放结果仍然一致；
            // 硬降总是会改变棋面，必定记录，保证最后一手不会丢。
            if (action == PlayerAction.HardDrop || _boardRevision != before)
                _recorder?.Record(action);
        }

        // ---------------------------------------------------------------- 暂停

        private void TogglePause()
        {
            _code.Reset();
            if (_screen == ScreenMode.Duel)
            {
                if (_duel.IsFinished) return;
                _duel.TogglePause();
                _audio.SetPaused(_duel.IsPaused);
                _btnPause.Text = _duel.IsPaused ? "继续 (P)" : "暂停 (P)";
                return;
            }
            if (_isReplayMode)
            {
                ToggleReplayPause();
                return;
            }

            if (!_isPlaying || _engine is null || _engine.IsGameOver)
                return;

            _isPaused = !_isPaused;
            _audio.SetPaused(_isPaused);
            _heldKeys.Clear();
            _lastHorizontalKey = Keys.None;

            if (_isPaused)
            {
                _gameTimer.Stop();
                _repeatTimer.Stop();
            }
            else
            {
                _gameTimer.Interval = _engine.FallIntervalMs;
                _gameTimer.Start();
                _repeatTimer.Start();
            }

            RefreshFromEngine();
            SyncChrome();
        }

        // ---------------------------------------------------------------- 高分

        private void LoadHighScore()
        {
            HighScoreLoadResult result = _highScoreStore.Load();
            _highScore = result.Data;
            _highScoreError = result.ErrorMessage;

            if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
                SetNotice(result.ErrorMessage, error: true);
        }

        private void SaveHighScore()
        {
            if (_engine is null)
                return;

            if (!_highScoreStore.TryUpdateIfHigher(
                    _engine.Score,
                    _engine.Lines,
                    _engine.Level,
                    out bool updated,
                    out string? error))
            {
                _highScoreError = error;
                if (!string.IsNullOrWhiteSpace(error))
                    SetNotice(error, error: true);
                return;
            }

            _highScoreError = error;

            if (updated)
            {
                _highScore = _highScoreStore.Load().Data;
                SetNotice($"新的最高分 0x{_highScore.Score:X} · 已写入高分存档", error: false);
            }
        }

        // ---------------------------------------------------------------- 回放

        private static string ReplayFolder
            => Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Tetris",
                "replays");

        private static string EnsureReplayFolder()
        {
            try
            {
                Directory.CreateDirectory(ReplayFolder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 目录建不出来时退回默认目录，由对话框负责提示。
                return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            }

            return ReplayFolder;
        }

        private void OpenReplayDialog()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "打开回放",
                Filter = "回放文件 (*.json)|*.json|所有文件 (*.*)|*.*",
                CheckFileExists = true,
                InitialDirectory = _lastReplayPath is not null && File.Exists(_lastReplayPath)
                    ? Path.GetDirectoryName(_lastReplayPath) ?? EnsureReplayFolder()
                    : EnsureReplayFolder()
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            LoadReplay(dialog.FileName);
        }

        private void LoadReplay(string path)
        {
            GameReplay? replay = GameReplay.TryLoadFromFile(path, out string? error);
            if (replay is null)
            {
                if (_screen == ScreenMode.Home)
                {
                    MessageBox.Show(this, error ?? "回放读取失败。", "打开回放", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                SetNotice(error ?? "回放读取失败。", error: true);
                return;
            }

            EnterReplayMode(replay, path);
        }

        private void EnterReplayMode(GameReplay replay, string path)
        {
            ChangeScreen(ScreenMode.Solo);

            _isPlaying = false;
            _isPaused = false;
            _heldKeys.Clear();
            _lastHorizontalKey = Keys.None;

            var player = new ReplayPlayer(replay) { Speed = 1.0 };
            player.Engine.OnBoardCleared += _boardPanel.Celebrate;
            _player = player;
            _isReplayMode = true;
            _replayStopFrame = Math.Max(1, replay.FinalFrame);
            _replayHasPendingAtStop = replay.Actions.Any(frame => frame.FrameNumber == _replayStopFrame);
            _lastReplayPath = path;

            _audio.Start(player.Engine);
            _replayTimer.Interval = player.TickIntervalMs;
            _replayTimer.Start();

            SetNotice(
                $"回放中：{Path.GetFileName(path)} · 种子 {replay.Seed} · 共 {replay.Actions.Count} 步",
                error: false);

            RefreshFromEngine();
            SyncChrome();
        }

        private void ToggleReplayPause()
        {
            if (_player is null || !_isReplayMode)
                return;

            _player.IsPaused = !_player.IsPaused;
            _audio.SetPaused(_player.IsPaused);

            if (_player.IsPaused)
                _replayTimer.Stop();
            else
            {
                _replayTimer.Interval = _player.TickIntervalMs;
                _replayTimer.Start();
            }

            RefreshFromEngine();
            SyncChrome();
        }

        private void SetReplaySpeed(double speed)
        {
            if (_player is null || !_isReplayMode)
                return;

            _player.Speed = speed;

            // 倍速只改播放节奏：暂停时只记下倍速，继续时再用新间隔。
            if (!_player.IsPaused)
                _replayTimer.Interval = _player.TickIntervalMs;

            RefreshFromEngine();
            SyncChrome();
        }

        private void StopReplay(bool finished)
        {
            _audio.StopMusic();
            _replayTimer.Stop();
            _player = null;
            _isReplayMode = false;
            _isPlaying = false;

            // 留下最后一帧的独立副本：播放器已经释放，但画面还能继续展示。
            ApplySnapshot(_snapshot?.Clone());

            SetNotice(
                finished
                    ? "回放结束 · R 开新局 · O 换一个回放"
                    : "已退出回放 · R 开新局 · O 重新打开回放",
                error: false);

            SyncChrome();
        }

        private void AutoSaveReplay()
        {
            // 每局只进行一次自动保存尝试；手动另存仍可单独执行。
            if (_autoReplaySaveAttempted)
                return;

            _autoReplaySaveAttempted = true;
            if (_recorder is null)
                return;

            string path = Path.Combine(
                EnsureReplayFolder(),
                $"replay-{DateTime.Now:yyyyMMdd-HHmmss-fff}-seed{_recorder.CurrentReplay.Seed}.json");

            if (_recorder.TrySaveToFile(path, out string? error))
            {
                _lastReplayPath = path;
                EnforceReplayLimit();
                SetNotice("回放已保存", error: false);
            }
            else
            {
                SetNotice(error ?? "回放保存失败。", error: true);
            }
        }

        private void SaveReplayDialog()
        {
            if (_recorder is null || _isReplayMode)
                return;

            using var dialog = new SaveFileDialog
            {
                Title = "保存回放",
                Filter = "回放文件 (*.json)|*.json|所有文件 (*.*)|*.*",
                DefaultExt = "json",
                AddExtension = true,
                InitialDirectory = EnsureReplayFolder(),
                FileName = $"replay-{DateTime.Now:yyyyMMdd-HHmmss}.json"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            if (_recorder.TrySaveToFile(dialog.FileName, out string? error))
            {
                _lastReplayPath = dialog.FileName;
                EnforceReplayLimit();
                SetNotice("回放已保存", error: false);
            }
            else
            {
                SetNotice(error ?? "回放保存失败。", error: true);
            }
        }

        private void ConfigureReplayLimit()
        {
            using var dialog = new Form
            {
                Text = "设置回放上限",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                ClientSize = new Size(250, 132),
                BackColor = Theme.PanelBack,
                ForeColor = Theme.TextPrimary
            };

            var label = new Label
            {
                AutoSize = true,
                Text = $"最多保存回放数量（{MinReplayLimit}～{MaxReplayLimit}）：",
                Location = new Point(16, 14),
                ForeColor = Theme.TextPrimary
            };

            var input = new NumericUpDown
            {
                Minimum = MinReplayLimit,
                Maximum = MaxReplayLimit,
                Value = _replayLimit,
                DecimalPlaces = 0,
                Increment = 1,
                Location = new Point(16, 42),
                Width = 92,
                TextAlign = HorizontalAlignment.Center
            };

            var okButton = CreateButton("确定");
            okButton.DialogResult = DialogResult.OK;
            okButton.SetBounds(82, 88, 72, 28);

            var cancelButton = CreateButton("取消");
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.SetBounds(162, 88, 72, 28);

            dialog.Controls.Add(label);
            dialog.Controls.Add(input);
            dialog.Controls.Add(okButton);
            dialog.Controls.Add(cancelButton);
            dialog.AcceptButton = okButton;
            dialog.CancelButton = cancelButton;

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            _replayLimit = Math.Clamp((int)input.Value, MinReplayLimit, MaxReplayLimit);
            _btnReplayLimit.Text = $"上限{_replayLimit}";
            EnforceReplayLimit();
            SetNotice($"回放上限已设为 {_replayLimit} 条", error: false);
        }

        private void EnforceReplayLimit()
        {
            try
            {
                if (!Directory.Exists(ReplayFolder))
                    return;

                var replayFiles = Directory.EnumerateFiles(
                        ReplayFolder,
                        "replay-*.json",
                        SearchOption.TopDirectoryOnly)
                    .Select(path => new FileInfo(path))
                    .OrderByDescending(file => file.LastWriteTimeUtc)
                    .ThenByDescending(file => file.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (FileInfo file in replayFiles.Skip(_replayLimit))
                {
                    try
                    {
                        file.Delete();
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        // 单个旧回放无法删除时继续处理其余文件，不影响本次保存成功。
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 回放数量清理失败不影响刚刚完成的回放保存。
            }
        }

        // ---------------------------------------------------------------- 状态 → 界面

        // 把当前引擎（或回放播放器）的状态复制成快照并交给面板绘制。
        private void RefreshFromEngine()
        {
            if (_isReplayMode)
            {
                if (_player is null)
                    return;

                ApplySnapshot(GameSnapshot.Capture(_player.Engine, _player.IsPaused));
                return;
            }

            if (_engine is null)
                return;

            ApplySnapshot(GameSnapshot.Capture(_engine, _isPaused));
        }

        private void ApplySnapshot(GameSnapshot? snapshot)
        {
            _snapshot = snapshot;
            _boardPanel.Snapshot = snapshot;
            _nextPanel.Snapshot = snapshot;
            _statsPanel.Snapshot = snapshot;
            _statsPanel.HighScore = _highScore.Score;
            _statsPanel.ModeText = CurrentModeText();
        }

        private string CurrentModeText()
        {
            if (_isReplayMode)
            {
                double speed = _player?.Speed ?? 1.0;
                string speedText = speed.ToString("0.#") + "×";
                return _player?.IsPaused == true ? $"回放暂停 {speedText}" : $"回放 {speedText}";
            }

            if (_engine?.IsGameOver == true)
                return "游戏结束";

            if (_isPaused)
                return "已暂停";

            return _isPlaying ? "游戏中" : "就绪";
        }

        private void SyncChrome()
        {
            bool paused = _isReplayMode ? _player?.IsPaused == true : _isPaused;

            _btnPause.Enabled = _isPlaying || _isReplayMode;
            _btnPause.Text = paused ? "继续 (P)" : "暂停 (P)";
            _btnStopReplay.Enabled = _isReplayMode;
            _btnSaveReplay.Enabled = !_isReplayMode && _recorder is not null;

            _btnSpeed1.Enabled = _isReplayMode;
            _btnSpeed2.Enabled = _isReplayMode;
            _btnSpeed4.Enabled = _isReplayMode;
            _btnReplayLimit.Enabled = true;

            double speed = _player?.Speed ?? 1.0;
            SetSpeedButtonActive(_btnSpeed1, _isReplayMode && Math.Abs(speed - 1.0) < 0.01);
            SetSpeedButtonActive(_btnSpeed2, _isReplayMode && Math.Abs(speed - 2.0) < 0.01);
            SetSpeedButtonActive(_btnSpeed4, _isReplayMode && Math.Abs(speed - 4.0) < 0.01);

            _statsPanel.ModeText = CurrentModeText();
            UpdateStatusText();
        }

        private static void SetSpeedButtonActive(Button button, bool active)
        {
            Color target = active ? Theme.ButtonActive : Theme.ButtonBack;
            if (button.BackColor != target)
                button.BackColor = target;
        }

        private void SetNotice(string message, bool error)
        {
            _notice = message;
            _noticeIsError = error;
            UpdateStatusText();
        }

        private void UpdateStatusText()
        {
            string hint = HintText();
            string text = string.IsNullOrWhiteSpace(_notice) ? hint : _notice + "    ·    " + hint;

            if (!string.IsNullOrWhiteSpace(_highScoreError))
                text += "    ·    高分存档：" + _highScoreError;

            _statusLabel.Text = text;
            _statusLabel.ForeColor = _noticeIsError ? Theme.Danger : Theme.TextMuted;
        }

        private string HintText()
        {
            if (_isReplayMode)
                return "回放：空格/P 暂停继续 · 1/2/4 倍速 · Esc 退出 · O 换一个回放";

            if (_engine?.IsGameOver == true)
                return "游戏结束：R 重新开始 · S 保存回放 · O 打开回放";

            if (_isPaused)
                return "已暂停：P 继续 · R 重新开始";

            return "←→ 移动 · ↑/X 旋转 · ↓ 软降 · 空格 硬降 · P 暂停 · R 重开";
        }
    }
}

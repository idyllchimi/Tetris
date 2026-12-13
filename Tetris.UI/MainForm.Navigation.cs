namespace Tetris.UI;

public partial class MainForm
{
    private enum ScreenMode { Home, Solo, Duel }

    private ScreenMode _screen;
    private readonly HomePanel _home = new();
    private readonly DuelPanel _duel = new();
    private readonly DirectionCode _code = new();
    private Button _btnHome = null!;
    private Button _btnSettings = null!;
    private Control[] _soloControls = [];

    private void BuildNavigation()
    {
        _soloControls = [_boardPanel, _statsPanel, _nextPanel, _btnOpenReplay, _btnSaveReplay,
            _btnStopReplay, _btnSpeed1, _btnSpeed2, _btnSpeed4];
        _btnHome = CreateButton("‹  返回首页");
        _btnSettings = CreateButton("设置 (F2)");
        _btnHome.Click += (_, _) => ShowHome();
        _btnSettings.Click += (_, _) => ShowSettings();
        _home.Chosen += choice =>
        {
            switch (choice)
            {
                case 0: StartNewGame(); break;
                case 1: StartDuel(); break;
                case 2: OpenReplayDialog(); break;
                case 3: Close(); break;
            }
        };
        _duel.Finished += result =>
        {
            _audio.StopMusic();
            _btnPause.Enabled = false;
            _statusLabel.Text = $"{result}    ·    R 再战一局    ·    H 返回首页";
        };
        Controls.AddRange([_home, _duel, _btnHome, _btnSettings]);
        _btnSettings.BringToFront();
    }

    private void LayoutNavigation(int margin, int top, int statusHeight)
    {
        _home.Bounds = ClientRectangle;
        _btnHome.SetBounds(margin, margin, 112, 34);
        _btnSettings.SetBounds(ClientSize.Width - margin - 120, margin, 120, 34);
        if (_screen != ScreenMode.Duel) return;
        _btnNewGame.SetBounds(ClientSize.Width / 2 - 126, margin, 122, 34);
        _btnPause.SetBounds(ClientSize.Width / 2 + 4, margin, 122, 34);
        _duel.SetBounds(margin - 6, top, ClientSize.Width - 2 * margin + 12,
            ClientSize.Height - top - statusHeight);
    }

    private void ChangeScreen(ScreenMode next)
    {
        StopAllTimers();
        _duel.Stop();
        _audio.StopMusic();
        _boardPanel.ResetEffects();
        _heldKeys.Clear();
        _lastHorizontalKey = Keys.None;
        _code.Reset();
        _isPlaying = _isPaused = _isReplayMode = false;
        _player = null;
        if (next != ScreenMode.Solo)
        {
            _engine = null;
            _recorder = null;
        }
        _screen = next;
        SuspendLayout();
        _btnSettings.Parent = next == ScreenMode.Home ? _home : this;
        _btnSettings.BringToFront();
        foreach (var control in _soloControls) control.Visible = next == ScreenMode.Solo;
        _home.Visible = next == ScreenMode.Home;
        _duel.Visible = next == ScreenMode.Duel;
        _btnNewGame.Visible = _btnPause.Visible = _btnHome.Visible =
            _statusStrip.Visible = next != ScreenMode.Home;
        ResumeLayout();
        LayoutUi();
        ActiveControl = next == ScreenMode.Home ? _home : null;
    }

    private void ShowHome() => ChangeScreen(ScreenMode.Home);

    private void StartDuel()
    {
        ChangeScreen(ScreenMode.Duel);
        _btnPause.Enabled = true;
        _btnPause.Text = "暂停 (P)";
        _statusLabel.ForeColor = Theme.TextPrimary;
        _statusLabel.Text = "双人对战    ·    相同方块序列，先堆到顶的一方落败    ·    P 暂停    ·    R 重开";
        _duel.Start(_audio);
    }

    private void RestartMatch()
    {
        if (_screen == ScreenMode.Duel) StartDuel();
        else StartNewGame();
    }

    private bool HandleNavigation(Keys key, bool repeated)
    {
        if (key == Keys.F2)
        {
            if (!repeated) ShowSettings();
            return true;
        }
        if (_screen == ScreenMode.Home)
        {
            if (key == Keys.Tab) return false;
            if (!repeated) _home.Navigate(key);
            return true;
        }
        if (key is Keys.H or Keys.M or Keys.R or Keys.P or Keys.Escape)
        {
            if (repeated) return true;
            if (key == Keys.H) ShowHome();
            else if (key == Keys.M) _audio.Muted = !_audio.Muted;
            else if (key == Keys.R) RestartMatch();
            else if (_isReplayMode && key == Keys.Escape) StopReplay(finished: false);
            else TogglePause();
            return true;
        }
        if (_screen == ScreenMode.Duel)
        {
            if (!repeated) _duel.Press(key);
            return true;
        }
        if (repeated && key is Keys.Enter or Keys.Space or Keys.Up or Keys.X) return true;
        if (!repeated && _isPlaying && !_isPaused && _code.Push(key))
        {
            PerformAction(PlayerAction.ClearBoard);
            return true;
        }
        return false;
    }
}

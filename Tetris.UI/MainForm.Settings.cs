namespace Tetris.UI;

// 只控制界面格式，存档、回放和引擎始终使用整数。
internal static class ScoreDisplay
{
    public static bool Hexadecimal { get; set; } = true;

    public static string Format(int score) => Hexadecimal ? $"0x{score:X}" : score.ToString();
}

public partial class MainForm
{
    private void ShowSettings()
    {
        // 模态窗口仍会处理计时器消息。只恢复由本窗口暂停的对局。
        bool resume = _screen == ScreenMode.Duel
            ? !_duel.IsFinished && !_duel.IsPaused
            : _isReplayMode ? _player?.IsPaused == false : _isPlaying && !_isPaused;
        if (resume) TogglePause();
        try
        {
            using var dialog = new Form
            {
                Text = "游戏设置",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                BackColor = Theme.PanelBack,
                ForeColor = Theme.TextPrimary,
                Font = new Font("Microsoft YaHei UI", 14, GraphicsUnit.Pixel),
                ClientSize = new Size(410, 308)
            };
            Label LabelAt(string text, int y) => new()
            {
                Text = text, Location = new Point(24, y), Size = new Size(185, 34),
                TextAlign = ContentAlignment.MiddleLeft
            };
            var mute = new CheckBox
            {
                Text = "全部静音", Checked = _audio.Muted,
                Location = new Point(232, 22), Size = new Size(150, 34)
            };
            var limit = new NumericUpDown
            {
                Minimum = MinReplayLimit, Maximum = MaxReplayLimit, Value = _replayLimit,
                Location = new Point(232, 79), Width = 150, BackColor = Theme.ButtonBack,
                ForeColor = Theme.TextPrimary, BorderStyle = BorderStyle.FixedSingle
            };
            var hint = LabelAt("降低上限后，将按时间删除超出的最早自动回放。", 111);
            hint.Width = 365;
            hint.ForeColor = Theme.TextMuted;
            var format = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
                Location = new Point(232, 165), Width = 150, BackColor = Theme.ButtonBack,
                ForeColor = Theme.TextPrimary
            };
            format.Items.AddRange(["十六进制  0xC8", "十进制  200"]);
            format.SelectedIndex = ScoreDisplay.Hexadecimal ? 0 : 1;
            var cancel = CreateButton("取消");
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(160, 242, 104, 38);
            var ok = CreateButton("应用设置");
            ok.BackColor = Theme.ButtonActive;
            ok.DialogResult = DialogResult.OK;
            ok.SetBounds(276, 242, 106, 38);
            ok.TabStop = cancel.TabStop = true;
            dialog.Controls.AddRange([LabelAt("音乐与音效", 22), mute,
                LabelAt($"回放上限（{MinReplayLimit}～{MaxReplayLimit} 条）", 74),
                limit, hint, LabelAt("分数显示", 161), format, cancel, ok]);
            dialog.AcceptButton = ok;
            dialog.CancelButton = cancel;
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            _audio.Muted = mute.Checked;
            ScoreDisplay.Hexadecimal = format.SelectedIndex == 0;
            if (_replayLimit != (int)limit.Value)
            {
                _replayLimit = (int)limit.Value;
                EnforceReplayLimit();
            }
            _statsPanel.Invalidate();
            _duel.Invalidate();
            if (_screen == ScreenMode.Solo) SetNotice("设置已应用", error: false);
        }
        finally
        {
            if (resume) TogglePause();
        }
    }
}

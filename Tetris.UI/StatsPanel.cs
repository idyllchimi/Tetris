using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tetris.UI
{
    // 统计面板：分数（十六进制）、等级、已消行数、最高分、帧号和当前状态。
    internal sealed class StatsPanel : Control
    {
        private static readonly string[] Labels = { "分数", "等级", "消行", "最高分", "帧号", "状态" };

        private GameSnapshot? _snapshot;
        private int _highScore;
        private string _modeText = "就绪";

        public StatsPanel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Theme.WindowBack;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public GameSnapshot? Snapshot
        {
            get => _snapshot;
            set
            {
                if (ReferenceEquals(_snapshot, value))
                    return;

                _snapshot = value;
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        // 历史最高分，来自 HighScoreStore，和本局快照无关。
        public int HighScore
        {
            get => _highScore;
            set
            {
                if (_highScore == value)
                    return;

                _highScore = value;
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        // 「游戏中 / 已暂停 / 游戏结束 / 回放 2×」之类的状态文字。
        public string ModeText
        {
            get => _modeText;
            set
            {
                if (string.Equals(_modeText, value, StringComparison.Ordinal))
                    return;

                _modeText = value ?? string.Empty;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.WindowBack);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Theme.RoundedRect(outer, 10f))
            {
                using (var fill = new SolidBrush(Theme.PanelBack))
                    g.FillPath(fill, path);

                using var border = new Pen(Theme.PanelBorder);
                g.DrawPath(border, path);
            }

            // 为六行统计留出更多垂直空间，避免字体高度超过行区域。
            int pad = Math.Max(8, Width / 20);
            int titleHeight = Math.Max(16, (int)(Height * 0.12f));
            int available = Height - pad * 2 - titleHeight;
            if (available < Labels.Length * 12)
                return;

            int rowHeight = available / Labels.Length;

            using (var titleFont = new Font("Segoe UI Semibold",
                       Math.Clamp(titleHeight * 0.58f, 8.5f, 13f), FontStyle.Bold))
            {
                TextRenderer.DrawText(g, "TETRIS", titleFont,
                    new Rectangle(pad, pad - 2, Width - pad * 2, titleHeight),
                    Theme.Accent,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            string[] values =
            {
                "0x" + (_snapshot?.ScoreHex ?? "0"),
                (_snapshot?.Level ?? 1).ToString(),
                (_snapshot?.Lines ?? 0).ToString(),
                "0x" + Math.Max(0, _highScore).ToString("X"),
                (_snapshot?.CurrentFrame ?? 0).ToString(),
                string.IsNullOrEmpty(_modeText) ? "就绪" : _modeText
            };

            using var labelFont = new Font("Microsoft YaHei UI",
                Math.Clamp(rowHeight * 0.32f, 7f, 10.5f), FontStyle.Regular);
            using var valueFont = new Font("Segoe UI Semibold",
                Math.Clamp(rowHeight * 0.40f, 8.5f, 14f), FontStyle.Bold);

            int y = pad + titleHeight;
            for (int i = 0; i < Labels.Length; i++)
            {
                var rowRect = new Rectangle(pad, y, Math.Max(1, Width - pad * 2), rowHeight);

                TextRenderer.DrawText(g, Labels[i], labelFont, rowRect,
                    Theme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                TextRenderer.DrawText(g, values[i], valueFont, rowRect,
                    i == 5 ? Theme.Accent : Theme.TextPrimary,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                y += rowHeight;
            }
        }
    }
}

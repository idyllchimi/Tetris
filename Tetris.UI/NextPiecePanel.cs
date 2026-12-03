using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tetris.UI
{
    // 「下一个方块」面板：从快照里取预告块形状绘制。
    internal sealed class NextPiecePanel : Control
    {
        private GameSnapshot? _snapshot;

        public NextPiecePanel()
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

            int pad = Math.Max(8, Width / 18);
            int titleHeight = Math.Max(16, (int)(Height * 0.18f));
            using var titleFont = new Font("Microsoft YaHei UI",
                Math.Clamp(Height * 0.085f, 8.5f, 13f), FontStyle.Regular);

            TextRenderer.DrawText(g, "下一个方块", titleFont,
                new Rectangle(pad, pad - 2, Width - pad * 2, titleHeight),
                Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            int previewTop = pad + titleHeight;
            var previewArea = new Rectangle(
                pad,
                previewTop,
                Math.Max(1, Width - pad * 2),
                Math.Max(1, Height - previewTop - pad));

            BoardRenderer.DrawNextPiece(g, previewArea, _snapshot);
        }
    }
}

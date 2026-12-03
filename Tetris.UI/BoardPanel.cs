using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Tetris.UI
{
    // 棋盘控件：只负责把 GameSnapshot 画出来，不读取引擎、不改状态。
    internal sealed class BoardPanel : Control
    {
        private GameSnapshot? _snapshot;

        public BoardPanel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Theme.WindowBack;
        }

        // 要绘制的状态快照；换一份快照就会自动重绘。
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

            // 先画一块圆角面板当「棋盘柜」，棋盘本身居中画在它里面。
            var outer = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Theme.RoundedRect(outer, 12f))
            {
                using (var fill = new SolidBrush(Theme.PanelBack))
                    g.FillPath(fill, path);

                using var border = new Pen(Theme.PanelBorder);
                g.DrawPath(border, path);
            }

            BoardRenderer.DrawBoard(g, ClientRectangle, _snapshot);
        }
    }
}

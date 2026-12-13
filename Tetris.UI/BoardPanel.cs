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
        private readonly System.Windows.Forms.Timer _animation = new() { Interval = 16 };
        private long _start;

        public void Celebrate()
        {
            _start = Environment.TickCount64;
            _animation.Start();
            Invalidate();
        }

        public void ResetEffects()
        {
            _animation.Stop();
            Invalidate();
        }

        public BoardPanel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw,
                true);

            BackColor = Theme.WindowBack;
            _animation.Tick += (_, _) =>
            {
                if (Environment.TickCount64 - _start >= 1550)
                    _animation.Stop();
                Invalidate();
            };
            Disposed += (_, _) => _animation.Dispose();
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
            if (_animation.Enabled)
                PaintFireworks(g, (Environment.TickCount64 - _start) / 1000f);
        }

        private void PaintFireworks(Graphics g, float time)
        {
            float size = Math.Min(Width, Height);
            Color[] colors = [Color.Gold, Color.Aquamarine, Color.HotPink, Color.DeepSkyBlue, Color.White];
            // 五束礼花错峰绽放。粒子带有重力加速度，尾迹逐渐消失。
            for (int burst = 0; burst < 5; burst++)
            {
                float t = time - burst * .13f;
                if (t < 0 || t >= 1) continue;
                float x = Width * (.2f + (burst * 3 % 5) * .15f);
                float y = Height * (.24f + (burst * 2 % 5) * .085f);
                using var pen = new Pen(Color.FromArgb((int)(255 * (1 - t)), colors[burst]), 3)
                    { StartCap = LineCap.Round, EndCap = LineCap.Round };
                for (int i = 0; i < 44; i++)
                {
                    float angle = i * 2.4f;
                    float speed = size * (.14f + i % 7 * .04f);
                    PointF Position(float s) => new(x + MathF.Cos(angle) * speed * s,
                        y + MathF.Sin(angle) * speed * s + size * .27f * s * s);
                    g.DrawLine(pen, Position(Math.Max(0, t - .08f)), Position(t));
                }
            }
            using var font = new Font("Microsoft YaHei UI", size * .072f, FontStyle.Bold, GraphicsUnit.Pixel);
            TextRenderer.DrawText(g, "清屏  ×10", font, ClientRectangle, Color.Gold,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}

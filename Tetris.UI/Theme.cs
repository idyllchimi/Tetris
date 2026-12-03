using System.Drawing;
using System.Drawing.Drawing2D;

namespace Tetris.UI
{
    // 界面配色与绘制辅助。只被渲染层引用，不参与任何游戏逻辑判断。
    internal static class Theme
    {
        public static readonly Color WindowBack = Color.FromArgb(17, 19, 27);
        public static readonly Color PanelBack = Color.FromArgb(25, 28, 39);
        public static readonly Color PanelBorder = Color.FromArgb(47, 52, 70);
        public static readonly Color BoardBack = Color.FromArgb(10, 12, 18);
        public static readonly Color GridLine = Color.FromArgb(33, 37, 50);
        public static readonly Color TextPrimary = Color.FromArgb(236, 239, 247);
        public static readonly Color TextMuted = Color.FromArgb(137, 145, 168);
        public static readonly Color Accent = Color.FromArgb(118, 190, 255);
        public static readonly Color Danger = Color.FromArgb(255, 118, 118);
        public static readonly Color ButtonBack = Color.FromArgb(34, 39, 55);
        public static readonly Color ButtonActive = Color.FromArgb(46, 84, 132);

        // 每种方块一种颜色，棋盘、预告块和幽灵块共用。
        public static Color BlockColor(TetrominoType type)
        {
            return type switch
            {
                TetrominoType.I => Color.FromArgb(83, 202, 236),
                TetrominoType.J => Color.FromArgb(92, 114, 226),
                TetrominoType.L => Color.FromArgb(238, 160, 74),
                TetrominoType.O => Color.FromArgb(240, 205, 88),
                TetrominoType.S => Color.FromArgb(94, 214, 143),
                TetrominoType.T => Color.FromArgb(176, 124, 235),
                TetrominoType.Z => Color.FromArgb(238, 102, 102),
                _ => Color.Gray
            };
        }

        // 圆角矩形路径，调用方负责 Dispose。
        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            if (rect.Width <= 0 || rect.Height <= 0)
                return path;

            float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            if (r <= 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }

            float d = r * 2f;
            path.AddArc(rect.Left, rect.Top, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.Left, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        // 单元格的配色：略亮的高光边 + 深色描边，让格子有立体感。
        public static void PaintCell(Graphics g, RectangleF rect, Color color, float alpha = 1f)
        {
            float radius = Math.Min(4f, Math.Min(rect.Width, rect.Height) * 0.22f);
            using GraphicsPath path = RoundedRect(rect, radius);

            int a = (int)Math.Round(Math.Clamp(alpha, 0f, 1f) * 255f);
            using (var fill = new SolidBrush(Color.FromArgb(a, color)))
                g.FillPath(fill, path);

            if (a < 240)
            {
                using var ghostPen = new Pen(Color.FromArgb(Math.Max(28, a / 2), color), 1f);
                g.DrawPath(ghostPen, path);
                return;
            }

            using (var highlight = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
            {
                if (rect.Width > 6f)
                    g.DrawLine(highlight,
                        rect.Left + radius, rect.Top + 1.5f,
                        rect.Right - radius, rect.Top + 1.5f);
            }

            using var shadow = new Pen(Color.FromArgb(90, 0, 0, 0), 1f);
            g.DrawPath(shadow, path);
        }
    }
}

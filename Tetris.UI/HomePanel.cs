using System.Drawing.Drawing2D;

namespace Tetris.UI;

// 首页以 880×660 为设计尺寸，所有图案用矢量路径绘制。
internal sealed class HomePanel : Control
{
    private readonly string[] _items = ["开始游戏", "双人对战", "对局回放", "退出游戏"];
    private int _selected;
    public event Action<int>? Chosen;
    private float ScaleFactor => Math.Min(Width / 880f, Height / 660f);
    private static Rectangle Item(int i) => new(90, 248 + 76 * i, 302, 60);

    public HomePanel()
    {
        DoubleBuffered = ResizeRedraw = true;
        BackColor = Theme.WindowBack;
        AccessibleName = "游戏首页";
    }

    public bool Navigate(Keys key)
    {
        switch (key)
        {
            case Keys.Up: _selected = (_selected + 3) % 4; break;
            case Keys.Down: _selected = (_selected + 1) % 4; break;
            case Keys.Enter:
            case Keys.Space: Chosen?.Invoke(_selected); break;
            default: return false;
        }
        Invalidate();
        return true;
    }

    private int Hit(Point p)
    {
        float k = ScaleFactor;
        for (int i = 0; i < 4; i++)
            if (Item(i).Contains((int)((p.X - Width / 2f) / k + 440),
                (int)((p.Y - Height / 2f) / k + 330))) return i;
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int i = Hit(e.Location);
        Cursor = i < 0 ? Cursors.Default : Cursors.Hand;
        if (i < 0 || i == _selected) return;
        _selected = i;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        int i = Hit(e.Location);
        if (i >= 0 && e.Button == MouseButtons.Left) Chosen?.Invoke(i);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (ScaleFactor <= 0) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var sky = new LinearGradientBrush(ClientRectangle, Color.FromArgb(10, 14, 35),
            Color.FromArgb(36, 27, 82), 72f);
        g.FillRectangle(sky, ClientRectangle);
        var random = new Random(82);
        using var star = new SolidBrush(Color.FromArgb(120, 184, 213, 255));
        for (int i = 0; i < 150; i++)
            g.FillEllipse(star, random.Next(Width), random.Next(Height), i % 3 + 1, i % 3 + 1);

        g.TranslateTransform(Width / 2f, Height / 2f);
        g.ScaleTransform(ScaleFactor, ScaleFactor);
        g.TranslateTransform(-440, -330);
        using var grid = new Pen(Color.FromArgb(60, 115, 126, 242), 1);
        for (int i = -20; i <= 20; i++)
            g.DrawLine(grid, 650 + 34 * i, 505, 650 + 210 * i, 900);
        for (int i = 0; i < 14; i++)
            g.DrawLine(grid, -600, 505 + i * i * 3, 1600, 505 + i * i * 3);

        using var halo = new GraphicsPath();
        halo.AddEllipse(350, 20, 580, 580);
        using var glow = new PathGradientBrush(halo)
        {
            CenterColor = Color.FromArgb(185, 91, 60, 208),
            SurroundColors = [Color.Transparent]
        };
        g.FillPath(glow, halo);
        using var orbit = new Pen(Color.FromArgb(95, 143, 181, 255), 1.5f);
        var saved = g.Save();
        g.TranslateTransform(636, 306);
        g.RotateTransform(-28);
        g.DrawEllipse(orbit, -217, -105, 434, 210);
        g.DrawEllipse(orbit, -201, -140, 402, 280);
        g.Restore(saved);

        Piece(494, 142, 28, -14, TetrominoType.O, ["11","11"]);
        Piece(751, 153, 26, 16, TetrominoType.S, ["011","110"]);
        Piece(642, 304, 66, -13, TetrominoType.T, ["111","010"]);
        Piece(506, 426, 27, 13, TetrominoType.L, ["001","111"]);
        Piece(758, 446, 26, -12, TetrominoType.I, ["1111"]);

        void Piece(int x, int y, int size, int angle, TetrominoType type, string[] rows)
        {
            var state = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angle);
            var color = Theme.BlockColor(type);
            for (int d = size / 5; d >= 0; d -= 1)
            for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < rows[r].Length; c++)
            {
                if (rows[r][c] != '1') continue;
                var rect = new RectangleF((c - rows[r].Length / 2f) * size + d * .4f,
                    (r - rows.Length / 2f) * size + d, size - 2, size - 2);
                Theme.PaintCell(g, rect, d == 0 ? color : Color.FromArgb(color.R / 2, color.G / 2, color.B / 2));
            }
            g.Restore(state);
        }

        using var title = new Font("Microsoft YaHei UI", 59, FontStyle.Bold, GraphicsUnit.Pixel);
        using var small = new Font("Microsoft YaHei UI", 15, FontStyle.Regular, GraphicsUnit.Pixel);
        using var label = new Font("Microsoft YaHei UI", 21, FontStyle.Bold, GraphicsUnit.Pixel);
        using var cyan = new SolidBrush(Color.FromArgb(111, 232, 245));
        g.DrawString("俄罗斯方块", title, Brushes.MediumSlateBlue, 80, 121);
        g.DrawString("俄罗斯方块", title, Brushes.White, 80, 117);
        g.DrawString("↑  ↓   选择        回车   确认", small, cyan, 94, 560);
        for (int i = 0; i < 4; i++)
        {
            bool active = i == _selected;
            var box = Item(i);
            using var path = Theme.RoundedRect(box, 15);
            using var fill = new LinearGradientBrush(box,
                active ? cyan.Color : Color.FromArgb(39, 46, 83),
                active ? Color.FromArgb(117, 176, 255) : Color.FromArgb(30, 34, 64), 10f);
            g.FillPath(fill, path);
            g.DrawPath(orbit, path);
            using var ink = new SolidBrush(active ? Theme.WindowBack : Theme.TextPrimary);
            g.DrawString(_items[i], label, ink, box.X + 68, box.Y + 15);
            using var pen = new Pen(ink, 2.5f) { LineJoin = LineJoin.Round };
            int x = box.X + 34, y = box.Y + 30;
            switch (i)
            {
                case 0: g.FillPolygon(ink, new Point[] { new(x-7,y-11), new(x+11,y), new(x-7,y+11) }); break;
                case 1:
                    foreach (int dx in new[] { -7, 7 })
                    {
                        g.DrawEllipse(pen, x+dx-4, y-10, 8, 8);
                        g.DrawArc(pen, x+dx-6, y+2, 12, 14, 180, 180);
                    }
                    break;
                case 2:
                    g.DrawArc(pen, x-10, y-10, 20, 20, 210, 300);
                    g.DrawLines(pen, new Point[] { new(x-10,y-12), new(x-10,y-4), new(x-2,y-4) });
                    break;
                case 3:
                    g.DrawArc(pen, x-10, y-10, 20, 20, -55, 290);
                    g.DrawLine(pen, x, y-12, x, y);
                    break;
            }
            if (active) g.DrawLines(pen, new Point[] { new(x+234,y-6), new(x+240,y), new(x+234,y+6) });
        }
    }
}

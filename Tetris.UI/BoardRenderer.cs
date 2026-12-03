using System.Drawing;
using System.Drawing.Drawing2D;

namespace Tetris.UI
{
    // 纯绘制逻辑：输入 Graphics + 矩形 + 快照，输出棋盘、方块和覆盖层。
    // 它不认识 GameEngine，也不持有控件，方便脱离窗体和定时器单独调用。
    internal static class BoardRenderer
    {
        private const int BoardPadding = 10;

        // 根据可用区域算出居中的棋盘矩形和格子边长。
        public static (Rectangle Board, int Cell) MeasureBoard(Rectangle area, int columns, int rows)
        {
            int safeColumns = Math.Max(1, columns);
            int safeRows = Math.Max(1, rows);

            int cell = Math.Min(
                (area.Width - BoardPadding * 2) / safeColumns,
                (area.Height - BoardPadding * 2) / safeRows);
            cell = Math.Max(4, cell);

            int width = cell * safeColumns;
            int height = cell * safeRows;

            var board = new Rectangle(
                area.X + (area.Width - width) / 2,
                area.Y + (area.Height - height) / 2,
                width,
                height);

            return (board, cell);
        }

        // 绘制 12×16 棋盘：已锁定格子 → 幽灵块 → 当前方块 → 暂停/结束覆盖层。
        public static void DrawBoard(Graphics g, Rectangle area, GameSnapshot? snapshot)
        {
            if (area.Width <= 8 || area.Height <= 8)
                return;

            int columns = snapshot?.Columns ?? Board.Width;
            int rows = snapshot?.Rows ?? Board.Height;
            var (board, cell) = MeasureBoard(area, columns, rows);
            if (board.Width <= 0 || board.Height <= 0)
                return;

            SmoothingMode previousSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var background = new SolidBrush(Theme.BoardBack))
                g.FillRectangle(background, board);

            using (var gridPen = new Pen(Theme.GridLine))
            {
                for (int x = 1; x < columns; x++)
                {
                    int px = board.X + x * cell;
                    g.DrawLine(gridPen, px, board.Y + 1, px, board.Bottom - 1);
                }

                for (int y = 1; y < rows; y++)
                {
                    int py = board.Y + y * cell;
                    g.DrawLine(gridPen, board.X + 1, py, board.Right - 1, py);
                }
            }

            using (var borderPen = new Pen(Theme.PanelBorder))
                g.DrawRectangle(borderPen, board.X, board.Y, board.Width - 1, board.Height - 1);

            if (snapshot is null)
            {
                g.SmoothingMode = previousSmoothing;
                return;
            }

            for (int y = 0; y < rows && y < snapshot.Rows; y++)
            {
                for (int x = 0; x < columns && x < snapshot.Columns; x++)
                {
                    if (snapshot.Cells[y, x] is TetrominoType locked)
                        DrawCell(g, board, cell, x, y, Theme.BlockColor(locked), 1f);
                }
            }

            // 幽灵块只在下落过程中显示；暂停或结束时不需要提示落点。
            if (!snapshot.IsGameOver && !snapshot.IsPaused && snapshot.CurrentType is TetrominoType ghostType)
            {
                foreach (var (x, y) in snapshot.GhostCells)
                    DrawCell(g, board, cell, x, y, Theme.BlockColor(ghostType), 0.22f);
            }

            // 当前方块始终绘制：暂停时画面要冻结在暂停那一刻，而不是让方块消失。
            if (snapshot.CurrentType is TetrominoType currentType)
            {
                foreach (var (x, y) in snapshot.CurrentCells)
                    DrawCell(g, board, cell, x, y, Theme.BlockColor(currentType), 1f);
            }

            if (snapshot.IsGameOver || snapshot.IsPaused)
                DrawOverlay(g, board, cell, snapshot);

            g.SmoothingMode = previousSmoothing;
        }

        // 绘制「下一个方块」预览。
        public static void DrawNextPiece(Graphics g, Rectangle area, GameSnapshot? snapshot)
        {
            if (snapshot?.NextType is not TetrominoType type)
                return;

            int[,] shape = snapshot.NextShape;
            if (shape.GetLength(0) == 0 || shape.GetLength(1) == 0)
                return;

            int minRow = int.MaxValue, maxRow = -1, minColumn = int.MaxValue, maxColumn = -1;
            for (int r = 0; r < shape.GetLength(0); r++)
            {
                for (int c = 0; c < shape.GetLength(1); c++)
                {
                    if (shape[r, c] != 1) continue;
                    minRow = Math.Min(minRow, r);
                    maxRow = Math.Max(maxRow, r);
                    minColumn = Math.Min(minColumn, c);
                    maxColumn = Math.Max(maxColumn, c);
                }
            }

            if (maxRow < 0)
                return;

            int shapeRows = maxRow - minRow + 1;
            int shapeColumns = maxColumn - minColumn + 1;
            int cell = Math.Max(6, Math.Min(
                area.Width / Math.Max(1, shapeColumns + 1),
                area.Height / Math.Max(1, shapeRows + 1)));

            int width = cell * shapeColumns;
            int height = cell * shapeRows;
            int originX = area.X + (area.Width - width) / 2 - (minColumn * cell);
            int originY = area.Y + (area.Height - height) / 2 - (minRow * cell);

            SmoothingMode previousSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color color = Theme.BlockColor(type);
            for (int r = 0; r < shape.GetLength(0); r++)
            {
                for (int c = 0; c < shape.GetLength(1); c++)
                {
                    if (shape[r, c] != 1) continue;

                    var rect = new RectangleF(
                        originX + c * cell + 1f,
                        originY + r * cell + 1f,
                        cell - 2f,
                        cell - 2f);

                    if (rect.Width >= 1f && rect.Height >= 1f)
                        Theme.PaintCell(g, rect, color);
                }
            }

            g.SmoothingMode = previousSmoothing;
        }

        private static void DrawCell(Graphics g, Rectangle board, int cell, int x, int y, Color color, float alpha)
        {
            if (x < 0 || y < 0)
                return;

            var rect = new RectangleF(
                board.X + x * cell + 1f,
                board.Y + y * cell + 1f,
                cell - 2f,
                cell - 2f);

            if (rect.Width < 1f || rect.Height < 1f)
                return;

            Theme.PaintCell(g, rect, color, alpha);
        }

        private static void DrawOverlay(Graphics g, Rectangle board, int cell, GameSnapshot snapshot)
        {
            using (var shade = new SolidBrush(Color.FromArgb(186, 8, 10, 16)))
                g.FillRectangle(shade, board);

            string title = snapshot.IsGameOver ? "游戏结束" : "已暂停";
            string hint = snapshot.IsGameOver ? "R 重新开始" : "P 继续游戏";

            float titleSize = Math.Clamp(cell * 0.72f, 12f, 24f);

            using var titleFont = new Font("Microsoft YaHei UI", titleSize, FontStyle.Bold);
            using var hintFont = new Font("Microsoft YaHei UI", Math.Max(9f, titleSize * 0.45f));

            // 先量出两行文字的真实高度，再垂直居中，避免标题和提示叠在一起或被裁掉。
            Size titleMeasure = TextRenderer.MeasureText(title, titleFont);
            Size hintMeasure = TextRenderer.MeasureText(hint, hintFont);
            int gap = (int)Math.Max(6f, titleSize * 0.35f);
            int titleHeight = titleMeasure.Height + 6;
            int hintHeight = hintMeasure.Height + 4;
            int blockHeight = titleHeight + gap + hintHeight;
            int top = board.Y + (board.Height - blockHeight) / 2;

            var titleRect = new Rectangle(board.X, top, board.Width, titleHeight);
            var hintRect = new Rectangle(board.X, titleRect.Bottom + gap, board.Width, hintHeight);

            TextRenderer.DrawText(g, title, titleFont, titleRect,
                Theme.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, hint, hintFont, hintRect,
                Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}

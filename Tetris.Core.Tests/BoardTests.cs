namespace Tetris.Core.Tests
{
    public class BoardTests
    {
        [Fact]
        public void Test1()
        {
            
        }
    }
    public class Board
    {
        // 面板自身信息：列数 × 行数，创建时确定
        private readonly int _columns;
        private readonly int _rows;

        // 构造时建立，默认 12 列 16 行
        public Board(int columns = 12, int rows = 16)
        {
            _columns = columns;
            _rows = rows;
        }

        // 展示当前表格信息（参数待定）
        public void DisplayInfo(/* 待定参数 */)
        {
            // TODO: 输出面板信息，例如列数、行数、格子内容
            Console.WriteLine($"面板大小：{_columns} 列 × {_rows} 行");
        }
    }
}

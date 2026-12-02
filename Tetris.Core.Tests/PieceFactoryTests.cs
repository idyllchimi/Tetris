namespace Tetris.Core.Tests
{
    public class PieceFactoryTests
    {
        [Fact]
        public void SameSeed_ProducesSameSequence()
        {
            var first = new PieceFactory(123456);
            var second = new PieceFactory(123456);

            var firstSequence = Enumerable.Range(0, 14)
                .Select(_ => first.GetNextPiece().Type)
                .ToArray();
            var secondSequence = Enumerable.Range(0, 14)
                .Select(_ => second.GetNextPiece().Type)
                .ToArray();

            Assert.Equal(firstSequence, secondSequence);
        }

        [Fact]
        public void FirstSevenPieces_ContainAllTypesOnce()
        {
            var factory = new PieceFactory(42);

            var types = Enumerable.Range(0, 7)
                .Select(_ => factory.GetNextPiece().Type)
                .ToList();

            Assert.Equal(7, types.Count);
            Assert.Equal(7, types.Distinct().Count());
        }

        [Fact]
        public void RotatingOnePiece_DoesNotPolluteLaterPieces()
        {
            var firstFactory = new PieceFactory(7);
            var firstBag = Enumerable.Range(0, 7)
                .Select(_ => firstFactory.GetNextPiece())
                .ToList();

            // 先保存标准形状，再旋转这一袋里的所有方块
            var standardShapes = firstBag
                .Select(piece => (int[,])piece.Shape.Clone())
                .ToArray();
            foreach (var piece in firstBag)
                piece.Rotate();

            // 同一个 seed 的新工厂应仍然拿到未被污染的标准形状
            var secondFactory = new PieceFactory(7);
            var secondBag = Enumerable.Range(0, 7)
                .Select(_ => secondFactory.GetNextPiece())
                .ToList();

            for (int i = 0; i < firstBag.Count; i++)
                AssertShapesEqual(standardShapes[i], secondBag[i].Shape);
        }

        [Fact]
        public void SpawnPositions_AreCenteredAndPiecesHaveFourCells()
        {
            var factory = new PieceFactory(1);

            var pieces = Enumerable.Range(0, 7)
                .Select(_ => factory.GetNextPiece())
                .ToList();

            var i = pieces.Single(piece => piece.Type == TetrominoType.I);
            var o = pieces.Single(piece => piece.Type == TetrominoType.O);
            var t = pieces.Single(piece => piece.Type == TetrominoType.T);

            Assert.Equal(4, i.X); // (12 - 4) / 2
            Assert.Equal(5, o.X); // (12 - 2) / 2
            Assert.Equal(4, t.X); // (12 - 3) / 2
            Assert.All(pieces, piece => Assert.Equal(4, piece.GetOccupiedCells().Count));
        }

        private static void AssertShapesEqual(int[,] expected, int[,] actual)
        {
            Assert.Equal(expected.GetLength(0), actual.GetLength(0));
            Assert.Equal(expected.GetLength(1), actual.GetLength(1));

            for (int row = 0; row < expected.GetLength(0); row++)
                for (int col = 0; col < expected.GetLength(1); col++)
                    Assert.Equal(expected[row, col], actual[row, col]);
        }
    }
}

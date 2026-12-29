using System.Collections.Generic;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // The normal CPU asks checkEdge about a square next to a corner. It looks along the line that leads
    // away from the corner, and mirrored boards must get the same answer.
    public class CheckEdgeTest
    {
        private const int Empty = 0;
        private const int Black = 1;
        private const int White = 2;

        public static IEnumerable<object[]> SquaresNextToACorner()
        {
            foreach (var size in new[] { 6, 8, 20 })
            {
                foreach (var cornerY in new[] { 0, size - 1 })
                {
                    foreach (var cornerX in new[] { 0, size - 1 })
                    {
                        var down = cornerY == 0 ? 1 : -1;
                        var right = cornerX == 0 ? 1 : -1;
                        yield return new object[] { size, cornerY, cornerX, 0, right };
                        yield return new object[] { size, cornerY, cornerX, down, 0 };
                        yield return new object[] { size, cornerY, cornerX, down, right };
                    }
                }
            }
        }

        // Puts two stones at the far end of the line and asks about the square next to the corner.
        private static int Ask(int size, int cornerY, int cornerX, int stepY, int stepX, int beforeEnd, int end)
        {
            var game = new MyReversi(size, size);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++) game.setMasuStsForcibly(Empty, y, x);
            }
            game.setMasuStsForcibly(beforeEnd, cornerY + (size - 2) * stepY, cornerX + (size - 2) * stepX);
            game.setMasuStsForcibly(end, cornerY + (size - 1) * stepY, cornerX + (size - 1) * stepX);
            return game.checkEdge(Black, cornerY + stepY, cornerX + stepX);
        }

        [Theory]
        [MemberData(nameof(SquaresNextToACorner))]
        public void AnOwnStoneInTheOppositeCornerIsSeen(int size, int cornerY, int cornerX, int stepY, int stepX)
        {
            Assert.Equal(1, Ask(size, cornerY, cornerX, stepY, stepX, Empty, Black));
        }

        [Theory]
        [MemberData(nameof(SquaresNextToACorner))]
        public void AnOpposingStoneInTheOppositeCornerIsSeen(int size, int cornerY, int cornerX, int stepY, int stepX)
        {
            Assert.Equal(0, Ask(size, cornerY, cornerX, stepY, stepX, Black, White));
        }
    }
}

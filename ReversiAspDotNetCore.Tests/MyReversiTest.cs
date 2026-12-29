using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // The expected boards are written by hand: '.' empty, 'B' black, 'W' white.
    // ReversiConst is internal to the application, so its values are repeated here.
    public class MyReversiTest
    {
        private const int Black = 1;
        private const int White = 2;

        private static MyReversi NewGame()
        {
            return new MyReversi(8, 20);
        }

        private static string[] Board(MyReversi game, int size)
        {
            return Enumerable.Range(0, size)
                .Select(y => string.Concat(Enumerable.Range(0, size).Select(x => ".BW"[game.getMasuSts(y, x)])))
                .ToArray();
        }

        private static List<string> Moves(MyReversi game, int color)
        {
            return Enumerable.Range(0, game.getPointCnt(color))
                .Select(i => game.getPoint(color, i))
                .Select(p => p.y + "," + p.x)
                .ToList();
        }

        private static readonly string[] Opening =
        {
            "........",
            "........",
            "........",
            "...BW...",
            "...WB...",
            "........",
            "........",
            "........",
        };

        [Fact]
        public void NewGameStartsWithTwoStonesEach()
        {
            var game = NewGame();

            Assert.Equal(Opening, Board(game, 8));
            Assert.Equal(2, game.getBetCnt(Black));
            Assert.Equal(2, game.getBetCnt(White));
            Assert.Equal(0, game.getGameEndSts());
        }

        [Fact]
        public void OpeningOffersFourMovesToEachColor()
        {
            var game = NewGame();

            Assert.Equal(new[] { "2,4", "3,5", "4,2", "5,3" }, Moves(game, Black));
            Assert.Equal(new[] { "2,3", "3,2", "4,5", "5,4" }, Moves(game, White));
        }

        [Fact]
        public void MovesFlipTheStonesBetween()
        {
            var game = NewGame();

            Assert.Equal(0, game.setMasuSts(Black, 2, 4));
            Assert.Equal(new[]
            {
                "........",
                "........",
                "....B...",
                "...BB...",
                "...WB...",
                "........",
                "........",
                "........",
            }, Board(game, 8));
            Assert.Equal(4, game.getBetCnt(Black));
            Assert.Equal(1, game.getBetCnt(White));

            Assert.Equal(0, game.setMasuSts(White, 2, 3));
            Assert.Equal(new[]
            {
                "........",
                "........",
                "...WB...",
                "...WB...",
                "...WB...",
                "........",
                "........",
                "........",
            }, Board(game, 8));
            Assert.Equal(3, game.getBetCnt(Black));
            Assert.Equal(3, game.getBetCnt(White));
        }

        [Fact]
        public void RestoreHistoryRebuildsTheBoardAndPreviousBoard()
        {
            var game = NewGame();

            game.restoreHistory(new[] { Black, 2, 4, White, 2, 3 });

            Assert.Equal(2, game.getHistoryCnt());
            Assert.Equal(White, game.getHistory(1).color);
            Assert.Equal(2, game.getHistory(1).point.y);
            Assert.Equal(3, game.getHistory(1).point.x);
            Assert.Equal(White, game.getMasuSts(2, 3));
            Assert.Equal(Black, game.getMasuStsOld(2, 4));
        }

        [Fact]
        public void HistoryRecordsEachMove()
        {
            var game = NewGame();
            game.setMasuSts(Black, 2, 4);
            game.setMasuSts(White, 2, 3);

            Assert.Equal(2, game.getHistoryCnt());
            Assert.Equal(Black, game.getHistory(0).color);
            Assert.Equal(2, game.getHistory(0).point.y);
            Assert.Equal(4, game.getHistory(0).point.x);
            Assert.Equal(White, game.getHistory(1).color);
            Assert.Equal(2, game.getHistory(1).point.y);
            Assert.Equal(3, game.getHistory(1).point.x);
        }

        [Theory]
        [InlineData(3, 3)]
        [InlineData(0, 0)]
        [InlineData(2, 3)]
        [InlineData(-1, 0)]
        [InlineData(0, 8)]
        public void IllegalMoveIsRefusedAndChangesNothing(int y, int x)
        {
            var game = NewGame();

            Assert.Equal(-1, game.setMasuSts(Black, y, x));
            Assert.Equal(Opening, Board(game, 8));
            Assert.Equal(0, game.getHistoryCnt());
        }

        [Fact]
        public void ChangingTheBoardSizeStartsANewGame()
        {
            var game = NewGame();
            game.setMasuSts(Black, 2, 4);

            Assert.Equal(0, game.setMasuCnt(6));
            Assert.Equal(new[]
            {
                "......",
                "......",
                "..BW..",
                "..WB..",
                "......",
                "......",
            }, Board(game, 6));
            Assert.Equal(0, game.getHistoryCnt());
        }

        [Theory]
        [InlineData(6)]
        [InlineData(8)]
        [InlineData(20)]
        public void SquaresBeyondTheBoardAreRefused(int size)
        {
            var game = NewGame();
            Assert.Equal(0, game.setMasuCnt(size));

            foreach (var (y, x) in new[] { (size, 0), (0, size), (size, size), (-1, 0), (0, -1) })
            {
                Assert.Equal(-1, game.getMasuSts(y, x));
                Assert.Equal(-1, game.getMasuStsOld(y, x));
                Assert.Equal(0, game.getMasuStsEna(Black, y, x));
                Assert.Equal(-1, game.getMasuStsCnt(Black, y, x));
                Assert.Equal(0, game.getPassEna(Black, y, x));
                Assert.Null(game.getPointAnz(Black, y, x));
                Assert.Equal(-1, game.setMasuSts(Black, y, x));
            }
            Assert.Null(game.getPoint(Black, size * size));
            Assert.Null(game.getHistory(size * size));

            Assert.Equal(0, game.getMasuSts(size - 1, size - 1));
            Assert.NotNull(game.getPoint(Black, size * size - 1));
            Assert.NotNull(game.getHistory(size * size - 1));
        }

        [Fact]
        public void LargestBoardIsAllowedAndALargerOneIsNot()
        {
            var game = NewGame();

            Assert.Equal(0, game.setMasuCnt(20));
            Assert.Equal(1, game.getMasuSts(9, 9));
            Assert.Equal(-1, game.setMasuCnt(21));
            Assert.Equal(1, game.getMasuSts(9, 9));
        }
    }
}

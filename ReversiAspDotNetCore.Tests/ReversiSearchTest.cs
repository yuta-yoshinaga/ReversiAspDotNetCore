using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // The levels "fairly strong" and "strong" look ahead with ReversiSearch, a port of reversigo's search.
    public class ReversiSearchTest
    {
        private const int Normal = 1, Hard = 2, Fair = 3;
        private const int Empty = 0, Black = 1, White = 2;

        private static int Opponent(int color) => color == Black ? White : Black;

        private static int[] Board(ReversiPlay play)
        {
            var size = play.mSetting.mMasuCnt;
            return Enumerable.Range(0, size * size).Select(i => play.mReversi.getMasuSts(i / size, i % size)).ToArray();
        }

        private static ReversiPlay NewGame(int size)
        {
            var play = new ReversiPlay
            {
                mSetting = new ReversiSetting { mMode = 1, mMasuCnt = size, mGameSpd = 0, mAssist = 0, mEndAnim = 0 },
                mCallbacks = new CallbacksJson(),
            };
            play.reset();
            return play;
        }

        // Plays a game of two players without random moves and calls visit before each move.
        private static void PlayOut(int size, Action<ReversiPlay> visit)
        {
            var play = NewGame(size);
            for (var move = 0; play.mGameEndSts == 0; move++)
            {
                Assert.True(move < size * size, "the game does not end");
                visit(play);
                var point = play.mReversi.getPoint(play.mCurColor, move * 7 % play.mReversi.getPointCnt(play.mCurColor));
                play.reversiPlay(point.y, point.x);
            }
        }

        // Each line has a size, a color, a budget, the board and the moves that reversigo finds equally good.
        [Fact]
        public void TheSearchFindsTheSameMovesAsReversigo()
        {
            var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "TestData", "search-moves.txt"));
            Assert.Equal(123, lines.Length);
            foreach (var line in lines)
            {
                var part = line.Split(' ');
                int size = int.Parse(part[0]), color = int.Parse(part[1]);
                var play = NewGame(size);
                var board = part[3].Select(c => ".BW".IndexOf(c)).ToArray();
                var search = new ReversiSearch(board, size, int.Parse(part[2]));
                var squares = Enumerable.Range(0, size * size).Where(i => board[i] == Empty && search.Legal(search.At(i / size, i % size), color)).ToList();
                var best = search.Best(squares.Select(i => search.At(i / size, i % size)).ToArray(), color).Select(i => $"{squares[i] / size},{squares[i] % size}");
                Assert.True(string.Join(" ", part.Skip(4).OrderBy(s => s)) == string.Join(" ", best.OrderBy(s => s)), line + " but the search found " + string.Join(" ", best));
            }
        }

        [Theory]
        [InlineData(6)]
        [InlineData(8)]
        [InlineData(10)]
        [InlineData(16)]
        [InlineData(20)]
        public void TheSearchFollowsTheRulesOfTheGame(int size)
        {
            var position = 0;
            PlayOut(size, play =>
            {
                // A game on a large board has hundreds of positions. Every tenth one is enough there.
                if (position++ % (size < 16 ? 1 : 10) != 0) return;
                var board = Board(play);
                var search = new ReversiSearch(board, size, 0);
                foreach (var color in new[] { Black, White })
                {
                    for (var i = 0; i < board.Length; i++)
                    {
                        int y = i / size, x = i % size, at = search.At(y, x);
                        var legal = play.mReversi.getMasuStsEna(color, y, x) != 0;
                        Assert.Equal(legal, board[i] == Empty && search.Legal(at, color));
                        if (!legal) continue;
                        var value = search.Estimate(color);
                        var turned = search.Play(at, color);
                        Assert.Equal(play.mReversi.getMasuStsCnt(color, y, x), turned);
                        search.Undo(at, color, turned);
                        Assert.Equal(value, search.Estimate(color));
                    }
                }
            });
        }

        // The final difference in stones for color when both play perfectly.
        private static int Result(ReversiSearch search, int[] squares, int color, bool passed = false)
        {
            int best = int.MinValue, stones = 0;
            foreach (var at in squares)
            {
                var stone = search.Stone(at);
                if (stone != Empty) stones += stone == color ? 1 : -1;
                if (stone != Empty || !search.Legal(at, color)) continue;
                var turned = search.Play(at, color);
                best = Math.Max(best, -Result(search, squares, Opponent(color)));
                search.Undo(at, color, turned);
            }
            if (best != int.MinValue) return best;
            return passed ? stones : -Result(search, squares, Opponent(color), true);
        }

        [Fact]
        public void TheSearchPlaysTheEndPerfectly()
        {
            var choices = 0;
            foreach (var size in new[] { 6, 8, 10 })
            {
                PlayOut(size, play =>
                {
                    var board = Board(play);
                    if (board.Count(s => s == Empty) > 6) return;
                    var color = play.mCurColor;
                    var search = new ReversiSearch(board, size, ReversiSearch.MoveBudget);
                    var squares = Enumerable.Range(0, board.Length).Select(i => search.At(i / size, i % size)).ToArray();
                    int Value(ReversiPoint move)
                    {
                        var at = search.At(move.y, move.x);
                        var turned = search.Play(at, color);
                        var value = -Result(search, squares, Opponent(color));
                        search.Undo(at, color, turned);
                        return value;
                    }
                    var values = Enumerable.Range(0, play.mReversi.getPointCnt(color)).Select(i => Value(play.mReversi.getPoint(color, i))).ToList();
                    if (values.Min() < values.Max()) choices++;
                    Assert.All(play.searchMoves(color, ReversiSearch.MoveBudget), move => Assert.Equal(values.Max(), Value(move)));
                });
            }
            Assert.True(choices >= 3, $"only {choices} positions have a wrong move");
        }

        [Fact]
        public void TheSearchKeepsToItsBudgetOnTheLargestBoard()
        {
            const int size = 20, budget = 100_000;
            var position = 0;
            PlayOut(size, play =>
            {
                if (position++ % 10 != 0) return;
                var search = new ReversiSearch(Board(play), size, budget);
                var moves = Enumerable.Range(0, play.mReversi.getPointCnt(play.mCurColor)).Select(i => play.mReversi.getPoint(play.mCurColor, i)).Select(p => search.At(p.y, p.x)).ToArray();
                Assert.NotEmpty(search.Best(moves, play.mCurColor));
                Assert.True(search.Remaining >= -size * size, $"{-search.Remaining} squares over the budget");
            });
        }

        [Fact]
        public void EachFurtherMoveOfAReplyGetsHalfTheBudget()
        {
            Assert.Equal(300_000, ReversiSearch.CpuBudget(0));
            Assert.Equal(150_000, ReversiSearch.CpuBudget(1));
            Assert.True(Enumerable.Range(0, 400).Sum(ReversiSearch.CpuBudget) <= 600_000);
        }

        [Theory]
        [InlineData(Hard, 8, 300_000, 300_000)]
        [InlineData(Fair, 6, 300_000, 3_600)]
        [InlineData(Fair, 8, 300_000, 6_400)]
        [InlineData(Fair, 16, 300_000, 25_600)]
        [InlineData(Fair, 16, 1_000, 1_000)]
        public void TheFairLevelGetsASmallPartOfTheBudget(int level, int size, int budget, int expected)
        {
            Assert.Equal(expected, ReversiSearch.LevelBudget(level, size, budget));
        }

        private class RecordingPlay : ReversiPlay
        {
            public readonly List<int> Budgets = new List<int>();
            public override List<ReversiPoint> searchMoves(int color, int budget)
            {
                Budgets.Add(budget);
                return base.searchMoves(color, 1);
            }
        }

        [Fact]
        public void TheCpuSharesOneBudgetAmongItsMovesWhileThePlayerPasses()
        {
            var longest = 0;
            for (var game = 0; game < 20; game++)
            {
                var play = new RecordingPlay
                {
                    mSetting = new ReversiSetting { mMode = 0, mType = Hard, mPlayer = Black, mMasuCnt = 6, mGameSpd = 0, mEndAnim = 0 },
                    mCallbacks = new CallbacksJson(),
                };
                play.reset();
                for (var move = 0; play.mGameEndSts == 0; move++)
                {
                    Assert.True(move < 36, "the game does not end");
                    play.Budgets.Clear();
                    // Weak moves of the player lead to passes.
                    var point = play.mReversi.getPoint(Black, (game + move) % play.mReversi.getPointCnt(Black));
                    play.reversiPlay(point.y, point.x);
                    Assert.Equal(Enumerable.Range(0, play.Budgets.Count).Select(i => 300_000 >> i), play.Budgets);
                    longest = Math.Max(longest, play.Budgets.Count);
                }
            }
            Assert.True(longest >= 2, "the player never passed");
        }

        // One stone difference between two boards with the same number of stones of each color.
        [Theory]
        [InlineData("more moves to choose from", "32W 33B 34W 55B", "32B 33W 34B 55W")]
        [InlineData("away from an empty corner", "25B 43B 44W", "11B 43B 44W")]
        [InlineData("beside a taken corner", "00W 11B 43B 44W", "00W 16B 43B 44W")]
        public void TheEstimatePrefers(string what, string better, string worse)
        {
            int Estimate(string stones)
            {
                var board = new int[64];
                foreach (var s in stones.Split(' ')) board[(s[0] - '0') * 8 + s[1] - '0'] = ".BW".IndexOf(s[2]);
                var search = new ReversiSearch(board, 8, 1_000);
                Assert.Equal(-search.Estimate(Black), search.Estimate(White));
                return search.Estimate(Black);
            }
            Assert.True(Estimate(better) > Estimate(worse), what);
        }

        [Fact]
        public void TheOpeningHasFourEqualMoves()
        {
            Assert.Equal(4, NewGame(8).searchMoves(Black, 100_000).Count);
        }

        // Stones that the first level has more than the second one at the end of a game.
        private static int Difference(int first, int second, int firstColor, int seed)
        {
            var play = new ReversiPlay(new Random(seed)) { mSetting = new ReversiSetting { mMasuCnt = 6, mGameSpd = 0, mAssist = 0, mEndAnim = 0 }, mCallbacks = new CallbacksJson() };
            play.reset();
            var turns = 0;
            for (var color = Black; play.mReversi.getGameEndSts() == 0; color = Opponent(color))
            {
                Assert.True(turns++ < 72, "the game does not end");
                play.mSetting.mType = color == firstColor ? first : second;
                if (play.mReversi.getColorEna(color) == 0) play.reversiPlayCpu(color, 1);
            }
            return play.mReversi.getBetCnt(firstColor) - play.mReversi.getBetCnt(Opponent(firstColor));
        }

        [Theory]
        [InlineData(Hard, Normal, 4, 4)]
        [InlineData(Fair, Normal, 10, 6)]
        [InlineData(Hard, Fair, 4, 4)]
        public void AHigherLevelWinsMostGames(int higher, int lower, int games, int wins)
        {
            var won = Enumerable.Range(0, games).Count(i => Difference(higher, lower, 1 + i % 2, i) > 0);
            Assert.True(won >= wins, $"won {won} of {games}");
        }
    }
}

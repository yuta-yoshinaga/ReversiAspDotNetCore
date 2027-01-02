using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // The CPU chooses at random among moves. These tests replace that choice by a fixed one.
    public class CpuTest
    {
        private const int Easy = 0, Normal = 1, Hard = 2, Fair = 3;
        private const int Black = 1, White = 2;

        private class FixedRandom : Random
        {
            private readonly int number;
            public FixedRandom(int number) { this.number = number; }
            public override int Next(int maxValue) => maxValue == 0 ? 0 : number % maxValue;
        }

        private static ReversiPlay NewGame(int type, int player, int size, int number, int endAnim = 0)
        {
            var controller = new ReversiController();
            var play = new ReversiPlay(new FixedRandom(number))
            {
                mSetting = new ReversiSetting { mMode = 0, mType = type, mPlayer = player, mMasuCnt = size, mGameSpd = 0, mAssist = 0, mEndAnim = endAnim },
                mCallbacks = new CallbacksJson(),
                viewMsgDlg = controller.ViewMsgDlg,
                gameResult = controller.GameResult,
                lastMove = controller.LastMove,
                drawSingle = controller.DrawSingle,
                curColMsg = controller.CurColMsg,
                curStsMsg = controller.CurStsMsg,
                wait = controller.Wait,
            };
            play.reset();
            return play;
        }

        // "." is an empty square, "B" a black stone and "W" a white one.
        private static void SetBoard(ReversiPlay play, params string[] rows)
        {
            for (var y = 0; y < rows.Length; y++)
            {
                for (var x = 0; x < rows.Length; x++) play.mReversi.setMasuStsForcibly(".BW".IndexOf(rows[y][x]), y, x);
            }
            // The board only works out the legal squares after a normal move, and this one was set by hand.
            var findLegalSquares = typeof(MyReversi).GetMethod("makeMasuSts", BindingFlags.Instance | BindingFlags.NonPublic);
            findLegalSquares.Invoke(play.mReversi, new object[] { Black });
            findLegalSquares.Invoke(play.mReversi, new object[] { White });
        }

        private static string Square(int y, int x) => $"{(char)('a' + x)}{y + 1}";

        private static List<string> LegalSquares(ReversiPlay play, int color) =>
            Enumerable.Range(0, play.mReversi.getPointCnt(color)).Select(i => play.mReversi.getPoint(color, i)).Select(p => Square(p.y, p.x)).ToList();

        private static string CpuMove(int type, int number, params string[] rows)
        {
            var play = NewGame(type, Black, rows.Length, number);
            SetBoard(play, rows);
            play.mCallbacks = new CallbacksJson();
            Assert.Equal(1, play.reversiPlayCpu(White, 1));
            var move = Assert.Single(play.mCallbacks.funcs, f => f.func == "LastMove");
            return Square(int.Parse(move.param1), int.Parse(move.param2));
        }

        // Every move of a game, and what the page says about passes and the result.
        private static string Transcript(int type, int player, int size, int number)
        {
            var play = NewGame(type, player, size, number);
            var text = new List<string>();
            for (var move = 0; play.mGameEndSts == 0; move++)
            {
                Assert.True(move < size * size, "the game does not end");
                var legal = LegalSquares(play, player);
                var square = legal[move * 7 % legal.Count];
                play.mCallbacks = new CallbacksJson();
                play.reversiPlay(square[1] - '1', square[0] - 'a');
                foreach (var f in play.mCallbacks.funcs)
                {
                    if (f.func == "LastMove") text.Add(Square(int.Parse(f.param1), int.Parse(f.param2)));
                    if (f.func == "ViewMsgDlg") text.Add(f.param2.Replace("あなたはパスです。", "you-pass").Replace("CPUはパスです。", "cpu-pass"));
                }
            }
            return string.Join(" ", text);
        }

        [Theory]
        [InlineData(Easy, Black, 6, 0, "d2 c2 b3 a2 b1 c1 b2 a1 b5 d1 b4 e2 e1 f1 f2 a3 you-pass e3 you-pass f3 you-pass a5 a4 c5 e4 d5 f4 e5 c6 f5 a6 b6 e6 d6 you-pass f6 プレイヤー1 = 4 プレイヤー2 = 32\nあなたの負けです。")]
        [InlineData(Easy, White, 8, 3, "c4 e3 e6 c5 c6 b6 b4 f6 f2 b3 g7 d3 b2 a3 c3 a2 a7 d2 c7 g1 b5 a4 f7 c2 a1 b7 d1 e2 g2 f1 e1 f3 a5 h2 h1 a6 a8 f4 f5 g4 g3 g5 h5 h4 h3 h6 h7 d7 d8 e7 e8 c8 g6 g8 f8 c1 b8 h8 b1 プレイヤー1 = 17 プレイヤー2 = 47\nあなたの勝ちです。")]
        [InlineData(Normal, Black, 6, 0, "d2 e4 d5 c6 b5 a4 f5 f3 f4 f6 e6 d6 a6 d1 e5 b4 e2 c5 e3 f1 b3 a3 c2 c1 b1 a1 b2 b6 f2 e1 a2 cpu-pass a5 プレイヤー1 = 10 プレイヤー2 = 26\nあなたの負けです。")]
        [InlineData(Normal, White, 6, 5, "c2 b4 a5 a4 e5 a6 f2 f3 d2 f1 c5 d6 f4 c1 b6 f6 a3 c6 e4 d5 b1 a1 b3 d1 e6 f5 e2 b5 e1 b2 a2 プレイヤー1 = 24 プレイヤー2 = 12\nあなたの負けです。")]
        [InlineData(Normal, Black, 8, 3, "e3 f3 d6 c6 c5 e6 g3 c3 d3 h3 f7 f6 e7 f8 g5 e8 d2 c1 g2 h1 c7 h4 f5 d7 f2 f1 g1 e1 c8 d8 g4 h5 b3 a3 g8 b6 g6 h6 b2 a1 a7 a6 b7 a8 c2 d1 e2 f4 b1 c4 a2 b4 b5 a5 g7 h8 h7 b8 a4 h2 プレイヤー1 = 25 プレイヤー2 = 39\nあなたの負けです。")]
        [InlineData(Normal, White, 8, 1, "d3 c6 f6 d2 g3 f5 c3 f3 g4 h3 g5 h5 f2 f1 b7 a8 e1 d1 e3 b3 h4 h6 e6 e7 g1 h1 f7 f8 g6 c5 h7 h8 e2 g7 e8 d8 c4 d6 b6 a6 c1 b4 b5 a5 c2 g2 h2 b2 a2 a1 g8 a3 c7 c8 a7 d7 a4 b1 b8 プレイヤー1 = 31 プレイヤー2 = 33\nあなたの勝ちです。")]
        public void AWholeGameStaysTheSame(int type, int player, int size, int number, string expected)
        {
            var played = Transcript(type, player, size, number);
            Assert.True(expected == played, "the game went: " + played);
        }

        // White may move to b2, which lets black take the corner, or to b4 and d2.
        [Theory]
        [InlineData(Easy, "b2 b4 d2")]
        [InlineData(Normal, "b4")]
        public void OnlyTheEasyCpuPlaysBesideACorner(int type, string expected)
        {
            var rows = new[] { "......", "......", "..BB..", "..BW..", "......", "......" };
            var played = Enumerable.Range(0, 12).Select(n => CpuMove(type, n, rows)).Distinct().OrderBy(s => s);
            Assert.Equal(expected, string.Join(" ", played));
        }

        [Fact]
        public void TheCpuOpensAtRandomWhenThePlayerIsWhite()
        {
            var openings = Enumerable.Range(0, 4).Select(n =>
            {
                var move = NewGame(Normal, White, 8, n).mReversi.getHistory(0);
                Assert.Equal(Black, move.color);
                return Square(move.point.y, move.point.x);
            });
            Assert.Equal(new[] { "c5", "d6", "e3", "f4" }, openings.OrderBy(s => s));
        }

        // Whatever number the CPU draws, these moves come first.
        [Theory]
        [InlineData("a corner", "a1", ".BW...", "......", "..WB..", "..BW..", "......", "......")]
        [InlineData("a move that takes every black stone", "e3", "......", "......", ".WBB..", "......", "......", "......")]
        public void TheNormalCpuPrefers(string what, string expected, params string[] rows)
        {
            Assert.All(Enumerable.Range(0, 12), n => Assert.True(expected == CpuMove(Normal, n, rows), what));
        }

        // On these boards the corner is the only best move for the depth that each level reaches.
        [Theory]
        [InlineData(Hard, ".BW...", "......", "..WB..", "..BW..", "......", "......")]
        [InlineData(Fair, ".BW.....", "........", "........", "...WB...", "...BW...", "........", "........", "........")]
        public void TheLevelsThatLookAheadTakeACorner(int type, params string[] rows)
        {
            Assert.All(Enumerable.Range(0, 4), n => Assert.Equal("a1", CpuMove(type, n, rows)));
        }

        // The four openings are equally good, so the CPU has to choose among them at random.
        [Theory]
        [InlineData(Hard)]
        [InlineData(Fair)]
        public void TheLevelsThatLookAheadVaryAmongEqualMoves(int type)
        {
            var rows = new[] { "........", "........", "........", "...WB...", "...BW...", "........", "........", "........" };
            Assert.Equal(4, Enumerable.Range(0, 4).Select(n => CpuMove(type, n, rows)).Distinct().Count());
        }

        // The page sends only the four levels. Any other number plays like the easy one.
        [Fact]
        public void AnUnknownLevelPlaysAnyLegalMove()
        {
            var rows = new[] { "......", "......", "..BB..", "..BW..", "......", "......" };
            Assert.Equal("b2 b4 d2", string.Join(" ", Enumerable.Range(0, 3).Select(n => CpuMove(9, n, rows)).OrderBy(s => s)));
        }

        [Fact]
        public void TheEndAnimationSortsTheStones()
        {
            var play = NewGame(Normal, Black, 6, 0, endAnim: 1);
            // Black plays a1 and turns b1. Nobody can move after that.
            SetBoard(play, ".WBWBW", "BBWWBB", "WWBBWW", "BWBWBW", "WBWBWB", "BBBWWW");
            play.mCallbacks = new CallbacksJson();
            play.reversiPlay(0, 0);

            var animation = play.mCallbacks.funcs.SkipWhile(f => f.func != "CurColMsg" || f.param1 != "").ToList();
            Assert.Equal(new[] { "CurColMsg", "CurStsMsg", "Wait" }, animation.Take(3).Select(f => f.func));
            Assert.Equal("500", animation[2].param1);
            var clear = animation.Skip(3).TakeWhile(f => f.func != "LastMove").ToList();
            Assert.Equal(36, clear.Count);
            Assert.All(clear, f => Assert.Equal("DrawSingle 0", f.func + " " + f.param3));
            Assert.Equal("-1", animation[39].param1); // no last move is marked any more

            var board = new string[6, 6];
            var draws = animation.Skip(40).TakeWhile(f => f.func != "GameResult").ToList();
            foreach (var draw in draws.Where(f => f.func == "DrawSingle")) board[int.Parse(draw.param1), int.Parse(draw.param2)] = draw.param3;
            Assert.Equal(new string('1', 19) + new string('2', 17), string.Concat(board.Cast<string>()));
            Assert.Contains(draws, f => f.func == "Wait" && f.param1 == "27");

            Assert.Equal(new[]
            {
                "GameResult 1 1 1", "ViewMsgDlg ゲーム終了 プレイヤー1 = 19 プレイヤー2 = 17\nあなたの勝ちです。",
                "CurColMsg あなたはプレイヤー1です", "CurStsMsg プレイヤー1 = 19 プレイヤー2 = 17", "Wait 0",
            }, animation.Skip(40 + draws.Count).Select(f => string.Join(" ", new[] { f.func, f.param1, f.param2, f.param3 }).Trim()));
        }
    }
}

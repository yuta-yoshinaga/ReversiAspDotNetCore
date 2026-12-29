using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // The session keeps the settings and the moves. The rest of the game is worked out again from them.
    public class SavedGameTest
    {
        private static ReversiPlay NewGame(int mode, int type, int player, int size, int endAnim)
        {
            var play = new ReversiPlay
            {
                mSetting = new ReversiSetting { mMode = mode, mType = type, mPlayer = player, mMasuCnt = size, mEndAnim = endAnim, mPlayerColor1 = "#123456" },
                mCallbacks = new CallbacksJson(),
            };
            play.reset();
            return play;
        }

        private static string Save(ReversiPlay play) => JsonConvert.SerializeObject(SavedGame.From(play));

        private static ReversiPlay Restore(string saved)
        {
            var play = JsonConvert.DeserializeObject<SavedGame>(saved).ToPlay();
            play.mCallbacks = new CallbacksJson();
            return play;
        }

        // Everything that a later command reads.
        private static JObject State(ReversiPlay play)
        {
            var state = JObject.FromObject(play);
            // The end animation sorts the stones. A restored game has them where they were played.
            if (play.mGameEndSts == 1 && play.mSetting.mEndAnim == 1)
            {
                ((JObject)state["mReversi"]).Remove("mMasuSts");
                ((JObject)state["mReversi"]).Remove("mMasuStsOld");
            }
            return state;
        }

        private static void AssertSame(ReversiPlay expected, ReversiPlay actual, string when)
        {
            // The CPU clears its lists before it uses them.
            actual.mCpu = expected.mCpu;
            actual.mEdge = expected.mEdge;
            // Comparing texts is much faster, and nearly always enough.
            if (JsonConvert.SerializeObject(expected) == JsonConvert.SerializeObject(actual)) return;
            var before = State(expected);
            var after = State(actual);
            if (JToken.DeepEquals(before, after)) return;
            var different = before.Descendants().OfType<JValue>().Where(v => !JToken.DeepEquals(v, after.SelectToken(v.Path))).Select(v => v.Path + " was " + v);
            Assert.Fail(when + ": " + string.Join(", ", different.Take(5)) + ". Replay it with " + Save(expected));
        }

        private static List<(int Y, int X)> LegalSquares(ReversiPlay play)
        {
            var size = play.mSetting.mMasuCnt;
            return (from y in Enumerable.Range(0, size)
                    from x in Enumerable.Range(0, size)
                    where play.mReversi.getMasuStsEna(play.mCurColor, y, x) != 0
                    select (y, x)).ToList();
        }

        // The CPU moves at random, but a saved game has to be the same after any move.
        [Theory]
        [InlineData(1, 0, 1, 6, 0)]
        [InlineData(1, 2, 1, 6, 1)]
        [InlineData(1, 2, 2, 8, 0)]
        [InlineData(0, 0, 1, 6, 0)]
        [InlineData(0, 0, 2, 6, 1)]
        [InlineData(0, 1, 1, 8, 1)]
        [InlineData(0, 1, 2, 8, 0)]
        [InlineData(0, 3, 1, 8, 0)]
        [InlineData(0, 2, 2, 6, 1)]
        [InlineData(0, 3, 2, 10, 0)]
        public void ARestoredGameIsTheSameAfterEveryMove(int mode, int type, int player, int size, int endAnim)
        {
            var choice = new Random(size);
            var play = NewGame(mode, type, player, size, endAnim);
            AssertSame(play, Restore(Save(play)), "new game");
            for (var move = 1; play.mGameEndSts == 0; move++)
            {
                var squares = LegalSquares(play);
                Assert.NotEmpty(squares);
                var (y, x) = squares[choice.Next(squares.Count)];
                play.mCallbacks = new CallbacksJson();
                play.reversiPlay(y, x);
                AssertSame(play, Restore(Save(play)), "move " + move);
            }
        }

        // Without a CPU nothing is random, so both games have to give the same replies to the end.
        [Fact]
        public void ARestoredGameGivesTheSameReplies()
        {
            var controller = new ReversiController();
            ReversiPlay Listen(ReversiPlay game)
            {
                game.mCallbacks = new CallbacksJson();
                game.viewMsgDlg = controller.ViewMsgDlg;
                game.gameResult = controller.GameResult;
                game.drawSingle = controller.DrawSingle;
                game.curColMsg = controller.CurColMsg;
                game.curStsMsg = controller.CurStsMsg;
                game.wait = controller.Wait;
                return game;
            }
            var choice = new Random(1);
            var kept = NewGame(1, 0, 1, 6, 0);
            var saved = Save(kept);
            while (kept.mGameEndSts == 0)
            {
                var squares = LegalSquares(kept);
                var (y, x) = squares[choice.Next(squares.Count)];
                Listen(kept).reversiPlay(y, x);
                var restored = Listen(Restore(saved));
                restored.reversiPlay(y, x);

                Assert.Equal(JsonConvert.SerializeObject(kept.mCallbacks), JsonConvert.SerializeObject(restored.mCallbacks));
                saved = Save(restored);
            }
            // A move after the end neither changes the game nor reports the result again.
            var ended = Listen(Restore(saved));
            ended.reversiPlay(0, 0);
            Assert.DoesNotContain(ended.mCallbacks.funcs, f => f.func == "GameResult");
        }

        // The sessions are in the memory of the server. A game used to take 300 KB on any board.
        [Fact]
        public void EvenTheLongestGameIsSmall()
        {
            var play = NewGame(1, 0, 1, 20, 0);
            var choice = new Random(1);
            while (play.mGameEndSts == 0)
            {
                var squares = LegalSquares(play);
                var (y, x) = squares[choice.Next(squares.Count)];
                play.mCallbacks = new CallbacksJson();
                play.reversiPlay(y, x);
            }

            Assert.True(play.mReversi.getHistoryCnt() > 300);
            Assert.InRange(Save(play).Length, 1, 6000);
        }
    }
}

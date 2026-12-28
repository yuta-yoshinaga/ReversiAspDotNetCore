using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // The end of a game is reported once, with the values that the page counts for its record.
    public class GameResultTest
    {
        // The first and the fourth row of the board.
        private const string Draw = "022221 222222"; // 18 to 18
        private const string White = "021222 222222"; // 15 to 21
        private const string Black = "022221 122222"; // 19 to 17

        // Black plays the last square, 0,0. It turns the first row up to the next black disc.
        private static List<string> EndOfGame(int mode, int player, int type, string changedRows)
        {
            var controller = new ReversiController();
            var play = new ReversiPlay
            {
                mSetting = new ReversiSetting { mMode = mode, mPlayer = player, mType = type, mMasuCnt = 6, mEndAnim = 0, mGameSpd = 0 },
                mCallbacks = new CallbacksJson(),
                viewMsgDlg = controller.ViewMsgDlg,
                gameResult = controller.GameResult,
            };
            play.reset();
            var rows = new[] { changedRows.Split(' ')[0], "111111", "111111", changedRows.Split(' ')[1], "222222", "222222" };
            for (var y = 0; y < 6; y++)
            {
                for (var x = 0; x < 6; x++) play.mReversi.setMasuStsForcibly(rows[y][x] - '0', y, x);
            }
            // The board only works out the legal squares after a normal move, and this one was set by hand.
            var findLegalSquares = typeof(MyReversi).GetMethod("makeMasuSts", BindingFlags.Instance | BindingFlags.NonPublic);
            findLegalSquares.Invoke(play.mReversi, new object[] { 1 });
            findLegalSquares.Invoke(play.mReversi, new object[] { 2 });
            play.mCurColor = 1;
            play.mCallbacks = new CallbacksJson();
            play.reversiPlay(0, 0);
            return play.mCallbacks.funcs.Select(f => f.func == "GameResult" ? $"{f.func} {f.param1} {f.param2} {f.param3}" : $"{f.func} {f.param1}").ToList();
        }

        [Theory]
        [InlineData(0, Draw, "GameResult 0 1 0")]
        [InlineData(1, White, "GameResult 2 1 1")]
        [InlineData(2, Black, "GameResult 1 1 2")]
        public void AGameAgainstTheCpuNamesTheWinnerThePlayerAndTheLevel(int type, string changedRows, string expected)
        {
            Assert.Equal(new[] { expected, "ViewMsgDlg ゲーム終了" }, EndOfGame(0, 1, type, changedRows));
        }

        [Fact]
        public void AGameOfTwoPlayersDoesNotCountForTheRecord()
        {
            Assert.Equal(new[] { "GameResult 2 0 0", "ViewMsgDlg ゲーム終了" }, EndOfGame(1, 1, 2, White));
        }
    }
}

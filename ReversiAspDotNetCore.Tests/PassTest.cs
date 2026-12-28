using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // A player who moves again after the pass of the other one still sees where to move.
    public class PassTest
    {
        [Theory]
        [InlineData(1, "11 13 21")]
        [InlineData(0, "")]
        public void TheLegalSquaresAreShownAfterAPassOfTheOtherPlayer(int assist, string expected)
        {
            var controller = new ReversiController();
            var play = new ReversiPlay
            {
                mSetting = new ReversiSetting { mMode = 1, mAssist = assist, mMasuCnt = 6, mGameSpd = 0 },
                mCallbacks = new CallbacksJson(),
                viewMsgDlg = controller.ViewMsgDlg,
                drawSingle = controller.DrawSingle,
            };
            play.reset();
            var marks = new Dictionary<string, string>();
            List<string> Move(string square)
            {
                play.mCallbacks = new CallbacksJson();
                play.reversiPlay(square[0] - '0', square[1] - '0');
                foreach (var draw in play.mCallbacks.funcs.Where(f => f.func == "DrawSingle")) marks[draw.param1 + draw.param2] = draw.param4;
                return play.mCallbacks.funcs.Where(f => f.func == "ViewMsgDlg").Select(f => f.param2).ToList();
            }

            foreach (var square in "31 43 54 53 44 45 24".Split(' ')) Assert.Empty(Move(square));
            Assert.Equal(new[] { "プレイヤー1はパスです。" }, Move("55"));

            Assert.Equal(expected, string.Join(" ", marks.Where(m => m.Value != "0").Select(m => m.Key).OrderBy(k => k)));
            // The page takes the refusal of a marked square as a lost game.
            Assert.DoesNotContain("そのマスには置けません。", Move("11"));
            Assert.Equal(2, play.mReversi.getMasuSts(1, 1));
        }
    }
}

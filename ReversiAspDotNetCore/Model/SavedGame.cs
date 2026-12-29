using System.Collections.Generic;

namespace ReversiAspDotNetCore
{
	/// <summary>セッションに保存する対局情報</summary>
	public class SavedGame
	{
		public ReversiSetting setting { get; set; }
		public int curColor { get; set; }
		public int gameEndSts { get; set; }
		public int[] moves { get; set; }

		public static SavedGame From(ReversiPlay play)
		{
			var moves = new List<int>();
			for (var i = 0; i < play.mReversi.getHistoryCnt(); i++) {
				var history = play.mReversi.getHistory(i);
				moves.Add(history.color);
				moves.Add(history.point.y);
				moves.Add(history.point.x);
			}
			return new SavedGame { setting = play.mSetting.Clone(), curColor = play.mCurColor, gameEndSts = play.mGameEndSts, moves = moves.ToArray() };
		}

		public ReversiPlay ToPlay()
		{
			var play = new ReversiPlay();
			play.mSetting = this.setting.Clone();
			play.mReversi.setMasuCnt(this.setting.mMasuCnt);
			play.mReversi.restoreHistory(this.moves ?? new int[0]);
			play.mCurColor = this.curColor;
			play.mGameEndSts = this.gameEndSts;
			play.mPlayLock = 0;
			if (play.mSetting.mType == ReversiConst.DEF_TYPE_HARD && (this.moves?.Length ?? 0) > 0)
				play.mReversi.AnalysisReversi(play.mPassEnaB, play.mPassEnaW);
			return play;
		}
	}
}

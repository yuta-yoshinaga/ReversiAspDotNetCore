using System.Collections.Generic;

namespace ReversiAspDotNetCore
{
	/// <summary>セッションに保存する対局情報</summary>
	public class SavedGame
	{
		/// <summary>対局の設定</summary>
		public ReversiSetting setting { get; set; }
		/// <summary>次に打つ色。CPU との対局ではプレイヤーの色</summary>
		public int curColor { get; set; }
		/// <summary>終わっていれば 1、続いていれば 0</summary>
		public int gameEndSts { get; set; }
		/// <summary>「待った」を使っていれば 1</summary>
		public int undone { get; set; }
		/// <summary>色、Y 座標、X 座標の順に並べた着手履歴</summary>
		public int[] moves { get; set; }

		/// <summary>現在の対局からセッション保存用の情報を作る</summary>
		/// <param name="play">保存する対局</param>
		/// <returns>設定、手番、状態、着手履歴を含む対局情報</returns>
		public static SavedGame From(ReversiPlay play)
		{
			var moves = new List<int>();
			for (var i = 0; i < play.mReversi.getHistoryCnt(); i++) {
				var history = play.mReversi.getHistory(i);
				moves.Add(history.color);
				moves.Add(history.point.y);
				moves.Add(history.point.x);
			}
			return new SavedGame { setting = play.mSetting.Clone(), curColor = play.mCurColor, gameEndSts = play.mGameEndSts, undone = play.mUndone, moves = moves.ToArray() };
		}

		/// <summary>保存した設定と着手履歴から対局を復元する</summary>
		/// <param name="random">CPU の手を選ぶ乱数。なければ新しいものを使う</param>
		/// <returns>復元した対局</returns>
		public ReversiPlay ToPlay(System.Random random = null)
		{
			var play = new ReversiPlay(random ?? new System.Random());
			play.mSetting = this.setting.Clone();
			play.mReversi.setMasuCnt(this.setting.mMasuCnt);
			play.mReversi.restoreHistory(this.moves ?? new int[0]);
			play.mCurColor = this.curColor;
			play.mGameEndSts = this.gameEndSts;
			play.mUndone = this.undone;
			play.mPlayLock = 0;
			return play;
		}
	}
}

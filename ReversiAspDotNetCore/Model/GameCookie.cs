using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ReversiAspDotNetCore
{
	/// <summary>
	/// 終わっていない対局を、ブラウザの Cookie に入れる文字列にする。サーバーが対局をなくしたときに使う。
	/// 形式は「番号.設定 9 個.待ったの有無.手」で、手は 1 手につき y と x の 2 文字。
	/// 項目や順番を変えるときは新しい番号にし、前の番号も読むこと。
	/// </summary>
	public static class GameCookie
	{
		/// <summary>盤面座標を 1 文字で表すための文字一覧</summary>
		private const string Digits = "0123456789abcdefghij";		// マスの座標 (盤は最大 20x20)
		/// <summary>Cookie に記録する設定値の数</summary>
		private const int SettingCnt = 9;
		/// <summary>現在の Cookie 形式に一致する正規表現</summary>
		private static readonly Regex Format = new Regex(@"\A1(?:\.(-?[0-9]+)){9}\.([01])\.((?:[0-9a-j]{2})*)\z", RegexOptions.CultureInvariant);

		/// <summary>終わった対局は続きがないので null を返す</summary>
		/// <summary>保存した対局を Cookie 用の文字列にする</summary>
		/// <param name="game">Cookie に記録する対局</param>
		/// <returns>継続中の対局を表す文字列。終局済みなら null</returns>
		public static string Encode(SavedGame game)
		{
			if (game.gameEndSts != 0) return null;
			var s = game.setting;
			var value = new StringBuilder("1");
			foreach (var number in new[] { s.mMode, s.mType, s.mPlayer, s.mAssist, s.mGameSpd, s.mEndAnim, s.mMasuCnt, s.mEndDrawInterVal, s.mEndInterVal, game.undone }) {
				value.Append('.').Append(number.ToString(CultureInfo.InvariantCulture));
			}
			value.Append('.');
			for (var i = 0; i < game.moves.Length; i += 3) {
				value.Append(Digits[game.moves[i + 1]]).Append(Digits[game.moves[i + 2]]);
			}
			return value.ToString();
		}

		/// <summary>ブラウザで書き換えられる値なので信用せず、続けられない対局には null を返す</summary>
		/// <summary>Cookie の文字列を検証し、続行できる対局に戻す</summary>
		/// <param name="value">ブラウザから受け取った Cookie 値</param>
		/// <returns>検証済みの対局。形式や手順が無効なら null</returns>
		public static SavedGame Decode(string value)
		{
			if (value == null || value.Length > 1024) return null;
			var match = Format.Match(value);
			if (!match.Success) return null;
			var n = new int[SettingCnt];
			for (var i = 0; i < n.Length; i++) {
				if (!int.TryParse(match.Groups[1].Captures[i].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n[i])) return null;
			}
			var setting = new ReversiSetting {
				mMode = n[0], mType = n[1], mPlayer = n[2], mAssist = n[3], mGameSpd = n[4], mEndAnim = n[5], mMasuCnt = n[6],
				mEndDrawInterVal = n[7], mEndInterVal = n[8],
			};
			if (!setting.isValid()) return null;
			setting.setInterVal();

			// 石の色と手番は、最初から打ち直して決める。何百手でも速いように、先読み用の盤を使う
			var size = setting.mMasuCnt;
			var start = new MyReversi(size, size);
			var stones = new int[size * size];
			for (var i = 0; i < stones.Length; i++) stones[i] = start.getMasuSts(i / size, i % size);
			var board = new ReversiSearch(stones, size, 0);
			var squares = match.Groups[3].Value;
			var moves = new List<int>();
			var color = ReversiConst.REVERSI_STS_BLACK;
			for (var i = 0; i < squares.Length; i += 2) {
				var y = Digits.IndexOf(squares[i]);
				var x = Digits.IndexOf(squares[i + 1]);
				if (y >= size || x >= size || board.Stone(board.At(y, x)) != 0 || board.Play(board.At(y, x), color) == 0) return null;
				moves.AddRange(new[] { color, y, x });
				color = Opponent(color);
				if (!board.CanMove(color)) color = Opponent(color);		// パス
			}
			if (!board.CanMove(color)) return null;					// 終わっている
			if (setting.mMode == ReversiConst.DEF_MODE_ONE && color != setting.mPlayer) return null;
			return new SavedGame { setting = setting, curColor = color, gameEndSts = 0, undone = match.Groups[2].Value == "1" ? 1 : 0, moves = moves.ToArray() };
		}

		/// <summary>指定した色と反対の石の色を返す</summary>
		/// <param name="color">現在の石の色</param>
		/// <returns>反対の石の色</returns>
		private static int Opponent(int color)
		{
			return color == ReversiConst.REVERSI_STS_BLACK ? ReversiConst.REVERSI_STS_WHITE : ReversiConst.REVERSI_STS_BLACK;
		}
	}
}

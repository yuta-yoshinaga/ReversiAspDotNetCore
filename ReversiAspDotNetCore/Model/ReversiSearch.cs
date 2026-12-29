using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace ReversiAspDotNetCore
{
	/// <summary>盤の写しで先読みする (reversigo の ReversiSearch.go の移植)</summary>
	////////////////////////////////////////////////////////////////////////////////
	///	@class		ReversiSearch
	///	@brief		盤面の写しで合法手と評価値を調べ、CPU の着手候補を探す
	///
	////////////////////////////////////////////////////////////////////////////////
	public class ReversiSearch
	{
		// 1 手で調べるマスの数の上限。時間で区切ると、遅いサーバーで弱くなり、試験も再現できない
		public const int MoveBudget = 300_000;	//!< 1 手の探索に使うマス調査数の上限
		// 「やや強い」が盤の 1 マスにつき使える数。同じ数にすると、小さい盤では強すぎ、大きい盤では弱すぎる
		private const int FairBudgetPerSquare = 100;	//!< やや強い CPU が盤の 1 マスあたりに使う調査数
		private const int SearchInfinity = 1 << 30;	//!< 探索の初期評価に使う十分大きな値
		// 終局での石 1 個の差は、どの見積もりよりも重い
		private const int SearchStoneValue = 100_000;	//!< 終局時の石差に掛ける評価値
		// 盤のまわりの枠。石の列は必ず枠の内側で終わる
		private const int SearchOutside = -1;	//!< 盤外を表す値
		// 起動直後の遅い応答を避けるため、よく通るメソッドは最初から最適化してコンパイルさせる
		private const MethodImplOptions Hot = MethodImplOptions.AggressiveOptimization;	//!< 頻繁に呼ぶ探索処理に指定する最適化設定
		private readonly int[] board;	//!< 盤の外枠を含む石の状態
		private readonly int[] directions;	//!< 隣接する 8 方向の配列位置差
		private readonly SearchSquare[] squares;	//!< 評価順に並べた盤上のマス
		private int[] flipped;	//!< 着手で裏返したマスの履歴
		private int flippedCount;	//!< 裏返したマスの履歴数
		private int budget;	//!< 残りの探索調査数
		private bool exhausted;	//!< 探索予算を使い切ったか
		private readonly int size;	//!< 盤の縦横サイズ
		private readonly int width;	//!< 外枠を含む盤の横幅

		/// @brief 探索順と評価に使う盤上のマス情報
		private struct SearchSquare
		{
			public int At;			//!< 外枠付きの配列での位置
			public int Value;		//!< 角や辺との位置関係から決めた評価値
			public int Corner;		//!< 隣の角の配列位置。なければ 0
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		プレイヤーがパスの間は CPU が続けて打つ。応答全体が遅くならないように、1 手ごとに予算を半分にする
		///	@param[in]	move	今回までに続けて行った CPU の着手数
		///	@return	この着手で使う調査数
		////////////////////////////////////////////////////////////////////////////////
		public static int CpuBudget(int move) { return MoveBudget >> Math.Min(move, 30); }

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		やや強い設定では盤面サイズに応じた上限を適用する
		///	@param[in]	level	CPU の強さ
		///	@param[in]	size	盤の縦横サイズ
		///	@param[in]	budget	通常の探索予算
		///	@return	この強さと盤面で使う調査数
		////////////////////////////////////////////////////////////////////////////////
		public static int LevelBudget(int level, int size, int budget)
		{
			return level == ReversiConst.DEF_TYPE_FAIR ? Math.Min(budget, FairBudgetPerSquare * size * size) : budget;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		盤面を外枠付き配列に写し、マスの評価順を準備する
		///	@param[in]	board	盤上の石の状態を行順に並べた配列
		///	@param[in]	size	盤の縦横サイズ
		///	@param[in]	budget	探索予算
		////////////////////////////////////////////////////////////////////////////////
		public ReversiSearch(int[] board, int size, int budget)
		{
			this.size = size;
			this.width = size + 2;
			this.budget = budget;
			this.board = new int[width * width];
			this.directions = new int[] { -width - 1, -width, -width + 1, -1, 1, width - 1, width, width + 1 };
			this.flipped = new int[Math.Max(16, size * size)];
			for (var i = 0; i < this.board.Length; i++) this.board[i] = SearchOutside;
			this.squares = new SearchSquare[board.Length];
			for (var i = 0; i < board.Length; i++)
			{
				var y = i / size;
				var x = i % size;
				this.board[At(y, x)] = board[i];
				this.squares[i] = MakeSquare(y, x);
			}
			// 価値の高いマスから調べる。同じ価値なら行順のまま (安定ソート)
			this.squares = this.squares.OrderByDescending(square => square.Value).ToArray();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		盤内の座標を外枠付き配列の位置に変換する
		///	@param[in]	y	盤内の Y 座標
		///	@param[in]	x	盤内の X 座標
		///	@return	配列内の位置
		////////////////////////////////////////////////////////////////////////////////
		public int At(int y, int x) { return (y + 1) * width + x + 1; }
		////////////////////////////////////////////////////////////////////////////////
		///	@brief		指定位置の石の状態を返す
		///	@param[in]	at	外枠付き配列内の位置
		///	@return	その位置の石の状態
		////////////////////////////////////////////////////////////////////////////////
		public int Stone(int at) { return board[at]; }
		/// @brief 残っている探索予算
		public int Remaining { get { return budget; } }

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		角や辺からの距離に基づいてマスの評価情報を作る
		///	@param[in]	y	盤内の Y 座標
		///	@param[in]	x	盤内の X 座標
		///	@return	位置と評価値を持つマス情報
		////////////////////////////////////////////////////////////////////////////////
		private SearchSquare MakeSquare(int y, int x)
		{
			var dy = Math.Min(y, size - 1 - y);
			var dx = Math.Min(x, size - 1 - x);
			var near = Math.Min(dy, dx);
			var far = Math.Max(dy, dx);
			var square = new SearchSquare { At = At(y, x) };
			if (far == 0) square.Value = 100;
			else if (far == 1)
			{
				square.Value = near == 1 ? -50 : -25;
				var cy = y > dy ? size - 1 : 0;
				var cx = x > dx ? size - 1 : 0;
				square.Corner = At(cy, cx);
			}
			else if (near == 0) square.Value = 8;
			else if (near == 1) square.Value = -2;
			else square.Value = 1;
			return square;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		指定位置に指定色の石を置くと相手の石を裏返せるか調べる
		///	@param[in]	at	外枠付き配列内の位置
		///	@param[in]	color	置く石の色
		///	@return	裏返せる方向があれば true
		////////////////////////////////////////////////////////////////////////////////
		[MethodImpl(Hot)]
		public bool Legal(int at, int color)
		{
			var other = Opponent(color);
			for (var d = 0; d < directions.Length; d++)
			{
				var i = at + directions[d];
				if (board[i] != other) continue;
				while (board[i] == other) i += directions[d];
				if (board[i] == color) return true;
			}
			return false;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		指定位置に石を置き、挟んだ相手の石を裏返す
		///	@param[in]	at	外枠付き配列内の位置
		///	@param[in]	color	置く石の色
		///	@return	裏返した石の数。着手できない場合は 0
		////////////////////////////////////////////////////////////////////////////////
		[MethodImpl(Hot)]
		public int Play(int at, int color)
		{
			var other = Opponent(color);
			var mark = flippedCount;
			for (var d = 0; d < directions.Length; d++)
			{
				var step = directions[d];
				var i = at + step;
				while (board[i] == other) i += step;
				if (board[i] != color) continue;
				for (i -= step; i != at; i -= step)
				{
					board[i] = color;
					if (flippedCount == flipped.Length) Array.Resize(ref flipped, flipped.Length * 2);
					flipped[flippedCount++] = i;
				}
			}
			if (flippedCount == mark) return 0;
			board[at] = color;
			return flippedCount - mark;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		着手した石と裏返した石を元の状態に戻す
		///	@param[in]	at	着手位置
		///	@param[in]	color	着手した石の色
		///	@param[in]	turned	裏返した石の数
		////////////////////////////////////////////////////////////////////////////////
		[MethodImpl(Hot)]
		public void Undo(int at, int color, int turned)
		{
			var mark = flippedCount - turned;
			for (var i = mark; i < flippedCount; i++) board[flipped[i]] = Opponent(color);
			flippedCount = mark;
			board[at] = 0;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		合法手数とマス評価を使って指定色から見た盤面を評価する
		///	@param[in]	color	評価する側の石の色
		///	@return	指定色から見た盤面評価値
		////////////////////////////////////////////////////////////////////////////////
		[MethodImpl(Hot)]
		public int Estimate(int color)
		{
			Spend();
			var value = 0;
			var own = 0;
			var other = 0;
			for (var i = 0; i < squares.Length; i++)
			{
				var square = squares[i];
				switch (board[square.At])
				{
					case 0:
						if (Legal(square.At, color)) own++;
						if (Legal(square.At, Opponent(color))) other++;
						break;
					case var stone when stone == color: value += Value(square); break;
					default: value -= Value(square); break;
				}
			}
			if (own == 0 && other == 0) return Stones(color) * SearchStoneValue;
			return value + 6 * (own - other);
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		予算が尽きるまで深さを増やして調べ、いちばん良い手をすべて返す
		///	@param[in]	moves	合法手の配列位置
		///	@param[in]	color	手番の石の色
		///	@return	いちばん良い手が moves の何番目か (0 から)
		////////////////////////////////////////////////////////////////////////////////
		public List<int> Best(int[] moves, int color)
		{
			var empty = 0;
			for (var i = 0; i < board.Length; i++) if (board[i] == 0) empty++;
			var order = new int[moves.Length];
			for (var i = 0; i < order.Length; i++) order[i] = i;
			var best = new List<int>();
			for (var depth = 0; depth < empty; depth++)
			{
				var equal = new List<int>();
				var value = -SearchInfinity;
				for (var j = 0; j < order.Length; j++)
				{
					var index = order[j];
					var turned = Play(moves[index], color);
					// 同じくらい良い手も見つけるため、窓を 1 だけ広げる
					var v = -Search(Opponent(color), depth, -SearchInfinity, -(value - 1));
					Undo(moves[index], color, turned);
					// 予算が尽きたら、最後まで調べ終えた深さの結果を使う。いちばん浅い深さは必ず終える
					if (exhausted && depth > 0) return best;
					if (v > value) { value = v; equal.Clear(); }
					if (v == value) equal.Add(index);
				}
				best = equal;
				// 良い手を先に調べると、次の深さで多くの手を省ける
				var next = new int[order.Length];
				var n = 0;
				for (var i = 0; i < best.Count; i++) next[n++] = best[i];
				for (var i = 0; i < order.Length; i++)
				{
					var found = false;
					for (var j = 0; j < best.Count; j++) if (order[i] == best[j]) { found = true; break; }
					if (!found) next[n++] = order[i];
				}
				order = next;
				if (exhausted) break;
			}
			return best;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		アルファベータ法で指定深さまで盤面を探索する
		///	@param[in]	color	手番の石の色
		///	@param[in]	depth	残り探索深さ
		///	@param[in]	alpha	評価値の下限
		///	@param[in]	beta	評価値の上限
		///	@return	指定色から見た探索評価値
		////////////////////////////////////////////////////////////////////////////////
		[MethodImpl(Hot)]
		private int Search(int color, int depth, int alpha, int beta)
		{
			if (depth == 0) return Estimate(color);
			Spend();
			if (exhausted) return 0;
			var value = -SearchInfinity;
			var moved = false;
			for (var i = 0; i < squares.Length; i++)
			{
				var at = squares[i].At;
				if (board[at] != 0) continue;
				var turned = Play(at, color);
				if (turned == 0) continue;
				moved = true;
				value = Math.Max(value, -Search(Opponent(color), depth - 1, -beta, -alpha));
				Undo(at, color, turned);
				if (exhausted) return 0;
				alpha = Math.Max(alpha, value);
				if (alpha >= beta) break;
			}
			if (moved) return value;
			if (CanMove(Opponent(color))) return -Search(Opponent(color), depth, -beta, -alpha);
			return Stones(color) * SearchStoneValue;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		現在の盤面サイズ分だけ探索予算を使う
		////////////////////////////////////////////////////////////////////////////////
		private void Spend() { budget -= squares.Length; if (budget < 0) exhausted = true; }
		////////////////////////////////////////////////////////////////////////////////
		///	@brief		角を自分か相手が確保済みなら隣接マスの評価を上げる
		///	@param[in]	square	評価するマス情報
		///	@return	このマスの評価値
		////////////////////////////////////////////////////////////////////////////////
		private int Value(SearchSquare square) { return square.Corner != 0 && board[square.Corner] != 0 ? 8 : square.Value; }
		////////////////////////////////////////////////////////////////////////////////
		///	@brief		盤上の指定色と相手色の石数の差を数える
		///	@param[in]	color	差を数える側の石の色
		///	@return	指定色から見た石数差
		////////////////////////////////////////////////////////////////////////////////
		private int Stones(int color)
		{
			var difference = 0;
			for (var i = 0; i < squares.Length; i++)
				if (board[squares[i].At] == color) difference++;
				else if (board[squares[i].At] != 0) difference--;
			return difference;
		}
		////////////////////////////////////////////////////////////////////////////////
		///	@brief		指定色で着手できる空きマスがあるか調べる
		///	@param[in]	color	着手する石の色
		///	@return	合法手があれば true
		////////////////////////////////////////////////////////////////////////////////
		[MethodImpl(Hot)]
		public bool CanMove(int color)
		{
			for (var i = 0; i < squares.Length; i++) if (board[squares[i].At] == 0 && Legal(squares[i].At, color)) return true;
			return false;
		}
		////////////////////////////////////////////////////////////////////////////////
		///	@brief		指定した石の反対色を返す
		///	@param[in]	color	現在の石の色
		///	@return	反対の石の色
		////////////////////////////////////////////////////////////////////////////////
		private static int Opponent(int color) { return color == ReversiConst.REVERSI_STS_BLACK ? ReversiConst.REVERSI_STS_WHITE : ReversiConst.REVERSI_STS_BLACK; }
	}
}

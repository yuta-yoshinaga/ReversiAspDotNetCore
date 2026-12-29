using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace ReversiAspDotNetCore
{
	/// <summary>盤の写しで先読みする (reversigo の ReversiSearch.go の移植)</summary>
	public class ReversiSearch
	{
		// 1 手で調べるマスの数の上限。時間で区切ると、遅いサーバーで弱くなり、試験も再現できない
		public const int MoveBudget = 300_000;
		// 「やや強い」が盤の 1 マスにつき使える数。同じ数にすると、小さい盤では強すぎ、大きい盤では弱すぎる
		private const int FairBudgetPerSquare = 100;
		private const int SearchInfinity = 1 << 30;
		// 終局での石 1 個の差は、どの見積もりよりも重い
		private const int SearchStoneValue = 100_000;
		// 盤のまわりの枠。石の列は必ず枠の内側で終わる
		private const int SearchOutside = -1;
		// 起動直後の遅い応答を避けるため、よく通るメソッドは最初から最適化してコンパイルさせる
		private const MethodImplOptions Hot = MethodImplOptions.AggressiveOptimization;
		private readonly int[] board;
		private readonly int[] directions;
		private readonly SearchSquare[] squares;
		private int[] flipped;
		private int flippedCount;
		private int budget;
		private bool exhausted;
		private readonly int size;
		private readonly int width;

		private struct SearchSquare
		{
			public int At;
			public int Value;
			public int Corner;		// 隣の角。なければ 0
		}

		// プレイヤーがパスの間は CPU が続けて打つ。応答全体が遅くならないように、1 手ごとに半分にする
		public static int CpuBudget(int move) { return MoveBudget >> Math.Min(move, 30); }

		public static int LevelBudget(int level, int size, int budget)
		{
			return level == ReversiConst.DEF_TYPE_FAIR ? Math.Min(budget, FairBudgetPerSquare * size * size) : budget;
		}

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

		public int At(int y, int x) { return (y + 1) * width + x + 1; }
		public int Stone(int at) { return board[at]; }
		public int Remaining { get { return budget; } }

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

		[MethodImpl(Hot)]
		public void Undo(int at, int color, int turned)
		{
			var mark = flippedCount - turned;
			for (var i = mark; i < flippedCount; i++) board[flipped[i]] = Opponent(color);
			flippedCount = mark;
			board[at] = 0;
		}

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

		private void Spend() { budget -= squares.Length; if (budget < 0) exhausted = true; }
		private int Value(SearchSquare square) { return square.Corner != 0 && board[square.Corner] != 0 ? 8 : square.Value; }
		private int Stones(int color)
		{
			var difference = 0;
			for (var i = 0; i < squares.Length; i++)
				if (board[squares[i].At] == color) difference++;
				else if (board[squares[i].At] != 0) difference--;
			return difference;
		}
		[MethodImpl(Hot)]
		private bool CanMove(int color)
		{
			for (var i = 0; i < squares.Length; i++) if (board[squares[i].At] == 0 && Legal(squares[i].At, color)) return true;
			return false;
		}
		private static int Opponent(int color) { return color == ReversiConst.REVERSI_STS_BLACK ? ReversiConst.REVERSI_STS_WHITE : ReversiConst.REVERSI_STS_BLACK; }
	}
}

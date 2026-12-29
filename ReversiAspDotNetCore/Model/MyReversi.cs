////////////////////////////////////////////////////////////////////////////////
///	@file			MyReversi.cs
///	@brief			リバーシクラス実装ファイル
///	@author			Yuta Yoshinaga
///	@date			2020.07.27
///	$Version:		$
///	$Revision:		$
///
/// Copyright (c) 2020 Yuta Yoshinaga.
///
/// Released under the MIT License. See the LICENSE file for details.
///
////////////////////////////////////////////////////////////////////////////////

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ReversiAspDotNetCore
{
	////////////////////////////////////////////////////////////////////////////////
	///	@class		MyReversi
	///	@brief		リバーシクラス
	///
	////////////////////////////////////////////////////////////////////////////////
	public class MyReversi
	{
		#region メンバ変数
		private int[,] _mMasuSts;										//!< マスの状態
		private int[,] _mMasuStsOld;									//!< 以前のマスの状態
		private int[,] _mMasuStsEnaB;									//!< 黒の置ける場所
		private int[,] _mMasuStsCntB;									//!< 黒の獲得コマ数
		private ReversiPoint[] _mMasuPointB;							//!< 黒の置ける場所座標一覧
		private int _mMasuPointCntB;									//!< 黒の置ける場所座標一覧数
		private int _mMasuBetCntB;										//!< 黒コマ数
		private int[,] _mMasuStsEnaW;									//!< 白の置ける場所
		private int[,] _mMasuStsCntW;									//!< 白の獲得コマ数
		private ReversiPoint[] _mMasuPointW;							//!< 白の置ける場所座標一覧
		private int _mMasuPointCntW;									//!< 白の置ける場所座標一覧数
		private int _mMasuBetCntW;										//!< 白コマ数
		private int _mMasuCnt;											//!< 縦横マス数
		private int _mMasuCntMax;										//!< 縦横マス最大数
		private int _mMasuHistCur;										//!< 履歴現在位置
		private ReversiHistory[] _mMasuHist;							//!< 履歴
		#endregion

		#region プロパティ
		///	@brief	マスの状態
		public int[,] mMasuSts
		{
			get { return _mMasuSts; }
			set { _mMasuSts = value; }
		}
		///	@brief	以前のマスの状態
		public int[,] mMasuStsOld
		{
			get { return _mMasuStsOld; }
			set { _mMasuStsOld = value; }
		}
		///	@brief	黒が置ける場所
		public int[,] mMasuStsEnaB
		{
			get { return _mMasuStsEnaB; }
			set { _mMasuStsEnaB = value; }
		}
		///	@brief	黒が各場所に置いたときに獲得するコマ数
		public int[,] mMasuStsCntB
		{
			get { return _mMasuStsCntB; }
			set { _mMasuStsCntB = value; }
		}
		///	@brief	黒が置ける場所の座標一覧
		public ReversiPoint[] mMasuPointB
		{
			get { return _mMasuPointB; }
			set { _mMasuPointB = value; }
		}
		///	@brief	黒が置ける場所の数
		public int mMasuPointCntB
		{
			get { return _mMasuPointCntB; }
			set { _mMasuPointCntB = value; }
		}
		///	@brief	黒コマ数
		public int mMasuBetCntB
		{
			get { return _mMasuBetCntB; }
			set { _mMasuBetCntB = value; }
		}
		///	@brief	白が置ける場所
		public int[,] mMasuStsEnaW
		{
			get { return _mMasuStsEnaW; }
			set { _mMasuStsEnaW = value; }
		}
		///	@brief	白が各場所に置いたときに獲得するコマ数
		public int[,] mMasuStsCntW
		{
			get { return _mMasuStsCntW; }
			set { _mMasuStsCntW = value; }
		}
		///	@brief	白が置ける場所の座標一覧
		public ReversiPoint[] mMasuPointW
		{
			get { return _mMasuPointW; }
			set { _mMasuPointW = value; }
		}
		///	@brief	白が置ける場所の数
		public int mMasuPointCntW
		{
			get { return _mMasuPointCntW; }
			set { _mMasuPointCntW = value; }
		}
		///	@brief	白コマ数
		public int mMasuBetCntW
		{
			get { return _mMasuBetCntW; }
			set { _mMasuBetCntW = value; }
		}
		///	@brief	盤の縦横マス数
		public int mMasuCnt
		{
			get { return _mMasuCnt; }
			set { _mMasuCnt = value; }
		}
		///	@brief	盤配列の縦横最大マス数
		public int mMasuCntMax
		{
			get { return _mMasuCntMax; }
			set { _mMasuCntMax = value; }
		}
		///	@brief	現在の履歴位置
		public int mMasuHistCur
		{
			get { return _mMasuHistCur; }
			set { _mMasuHistCur = value; }
		}
		///	@brief	着手履歴
		public ReversiHistory[] mMasuHist
		{
			get { return _mMasuHist; }
			set { _mMasuHist = value; }
		}
		#endregion

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コンストラクタ
		///	@fn				MyReversi(int masuCnt, int masuMax)
		///	@param[in]		masuCnt		縦横マス数
		///	@param[in]		masuMax		縦横マス最大数
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public MyReversi(int masuCnt, int masuMax)
		{
			this.mMasuCnt = masuCnt;
			this.mMasuCntMax = masuMax;

			this.mMasuSts = new int[ReversiConst.DEF_MASU_CNT_MAX_VAL,ReversiConst.DEF_MASU_CNT_MAX_VAL];
			this.mMasuStsOld = new int[ReversiConst.DEF_MASU_CNT_MAX_VAL,ReversiConst.DEF_MASU_CNT_MAX_VAL];

			this.mMasuStsEnaB	= new int[ReversiConst.DEF_MASU_CNT_MAX_VAL,ReversiConst.DEF_MASU_CNT_MAX_VAL];
			this.mMasuStsCntB	= new int[ReversiConst.DEF_MASU_CNT_MAX_VAL,ReversiConst.DEF_MASU_CNT_MAX_VAL];

			this.mMasuStsEnaW	= new int[ReversiConst.DEF_MASU_CNT_MAX_VAL,ReversiConst.DEF_MASU_CNT_MAX_VAL];
			this.mMasuStsCntW	= new int[ReversiConst.DEF_MASU_CNT_MAX_VAL,ReversiConst.DEF_MASU_CNT_MAX_VAL];

			for (var i = 0; i < this.mMasuCntMax; i++) {
				for (var j = 0; j < this.mMasuCntMax; j++) {
					this.mMasuSts[i,j]			= ReversiConst.REVERSI_STS_NONE;

					this.mMasuStsEnaB[i,j]		= ReversiConst.REVERSI_STS_NONE;
					this.mMasuStsCntB[i,j]		= ReversiConst.REVERSI_STS_NONE;

					this.mMasuStsEnaW[i,j]		= ReversiConst.REVERSI_STS_NONE;
					this.mMasuStsCntW[i,j]		= ReversiConst.REVERSI_STS_NONE;
				}
			}
			this.mMasuPointB = new ReversiPoint[ReversiConst.DEF_MASU_CNT_MAX_VAL * ReversiConst.DEF_MASU_CNT_MAX_VAL];
			this.mMasuPointW = new ReversiPoint[ReversiConst.DEF_MASU_CNT_MAX_VAL * ReversiConst.DEF_MASU_CNT_MAX_VAL];
			for (var i = 0; i < (this.mMasuCntMax * this.mMasuCntMax); i++) {
				this.mMasuPointB[i] = new ReversiPoint();
				this.mMasuPointW[i] = new ReversiPoint();
			}
			this.mMasuPointCntB = 0;
			this.mMasuPointCntW = 0;

			this.mMasuBetCntB = 0;
			this.mMasuBetCntW = 0;

			this.mMasuHist = new ReversiHistory[ReversiConst.DEF_MASU_CNT_MAX_VAL * ReversiConst.DEF_MASU_CNT_MAX_VAL];
			for (var i = 0; i < (this.mMasuCntMax * this.mMasuCntMax); i++) {
				this.mMasuHist[i] = new ReversiHistory();
			}
			this.mMasuHistCur = 0;
			Array.Copy(this.mMasuSts, this.mMasuStsOld, this.mMasuSts.Length);
			this.reset();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コピー
		///	@fn				MyReversi Clone()
		///	@return			オブジェクトコピー
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public MyReversi Clone()
		{
			return (MyReversi)MemberwiseClone();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			リセット
		///	@fn				void reset()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void reset()
		{
			for (var i = 0; i < this.mMasuCnt; i++) {
				for (var j = 0; j < this.mMasuCnt; j++) {
					this.mMasuSts[i,j]			= ReversiConst.REVERSI_STS_NONE;
				}
			}
			this.mMasuSts[(this.mMasuCnt >> 1) - 1,(this.mMasuCnt >> 1) - 1]	= ReversiConst.REVERSI_STS_BLACK;
			this.mMasuSts[(this.mMasuCnt >> 1) - 1,(this.mMasuCnt >> 1)]		= ReversiConst.REVERSI_STS_WHITE;
			this.mMasuSts[(this.mMasuCnt >> 1),(this.mMasuCnt >> 1) - 1]		= ReversiConst.REVERSI_STS_WHITE;
			this.mMasuSts[(this.mMasuCnt >> 1),(this.mMasuCnt >> 1)]			= ReversiConst.REVERSI_STS_BLACK;
			this.makeMasuSts(ReversiConst.REVERSI_STS_BLACK);
			this.makeMasuSts(ReversiConst.REVERSI_STS_WHITE);
			this.mMasuHistCur = 0;
			Array.Copy(this.mMasuSts, this.mMasuStsOld, this.mMasuSts.Length);
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			各コマの置ける場所等のステータス作成
		///	@fn				int makeMasuSts(int color)
		///	@param[in]		color		ステータスを作成するコマ
		///	@return			ありません
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		private int makeMasuSts(int color)
		{
			int flg;
			int okflg = 0;
			int cnt1;
			int cnt2;
			int count1;
			int count2 = 0;
			int ret = -1;
			int countMax = 0;
			int loop;

			for (var i = 0; i < this.mMasuCnt; i++) {								// 初期化
				for (var j = 0; j < this.mMasuCnt; j++) {
					if (color == ReversiConst.REVERSI_STS_BLACK) {
						this.mMasuStsEnaB[i,j] = 0;
						this.mMasuStsCntB[i,j] = 0;
					} else {
						this.mMasuStsEnaW[i,j] = 0;
						this.mMasuStsCntW[i,j] = 0;
					}
				}
			}

			loop = this.mMasuCnt * this.mMasuCnt;
			for (var i = 0; i < loop; i++) {										// 初期化
				if (color == ReversiConst.REVERSI_STS_BLACK) {
					this.mMasuPointB[i].x = 0;
					this.mMasuPointB[i].y = 0;
				} else {
					this.mMasuPointW[i].x = 0;
					this.mMasuPointW[i].y = 0;
				}
			}
			if (color == ReversiConst.REVERSI_STS_BLACK) {
				this.mMasuPointCntB = 0;
			} else {
				this.mMasuPointCntW = 0;
			}
			this.mMasuBetCntB = 0;
			this.mMasuBetCntW = 0;

			for (var i = 0; i < this.mMasuCnt; i++) {
				for (var j = 0; j < this.mMasuCnt; j++) {
					okflg = 0;
					count2 = 0;
					if (this.mMasuSts[i,j] == ReversiConst.REVERSI_STS_NONE) {		// 何も置かれていないマスなら
						cnt1 = i;
						count1 = flg = 0;
						// *** 上方向を調べる *** //
						while ((cnt1 > 0) && (this.mMasuSts[cnt1 - 1,j] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt1 - 1,j] != color)) {
							flg = 1;
							cnt1--;
							count1++;
						}
						if ((cnt1 > 0) && (flg == 1) && (this.mMasuSts[cnt1 - 1,j] == color)) {
							okflg = 1;
							count2 += count1;
						}
						cnt1 = i;
						count1 = flg = 0;
						// *** 下方向を調べる *** //
						while ((cnt1 < (this.mMasuCnt - 1)) && (this.mMasuSts[cnt1 + 1,j] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt1 + 1,j] != color)) {
							flg = 1;
							cnt1++;
							count1++;
						}
						if ((cnt1 < (this.mMasuCnt - 1)) && (flg == 1) && (this.mMasuSts[cnt1 + 1,j] == color)) {
							okflg = 1;
							count2 += count1;
						}
						cnt2 = j;
						count1 = flg = 0;
						// *** 右方向を調べる *** //
						while ((cnt2 < (this.mMasuCnt - 1)) && (this.mMasuSts[i,cnt2 + 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[i,cnt2 + 1] != color)) {
							flg = 1;
							cnt2++;
							count1++;
						}
						if ((cnt2 < (this.mMasuCnt - 1)) && (flg == 1) && (this.mMasuSts[i,cnt2 + 1] == color)) {
							okflg = 1;
							count2 += count1;
						}
						cnt2 = j;
						count1 = flg = 0;
						// *** 左方向を調べる *** //
						while ((cnt2 > 0) && (this.mMasuSts[i,cnt2 - 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[i,cnt2 - 1] != color)) {
							flg = 1;
							cnt2--;
							count1++;
						}
						if ((cnt2 > 0) && (flg == 1) && (this.mMasuSts[i,cnt2 - 1] == color)) {
							okflg = 1;
							count2 += count1;
						}
						cnt2 = j;
						cnt1 = i;
						count1 = flg = 0;
						// *** 右上方向を調べる *** //
						while (((cnt2 < (this.mMasuCnt - 1)) && (cnt1 > 0)) && (this.mMasuSts[cnt1 - 1,cnt2 + 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt1 - 1,cnt2 + 1] != color)) {
							flg = 1;
							cnt1--;
							cnt2++;
							count1++;
						}
						if (((cnt2 < (this.mMasuCnt - 1)) && (cnt1 > 0)) && (flg == 1) && (this.mMasuSts[cnt1 - 1,cnt2 + 1] == color)) {
							okflg = 1;
							count2 += count1;
						}
						cnt2 = j;
						cnt1 = i;
						count1 = flg = 0;
						// *** 左上方向を調べる *** //
						while (((cnt2 > 0) && (cnt1 > 0)) && (this.mMasuSts[cnt1 - 1,cnt2 - 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt1 - 1,cnt2 - 1] != color)) {
							flg = 1;
							cnt1--;
							cnt2--;
							count1++;
						}
						if (((cnt2 > 0) && (cnt1 > 0)) && (flg == 1) && (this.mMasuSts[cnt1 - 1,cnt2 - 1] == color)) {
							okflg = 1;
							count2 += count1;
						}
						cnt2 = j;
						cnt1 = i;
						count1 = flg = 0;
						// *** 右下方向を調べる *** //
						while (((cnt2 < (this.mMasuCnt - 1)) && (cnt1 < (this.mMasuCnt - 1))) && (this.mMasuSts[cnt1 + 1,cnt2 + 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt1 + 1,cnt2 + 1] != color)) {
							flg = 1;
							cnt1++;
							cnt2++;
							count1++;
						}
						if (((cnt2 < (this.mMasuCnt - 1)) && (cnt1 < (this.mMasuCnt - 1))) && (flg == 1) && (this.mMasuSts[cnt1 + 1,cnt2 + 1] == color)) {
							okflg = 1;
							count2 += count1;
						}
						cnt2 = j;
						cnt1 = i;
						count1 = flg = 0;
						// *** 左下方向を調べる *** //
						while (((cnt2 > 0) && (cnt1 < (this.mMasuCnt - 1))) && (this.mMasuSts[cnt1 + 1,cnt2 - 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt1 + 1,cnt2 - 1] != color)) {
							flg = 1;
							cnt1++;
							cnt2--;
							count1++;
						}
						if (((cnt2 > 0) && (cnt1 < (this.mMasuCnt - 1))) && (flg == 1) && (this.mMasuSts[cnt1 + 1,cnt2 - 1] == color)) {
							okflg = 1;
							count2 += count1;
						}
						if (okflg == 1) {
							if (color == ReversiConst.REVERSI_STS_BLACK) {
								this.mMasuStsEnaB[i,j] = 1;
								this.mMasuStsCntB[i,j] = count2;
								// *** 置ける場所をリニアに保存、置けるポイント数も保存 *** //
								this.mMasuPointB[this.mMasuPointCntB].y = i;
								this.mMasuPointB[this.mMasuPointCntB].x = j;
								this.mMasuPointCntB++;
							} else {
								this.mMasuStsEnaW[i,j] = 1;
								this.mMasuStsCntW[i,j] = count2;
								// *** 置ける場所をリニアに保存、置けるポイント数も保存 *** //
								this.mMasuPointW[this.mMasuPointCntW].y = i;
								this.mMasuPointW[this.mMasuPointCntW].x = j;
								this.mMasuPointCntW++;
							}
							ret = 0;
							if (countMax < count2) countMax = count2;
						}
					} else if (this.mMasuSts[i,j] == ReversiConst.REVERSI_STS_BLACK) {
						this.mMasuBetCntB++;
					} else if (this.mMasuSts[i,j] == ReversiConst.REVERSI_STS_WHITE) {
						this.mMasuBetCntW++;
					}
				}
			}

			// *** 一番枚数を獲得できるマスを設定 *** //
			for (var i = 0; i < this.mMasuCnt; i++) {
				for (var j = 0; j < this.mMasuCnt; j++) {
					if (color == ReversiConst.REVERSI_STS_BLACK) {
						if (this.mMasuStsEnaB[i,j] != 0 && this.mMasuStsCntB[i,j] == countMax) {
							this.mMasuStsEnaB[i,j] = 2;
						}
					} else {
						if (this.mMasuStsEnaW[i,j] != 0 && this.mMasuStsCntW[i,j] == countMax) {
							this.mMasuStsEnaW[i,j] = 2;
						}
					}
				}
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コマをひっくり返す
		///	@fn				void revMasuSts(int color, int y, int x)
		///	@param[in]		color		ひっくり返す元コマ
		///	@param[in]		y			ひっくり返す元コマのY座標
		///	@param[in]		x			ひっくり返す元コマのX座標
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		private void revMasuSts(int color, int y, int x)
		{
			int cnt1;
			int cnt2;
			int rcnt1;
			int rcnt2;
			int flg = 0;

			// *** 左方向にある駒を調べる *** //
			for (flg = 0, cnt1 = x, cnt2 = y; cnt1 > 0;) {
				if (this.mMasuSts[cnt2,cnt1 - 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt2,cnt1 - 1] != color) {
					// *** プレイヤー以外の色の駒があるなら *** //
					cnt1--;
				} else if (this.mMasuSts[cnt2,cnt1 - 1] == color) {
					flg = 1;
					break;
				} else if (this.mMasuSts[cnt2,cnt1 - 1] == ReversiConst.REVERSI_STS_NONE) {
					break;
				}
			}
			if (flg == 1) {
				// *** 駒をひっくり返す *** //
				for (rcnt1 = cnt1; rcnt1 < x; rcnt1++) {
					this.mMasuSts[cnt2,rcnt1] = color;
				}
			}

			// *** 右方向にある駒を調べる *** //
			for (flg = 0, cnt1 = x, cnt2 = y; cnt1 < (this.mMasuCnt - 1);) {
				if (this.mMasuSts[cnt2,cnt1 + 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt2,cnt1 + 1] != color) {
					// *** プレイヤー以外の色の駒があるなら *** //
					cnt1++;
				} else if (this.mMasuSts[cnt2,cnt1 + 1] == color) {
					flg = 1;
					break;
				} else if (this.mMasuSts[cnt2,cnt1 + 1] == ReversiConst.REVERSI_STS_NONE) {
					break;
				}
			}
			if (flg == 1) {
				// *** 駒をひっくり返す *** //
				for (rcnt1 = cnt1; rcnt1 > x; rcnt1--) {
					this.mMasuSts[cnt2,rcnt1] = color;
				}
			}

			// *** 上方向にある駒を調べる *** //
			for (flg = 0, cnt1 = x, cnt2 = y; cnt2 > 0;) {
				if (this.mMasuSts[cnt2 - 1,cnt1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt2 - 1,cnt1] != color) {
					// *** プレイヤー以外の色の駒があるなら *** //
					cnt2--;
				} else if (this.mMasuSts[cnt2 - 1,cnt1] == color) {
					flg = 1;
					break;
				} else if (this.mMasuSts[cnt2 - 1,cnt1] == ReversiConst.REVERSI_STS_NONE) {
					break;
				}
			}
			if (flg == 1) {
				// *** 駒をひっくり返す *** //
				for (rcnt1 = cnt2; rcnt1 < y; rcnt1++) {
					this.mMasuSts[rcnt1,cnt1] = color;
				}
			}

			// *** 下方向にある駒を調べる *** //
			for (flg = 0, cnt1 = x, cnt2 = y; cnt2 < (this.mMasuCnt - 1);) {
				if (this.mMasuSts[cnt2 + 1,cnt1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt2 + 1,cnt1] != color) {
					// *** プレイヤー以外の色の駒があるなら *** //
					cnt2++;
				} else if (this.mMasuSts[cnt2 + 1,cnt1] == color) {
					flg = 1;
					break;
				} else if (this.mMasuSts[cnt2 + 1,cnt1] == ReversiConst.REVERSI_STS_NONE) {
					break;
				}
			}
			if (flg == 1) {
				// *** 駒をひっくり返す *** //
				for (rcnt1 = cnt2; rcnt1 > y; rcnt1--) {
					this.mMasuSts[rcnt1,cnt1] = color;
				}
			}

			// *** 左上方向にある駒を調べる *** //
			for (flg = 0, cnt1 = x, cnt2 = y; cnt2 > 0 && cnt1 > 0;) {
				if (this.mMasuSts[cnt2 - 1,cnt1 - 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt2 - 1,cnt1 - 1] != color) {
					// *** プレイヤー以外の色の駒があるなら *** //
					cnt2--;
					cnt1--;
				} else if (this.mMasuSts[cnt2 - 1,cnt1 - 1] == color) {
					flg = 1;
					break;
				} else if (this.mMasuSts[cnt2 - 1,cnt1 - 1] == ReversiConst.REVERSI_STS_NONE) {
					break;
				}
			}
			if (flg == 1) {
				// *** 駒をひっくり返す *** //
				for (rcnt1 = cnt2, rcnt2 = cnt1; (rcnt1 < y) && (rcnt2 < x); rcnt1++ , rcnt2++) {
					this.mMasuSts[rcnt1,rcnt2] = color;
				}
			}

			// *** 左下方向にある駒を調べる *** //
			for (flg = 0, cnt1 = x, cnt2 = y; cnt2 < (this.mMasuCnt - 1) && cnt1 > 0;) {
				if (this.mMasuSts[cnt2 + 1,cnt1 - 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt2 + 1,cnt1 - 1] != color) {
					// *** プレイヤー以外の色の駒があるなら *** //
					cnt2++;
					cnt1--;
				} else if (this.mMasuSts[cnt2 + 1,cnt1 - 1] == color) {
					flg = 1;
					break;
				} else if (this.mMasuSts[cnt2 + 1,cnt1 - 1] == ReversiConst.REVERSI_STS_NONE) {
					break;
				}
			}
			if (flg == 1) {
				// *** 駒をひっくり返す *** //
				for (rcnt1 = cnt2, rcnt2 = cnt1; (rcnt1 > y) && (rcnt2 < x); rcnt1-- , rcnt2++) {
					this.mMasuSts[rcnt1,rcnt2] = color;
				}
			}

			// *** 右上方向にある駒を調べる *** //
			for (flg = 0, cnt1 = x, cnt2 = y; cnt2 > 0 && cnt1 < (this.mMasuCnt - 1);) {
				if (this.mMasuSts[cnt2 - 1,cnt1 + 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt2 - 1,cnt1 + 1] != color) {
					// *** プレイヤー以外の色の駒があるなら *** //
					cnt2--;
					cnt1++;
				} else if (this.mMasuSts[cnt2 - 1,cnt1 + 1] == color) {
					flg = 1;
					break;
				} else if (this.mMasuSts[cnt2 - 1,cnt1 + 1] == ReversiConst.REVERSI_STS_NONE) {
					break;
				}
			}
			if (flg == 1) {
				// *** 駒をひっくり返す *** //
				for (rcnt1 = cnt2, rcnt2 = cnt1; (rcnt1 < y) && (rcnt2 > x); rcnt1++ , rcnt2--) {
					this.mMasuSts[rcnt1,rcnt2] = color;
				}
			}

			// *** 右下方向にある駒を調べる *** //
			for (flg = 0, cnt1 = x, cnt2 = y; cnt2 < (this.mMasuCnt - 1) && cnt1 < (this.mMasuCnt - 1);) {
				if (this.mMasuSts[cnt2 + 1,cnt1 + 1] != ReversiConst.REVERSI_STS_NONE && this.mMasuSts[cnt2 + 1,cnt1 + 1] != color) {
					// *** プレイヤー以外の色の駒があるなら *** //
					cnt2++;
					cnt1++;
				} else if (this.mMasuSts[cnt2 + 1,cnt1 + 1] == color) {
					flg = 1;
					break;
				} else if (this.mMasuSts[cnt2 + 1,cnt1 + 1] == ReversiConst.REVERSI_STS_NONE) {
					break;
				}
			}
			if (flg == 1) {
				// *** 駒をひっくり返す *** //
				for (rcnt1 = cnt2, rcnt2 = cnt1; (rcnt1 > y) && (rcnt2 > x); rcnt1-- , rcnt2--) {
					this.mMasuSts[rcnt1,rcnt2] = color;
				}
			}
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			パラメーター範囲チェック
		///	@fn				int checkPara(int para, int min, int max)
		///	@param[in]		para 	チェックパラメーター
		///	@param[in]		min		パラメーター最小値
		///	@param[in]		max		パラメーター最大値
		///	@return			0 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		private int checkPara(int para, int min, int max)
		{
			int ret = -1;
			if (min <= para && para < max) ret = 0;
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			マスステータスを取得
		///	@fn				int getMasuSts(int y, int x)
		///	@param[in]		y			取得するマスのY座標
		///	@param[in]		x			取得するマスのX座標
		///	@return			-1 : 失敗 それ以外 : マスステータス
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getMasuSts(int y, int x)
		{
			int ret = -1;
			if (this.checkPara(y, 0, this.mMasuCnt) == 0 && this.checkPara(x, 0, this.mMasuCnt) == 0) ret = this.mMasuSts[y,x];
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			以前のマスステータスを取得
		///	@fn				int getMasuStsOld(int y, int x)
		///	@param[in]		y			取得するマスのY座標
		///	@param[in]		x			取得するマスのX座標
		///	@return			-1 : 失敗 それ以外 : マスステータス
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getMasuStsOld(int y, int x)
		{
			int ret = -1;
			if (this.checkPara(y, 0, this.mMasuCnt) == 0 && this.checkPara(x, 0, this.mMasuCnt) == 0) ret = this.mMasuStsOld[y,x];
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			指定座標に指定色を置けるかチェック
		///	@fn				int getMasuStsEna(int color, int y, int x)
		///	@param[in]		color		コマ色
		///	@param[in]		y			マスのY座標
		///	@param[in]		x			マスのX座標
		///	@return			1 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getMasuStsEna(int color, int y, int x)
		{
			int ret = 0;
			if (this.checkPara(y, 0, this.mMasuCnt) == 0 && this.checkPara(x, 0, this.mMasuCnt) == 0) {
				if (color == ReversiConst.REVERSI_STS_BLACK) ret = this.mMasuStsEnaB[y,x];
				else ret = this.mMasuStsEnaW[y,x];
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			指定座標の獲得コマ数取得
		///	@fn				int getMasuStsCnt(int color, int y, int x)
		///	@param[in]		color		コマ色
		///	@param[in]		y			マスのY座標
		///	@param[in]		x			マスのX座標
		///	@return			-1 : 失敗 それ以外 : 獲得コマ数
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getMasuStsCnt(int color, int y, int x)
		{
			int ret = -1;
			if (this.checkPara(y, 0, this.mMasuCnt) == 0 && this.checkPara(x, 0, this.mMasuCnt) == 0) {
				if (color == ReversiConst.REVERSI_STS_BLACK) ret = this.mMasuStsCntB[y,x];
				else ret = this.mMasuStsCntW[y,x];
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			指定色が現在置ける場所があるかチェック
		///	@fn				int getColorEna(int color)
		///	@param[in]		color		コマ色
		///	@return			0 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getColorEna(int color)
		{
			int ret = -1;
			for (var i = 0; i < this.mMasuCnt; i++) {
				for (var j = 0; j < this.mMasuCnt; j++) {
					if (this.getMasuStsEna(color, i, j) != 0) {
						ret = 0;
						break;
					}
				}
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			ゲーム終了かチェック
		///	@fn				int getGameEndSts()
		///	@return			0 : 続行 それ以外 : ゲーム終了
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getGameEndSts()
		{
			int ret = 1;
			if (this.getColorEna(ReversiConst.REVERSI_STS_BLACK) == 0) ret = 0;
			if (this.getColorEna(ReversiConst.REVERSI_STS_WHITE) == 0) ret = 0;
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			指定座標にコマを置く
		///	@fn				int setMasuSts(int color, int y, int x)
		///	@param[in]		color		コマ色
		///	@param[in]		y			マスのY座標
		///	@param[in]		x			マスのX座標
		///	@return			0 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int setMasuSts(int color, int y, int x)
		{
			int ret = -1;
			if (this.getMasuStsEna(color, y, x) != 0) {
				ret = 0;
				Array.Copy(this.mMasuSts, this.mMasuStsOld, this.mMasuSts.Length);
				this.mMasuSts[y,x] = color;
				this.revMasuSts(color, y, x);
				this.makeMasuSts(ReversiConst.REVERSI_STS_BLACK);
				this.makeMasuSts(ReversiConst.REVERSI_STS_WHITE);
				// *** 履歴保存 *** //
				if (this.mMasuHistCur < (this.mMasuCntMax * this.mMasuCntMax)) {
					this.mMasuHist[this.mMasuHistCur].color = color;
					this.mMasuHist[this.mMasuHistCur].point.y = y;
					this.mMasuHist[this.mMasuHistCur].point.x = x;
					this.mMasuHistCur++;
				}
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			指定座標にコマを強制的に置く
		///	@fn				int setMasuStsForcibly(int color, int y, int x)
		///	@param[in]		color		コマ色
		///	@param[in]		y			マスのY座標
		///	@param[in]		x			マスのX座標
		///	@return			0 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int setMasuStsForcibly(int color, int y, int x)
		{
			int ret = -1;
			ret = 0;
			Array.Copy(this.mMasuSts, this.mMasuStsOld, this.mMasuSts.Length);
			this.mMasuSts[y,x] = color;
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			マスの数変更
		///	@fn				int setMasuCnt(int cnt)
		///	@param[in]		cnt		マスの数
		///	@return			0 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int setMasuCnt(int cnt)
		{
			int ret = -1;
			int chg = 0;

			if (this.checkPara(cnt, 0, this.mMasuCntMax + 1) == 0) {		// 個数なので上限を含む
				if (this.mMasuCnt != cnt) chg = 1;
				this.mMasuCnt = cnt;
				ret = 0;
				if (chg == 1) this.reset();
			}

			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			ポイント座標取得
		///	@fn				ReversiPoint getPoint(int color, int num)
		///	@param[in]		color		コマ色
		///	@param[in]		num			一覧の何番目か (0 から)
		///	@return			ポイント座標 null : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiPoint getPoint(int color, int num)
		{
			ReversiPoint ret = null;
			if (this.checkPara(num, 0, (this.mMasuCnt * this.mMasuCnt)) == 0) {
				if (color == ReversiConst.REVERSI_STS_BLACK) ret = this.mMasuPointB[num];
				else ret = this.mMasuPointW[num];
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			ポイント座標数取得
		///	@fn				int getPointCnt(int color)
		///	@param[in]		color		コマ色
		///	@return			ポイント座標数取得
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getPointCnt(int color)
		{
			int ret = 0;
			if (color == ReversiConst.REVERSI_STS_BLACK) ret = this.mMasuPointCntB;
			else ret = this.mMasuPointCntW;
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コマ数取得
		///	@fn				int getBetCnt(int color)
		///	@param[in]		color		コマ色
		///	@return			コマ数取得
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getBetCnt(int color)
		{
			int ret = 0;
			if (color == ReversiConst.REVERSI_STS_BLACK) ret = this.mMasuBetCntB;
			else ret = this.mMasuBetCntW;
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			履歴取得
		///	@fn				ReversiHistory getHistory(int num)
		///	@param[in]		num		一覧の何番目か (0 から)
		///	@return			履歴 null : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiHistory getHistory(int num)
		{
			ReversiHistory ret = null;
			if (this.checkPara(num, 0, (this.mMasuCnt * this.mMasuCnt)) == 0) {
				ret = this.mMasuHist[num];
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			履歴数取得
		///	@fn				int getHistoryCnt()
		///	@return			履歴数
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getHistoryCnt()
		{
			int ret = 0;
			ret = this.mMasuHistCur;
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			履歴から盤を復元
		///	@fn				void restoreHistory(int[] moves)
		///	@param[in]		moves		手の一覧 (1 手につき 色, y, x)
		///
		////////////////////////////////////////////////////////////////////////////////
		public void restoreHistory(int[] moves)
		{
			this.reset();
			for (var i = 0; i < moves.Length; i += 3) {
				var history = this.mMasuHist[this.mMasuHistCur++];
				history.color = moves[i];
				history.point.y = moves[i + 1];
				history.point.x = moves[i + 2];
				Array.Copy(this.mMasuSts, this.mMasuStsOld, this.mMasuSts.Length);
				this.mMasuSts[history.point.y,history.point.x] = history.color;
				this.revMasuSts(history.color, history.point.y, history.point.x);
			}
			// 置ける場所は最後の盤だけで決まるので、1 手ごとには調べない
			this.makeMasuSts(ReversiConst.REVERSI_STS_BLACK);
			this.makeMasuSts(ReversiConst.REVERSI_STS_WHITE);
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			角の隣に置いても角を取られないマス検索
		///	@fn				int checkEdge(int color, int y, int x)
		///	@param[in]		color		コマ色
		///	@param[in]		y			マスのY座標
		///	@param[in]		x			マスのX座標
		///	@return			0 : 取られる それ以外 : 取られない
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int checkEdge(int color, int y, int x)
		{
			int style = 0;
			int flg1 = 0;
			int flg2 = 0;
			int loop;
			int loop2;

			if (y == 0 && x == 1) {
				for (loop = x, flg1 = 0, flg2 = 0; loop < this.mMasuCnt; loop++) {
					if (this.getMasuSts(y, loop) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(y, loop) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(y, loop) != color) && (this.getMasuSts(y, loop) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == 1 && x == 0) {
				for (loop = y, flg1 = 0, flg2 = 0; loop < this.mMasuCnt; loop++) {
					if (this.getMasuSts(loop, x) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(loop, x) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(loop, x) != color) && (this.getMasuSts(loop, x) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == 1 && x == 1) {
				for (loop = y, flg1 = 0, flg2 = 0; loop < this.mMasuCnt; loop++) {
					if (this.getMasuSts(loop, loop) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(loop, loop) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(loop, loop) != color) && (this.getMasuSts(loop, loop) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == 0 && x == (this.mMasuCnt - 2)) {
				for (loop = x, flg1 = 0, flg2 = 0; loop >= 0; loop--) {
					if (this.getMasuSts(y, loop) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(y, loop) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(y, loop) != color) && (this.getMasuSts(y, loop) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == 1 && x == (this.mMasuCnt - 1)) {
				for (loop = y, flg1 = 0, flg2 = 0; loop < this.mMasuCnt; loop++) {
					if (this.getMasuSts(loop, x) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(loop, x) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(loop, x) != color) && (this.getMasuSts(loop, x) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == 1 && x == (this.mMasuCnt - 2)) {
				for (loop = y, loop2 = x, flg1 = 0, flg2 = 0; loop < this.mMasuCnt; loop++ , loop2--) {
					if (this.getMasuSts(loop, loop2) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(loop, loop2) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(loop, loop2) != color) && (this.getMasuSts(loop, loop2) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == (this.mMasuCnt - 2) && x == 0) {
				for (loop = y, flg1 = 0, flg2 = 0; loop >= 0; loop--) {
					if (this.getMasuSts(loop, x) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(loop, x) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(loop, x) != color) && (this.getMasuSts(loop, x) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == (this.mMasuCnt - 1) && x == 1) {
				for (loop = x, flg1 = 0, flg2 = 0; loop < this.mMasuCnt; loop++) {
					if (this.getMasuSts(y, loop) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(y, loop) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(y, loop) != color) && (this.getMasuSts(y, loop) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == (this.mMasuCnt - 2) && x == 1) {
				for (loop = y, loop2 = x, flg1 = 0, flg2 = 0; loop >= 0; loop-- , loop2++) {
					if (this.getMasuSts(loop, loop2) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(loop, loop2) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(loop, loop2) != color) && (this.getMasuSts(loop, loop2) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == (this.mMasuCnt - 2) && x == (this.mMasuCnt - 1)) {
				for (loop = y, flg1 = 0, flg2 = 0; loop >= 0; loop--) {
					if (this.getMasuSts(loop, x) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(loop, x) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(loop, x) != color) && (this.getMasuSts(loop, x) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == (this.mMasuCnt - 1) && x == (this.mMasuCnt - 2)) {
				for (loop = x, flg1 = 0, flg2 = 0; loop >= 0; loop--) {
					if (this.getMasuSts(y, loop) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(y, loop) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(y, loop) != color) && (this.getMasuSts(y, loop) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}
			if (y == (this.mMasuCnt - 2) && x == (this.mMasuCnt - 2)) {
				for (loop = y, loop2 = x, flg1 = 0, flg2 = 0; loop >= 0; loop-- , loop2--) {
					if (this.getMasuSts(loop, loop2) == color) flg1 = 1;
					if (flg1 == 1 && this.getMasuSts(loop, loop2) == ReversiConst.REVERSI_STS_NONE) break;
					if ((flg1 == 1) && (this.getMasuSts(loop, loop2) != color) && (this.getMasuSts(loop, loop2) != ReversiConst.REVERSI_STS_NONE)) flg2 = 1;
				}
				if ((flg1 == 1) && (flg2 == 0)) style = 1;
			}

			return style;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			指定座標が角か取得
		///	@fn				int getEdgeSideZero(int y, int x)
		///	@param[in]		y			Y座標
		///	@param[in]		x			X座標
		///	@return			0 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getEdgeSideZero(int y, int x)
		{
			int ret = -1;
			if (
				(y == 0 && x == 0)
				|| (y == 0 && x == (this.mMasuCnt - 1))
				|| (y == (this.mMasuCnt - 1) && x == 0)
				|| (y == (this.mMasuCnt - 1) && x == (this.mMasuCnt - 1))
			) {
				ret = 0;
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			指定座標が角の一つ手前か取得
		///	@fn				int getEdgeSideOne(int y, int x)
		///	@param[in]		y			Y座標
		///	@param[in]		x			X座標
		///	@return			0 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getEdgeSideOne(int y, int x)
		{
			int ret = -1;
			if (
				(y == 0 && x == 1)
				|| (y == 0 && x == (this.mMasuCnt - 2))
				|| (y == 1 && x == 0)
				|| (y == 1 && x == 1)
				|| (y == 1 && x == (this.mMasuCnt - 2))
				|| (y == 1 && x == (this.mMasuCnt - 1))
				|| (y == (this.mMasuCnt - 2) && x == 0)
				|| (y == (this.mMasuCnt - 2) && x == 1)
				|| (y == (this.mMasuCnt - 2) && x == (this.mMasuCnt - 2))
				|| (y == (this.mMasuCnt - 2) && x == (this.mMasuCnt - 1))
				|| (y == (this.mMasuCnt - 1) && x == 1)
				|| (y == (this.mMasuCnt - 1) && x == (this.mMasuCnt - 2))
			) {
				ret = 0;
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			指定座標が角の二つ手前か取得
		///	@fn				int getEdgeSideTwo(int y, int x)
		///	@param[in]		y			Y座標
		///	@param[in]		x			X座標
		///	@return			0 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getEdgeSideTwo(int y, int x)
		{
			int ret = -1;
			if (
				(y == 0 && x == 2)
				|| (y == 0 && x == (this.mMasuCnt - 3))
				|| (y == 2 && x == 0)
				|| (y == 2 && x == 2)
				|| (y == 2 && x == (this.mMasuCnt - 3))
				|| (y == 2 && x == (this.mMasuCnt - 1))
				|| (y == (this.mMasuCnt - 3) && x == 0)
				|| (y == (this.mMasuCnt - 3) && x == 2)
				|| (y == (this.mMasuCnt - 3) && x == (this.mMasuCnt - 3))
				|| (y == (this.mMasuCnt - 3) && x == (this.mMasuCnt - 1))
				|| (y == (this.mMasuCnt - 1) && x == 2)
				|| (y == (this.mMasuCnt - 1) && x == (this.mMasuCnt - 3))
			) {
				ret = 0;
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			指定座標が角の三つ以上手前か取得
		///	@fn				int getEdgeSideThree(int y, int x)
		///	@param[in]		y			Y座標
		///	@param[in]		x			X座標
		///	@return			0 : 成功 それ以外 : 失敗
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int getEdgeSideThree(int y, int x)
		{
			int ret = -1;
			if (
				(y == 0 && (3 <= x && x <= (this.mMasuCnt - 4)))
				|| ((3 <= y && y <= (this.mMasuCnt - 4)) && x == 0)
				|| (y == (this.mMasuCnt - 1) && (3 <= x && x <= (this.mMasuCnt - 4)))
				|| ((3 <= y && y <= (this.mMasuCnt - 4)) && x == (this.mMasuCnt - 1))
			) {
				ret = 0;
			}
			return ret;
		}
	}
}

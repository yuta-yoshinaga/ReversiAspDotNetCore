////////////////////////////////////////////////////////////////////////////////
///	@file			ReversiSetting.cs
///	@brief			アプリ設定クラス
///	@author			Yuta Yoshinaga
///	@date			2020.07.27
///	$Version:		$
///	$Revision:		$
///
/// Copyright (c) 2020 Yuta Yoshinaga.
///
/// Released under the MIT License. See the LICENSE file for details.
////////////////////////////////////////////////////////////////////////////////

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace ReversiAspDotNetCore
{
	////////////////////////////////////////////////////////////////////////////////
	///	@class		ReversiSetting
	///	@brief		アプリ設定クラス
	///
	////////////////////////////////////////////////////////////////////////////////
	[BindProperties(SupportsGet = true)]
	public class ReversiSetting
	{
		#region メンバ変数
		private int _mMode = ReversiConst.DEF_MODE_ONE;								//!< 現在のモード
		private int _mType = ReversiConst.DEF_TYPE_HARD;							//!< 現在のタイプ
		private int _mPlayer = ReversiConst.REVERSI_STS_BLACK;						//!< プレイヤーの色
		private int _mAssist = ReversiConst.DEF_ASSIST_ON;							//!< アシスト
		private int _mGameSpd = ReversiConst.DEF_GAME_SPD_MID;						//!< ゲームスピード
		private int _mEndAnim = ReversiConst.DEF_END_ANIM_ON;						//!< ゲーム終了アニメーション
		private int _mMasuCntMenu = ReversiConst.DEF_MASU_CNT_8;					//!< マスの数
		private int _mMasuCnt = ReversiConst.DEF_MASU_CNT_8_VAL;					//!< マスの数
		private int _mPlayCpuInterVal = ReversiConst.DEF_GAME_SPD_MID_VAL2;			//!< CPU対戦時のインターバル(msec)
		private int _mPlayDrawInterVal = ReversiConst.DEF_GAME_SPD_MID_VAL;			//!< 描画のインターバル(msec)
		private int _mEndDrawInterVal = ReversiConst.DEF_GAME_SPD_MID_END / (ReversiConst.DEF_MASU_CNT_8_VAL * ReversiConst.DEF_MASU_CNT_8_VAL);	//!< 終了アニメーション描画のインターバル(msec)
		private int _mEndInterVal = 500;											//!< 終了アニメーションのインターバル(msec)
		private string _mPlayerColor1 = "#000000";									//!< プレイヤー1の色
		private string _mPlayerColor2 = "#FFFFFF";									//!< プレイヤー2の色
		private string _mBackGroundColor = "#00FF00";								//!< 背景の色
		private string _mBorderColor = "#000000";									//!< 枠線の色
		#endregion

		#region プロパティ
		///	@brief	対局モード (CPU との対局か、二人対戦か)
		public int mMode
		{
			get { return _mMode; }
			set { _mMode = value; }
		}
		///	@brief	CPU の強さ
		public int mType
		{
			get { return _mType; }
			set { _mType = value; }
		}
		///	@brief	プレイヤーの石の色
		public int mPlayer
		{
			get { return _mPlayer; }
			set { _mPlayer = value; }
		}
		///	@brief	置けるマスを示すか
		public int mAssist
		{
			get { return _mAssist; }
			set { _mAssist = value; }
		}
		///	@brief	ゲームの速さ
		public int mGameSpd
		{
			get { return _mGameSpd; }
			set { _mGameSpd = value; }
		}
		///	@brief	終了時に石を並べ直すアニメーションの有無
		public int mEndAnim
		{
			get { return _mEndAnim; }
			set { _mEndAnim = value; }
		}
		///	@brief	盤面サイズメニューの選択値
		public int mMasuCntMenu
		{
			get { return _mMasuCntMenu; }
			set { _mMasuCntMenu = value; }
		}
		///	@brief	盤面の縦横マス数
		public int mMasuCnt
		{
			get { return _mMasuCnt; }
			set { _mMasuCnt = value; }
		}
		///	@brief	CPU の手を表示する間隔 (ミリ秒)
		public int mPlayCpuInterVal
		{
			get { return _mPlayCpuInterVal; }
			set { _mPlayCpuInterVal = value; }
		}
		///	@brief	盤面を描画する間隔 (ミリ秒)
		public int mPlayDrawInterVal
		{
			get { return _mPlayDrawInterVal; }
			set { _mPlayDrawInterVal = value; }
		}
		///	@brief	終局アニメーションを描画する間隔 (ミリ秒)
		public int mEndDrawInterVal
		{
			get { return _mEndDrawInterVal; }
			set { _mEndDrawInterVal = value; }
		}
		///	@brief	終局アニメーションの待ち時間 (ミリ秒)
		public int mEndInterVal
		{
			get { return _mEndInterVal; }
			set { _mEndInterVal = value; }
		}
		///	@brief	プレイヤー 1 の石の色
		public string mPlayerColor1
		{
			get { return _mPlayerColor1; }
			set { _mPlayerColor1 = value; }
		}
        ///	@brief	プレイヤー 2 の石の色
        public string mPlayerColor2
		{
			get { return _mPlayerColor2; }
			set { _mPlayerColor2 = value; }
		}
        ///	@brief	盤面の背景色
        public string mBackGroundColor
		{
			get { return _mBackGroundColor; }
			set { _mBackGroundColor = value; }
		}
        ///	@brief	盤面の枠線色
        public string mBorderColor
		{
			get { return _mBorderColor; }
			set { _mBorderColor = value; }
		}
		#endregion

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コンストラクタ
		///	@fn				ReversiSetting()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiSetting()
		{
			this.reset();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			対局を始められる設定か調べる
		///	@fn				bool isValid()
		///	@return			true : 有効 false : 無効
		///
		////////////////////////////////////////////////////////////////////////////////
		public bool isValid()
		{
			if (mMode != ReversiConst.DEF_MODE_ONE && mMode != ReversiConst.DEF_MODE_TWO) return false;
			if (mPlayer != ReversiConst.REVERSI_STS_BLACK && mPlayer != ReversiConst.REVERSI_STS_WHITE) return false;
			if (mMasuCnt < ReversiConst.DEF_MASU_CNT_6_VAL || mMasuCnt > ReversiConst.DEF_MASU_CNT_MAX_VAL) return false;
			// 色は画面だけが使う。対局と一緒に保存するので長さを制限する
			foreach (var color in new[] { mPlayerColor1, mPlayerColor2, mBackGroundColor, mBorderColor }) {
				if (color != null && Encoding.UTF8.GetByteCount(color) > 64) return false;
			}
			return true;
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
			mMode = ReversiConst.DEF_MODE_ONE;								// 現在のモード
			mType = ReversiConst.DEF_TYPE_HARD;								// 現在のタイプ
			mPlayer = ReversiConst.REVERSI_STS_BLACK;						// プレイヤーの色
			mAssist = ReversiConst.DEF_ASSIST_ON;							// アシスト
			mGameSpd = ReversiConst.DEF_GAME_SPD_MID;						// ゲームスピード
			mEndAnim = ReversiConst.DEF_END_ANIM_ON;						// ゲーム終了アニメーション
			mMasuCntMenu = ReversiConst.DEF_MASU_CNT_8;						// マスの数
			mMasuCnt = ReversiConst.DEF_MASU_CNT_8_VAL;						// マスの数
			mPlayCpuInterVal = ReversiConst.DEF_GAME_SPD_MID_VAL2;			// CPU対戦時のインターバル(msec)
			mPlayDrawInterVal = ReversiConst.DEF_GAME_SPD_MID_VAL;			// 描画のインターバル(msec)
			mEndDrawInterVal = ReversiConst.DEF_GAME_SPD_MID_END / (mMasuCnt * mMasuCnt);	// 終了アニメーション描画のインターバル(msec)
			mEndInterVal = 500;												// 終了アニメーションのインターバル(msec)
			mPlayerColor1 = "#000000";										// プレイヤー1の色
			mPlayerColor2 = "#FFFFFF";										// プレイヤー2の色
			mBackGroundColor = "#00FF00";									// 背景の色
			mBorderColor = "#000000";										// 枠線の色
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コピー
		///	@fn				ReversiSetting Clone()
		///	@return			オブジェクトコピー
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiSetting Clone()
		{
			return (ReversiSetting)MemberwiseClone();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			ゲームスピードと盤面サイズからインターバルを決める
		///	@fn				void setInterVal()
		///
		////////////////////////////////////////////////////////////////////////////////
		public void setInterVal()
		{
			if (this.mGameSpd == ReversiConst.DEF_GAME_SPD_FAST) {
				this.mPlayDrawInterVal = ReversiConst.DEF_GAME_SPD_FAST_VAL;				// 描画のインターバル(msec)
				this.mPlayCpuInterVal = ReversiConst.DEF_GAME_SPD_FAST_VAL2;			// CPU対戦時のインターバル(msec)
				this.mEndDrawInterVal = ReversiConst.DEF_GAME_SPD_FAST_END / (this.mMasuCnt * this.mMasuCnt);	// 終了アニメーション描画のインターバル(msec)
			} else if (this.mGameSpd == ReversiConst.DEF_GAME_SPD_MID) {
				this.mPlayDrawInterVal = ReversiConst.DEF_GAME_SPD_MID_VAL;
				this.mPlayCpuInterVal = ReversiConst.DEF_GAME_SPD_MID_VAL2;
				this.mEndDrawInterVal = ReversiConst.DEF_GAME_SPD_MID_END / (this.mMasuCnt * this.mMasuCnt);
			} else {
				this.mPlayDrawInterVal = ReversiConst.DEF_GAME_SPD_SLOW_VAL;
				this.mPlayCpuInterVal = ReversiConst.DEF_GAME_SPD_SLOW_VAL2;
				this.mEndDrawInterVal = ReversiConst.DEF_GAME_SPD_SLOW_END / (this.mMasuCnt * this.mMasuCnt);
			}
		}
	}
}

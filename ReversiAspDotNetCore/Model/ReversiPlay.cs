////////////////////////////////////////////////////////////////////////////////
///	@file			ReversiPlay.cs
///	@brief			リバーシプレイクラス実装ファイル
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
using Newtonsoft.Json;

namespace ReversiAspDotNetCore
{
	////////////////////////////////////////////////////////////////////////////////
	///	@class		ReversiPlay
	///	@brief		リバーシプレイクラス
	///
	////////////////////////////////////////////////////////////////////////////////
	public class ReversiPlay
	{
		#region デリゲート
		///	@brief	ダイアログの内容を通知する関数型
		///	@param[in]	title	ダイアログのタイトル
		///	@param[in]	msg	ダイアログ本文
		///	@return	画面に送る命令
		public delegate FuncsJson ViewMsgDlg(string title , string msg);
		///	@brief	対局結果を通知する関数型
		///	@param[in]	winner	勝者 (0: 引き分け、1: プレイヤー1、2: プレイヤー2)
		///	@param[in]	player	戦績に数える対局でのプレイヤーの色 (1: 黒、2: 白)。数えない対局は 0
		///	@param[in]	level	戦績に数える対局での CPU の強さ。数えない対局は 0
		///	@return	画面に送る命令
		public delegate FuncsJson GameResult(int winner, int player, int level);
		///	@brief	直前の着手座標を通知する関数型
		///	@param[in]	y	マスのY座標
		///	@param[in]	x	マスのX座標
		///	@return	画面に送る命令
		public delegate FuncsJson LastMove(int y, int x);
		///	@brief	棋譜と、「待った」ができるかを通知する関数型
		///	@param[in]	moves	棋譜
		///	@param[in]	canUndo	「待った」ができるか
		///	@return	画面に送る命令
		public delegate FuncsJson Moves(string moves, bool canUndo);
		///	@brief	1マスの描画内容を通知する関数型
		///	@param[in]	y	マスのY座標
		///	@param[in]	x	マスのX座標
		///	@param[in]	sts	マスの状態
		///	@param[in]	bk	背景の種類 (置けるマスなど)
		///	@param[in]	text	表示文字列
		///	@return	画面に送る命令
		public delegate FuncsJson DrawSingle(int y, int x, int sts, int bk, string text);
		///	@brief	現在の色を通知する関数型
		///	@param[in]	text	表示文字列
		///	@return	画面に送る命令
		public delegate FuncsJson CurColMsg(string text);
		///	@brief	現在の状態を通知する関数型
		///	@param[in]	text	表示文字列
		///	@return	画面に送る命令
		public delegate FuncsJson CurStsMsg(string text);
		///	@brief	待機時間を通知する関数型
		///	@param[in]	time	待機時間（ミリ秒）
		///	@return	画面に送る命令
		public delegate FuncsJson Wait(int time);
		#endregion

		#region メンバ変数
		private MyReversi _mReversi;							//!< リバーシクラス
		private ReversiSetting _mSetting;						//!< リバーシ設定クラス
		private int _mCurColor = 0;								//!< 現在の色
		private ReversiPoint[] _mCpu;							//!< CPU用ワーク
		private ReversiPoint[] _mEdge;							//!< CPU用角マスワーク
		private int _mGameEndSts = 0;							//!< ゲーム終了ステータス
		private int _mPlayLock = 0;								//!< プレイロック
		private int _mUndone = 0;								//!< 待った使用済み
		private ViewMsgDlg _viewMsgDlg = null;					//!< メッセージコールバック
		private GameResult _gameResult = null;					//!< ゲーム結果コールバック
		private LastMove _lastMove = null;						//!< 直前の手コールバック
		private Moves _moves = null;							//!< 棋譜コールバック
		private DrawSingle _drawSingle = null;					//!< 描画コールバック
		private CurColMsg _curColMsg = null;					//!< 現在の色メッセージコールバック
		private CurStsMsg _curStsMsg = null;					//!< 現在のステータスメッセージコールバック
		private Wait _wait = null;                              //!< ウェイトコールバック
		[JsonIgnore]
		private readonly System.Random r;						//!< 乱数
		private CallbacksJson _mCallbacks = null;				//!< コールバック
		#endregion

		#region プロパティ
		///	@brief	現在の盤面と着手履歴
		public MyReversi mReversi
		{
			get { return _mReversi; }
			set { _mReversi = value; }
		}
		///	@brief	対局設定
		public ReversiSetting mSetting
		{
			get { return _mSetting; }
			set { _mSetting = value; }
		}
		///	@brief	現在手番の色
		public int mCurColor
		{
			get { return _mCurColor; }
			set { _mCurColor = value; }
		}
		///	@brief	「普通」の CPU が打てるマスのうち、角の一つ手前ではないもの
		public ReversiPoint[] mCpu
		{
			get { return _mCpu; }
			set { _mCpu = value; }
		}
		///	@brief	「普通」の CPU が打てるマスのうち、角の一つ手前のもの
		public ReversiPoint[] mEdge
		{
			get { return _mEdge; }
			set { _mEdge = value; }
		}
		///	@brief	ゲーム終了状態
		public int mGameEndSts
		{
			get { return _mGameEndSts; }
			set { _mGameEndSts = value; }
		}
		///	@brief	1 の間は手を受け付けない (処理中と終局の後)
		public int mPlayLock
		{
			get { return _mPlayLock; }
			set { _mPlayLock = value; }
		}
		///	@brief	待ったを使用済みか示す状態
		public int mUndone
		{
			get { return _mUndone; }
			set { _mUndone = value; }
		}
		[JsonIgnore]
		///	@brief	画面へ通知するコールバック群
		public CallbacksJson mCallbacks
		{
			get { return _mCallbacks; }
			set { _mCallbacks = value; }
		}
		[JsonIgnore]
		///	@brief	タイトルと本文を画面へ通知するコールバック
		public ViewMsgDlg viewMsgDlg
		{
			get { return _viewMsgDlg; }
			set { _viewMsgDlg = value; }
		}
		[JsonIgnore]
		///	@brief	勝者、プレイヤー、レベルを通知するコールバック
		public GameResult gameResult
		{
			get { return _gameResult; }
			set { _gameResult = value; }
		}
		[JsonIgnore]
		///	@brief	直前の着手座標を通知するコールバック
		public LastMove lastMove
		{
			get { return _lastMove; }
			set { _lastMove = value; }
		}
		[JsonIgnore]
		///	@brief	棋譜と、「待った」ができるかを通知するコールバック
		public Moves moves
		{
			get { return _moves; }
			set { _moves = value; }
		}
		[JsonIgnore]
		///	@brief	1マスの描画内容を通知するコールバック
		public DrawSingle drawSingle
		{
			get { return _drawSingle; }
			set { _drawSingle = value; }
		}
		[JsonIgnore]
		///	@brief	現在の色を通知するコールバック
		public CurColMsg curColMsg
		{
			get { return _curColMsg; }
			set { _curColMsg = value; }
		}
		[JsonIgnore]
		///	@brief	現在の状態を通知するコールバック
		public CurStsMsg curStsMsg
		{
			get { return _curStsMsg; }
			set { _curStsMsg = value; }
		}
		[JsonIgnore]
		///	@brief	指定時間の待機を行うコールバック
		public Wait wait
		{
			get { return _wait; }
			set { _wait = value; }
		}
		#endregion

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コンストラクタ
		///	@fn				ReversiPlay()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiPlay() : this(new System.Random())
		{
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コンストラクタ
		///	@fn				ReversiPlay(System.Random random)
		///	@param[in]		random	CPUの手を選ぶ乱数 (試験では決まった値を返すものを渡す)
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiPlay(System.Random random)
		{
			this.r			= random;
			this.mReversi	= new MyReversi(ReversiConst.DEF_MASU_CNT_MAX_VAL, ReversiConst.DEF_MASU_CNT_MAX_VAL);
			this.mSetting	= new ReversiSetting();
			this.mCpu		= new ReversiPoint[ReversiConst.DEF_MASU_CNT_MAX_VAL * ReversiConst.DEF_MASU_CNT_MAX_VAL];
			this.mEdge		= new ReversiPoint[ReversiConst.DEF_MASU_CNT_MAX_VAL * ReversiConst.DEF_MASU_CNT_MAX_VAL];
			for (var i = 0; i < (ReversiConst.DEF_MASU_CNT_MAX_VAL * ReversiConst.DEF_MASU_CNT_MAX_VAL); i++) {
				this.mCpu[i]	= new ReversiPoint();
				this.mEdge[i]	= new ReversiPoint();
			}
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			コピー
		///	@fn				ReversiPlay Clone()
		///	@return			オブジェクトコピー
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public ReversiPlay Clone()
		{
			return (ReversiPlay)MemberwiseClone();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			リバーシプレイ
		///	@fn				void reversiPlay(int y, int x)
		///	@param[in]		y			Y座標
		///	@param[in]		x			X座標
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void reversiPlay(int y, int x)
		{
			int update = 0;
			int cpuEna = 0;
			int tmpCol = this.mCurColor;
			int pass = 0;

			if(this.mPlayLock == 1) return;
			this.mPlayLock = 1;
			if (this.mReversi.getColorEna(this.mCurColor) == 0) {
				if (this.mReversi.setMasuSts(this.mCurColor, y, x) == 0) {
					if (this.mSetting.mAssist == ReversiConst.DEF_ASSIST_ON) {
						// *** メッセージ送信 *** //
						this.execMessage(ReversiConst.LC_MSG_ERASE_INFO_ALL, null);
					}
					this.sendDrawMsg(y, x);												// 描画
					this.LastMoveLocal(y, x);
					this.drawUpdate(ReversiConst.DEF_ASSIST_OFF);						// その他コマ描画
					if (this.mReversi.getGameEndSts() == 0) {
						if (tmpCol == ReversiConst.REVERSI_STS_BLACK) tmpCol = ReversiConst.REVERSI_STS_WHITE;
						else tmpCol = ReversiConst.REVERSI_STS_BLACK;
						if (this.mReversi.getColorEna(tmpCol) == 0) {
							if (this.mSetting.mMode == ReversiConst.DEF_MODE_ONE) {		// CPU対戦
								cpuEna = 1;
							} else {													// 二人対戦
								this.mCurColor = tmpCol;
								this.drawUpdate(this.mSetting.mAssist);					// 次のプレイヤーコマ描画
							}
						} else {
							// *** パスメッセージ *** //
							this.reversiPlayPass(tmpCol);
							pass = 1;
						}
					} else {
						// *** ゲーム終了メッセージ *** //
						this.reversiPlayEnd();
					}
					update = 1;
				} else {
					// *** エラーメッセージ *** //
					this.ViewMsgDlgLocal("エラー", "そのマスには置けません。");
				}
			} else {
				if (this.mReversi.getGameEndSts() == 0) {
					if (tmpCol == ReversiConst.REVERSI_STS_BLACK) tmpCol = ReversiConst.REVERSI_STS_WHITE;
					else tmpCol = ReversiConst.REVERSI_STS_BLACK;
					if (this.mReversi.getColorEna(tmpCol) == 0) {
						if (this.mSetting.mMode == ReversiConst.DEF_MODE_ONE) {			// CPU対戦
							update = 1;
							cpuEna = 1;
						} else {														// 二人対戦
							this.mCurColor = tmpCol;
						}
					} else {
						// *** パスメッセージ *** //
						this.reversiPlayPass(tmpCol);
						pass = 1;
					}
				} else {
					// *** ゲーム終了メッセージ *** //
					this.reversiPlayEnd();
				}
			}
			if (pass == 1 && this.mSetting.mAssist == ReversiConst.DEF_ASSIST_ON) {
				// 同じプレイヤーが続けて置くので、置ける場所を描き直す
				this.execMessage(ReversiConst.LC_MSG_DRAW_INFO_ALL, null);
			}
			if (update == 1) {
				var waitTime = 0;
				if (cpuEna == 1) {
					waitTime = this.mSetting.mPlayCpuInterVal;
				}
				this.WaitLocal(waitTime);
				this.reversiPlaySub(cpuEna, tmpCol);
				this.mPlayLock = 0;
			}else{
				this.mPlayLock = 0;
			}
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			リバーシプレイサブ
		///	@fn				void reversiPlaySub(int cpuEna, int tmpCol)
		///	@param[in]		cpuEna	CPUの着手を行うか示す値
		///	@param[in]		tmpCol	次に打つ色
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void reversiPlaySub(int cpuEna, int tmpCol)
		{
			int ret;
			var move = 0;
			for (; ;) {
				ret = this.reversiPlayCpu(tmpCol, cpuEna, move++);
				cpuEna = 0;
				if (ret == 1) {
					if (this.mReversi.getGameEndSts() == 0) {
						if (this.mReversi.getColorEna(this.mCurColor) != 0) {
							// *** パスメッセージ *** //
							this.reversiPlayPass(this.mCurColor);
							cpuEna = 1;
						}
					} else {
						// *** ゲーム終了メッセージ *** //
						this.reversiPlayEnd();
					}
				}
				if (cpuEna == 0) break;
			}
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			リバーシプレイ終了
		///	@fn				void reversiPlayEnd()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void reversiPlayEnd()
		{
			if (this.mGameEndSts == 0) {
				this.mGameEndSts = 1;
				var waitTime = this.gameEndAnimExec();					// 終了アニメ実行
				this.mPlayLock = 1;
				this.WaitLocal(waitTime);
				this.SendGameResult();

				if (this.mSetting.mEndAnim == ReversiConst.DEF_END_ANIM_ON) {
					// *** メッセージ送信 *** //
					this.execMessage(ReversiConst.LC_MSG_CUR_COL, null);
					// *** メッセージ送信 *** //
					this.execMessage(ReversiConst.LC_MSG_CUR_STS, null);
				}
			}
		}

		///	@brief	対局の結果を画面に知らせる。「待った」を使った対局は戦績に数えない
		private void SendGameResult()
		{
			string tmpMsg1, tmpMsg2, msgStr;
			int blk = this.mReversi.getBetCnt(ReversiConst.REVERSI_STS_BLACK);
			int whi = this.mReversi.getBetCnt(ReversiConst.REVERSI_STS_WHITE);
			tmpMsg1 = "プレイヤー1 = " + blk.ToString() + " プレイヤー2 = " + whi.ToString();
			if (this.mSetting.mMode == ReversiConst.DEF_MODE_ONE) {
				if (whi == blk) tmpMsg2 = "引き分けです。";
				else if (whi < blk) {
					if (this.mCurColor == ReversiConst.REVERSI_STS_BLACK) tmpMsg2 = "あなたの勝ちです。";
					else tmpMsg2 = "あなたの負けです。";
				} else {
					if (this.mCurColor == ReversiConst.REVERSI_STS_WHITE) tmpMsg2 = "あなたの勝ちです。";
					else tmpMsg2 = "あなたの負けです。";
				}
			} else {
				if (whi == blk) tmpMsg2 = "引き分けです。";
				else if (whi < blk) tmpMsg2 = "プレイヤー1の勝ちです。";
				else tmpMsg2 = "プレイヤー2の勝ちです。";
			}
			msgStr = tmpMsg1 + "\n" + tmpMsg2;
			int winner = whi == blk ? 0 : (whi < blk ? 1 : 2);
			int player = this.mSetting.mMode == ReversiConst.DEF_MODE_ONE && this.mUndone == 0 ? this.mSetting.mPlayer : 0;
			int level = this.mSetting.mMode == ReversiConst.DEF_MODE_ONE && this.mUndone == 0 ? this.mSetting.mType : 0;
			if (this.mSetting.mMode == ReversiConst.DEF_MODE_ONE && this.mUndone != 0) msgStr += "\n待ったを使ったので、戦績には数えません。";
			this.GameResultLocal(winner, player, level);
			this.ViewMsgDlgLocal("ゲーム終了", msgStr);
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			対局の描き直し
		///	@fn				void redraw()
		///
		////////////////////////////////////////////////////////////////////////////////
		public void redraw()
		{
			if (this.mGameEndSts == 0) {
				this.drawUpdateForcibly(this.mSetting.mAssist);
			} else {
				this.drawUpdateForcibly(ReversiConst.DEF_ASSIST_OFF);
				this.SendGameResult();											// 画面が結果を受け取れなかったときのため
			}
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			待ったの後に残る手数
		///	@fn				int movesToKeep()
		///	@return			残る手数 (取り消せる手が無いときは -1)
		///
		////////////////////////////////////////////////////////////////////////////////
		private int movesToKeep()
		{
			if (this.mGameEndSts != 0) return -1;
			int count = this.mReversi.getHistoryCnt();
			if (count == 0) return -1;
			if (this.mSetting.mMode != ReversiConst.DEF_MODE_ONE) return count - 1;
			for (var i = count - 1; i >= 0; i--) {
				// CPUの返し手は、プレイヤーの手と一緒に取り消す
				if (this.mReversi.getHistory(i).color == this.mCurColor) return i;
			}
			return -1;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			待った
		///	@fn				void undo()
		///
		////////////////////////////////////////////////////////////////////////////////
		public void undo()
		{
			int keep = this.movesToKeep();
			if (keep >= 0) {
				int color = this.mReversi.getHistory(keep).color;
				var moves = new int[keep * 3];
				for (var i = 0; i < keep; i++) {
					var item = this.mReversi.getHistory(i);
					moves[i * 3] = item.color;
					moves[i * 3 + 1] = item.point.y;
					moves[i * 3 + 2] = item.point.x;
				}
				this.mReversi.restoreHistory(moves);
				if (this.mSetting.mMode != ReversiConst.DEF_MODE_ONE) this.mCurColor = color;
				this.mUndone = 1;
			}
			this.redraw();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			棋譜の送信
		///	@fn				void sendMoves()
		///
		////////////////////////////////////////////////////////////////////////////////
		public void sendMoves()
		{
			if (this.moves == null) return;
			var items = new List<string>();
			for (var i = 0; i < this.mReversi.getHistoryCnt(); i++) {
				var history = this.mReversi.getHistory(i);
				items.Add(history.color.ToString() + (char)('a' + history.point.x) + (history.point.y + 1).ToString());
			}
			this.mCallbacks.funcs.Add(this.moves(string.Join(" ", items), this.movesToKeep() >= 0));
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			リバーシプレイパス
		///	@fn				void reversiPlayPass(int color)
		///	@param[in]		color		パス色
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void reversiPlayPass(int color)
		{
			// *** パスメッセージ *** //
			if (this.mSetting.mMode == ReversiConst.DEF_MODE_ONE) {
				if (color == this.mCurColor) this.ViewMsgDlgLocal("", "あなたはパスです。");
				else this.ViewMsgDlgLocal("", "CPUはパスです。");
			} else {
				if (color == ReversiConst.REVERSI_STS_BLACK) this.ViewMsgDlgLocal("", "プレイヤー1はパスです。");
				else this.ViewMsgDlgLocal("", "プレイヤー2はパスです。");
			}
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			先読みで選んだ手
		///	@fn				List<ReversiPoint> searchMoves(int color, int budget)
		///	@param[in]		color		CPU色
		///	@param[in]		budget		調べるマスの数の上限
		///	@return			同じくらい良い手の一覧
		///
		////////////////////////////////////////////////////////////////////////////////
		public virtual List<ReversiPoint> searchMoves(int color, int budget)
		{
			var size = this.mSetting.mMasuCnt;
			var board = new int[size * size];
			for (var i = 0; i < board.Length; i++) board[i] = this.mReversi.getMasuSts(i / size, i % size);
			var search = new ReversiSearch(board, size, budget);
			var moves = new int[this.mReversi.getPointCnt(color)];
			for (var i = 0; i < moves.Length; i++) {
				var point = this.mReversi.getPoint(color, i);
				moves[i] = search.At(point.y, point.x);
			}
			return search.Best(moves, color).Select(i => this.mReversi.getPoint(color, i)).ToList();
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			リバーシプレイコンピューター
		///	@fn				int reversiPlayCpu(int color, int cpuEna, int move)
		///	@param[in]		color		CPU色
		///	@param[in]		cpuEna		CPU有効フラグ
		///	@param[in]		move		1回の応答の中で何手目か (0から。プレイヤーがパスの間は続けて打つ)
		///	@return			ありません
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int reversiPlayCpu(int color, int cpuEna, int move = 0)
		{
			int update = 0;
			int setY;
			int setX;

			for (; ;) {
				if (cpuEna == 1) {
					cpuEna = 0;
					// *** CPU対戦 *** //
					int pCnt = this.mReversi.getPointCnt(color);
					ReversiPoint pInfo = this.mReversi.getPoint(color, r.Next(pCnt));
					if (pInfo != null) {
						setY = pInfo.y;
						setX = pInfo.x;
						if (this.mSetting.mType == ReversiConst.DEF_TYPE_HARD || this.mSetting.mType == ReversiConst.DEF_TYPE_FAIR) {
							var budget = ReversiSearch.LevelBudget(this.mSetting.mType, this.mSetting.mMasuCnt, ReversiSearch.CpuBudget(move));
							var points = this.searchMoves(color, budget);
							var point = points[r.Next(points.Count)];
							setY = point.y;
							setX = point.x;
						} else if (this.mSetting.mType == ReversiConst.DEF_TYPE_NOR) {
							int cpuflg0, cpuflg1, cpuflg2, cpuflg3, mem, rcnt1, rcnt2, kadocnt, loop, pcnt, othColor, othBet;
							cpuflg0 = 0;
							cpuflg1 = 0;
							cpuflg2 = 0;
							cpuflg3 = 0;
							mem = -1;
							rcnt1 = 0;
							rcnt2 = 0;
							kadocnt = 0;
							loop = this.mSetting.mMasuCnt * this.mSetting.mMasuCnt;
							pcnt = 0;
							if (color == ReversiConst.REVERSI_STS_BLACK) othColor = ReversiConst.REVERSI_STS_WHITE;
							else othColor = ReversiConst.REVERSI_STS_BLACK;
							othBet = this.mReversi.getBetCnt(othColor);				// 対戦相手のコマ数
							for (var i = 0; i < loop; i++) {
								this.mCpu[i].x = 0;
								this.mCpu[i].y = 0;
								this.mEdge[i].x = 0;
								this.mEdge[i].y = 0;
							}

							for (var i = 0; i < this.mSetting.mMasuCnt; i++) {
								for (var j = 0; j < this.mSetting.mMasuCnt; j++) {
									if (this.mReversi.getMasuStsEna(color, i, j) != 0) {
										// *** 角の一つ手前なら別のとこに格納 *** //
										if (this.mReversi.getEdgeSideOne(i, j) == 0) {
											this.mEdge[kadocnt].x = j;
											this.mEdge[kadocnt].y = i;
											kadocnt++;
										} else {
											this.mCpu[rcnt1].x = j;
											this.mCpu[rcnt1].y = i;
											rcnt1++;
										}
										// *** 角に置けるなら優先的にとらせるため場所を記憶させる *** //
										if (this.mReversi.getEdgeSideZero(i, j) == 0) {
											cpuflg1 = 1;
											rcnt2 = (rcnt1 - 1);
										}
										// *** 角の二つ手前も優先的にとらせるため場所を記憶させる *** //
										if (cpuflg1 == 0) {
											if (this.mReversi.getEdgeSideTwo(i, j) == 0) {
												cpuflg2 = 1;
												rcnt2 = (rcnt1 - 1);
											}
										}
										// *** 角の三つ手前も優先的にとらせるため場所を記憶させる *** //
										if (cpuflg1 == 0 && cpuflg2 == 0) {
											if (this.mReversi.getEdgeSideThree(i, j) == 0) {
												cpuflg0 = 1;
												rcnt2 = (rcnt1 - 1);
											}
										}
										// *** パーフェクトゲームなら *** //
										if (this.mReversi.getMasuStsCnt(color, i, j) == othBet) {
											setY = i;
											setX = j;
											pcnt = 1;
										}
									}
								}
							}

							if (pcnt == 0) {
								if (rcnt1 != 0) {
									for (var i = 0; i < rcnt1; i++) {
										if (this.mReversi.getMasuStsEna(color, this.mCpu[i].y, this.mCpu[i].x) == 2) {
											mem = i;
										}
									}
									if (mem == -1) mem = r.Next(rcnt1);
								} else if (kadocnt != 0) {
									for (var i = 0; i < kadocnt; i++) {
										if (this.mReversi.getMasuStsEna(color, this.mEdge[i].y, this.mEdge[i].x) == 2) {
											mem = i;
										}
									}
									if (mem == -1) mem = r.Next(kadocnt);
									// *** 置いても平気な角があればそこに置く*** //
									for (var i = 0; i < kadocnt; i++) {
										if (this.mReversi.checkEdge(color, this.mEdge[i].y, this.mEdge[i].x) != 0) {
											if ((cpuflg0 == 0) && (cpuflg1 == 0) && (cpuflg2 == 0)) {
												cpuflg3 = 1;
												rcnt2 = i;
											}
										}
									}
								}
								if ((cpuflg1 == 0) && (cpuflg2 == 0) && (cpuflg0 == 0) && (cpuflg3 == 0)) {
									rcnt2 = mem;
								}
								if (rcnt1 != 0) {
									setY = this.mCpu[rcnt2].y;
									setX = this.mCpu[rcnt2].x;
								} else if (kadocnt != 0) {
									setY = this.mEdge[rcnt2].y;
									setX = this.mEdge[rcnt2].x;
								}
							}
						}
						if (this.mReversi.setMasuSts(color, setY, setX) == 0) {
							this.sendDrawMsg(setY, setX);							// 描画
							this.LastMoveLocal(setY, setX);
							update = 1;
						}
					}
				} else {
					break;
				}
			}
			if (update == 1) {
				this.drawUpdate(ReversiConst.DEF_ASSIST_OFF);
				if (this.mSetting.mAssist == ReversiConst.DEF_ASSIST_ON) {
					// *** メッセージ送信 *** //
					this.execMessage(ReversiConst.LC_MSG_DRAW_INFO_ALL, null);
				}
			}

			return update;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			マス描画更新
		///	@fn				void drawUpdate(int assist)
		///	@param[in]		assist	アシスト設定
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void drawUpdate(int assist)
		{
			if (assist == ReversiConst.DEF_ASSIST_ON) {
				for (var i = 0; i < this.mSetting.mMasuCnt; i++) {
					for (var j = 0; j < this.mSetting.mMasuCnt; j++) {
						this.sendDrawInfoMsg(i, j);
					}
				}
			}
			var waitTime = this.mSetting.mPlayDrawInterVal;
			for (var i = 0; i < this.mSetting.mMasuCnt; i++) {
				for (var j = 0; j < this.mSetting.mMasuCnt; j++) {
					if(this.mReversi.getMasuSts(i,j) != this.mReversi.getMasuStsOld(i,j)){
						this.WaitLocal(waitTime);
						this.sendDrawMsg(i, j);
					}
				}
			}
			// *** メッセージ送信 *** //
			this.execMessage(ReversiConst.LC_MSG_CUR_COL, null);
			// *** メッセージ送信 *** //
			this.execMessage(ReversiConst.LC_MSG_CUR_STS, null);
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			マス描画強制更新
		///	@fn				void drawUpdateForcibly(int assist)
		///	@param[in]		assist	アシスト設定
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void drawUpdateForcibly(int assist)
		{
			// *** メッセージ送信 *** //
			this.execMessage(ReversiConst.LC_MSG_DRAW_ALL, null);
			if (assist == ReversiConst.DEF_ASSIST_ON) {
				// *** メッセージ送信 *** //
				this.execMessage(ReversiConst.LC_MSG_DRAW_INFO_ALL, null);
			} else {
				// *** メッセージ送信 *** //
				this.execMessage(ReversiConst.LC_MSG_ERASE_INFO_ALL, null);
			}
			var history = this.mReversi.getHistory(this.mReversi.getHistoryCnt() - 1);
			if (history == null) this.LastMoveLocal(-1, -1);
			else this.LastMoveLocal(history.point.y, history.point.x);
			this.sendMoves();
			// *** メッセージ送信 *** //
			this.execMessage(ReversiConst.LC_MSG_CUR_COL, null);
			// *** メッセージ送信 *** //
			this.execMessage(ReversiConst.LC_MSG_CUR_STS, null);
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			リセット処理
		///	@fn				void reset()
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void reset()
		{
			this.mSetting.setInterVal();

			this.mCurColor = this.mSetting.mPlayer;
			if (this.mSetting.mMode == ReversiConst.DEF_MODE_TWO) this.mCurColor = ReversiConst.REVERSI_STS_BLACK;

			this.mReversi.setMasuCnt(this.mSetting.mMasuCnt);											// マスの数設定

			this.mReversi.reset();
			if (this.mSetting.mMode == ReversiConst.DEF_MODE_ONE) {
				if (this.mCurColor == ReversiConst.REVERSI_STS_WHITE) {
					var pCnt = this.mReversi.getPointCnt(ReversiConst.REVERSI_STS_BLACK);
					ReversiPoint pInfo = this.mReversi.getPoint(ReversiConst.REVERSI_STS_BLACK, r.Next(pCnt));
					if (pInfo != null) {
						this.mReversi.setMasuSts(ReversiConst.REVERSI_STS_BLACK, pInfo.y, pInfo.x);
					}
				}
			}

			this.mPlayLock = 1;
			this.mGameEndSts = 0;
			this.mUndone = 0;

			this.drawUpdateForcibly(this.mSetting.mAssist);

			// *** 終了通知 *** //
			// *** メッセージ送信 *** //
			this.execMessage(ReversiConst.LC_MSG_DRAW_END, null);
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			ゲーム終了アニメーション
		///	@fn				int gameEndAnimExec()
		///	@return			ウェイト時間
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public int gameEndAnimExec()
		{
			int bCnt, wCnt;
			int ret = 0;

			if (this.mSetting.mEndAnim == ReversiConst.DEF_END_ANIM_ON) {
				bCnt = this.mReversi.getBetCnt(ReversiConst.REVERSI_STS_BLACK);
				wCnt = this.mReversi.getBetCnt(ReversiConst.REVERSI_STS_WHITE);

				// *** 色、コマ数表示消去 *** //
				// *** メッセージ送信 *** //
				this.execMessage(ReversiConst.LC_MSG_CUR_COL_ERASE, null);
				// *** メッセージ送信 *** //
				this.execMessage(ReversiConst.LC_MSG_CUR_STS_ERASE, null);

				this.WaitLocal(this.mSetting.mEndInterVal);
				// *** マス消去 *** //
				for (var i = 0; i < this.mSetting.mMasuCnt; i++) {
					for (var j = 0; j < this.mSetting.mMasuCnt; j++) {
						this.mReversi.setMasuStsForcibly(ReversiConst.REVERSI_STS_NONE, i, j);
					}
				}
				// *** メッセージ送信 *** //
				this.execMessage(ReversiConst.LC_MSG_ERASE_ALL, null);
				this.LastMoveLocal(-1, -1);

				// *** マス描画 *** //
				int bCnt2, wCnt2, bEnd, wEnd;
				bCnt2 = 0;
				wCnt2 = 0;
				bEnd = 0;
				wEnd = 0;
				for (var i = 0; i < this.mSetting.mMasuCnt; i++) {
					for (var j = 0; j < this.mSetting.mMasuCnt; j++) {
						if (bCnt2 < bCnt) {
							bCnt2++;
							this.mReversi.setMasuStsForcibly(ReversiConst.REVERSI_STS_BLACK, i, j);
							this.sendDrawMsg(i, j);
						} else {
							bEnd = 1;
						}
						if (wCnt2 < wCnt) {
							wCnt2++;
							this.mReversi.setMasuStsForcibly(ReversiConst.REVERSI_STS_WHITE, (this.mSetting.mMasuCnt - 1) - i, (this.mSetting.mMasuCnt - 1) - j);
							this.sendDrawMsg((this.mSetting.mMasuCnt - 1) - i, (this.mSetting.mMasuCnt - 1) - j);
						} else {
							wEnd = 1;
						}
						if (bEnd == 1 && wEnd == 1) {
							break;
						}else{
							this.WaitLocal(this.mSetting.mEndDrawInterVal);
						}
					}
				}
				ret = 0;
			}
			return ret;
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			描画メッセージ送信
		///	@fn				void sendDrawMsg(int y, int x)
		///	@param[in]		y			Y座標
		///	@param[in]		x			X座標
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void sendDrawMsg(int y, int x)
		{
			ReversiPoint mTmpPoint = new ReversiPoint();
			mTmpPoint.y = y;
			mTmpPoint.x = x;
			// *** メッセージ送信 *** //
			this.execMessage(ReversiConst.LC_MSG_DRAW, mTmpPoint);
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			情報描画メッセージ送信
		///	@fn				void sendDrawInfoMsg(int y, int x)
		///	@param[in]		y			Y座標
		///	@param[in]		x			X座標
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		public void sendDrawInfoMsg(int y, int x)
		{
			ReversiPoint mTmpPoint = new ReversiPoint();
			mTmpPoint.y = y;
			mTmpPoint.x = x;
			// *** メッセージ送信 *** //
			this.execMessage(ReversiConst.LC_MSG_DRAW_INFO, mTmpPoint);
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			メッセージ
		///	@fn				void execMessage(int what, var obj)
		///	@param[in]		what	実行する通知の種類
		///	@param[in]		obj		描画するマスの座標 (ReversiPoint)。マスを使わない通知では使わない
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		private void execMessage(int what, Object obj)
		{
			int dMode, dBack, dCnt;
			if (what == ReversiConst.LC_MSG_DRAW) {
				// *** マス描画 *** //
				ReversiPoint msgPoint = (ReversiPoint)obj;
				dMode = this.mReversi.getMasuSts(msgPoint.y, msgPoint.x);
				dBack = this.mReversi.getMasuStsEna(this.mCurColor, msgPoint.y, msgPoint.x);
				dCnt = this.mReversi.getMasuStsCnt(this.mCurColor, msgPoint.y, msgPoint.x);
				this.DrawSingleLocal(msgPoint.y, msgPoint.x, dMode, dBack, dCnt.ToString());
			} else if (what == ReversiConst.LC_MSG_ERASE) {
				// *** マス消去 *** //
				ReversiPoint msgPoint = (ReversiPoint)obj;
				this.DrawSingleLocal(msgPoint.y, msgPoint.x, 0, 0, "0");
			} else if (what == ReversiConst.LC_MSG_DRAW_INFO) {
				// *** マス情報描画 *** //
				ReversiPoint msgPoint = (ReversiPoint)obj;
				dMode = this.mReversi.getMasuSts(msgPoint.y, msgPoint.x);
				dBack = this.mReversi.getMasuStsEna(this.mCurColor, msgPoint.y, msgPoint.x);
				dCnt = this.mReversi.getMasuStsCnt(this.mCurColor, msgPoint.y, msgPoint.x);
				this.DrawSingleLocal(msgPoint.y, msgPoint.x, dMode, dBack, dCnt.ToString());
			} else if (what == ReversiConst.LC_MSG_ERASE_INFO) {
				// *** マス情報消去 *** //
				ReversiPoint msgPoint = (ReversiPoint)obj;
				dMode = this.mReversi.getMasuSts(msgPoint.y, msgPoint.x);
				this.DrawSingleLocal(msgPoint.y, msgPoint.x, dMode, 0, "0");
			} else if (what == ReversiConst.LC_MSG_DRAW_ALL) {
				// *** 全マス描画 *** //
				for (var i = 0; i < this.mSetting.mMasuCnt; i++) {
					for (var j = 0; j < this.mSetting.mMasuCnt; j++) {
						dMode = this.mReversi.getMasuSts(i, j);
						dBack = this.mReversi.getMasuStsEna(this.mCurColor, i, j);
						dCnt = this.mReversi.getMasuStsCnt(this.mCurColor, i, j);
						this.DrawSingleLocal(i, j, dMode, dBack, dCnt.ToString());
					}
				}
			} else if (what == ReversiConst.LC_MSG_ERASE_ALL) {
				// *** 全マス消去 *** //
				for (var i = 0; i < this.mSetting.mMasuCnt; i++) {
					for (var j = 0; j < this.mSetting.mMasuCnt; j++) {
						this.DrawSingleLocal(i, j, 0, 0, "0");
					}
				}
			} else if (what == ReversiConst.LC_MSG_DRAW_INFO_ALL) {
				// *** 全マス情報描画 *** //
				for (var i = 0; i < this.mSetting.mMasuCnt; i++) {
					for (var j = 0; j < this.mSetting.mMasuCnt; j++) {
						dMode = this.mReversi.getMasuSts(i, j);
						dBack = this.mReversi.getMasuStsEna(this.mCurColor, i, j);
						dCnt = this.mReversi.getMasuStsCnt(this.mCurColor, i, j);
						this.DrawSingleLocal(i, j, dMode, dBack, dCnt.ToString());
					}
				}
			} else if (what == ReversiConst.LC_MSG_ERASE_INFO_ALL) {
				// *** 全マス情報消去 *** //
				for (var i = 0; i < this.mSetting.mMasuCnt; i++) {
					for (var j = 0; j < this.mSetting.mMasuCnt; j++) {
						dMode = this.mReversi.getMasuSts(i, j);
						this.DrawSingleLocal(i, j, dMode, 0, "0");
					}
				}
			} else if (what == ReversiConst.LC_MSG_DRAW_END) {
				this.mPlayLock = 0;
			} else if (what == ReversiConst.LC_MSG_CUR_COL) {
				string tmpStr = "";
				if (this.mSetting.mMode == ReversiConst.DEF_MODE_ONE) {
					if (this.mCurColor == ReversiConst.REVERSI_STS_BLACK) tmpStr = "あなたはプレイヤー1です ";
					else tmpStr = "あなたはプレイヤー2です ";
				} else {
					if (this.mCurColor == ReversiConst.REVERSI_STS_BLACK) tmpStr = "プレイヤー1の番です ";
					else tmpStr = "プレイヤー2の番です ";
				}
				this.CurColMsgLocal(tmpStr);
			} else if (what == ReversiConst.LC_MSG_CUR_COL_ERASE) {
				this.CurColMsgLocal("");
			} else if (what == ReversiConst.LC_MSG_CUR_STS) {
				string tmpStr = "プレイヤー1 = " + this.mReversi.getBetCnt(ReversiConst.REVERSI_STS_BLACK) + " プレイヤー2 = " + this.mReversi.getBetCnt(ReversiConst.REVERSI_STS_WHITE);
				this.CurStsMsgLocal(tmpStr);
			} else if (what == ReversiConst.LC_MSG_CUR_STS_ERASE) {
				this.CurStsMsgLocal("");
			} else if (what == ReversiConst.LC_MSG_MSG_DLG) {
			} else if (what == ReversiConst.LC_MSG_DRAW_ALL_RESET) {
			}
		}

		///	@brief	対局結果コールバックを呼び出す
		///	@param[in]	winner	勝者 (0: 引き分け、1: プレイヤー1、2: プレイヤー2)
		///	@param[in]	player	戦績に数える対局でのプレイヤーの色 (1: 黒、2: 白)。数えない対局は 0
		///	@param[in]	level	戦績に数える対局での CPU の強さ。数えない対局は 0
		private void GameResultLocal(int winner, int player, int level)
		{
			if(this.gameResult != null) this.mCallbacks.funcs.Add(this.gameResult(winner, player, level));
		}

		///	@brief	直前の着手コールバックを呼び出す
		///	@param[in]	y	マスのY座標
		///	@param[in]	x	マスのX座標
		private void LastMoveLocal(int y, int x)
		{
			if(this.lastMove != null) this.mCallbacks.funcs.Add(this.lastMove(y, x));
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			メッセージダイアログ
		///	@fn				void ViewMsgDlgLocal(string title , string msg)
		///	@param[in]		title	タイトル
		///	@param[in]		msg		メッセージ
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		private void ViewMsgDlgLocal(string title , string msg)
		{
			if(this.viewMsgDlg != null) this.mCallbacks.funcs.Add(this.viewMsgDlg(title, msg));
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			1マス描画
		///	@fn				void DrawSingleLocal(int y, int x, int sts, int bk, string text)
		///	@param[in]		y		Y座標
		///	@param[in]		x		X座標
		///	@param[in]		sts		ステータス
		///	@param[in]		bk		背景
		///	@param[in]		text	テキスト
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		private void DrawSingleLocal(int y, int x, int sts, int bk, string text)
		{
			if(this.drawSingle != null) this.mCallbacks.funcs.Add(this.drawSingle(y, x, sts, bk, text));
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			現在の色メッセージ
		///	@fn				void CurColMsgLocal(string text)
		///	@param[in]		text	テキスト
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		private void CurColMsgLocal(string text)
		{
			if(this.curColMsg != null) this.mCallbacks.funcs.Add(this.curColMsg(text));
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			現在のステータスメッセージ
		///	@fn				void CurStsMsgLocal(string text)
		///	@param[in]		text	テキスト
		///	@author			Yuta Yoshinaga
		///	@date			2020.07.27
		///
		////////////////////////////////////////////////////////////////////////////////
		private void CurStsMsgLocal(string text)
		{
			if(this.curStsMsg != null) this.mCallbacks.funcs.Add(this.curStsMsg(text));
		}

		////////////////////////////////////////////////////////////////////////////////
		///	@brief			ウェイト
		///	@fn				void WaitLocal(int time)
		///	@param[in]		time	ウェイト時間(msec)
		///	@author			Yuta Yoshinaga
		///	@date			2018.04.01
		///
		////////////////////////////////////////////////////////////////////////////////
		private void WaitLocal(int time)
		{
			if(this.wait != null) this.mCallbacks.funcs.Add(this.wait(time));
		}
	}
}

using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling MVC for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace ReversiAspDotNetCore
{
    /// @brief セッション値を JSON として保存、復元する拡張メソッド
    public static class SessionExtensions
    {
        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		値を JSON に変換して指定したセッションキーに保存する
        ///	@param[in]	session	保存先セッション
        ///	@param[in]	key	値を保存するキー
        ///	@param[in]	value	JSON に変換する値
        ////////////////////////////////////////////////////////////////////////////////
        public static void Set<T>(this ISession session, string key, T value)
        {
            session.SetString(key, Newtonsoft.Json.JsonConvert.SerializeObject(value));
        }
        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		指定したキーの JSON を T 型に復元し、値がなければ既定値を返す
        ///	@param[in]	session	読み込み元セッション
        ///	@param[in]	key	読み込むキー
        ///	@return	保存値を復元した T 型の値、または既定値
        ////////////////////////////////////////////////////////////////////////////////
        public static T Get<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default(T) : JsonConvert.DeserializeObject<T>(value);
        }
    }

    /// @brief セッションの対局状態を使ってフォーム要求を処理する
    public class ReversiController : ControllerBase
    {
        const string SessionKey = "_ReversiPlay";	//!< セッションに対局を保存するキー
        private readonly Random random;	//!< CPU の手を選ぶ乱数

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		要求ごとに作られる。乱数を登録していなければ、新しいものを使う
        ///	@param[in]	random	CPU の手を選ぶ乱数 (試験では決まった数列を渡す)
        ////////////////////////////////////////////////////////////////////////////////
        public ReversiController(Random random = null)
        {
            this.random = random ?? new Random();
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		対局の描画通知を、このコントローラーが JSON 化するメソッドに接続する
        ///	@param[in]	rvPlay	通知先を設定する対局
        ////////////////////////////////////////////////////////////////////////////////
        private void AttachCallbacks(ReversiPlay rvPlay)
        {
            rvPlay.mCallbacks = new CallbacksJson();
            rvPlay.viewMsgDlg = this.ViewMsgDlg;
            rvPlay.gameResult = this.GameResult;
            rvPlay.lastMove = this.LastMove;
            rvPlay.moves = this.Moves;
            rvPlay.drawSingle = this.DrawSingle;
            rvPlay.curColMsg = this.CurColMsg;
            rvPlay.curStsMsg = this.CurStsMsg;
            rvPlay.wait = this.Wait;
        }

        [NonAction]
        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		コールバックを JSON 化し、対局をセッションと Cookie に保存して返す
        ///	@param[in]	rvPlay	応答に含めて保存する対局
        ///	@return	コールバックを含む JSON 文字列
        ////////////////////////////////////////////////////////////////////////////////
        public async Task<string> getResJson(ReversiPlay rvPlay)
        {
            ResJson resJson = new ResJson();
            resJson.auth = "[SUCCESS]";
            resJson.callbacks = rvPlay.mCallbacks;
            var savedGame = SavedGame.From(rvPlay);
            HttpContext.Session.Set<SavedGame>(SessionKey, savedGame);
            var cookieOptions = new CookieOptions {
                Path = "/FrontController",
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                Secure = Request.IsHttps,
            };
            var cookie = GameCookie.Encode(savedGame);
            if (cookie == null) Response.Cookies.Delete("reversi-game", cookieOptions);
            else {
                cookieOptions.MaxAge = TimeSpan.FromDays(30);
                Response.Cookies.Append("reversi-game", cookie, cookieOptions);
            }
            // 応答の後に保存されると、すぐ次の要求が古い盤面を読むため、先に確定する
            await HttpContext.Session.CommitAsync();
            return Newtonsoft.Json.JsonConvert.SerializeObject(resJson);
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		セッションの対局を読み、なければ Cookie の対局を検証して読み込む
        ///	@return	読み込んだ対局。存在しないか無効なら null
        ////////////////////////////////////////////////////////////////////////////////
        private SavedGame LoadGame()
        {
            var savedGame = HttpContext.Session.Get<SavedGame>(SessionKey);
            if (savedGame != default) return savedGame;
            return Request.Cookies.TryGetValue("reversi-game", out var value) ? GameCookie.Decode(value) : null;
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		指定した HTTP ステータスと空のコールバック一覧を返す
        ///	@param[in]	statusCode	応答に設定する HTTP ステータス
        ///	@return	JSON 形式の空応答
        ////////////////////////////////////////////////////////////////////////////////
        private IActionResult EmptyResponse(int statusCode)
        {
            return new ContentResult { StatusCode = statusCode, Content = "{\"auth\":\"\",\"callbacks\":{\"funcs\":[]}}", ContentType = "application/json" };
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		Sec-Fetch-Site または Origin ヘッダーで同一サイトからの要求か判定する
        ///	@return	同一サイトまたはヘッダーがない場合は true
        ////////////////////////////////////////////////////////////////////////////////
        private bool IsFromThisSite()
        {
            if (Request.Headers.TryGetValue("Sec-Fetch-Site", out var fetchSite))
            {
                return string.Equals(fetchSite.ToString(), "same-origin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fetchSite.ToString(), "none", StringComparison.OrdinalIgnoreCase);
            }

            if (!Request.Headers.TryGetValue("Origin", out var origin)) return true;
            if (!Uri.TryCreate(origin.ToString(), UriKind.Absolute, out var originUri)) return false;
            return string.Equals(originUri.Authority, Request.Host.Value, StringComparison.OrdinalIgnoreCase);
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		JSON 設定を解析し、対局設定として有効か調べる
        ///	@param[in]	para	解析する設定 JSON
        ///	@param[in]	setting	解析結果の設定
        ///	@return	設定が有効なら true
        ////////////////////////////////////////////////////////////////////////////////
        private bool TryParseSetting(string para, out ReversiSetting setting)
        {
            setting = null;
            try
            {
                if (string.IsNullOrEmpty(para)) return false;
                var json = JToken.Parse(para);
                if (json.Type != JTokenType.Object) return false;
                setting = json.ToObject<ReversiSetting>();
                return setting != null && setting.isValid();
            }
            catch (JsonException)
            {
                return false;
            }
        }

        [HttpPost("/FrontController")]
        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		フォーム操作を検証し、設定、対局、再描画、待ったの要求を処理する
        ///	@param[in]	func	実行する操作名
        ///	@param[in]	para	設定 JSON
        ///	@param[in]	y	着手するマスの Y 座標
        ///	@param[in]	x	着手するマスの X 座標
        ///	@return	操作結果の HTTP 応答
        ////////////////////////////////////////////////////////////////////////////////
        public async Task<IActionResult> FrontController([FromForm] string func, [FromForm] string para, [FromForm] int? y, [FromForm] int? x)
        {
            if (!IsFromThisSite()) return StatusCode(StatusCodes.Status403Forbidden);

            if (func == "setSetting" || func == "resume")
            {
                if (!TryParseSetting(para, out var setting))
                    return EmptyResponse(StatusCodes.Status400BadRequest);

                SavedGame savedGame = LoadGame();
                if (func == "resume" && savedGame != default)
                {
                    ReversiPlay savedPlay = savedGame.ToPlay(this.random);
                    if (savedPlay.mGameEndSts == 0
                        && savedPlay.mSetting.mMode == setting.mMode
                        && savedPlay.mSetting.mType == setting.mType
                        && savedPlay.mSetting.mPlayer == setting.mPlayer
                        && savedPlay.mSetting.mMasuCnt == setting.mMasuCnt)
                    {
                        savedPlay.mSetting = setting;
                        savedPlay.mSetting.setInterVal();
                        AttachCallbacks(savedPlay);
                        savedPlay.redraw();
                        return Content(await this.getResJson(savedPlay), "application/json");
                    }
                }

                ReversiPlay rvPlay = new ReversiPlay(this.random);
                rvPlay.mSetting = setting;
                AttachCallbacks(rvPlay);
                rvPlay.reset();
                return Content(await this.getResJson(rvPlay), "application/json");
            }

            if (func == "reset" || func == "reversiPlay" || func == "redraw" || func == "undo")
            {
                if (func == "reversiPlay" && (!y.HasValue || !x.HasValue)) return EmptyResponse(StatusCodes.Status400BadRequest);
                SavedGame savedGame = LoadGame();
                if (savedGame == default) return EmptyResponse(StatusCodes.Status409Conflict);
                ReversiPlay rvPlay = savedGame.ToPlay(this.random);
                AttachCallbacks(rvPlay);
                if (func == "reset") rvPlay.reset();
                else if (func == "redraw") rvPlay.redraw();
                else if (func == "undo") rvPlay.undo();
                else
                {
                    rvPlay.reversiPlay(y.Value, x.Value);
                    rvPlay.sendMoves();
                }
                return Content(await this.getResJson(rvPlay), "application/json");
            }

            return EmptyResponse(StatusCodes.Status200OK);
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief			メッセージダイアログ
        ///	@param[in]	title	タイトル
        ///	@param[in]	msg		メッセージ
        ///	@return			FuncsJson
        ///	@author			Yuta Yoshinaga
        ///	@date			2020.07.27
        ///
        ////////////////////////////////////////////////////////////////////////////////
        [NonAction]
        public FuncsJson ViewMsgDlg(string title , string msg)
        {
            FuncsJson funcs = new FuncsJson();
            funcs.func = "ViewMsgDlg";
            funcs.param1 = title;
            funcs.param2 = msg;
            return funcs;
        }

        [NonAction]
        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		勝者、プレイヤー色、CPU レベルを通知するコールバックを作る
        ///	@param[in]	winner	勝者 (0: 引き分け、1: プレイヤー1、2: プレイヤー2)
        ///	@param[in]	player	戦績に数える対局でのプレイヤーの色 (1: 黒、2: 白)。数えない対局は 0
        ///	@param[in]	level	戦績に数える対局での CPU の強さ。数えない対局は 0
        ///	@return	GameResult コールバック
        ////////////////////////////////////////////////////////////////////////////////
        public FuncsJson GameResult(int winner, int player, int level)
        {
            FuncsJson funcs = new FuncsJson();
            funcs.func = "GameResult";
            funcs.param1 = Convert.ToString(winner);
            funcs.param2 = Convert.ToString(player);
            funcs.param3 = Convert.ToString(level);
            return funcs;
        }

        [NonAction]
        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		最後に打ったマスを通知するコールバックを作る
        ///	@param[in]	y	マスの Y 座標
        ///	@param[in]	x	マスの X 座標
        ///	@return	LastMove コールバック
        ////////////////////////////////////////////////////////////////////////////////
        public FuncsJson LastMove(int y, int x)
        {
            FuncsJson funcs = new FuncsJson();
            funcs.func = "LastMove";
            funcs.param1 = Convert.ToString(y);
            funcs.param2 = Convert.ToString(x);
            return funcs;
        }

        [NonAction]
        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief		着手一覧と「待った」ができるかを通知するコールバックを作る
        ///	@param[in]	moves	画面に表示する着手一覧
        ///	@param[in]	canUndo	「待った」ができれば true
        ///	@return	Moves コールバック
        ////////////////////////////////////////////////////////////////////////////////
        public FuncsJson Moves(string moves, bool canUndo)
        {
            FuncsJson funcs = new FuncsJson();
            funcs.func = "Moves";
            funcs.param1 = moves;
            funcs.param2 = canUndo ? "1" : "";
            return funcs;
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief			1マス描画
        ///	@param[in]	y		Y座標
        ///	@param[in]	x		X座標
        ///	@param[in]	sts		ステータス
        ///	@param[in]	bk		背景
        ///	@param[in]	text	テキスト
        ///	@return			FuncsJson
        ///	@author			Yuta Yoshinaga
        ///	@date			2020.07.27
        ///
        ////////////////////////////////////////////////////////////////////////////////
        [NonAction]
        public FuncsJson DrawSingle(int y, int x, int sts, int bk, string text)
        {
            FuncsJson funcs = new FuncsJson();
            funcs.func = "DrawSingle";
            funcs.param1 = Convert.ToString(y);
            funcs.param2 = Convert.ToString(x);
            funcs.param3 = Convert.ToString(sts);
            funcs.param4 = Convert.ToString(bk);
            funcs.param5 = text;
            return funcs;
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief			現在の色メッセージ
        ///	@fn				FuncsJson CurColMsg(string text)
        ///	@param[in]	text	テキスト
        ///	@return			FuncsJson
        ///	@author			Yuta Yoshinaga
        ///	@date			2020.07.27
        ///
        ////////////////////////////////////////////////////////////////////////////////
        [NonAction]
        public FuncsJson CurColMsg(string text)
        {
            FuncsJson funcs = new FuncsJson();
            funcs.func = "CurColMsg";
            funcs.param1 = text;
            return funcs;
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief			現在のステータスメッセージ
        ///	@fn				FuncsJson CurStsMsg(string text)
        ///	@param[in]	text	テキスト
        ///	@return			FuncsJson
        ///	@author			Yuta Yoshinaga
        ///	@date			2020.07.27
        ///
        ////////////////////////////////////////////////////////////////////////////////
        [NonAction]
        public FuncsJson CurStsMsg(string text)
        {
            FuncsJson funcs = new FuncsJson();
            funcs.func = "CurStsMsg";
            funcs.param1 = text;
            return funcs;
        }

        ////////////////////////////////////////////////////////////////////////////////
        ///	@brief			ウェイト
        ///	@fn				FuncsJson Wait(int time)
        ///	@param[in]	time	ウェイト時間(msec)
        ///	@return			FuncsJson
        ///	@author			Yuta Yoshinaga
        ///	@date			2020.07.27
        ///
        ////////////////////////////////////////////////////////////////////////////////
        [NonAction]
        public FuncsJson Wait(int time)
        {
            FuncsJson funcs = new FuncsJson();
            funcs.func = "Wait";
            funcs.param1 = Convert.ToString(time);
            return funcs;
        }
    }
}

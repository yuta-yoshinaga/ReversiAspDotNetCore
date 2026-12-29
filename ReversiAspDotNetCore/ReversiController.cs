using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling MVC for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace ReversiAspDotNetCore
{
    public static class SessionExtensions
    {
        public static void Set<T>(this ISession session, string key, T value)
        {
            session.SetString(key, Newtonsoft.Json.JsonConvert.SerializeObject(value));
        }
        public static T Get<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default(T) : JsonConvert.DeserializeObject<T>(value);
        }
    }

    public class ReversiController : ControllerBase
    {
        const string SessionKey = "_ReversiPlay";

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
                Secure = Request.IsHttps || string.Equals(Request.Headers["X-Forwarded-Proto"].ToString(), "https", StringComparison.OrdinalIgnoreCase),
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

        private SavedGame LoadGame()
        {
            var savedGame = HttpContext.Session.Get<SavedGame>(SessionKey);
            if (savedGame != default) return savedGame;
            return Request.Cookies.TryGetValue("reversi-game", out var value) ? GameCookie.Decode(value) : null;
        }

        private IActionResult EmptyResponse(int statusCode)
        {
            return new ContentResult { StatusCode = statusCode, Content = "{\"auth\":\"\",\"callbacks\":{\"funcs\":[]}}", ContentType = "application/json" };
        }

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
                    ReversiPlay savedPlay = savedGame.ToPlay();
                    if (savedPlay.mGameEndSts == 0
                        && savedPlay.mSetting.mMode == setting.mMode
                        && savedPlay.mSetting.mType == setting.mType
                        && savedPlay.mSetting.mPlayer == setting.mPlayer
                        && savedPlay.mSetting.mAssist == setting.mAssist
                        && savedPlay.mSetting.mGameSpd == setting.mGameSpd
                        && savedPlay.mSetting.mEndAnim == setting.mEndAnim
                        && savedPlay.mSetting.mMasuCnt == setting.mMasuCnt)
                    {
                        AttachCallbacks(savedPlay);
                        savedPlay.redraw();
                        return Content(await this.getResJson(savedPlay), "application/json");
                    }
                }

                ReversiPlay rvPlay = new ReversiPlay();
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
                ReversiPlay rvPlay = savedGame.ToPlay();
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
        ///	@fn				FuncsJson ViewMsgDlg(String title , String msg)
        ///	@param[in]		String title	タイトル
        ///	@param[in]		String msg		メッセージ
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
        public FuncsJson LastMove(int y, int x)
        {
            FuncsJson funcs = new FuncsJson();
            funcs.func = "LastMove";
            funcs.param1 = Convert.ToString(y);
            funcs.param2 = Convert.ToString(x);
            return funcs;
        }

        [NonAction]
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
        ///	@fn				CallbacksJson DrawSingle(int y, int x, int sts, int bk, string text)
        ///	@param[in]		int y		Y座標
        ///	@param[in]		int x		X座標
        ///	@param[in]		int sts		ステータス
        ///	@param[in]		int bk		背景
        ///	@param[in]		string text	テキスト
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
        ///	@param[in]		string text	テキスト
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
        ///	@param[in]		string text	テキスト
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
        ///	@param[in]		int time	ウェイト時間(msec)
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

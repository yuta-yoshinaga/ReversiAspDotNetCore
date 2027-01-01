using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // The browser keeps the unfinished game in a cookie, for when the server has lost it.
    public class GameCookieTest : IClassFixture<ServerFixture>
    {
        private const string Name = "reversi-game";
        // Mode, Type, Player, Assist, GameSpd, EndAnim, MasuCnt, EndDrawInterVal, EndInterVal, undone, moves.
        private const string Good = "1.1.2.1.1.1.1.6.83.500.0.13";

        private readonly ServerFixture _server;

        public GameCookieTest(ServerFixture server)
        {
            _server = server;
        }

        private static ReversiPlay NewGame(int mode, int type = 0, int player = 1, int size = 6, int speed = 0)
        {
            var play = new ReversiPlay
            {
                mSetting = new ReversiSetting { mMode = mode, mType = type, mPlayer = player, mMasuCnt = size, mGameSpd = speed, mEndAnim = 0, mAssist = 0, mEndDrawInterVal = 7, mEndInterVal = 30 },
                mCallbacks = new CallbacksJson(),
            };
            play.reset();
            return play;
        }

        private static void RandomMove(ReversiPlay play, Random choice)
        {
            var squares = Enumerable.Range(0, play.mReversi.getPointCnt(play.mCurColor)).Select(i => play.mReversi.getPoint(play.mCurColor, i)).ToList();
            var square = squares[choice.Next(squares.Count)];
            play.mCallbacks = new CallbacksJson();
            play.reversiPlay(square.y, square.x);
        }

        private static string Text(SavedGame game) => JsonConvert.SerializeObject(game);

        private static void AssertKept(ReversiPlay play)
        {
            var saved = SavedGame.From(play);
            var value = GameCookie.Encode(saved);
            if (play.mGameEndSts != 0)
            {
                Assert.Null(value);
                return;
            }
            Assert.Matches("^[0-9a-z.-]+$", value);
            Assert.Equal(Text(saved), Text(GameCookie.Decode(value)));
        }

        [Fact]
        public void TheFormatIsFixedBecauseBrowsersKeepIt()
        {
            var play = NewGame(1, type: 2, speed: 2);
            Assert.Equal("1.1.2.1.0.2.0.6.166.30.0.", GameCookie.Encode(SavedGame.From(play)));
            play.reversiPlay(1, 3);
            Assert.Equal("1.1.2.1.0.2.0.6.166.30.0.13", GameCookie.Encode(SavedGame.From(play)));
            play.undo();
            Assert.Equal("1.1.2.1.0.2.0.6.166.30.1.", GameCookie.Encode(SavedGame.From(play)));
        }

        // Until v1.6.2 the page chose the delay of the end animation, and sent 100.
        [Fact]
        public void ACookieWithAnotherDelayStillWorks()
        {
            var game = GameCookie.Decode("1.1.2.1.1.1.1.6.100.500.0.13");

            Assert.Equal(Text(GameCookie.Decode(Good)), Text(game));
            Assert.Equal(83, game.setting.mEndDrawInterVal);
        }

        [Theory]
        [InlineData(1, 0, 1, 6, 0)]
        [InlineData(1, 0, 1, 20, 1)]
        [InlineData(0, 0, 1, 6, 2)]
        [InlineData(0, 0, 2, 8, 0)]
        [InlineData(0, 1, 1, 16, 1)]
        [InlineData(0, 3, 2, 6, 1)]
        [InlineData(0, 2, 1, 6, 0)]
        public void EveryUnfinishedGameIsKept(int mode, int type, int player, int size, int speed)
        {
            var choice = new Random(size);
            var play = NewGame(mode, type, player, size, speed);
            AssertKept(play);
            for (var move = 1; play.mGameEndSts == 0; move++)
            {
                RandomMove(play, choice);
                if (move == 5) play.undo();
                AssertKept(play);
            }
        }

        [Fact]
        public void TheTurnIsKeptAfterAPass()
        {
            var play = NewGame(1);
            foreach (var square in "31 43 54 53 44 45 24 55".Split(' ')) play.reversiPlay(square[0] - '0', square[1] - '0');
            Assert.Equal(2, play.mCurColor);
            AssertKept(play);
            play.reversiPlay(1, 1);
            AssertKept(play);
        }

        // The page of an older or a newer version may send other numbers, and the server accepts them.
        [Theory]
        [InlineData(int.MinValue)]
        [InlineData(-1)]
        [InlineData(int.MaxValue)]
        public void EverySettingThatTheServerAcceptsIsKept(int value)
        {
            var play = NewGame(1);
            play.mSetting.mType = play.mSetting.mAssist = play.mSetting.mGameSpd = play.mSetting.mEndAnim = value;
            play.mSetting.mEndDrawInterVal = play.mSetting.mEndInterVal = value;
            play.reset();
            AssertKept(play);
        }

        public static IEnumerable<object[]> BadValues()
        {
            var bad = new[]
            {
                null, "", ".", "...........", "garbage", "\u3042", "2" + Good.Substring(1), "0" + Good.Substring(1),
                "1.1.2.1.1.1.1.6.100.500.13", "1.1.2.1.1.1.1.6.100.500.0.0.13", " " + Good, Good + "\n", Good + ".",
                "1.2.2.1.1.1.1.6.100.500.0.13", "1.-1.2.1.1.1.1.6.100.500.0.13", "1.1.2.0.1.1.1.6.100.500.0.13", "1.1.2.3.1.1.1.6.100.500.0.13",
                "1.1.2.1.1.1.1.5.100.500.0.13", "1.1.2.1.1.1.1.21.100.500.0.13", "1.1.2.1.1.1.1.-6.100.500.0.13", "1.1.2.1.1.1.1.2147483648.100.500.0.13",
                "1.1.99999999999999999999.1.1.1.1.6.100.500.0.13", "1.1.+2.1.1.1.1.6.100.500.0.13", "1.1..1.1.1.1.6.100.500.0.13", "1.1.\uff12.1.1.1.1.6.100.500.0.13",
                "1.1.2.1.1.1.1.6.100.500.2.13", "1.1.2.1.1.1.1.6.100.500.-1.13", "1.1.2.1.1.1.1.6.100.500..13",
                "1.1.2.1.1.1.1.6.100.500.0.131", "1.1.2.1.1.1.1.6.100.500.0.1A", "1.1.2.1.1.1.1.6.100.500.0.-1", "1.1.2.1.1.1.1.6.100.500.0.zz",
                "1.1.2.1.1.1.1.6.100.500.0.22", "1.1.2.1.1.1.1.6.100.500.0.12", "1.1.2.1.1.1.1.6.100.500.0.1313", "1.1.2.1.1.1.1.6.100.500.0.00",
                // It is the turn of the CPU, or its first move is missing.
                "1.0.2.1.1.1.1.6.100.500.0.13", "1.0.2.2.1.1.1.6.100.500.0.",
                "1.1.2.1.1.1.1.6.100.500.0." + string.Concat(Enumerable.Repeat("13", 500)),
            };
            return bad.Select(value => new object[] { value });
        }

        [Theory]
        [MemberData(nameof(BadValues))]
        public async Task AValueThatIsNoUnfinishedGameIsALostGame(string value)
        {
            Assert.Null(GameCookie.Decode(value));
            // HTTP cannot carry these, or drops the spaces.
            if (value == null || value != value.Trim() || value.Any(c => c > '~')) return;

            Assert.Equal(HttpStatusCode.Conflict, (await Send("redraw", value)).Status);
            var resumed = await Send("resume", value, para: "{\"mMode\":1,\"mMasuCnt\":6}");
            Assert.Equal(HttpStatusCode.OK, resumed.Status);
            Assert.Equal("", resumed.Moves);
        }

        [Fact]
        public void MovesThatEndTheGameAreRefused()
        {
            var choice = new Random(6);
            var play = NewGame(1);
            var before = "";
            while (play.mGameEndSts == 0)
            {
                before = GameCookie.Encode(SavedGame.From(play));
                RandomMove(play, choice);
            }
            var last = play.mReversi.getHistory(play.mReversi.getHistoryCnt() - 1).point;

            Assert.NotNull(GameCookie.Decode(before));
            Assert.Null(GameCookie.Decode(before + last.y + last.x));
        }

        // The cookie is checked with another board than the one of the game, so both have to agree on every square.
        [Theory]
        [InlineData(6, 1)]
        [InlineData(8, 4)]
        public void OnlyTheLegalMovesAreAccepted(int size, int step)
        {
            const string digits = "0123456789abcdefghij";
            var choice = new Random(size);
            var play = NewGame(1, size: size);
            while (play.mGameEndSts == 0)
            {
                var value = GameCookie.Encode(SavedGame.From(play));
                for (var y = 0; y < digits.Length; y++)
                {
                    for (var x = 0; x < digits.Length; x++)
                    {
                        var legal = y < size && x < size && play.mReversi.getMasuStsEna(play.mCurColor, y, x) != 0;
                        var accepted = GameCookie.Decode(value + digits[y] + digits[x]) != null;
                        // A legal move can also end the game, which is tested above.
                        if (legal ? !accepted && play.mReversi.getHistoryCnt() < size * size / 2 : accepted) Assert.Fail($"{y},{x} after {value}");
                    }
                }
                for (var i = 0; i < step && play.mGameEndSts == 0; i++) RandomMove(play, choice);
            }
        }

        [Fact]
        public void TheLongestGameFitsIntoACookie()
        {
            var choice = new Random(1);
            var play = NewGame(1, size: 20);
            var longest = 0;
            while (play.mGameEndSts == 0)
            {
                longest = Math.Max(longest, GameCookie.Encode(SavedGame.From(play)).Length);
                RandomMove(play, choice);
            }

            Assert.InRange(longest, 600, 1000);
        }

        private sealed class Reply
        {
            public HttpStatusCode Status { get; set; }
            public string Moves { get; set; }
            public string Result { get; set; }
            public string SetCookie { get; set; }
        }

        // Sends one command of a browser that has only this game cookie, so the server has no game for it.
        private async Task<Reply> Send(string func, string game, string para = null, string square = null, string session = null, bool https = false)
        {
            using var client = new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = _server.Address };
            var fields = new Dictionary<string, string> { ["func"] = func };
            if (para != null) fields["para"] = para;
            if (square != null)
            {
                fields["y"] = square.Split(',')[0];
                fields["x"] = square.Split(',')[1];
            }
            using var request = new HttpRequestMessage(HttpMethod.Post, "/FrontController") { Content = new FormUrlEncodedContent(fields) };
            var cookies = string.Join("; ", new[] { session, game == null ? null : Name + "=" + game }.Where(c => c != null));
            if (cookies != "") request.Headers.TryAddWithoutValidation("Cookie", cookies);
            if (https) request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            var funcs = JObject.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))["callbacks"]["funcs"];
            response.Headers.TryGetValues("Set-Cookie", out var set);
            return new Reply
            {
                Status = response.StatusCode,
                Moves = funcs.Where(f => (string)f["func"] == "Moves").Select(f => (string)f["param1"]).LastOrDefault(),
                Result = funcs.Where(f => (string)f["func"] == "GameResult").Select(f => $"{f["param2"]} {f["param3"]}").LastOrDefault(),
                SetCookie = string.Join("\n", set ?? Array.Empty<string>()),
            };
        }

        private static string GameCookieOf(Reply reply) => reply.SetCookie.Split('\n').SingleOrDefault(c => c.StartsWith(Name + "="));
        private static string ValueOf(Reply reply) => GameCookieOf(reply)?.Split(';')[0].Substring(Name.Length + 1);
        private static string SessionOf(Reply reply) => reply.SetCookie.Split('\n').Single(c => c.StartsWith(".AspNetCore.Session=")).Split(';')[0];

        [Fact]
        public async Task EveryCommandGoesOnWithTheGameInTheCookie()
        {
            var moved = await Send("reversiPlay", Good, square: "1,2");
            Assert.Equal("1d2 2c2", moved.Moves);
            Assert.Equal(Good + "12", ValueOf(moved));
            Assert.Equal("1d2", (await Send("redraw", Good)).Moves);
            Assert.Equal("1d2", (await Send("undo", Good + "12")).Moves);
            Assert.Equal("", (await Send("reset", Good)).Moves);
            const string same = "{\"mMode\":1,\"mType\":2,\"mPlayer\":1,\"mAssist\":1,\"mGameSpd\":1,\"mEndAnim\":1,\"mMasuCnt\":6}";
            Assert.Equal("1d2", (await Send("resume", Good, para: same)).Moves);
            Assert.Equal("", (await Send("resume", Good, para: same.Replace("\"mMasuCnt\":6", "\"mMasuCnt\":8"))).Moves);
            Assert.Equal("", (await Send("setSetting", Good, para: same)).Moves);
        }

        [Fact]
        public async Task TheGameOfTheServerWinsOverTheCookie()
        {
            var first = await Send("redraw", Good);

            var reply = await Send("redraw", Good + "12", session: SessionOf(first));

            Assert.Equal("1d2", reply.Moves);
            Assert.Equal(Good, ValueOf(reply));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task TheCookieIsForThisServerOnly(bool https)
        {
            var cookie = GameCookieOf(await Send("redraw", Good, https: https)).ToLowerInvariant();

            Assert.Contains("; path=/frontcontroller", cookie);
            Assert.Contains("; httponly", cookie);
            Assert.Contains("; samesite=lax", cookie);
            Assert.Contains("; max-age=2592000", cookie);
            Assert.Equal(https, cookie.Contains("; secure"));
        }

        [Fact]
        public async Task ARefusedCommandLeavesTheCookieAlone()
        {
            Assert.Null(GameCookieOf(await Send("setSetting", Good, para: "{broken")));
            Assert.Null(GameCookieOf(await Send("redraw", "garbage")));
        }

        // Every command goes to another server, like after a restart. The browser removes the cookie at the end.
        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 0)]
        public async Task AGameIsPlayedToTheEndWithoutTheSession(int mode, int undos)
        {
            var choice = new Random(2);
            var reply = await Send("setSetting", null, para: $"{{\"mMode\":{mode},\"mType\":1,\"mMasuCnt\":6,\"mEndAnim\":1,\"mGameSpd\":0}}");
            var game = ValueOf(reply);
            for (var move = 0; reply.Result == null; move++)
            {
                var play = GameCookie.Decode(game).ToPlay();
                var square = play.mReversi.getPoint(play.mCurColor, choice.Next(play.mReversi.getPointCnt(play.mCurColor)));
                reply = await Send("reversiPlay", game, square: square.y + "," + square.x);
                if (reply.Result != null) break;
                Assert.Equal(HttpStatusCode.OK, reply.Status);
                game = ValueOf(reply);
                if (move < undos) game = ValueOf(await Send("undo", game));
            }

            Assert.Equal("0 0", reply.Result);
            Assert.Equal("", ValueOf(reply));
            Assert.Contains("expires=thu, 01 jan 1970", GameCookieOf(reply).ToLowerInvariant());
            Assert.Contains("; path=/frontcontroller", GameCookieOf(reply).ToLowerInvariant());
            // The page may have missed the reply, so the server can still draw the end.
            var again = await Send("redraw", null, session: SessionOf(reply));
            Assert.Equal("0 0", again.Result);
        }
    }
}

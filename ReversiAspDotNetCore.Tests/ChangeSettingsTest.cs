using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // The hints, the speed and the end animation can change while a game goes on.
    public class ChangeSettingsTest : IClassFixture<ServerFixture>
    {
        private readonly ServerFixture _server;

        public ChangeSettingsTest(ServerFixture server)
        {
            _server = server;
        }

        private sealed class Reply
        {
            public HttpStatusCode Status;
            public List<string[]> Events; // name, param1, param2, ...
            public IEnumerable<string> All(string name) => Events.Where(e => e[0] == name).Select(e => string.Join(" ", e.Skip(1)).TrimEnd());
            // A square can be drawn twice in one reply, and the last time counts.
            private IEnumerable<string[]> Squares => Events.Where(e => e[0] == "DrawSingle").GroupBy(e => e[1] + "," + e[2]).Select(g => g.Last());
            public string Stones => string.Join(" ", Squares.Select(e => $"{e[1]},{e[2]}={e[3]}").OrderBy(s => s, StringComparer.Ordinal));
            public List<string> Hints => Squares.Where(e => e[4] != "0").Select(e => e[1] + "," + e[2]).ToList();
        }

        // Keeps the cookies as a browser does. The game cookie shows the whole state of the game.
        private sealed class Browser : IDisposable
        {
            private readonly CookieContainer _cookies = new CookieContainer();
            private readonly HttpClient _client;
            private readonly Uri _command;

            public Browser(Uri address)
            {
                _command = new Uri(address, "/FrontController");
                _client = new HttpClient(new HttpClientHandler { CookieContainer = _cookies });
            }

            public string Game => _cookies.GetCookies(_command)["reversi-game"]?.Value;

            public void LoseSession() => _cookies.GetCookies(_command)[".AspNetCore.Session"].Expired = true;

            public async Task<Reply> Send(string func, string para = null, string square = null)
            {
                var fields = new Dictionary<string, string> { ["func"] = func };
                if (para != null) fields["para"] = para;
                if (square != null) (fields["y"], fields["x"]) = (square.Split(',')[0], square.Split(',')[1]);
                using var response = await _client.PostAsync(_command, new FormUrlEncodedContent(fields), TestContext.Current.CancellationToken);
                var funcs = JObject.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))["callbacks"]["funcs"];
                return new Reply
                {
                    Status = response.StatusCode,
                    Events = funcs.Select(f => new[] { "func", "param1", "param2", "param3", "param4", "param5" }.Select(n => (string)f[n] ?? "").ToArray()).ToList(),
                };
            }

            public void Dispose() => _client.Dispose();
        }

        // The page also sends the delays that belong to the speed. Here they are wrong on purpose.
        private static string Setting(int mode = 1, int type = 0, int player = 1, int assist = 1, int speed = 1, int endAnim = 1, int size = 6, string color = "#000000") =>
            $"{{\"mMode\":{mode},\"mType\":{type},\"mPlayer\":{player},\"mAssist\":{assist},\"mGameSpd\":{speed},\"mEndAnim\":{endAnim},\"mMasuCnt\":{size}," +
            $"\"mPlayDrawInterVal\":7,\"mPlayCpuInterVal\":8,\"mEndDrawInterVal\":9,\"mEndInterVal\":500,\"mPlayerColor1\":\"{color}\"}}";

        [Theory]
        [InlineData(0, 1, 1, "1.1.0.1.0.1.1.6.83.500.0.1312", false)]
        [InlineData(1, 0, 1, "1.1.0.1.1.0.1.6.27.500.0.1312", false)]
        [InlineData(1, 2, 1, "1.1.0.1.1.2.1.6.166.500.0.1312", false)]
        [InlineData(1, 1, 0, "1.1.0.1.1.1.0.6.83.500.0.1312", false)]
        [InlineData(0, 2, 0, "1.1.0.1.0.2.0.6.166.500.0.1312", false)]
        [InlineData(0, 2, 0, "1.1.0.1.0.2.0.6.166.500.0.1312", true)]
        public async Task TheGameGoesOnWithTheNewSettings(int assist, int speed, int endAnim, string game, bool lost)
        {
            using var browser = new Browser(_server.Address);
            await browser.Send("setSetting", Setting());
            await browser.Send("reversiPlay", square: "1,3");
            await browser.Send("reversiPlay", square: "1,2");
            Assert.Equal("1.1.0.1.1.1.1.6.83.500.0.1312", browser.Game);
            var before = await browser.Send("redraw");
            Assert.NotEmpty(before.Hints);
            if (lost) browser.LoseSession(); // now the server knows the game only from the cookie

            var changed = await browser.Send("resume", Setting(assist: assist, speed: speed, endAnim: endAnim));

            Assert.Equal(HttpStatusCode.OK, changed.Status);
            Assert.Equal(game, browser.Game);
            var after = await browser.Send("redraw");
            Assert.Equal(game, browser.Game);
            foreach (var reply in new[] { changed, after })
            {
                Assert.Equal(before.Stones, reply.Stones);
                Assert.Equal(before.All("Moves"), reply.All("Moves"));
                Assert.Equal(before.All("LastMove"), reply.All("LastMove"));
                Assert.Equal(before.All("CurColMsg"), reply.All("CurColMsg"));
                Assert.Equal(assist == 1 ? before.Hints : new List<string>(), reply.Hints);
            }
        }

        [Fact]
        public async Task AnUndoneMoveStillKeepsTheGameOutOfTheRecord()
        {
            using var browser = new Browser(_server.Address);
            await browser.Send("setSetting", Setting(mode: 0));
            await browser.Send("reversiPlay", square: "1,3");
            await browser.Send("undo");
            Assert.Equal("1.0.0.1.1.1.1.6.83.500.1.", browser.Game);

            await browser.Send("resume", Setting(mode: 0, speed: 0));

            Assert.Equal("1.0.0.1.1.0.1.6.27.500.1.", browser.Game);
        }

        // Nobody passes this early, whatever move the CPU chooses.
        [Theory]
        [InlineData(0, "0")]
        [InlineData(1, "50 500")]
        [InlineData(2, "100 1000")]
        public async Task TheCpuAnswersAtTheNewSpeed(int speed, string delays)
        {
            using var browser = new Browser(_server.Address);
            await browser.Send("setSetting", Setting(mode: 0, speed: speed == 1 ? 2 : 1));
            await browser.Send("resume", Setting(mode: 0, speed: speed));

            var reply = await browser.Send("reversiPlay", square: "1,3");

            Assert.Equal(delays, string.Join(" ", reply.All("Wait").Distinct().OrderBy(int.Parse)));
        }

        [Theory]
        [InlineData(0, 27)]
        [InlineData(1, 83)]
        [InlineData(2, 166)]
        public async Task TheEndAnimationRunsAtTheNewSpeed(int speed, int delay)
        {
            using var browser = new Browser(_server.Address);
            await browser.Send("setSetting", Setting(speed: speed == 1 ? 2 : 1));
            var reply = await browser.Send("resume", Setting(speed: speed));

            // Two players, so the same moves lead to the same end each time.
            while (!reply.All("GameResult").Any())
            {
                reply = await browser.Send("reversiPlay", square: (await browser.Send("redraw")).Hints[0]);
            }

            // The animation starts after 500 ms and has a step for each square until both colors are drawn.
            var animation = reply.All("Wait").SkipWhile(w => w != "500").Skip(1).TakeWhile(w => w == delay.ToString());
            Assert.InRange(animation.Count(), 18, 36);
        }

        // At most one step for each square, so a large board does not take longer.
        [Theory]
        [InlineData(0, 6, 27)]
        [InlineData(0, 20, 2)]
        [InlineData(1, 8, 46)]
        [InlineData(1, 16, 11)]
        [InlineData(2, 8, 93)]
        [InlineData(2, 20, 15)]
        public async Task TheEndAnimationIsEquallyShortOnEveryBoard(int speed, int size, int delay)
        {
            using var browser = new Browser(_server.Address);

            await browser.Send("setSetting", Setting(speed: speed, size: size));

            Assert.Equal($"1.1.0.1.1.{speed}.1.{size}.{delay}.500.0.", browser.Game);
        }

        [Fact]
        public async Task AnotherOpponentLevelColorOrBoardStartsANewGame()
        {
            foreach (var other in new[] { Setting(mode: 0, assist: 0), Setting(type: 1, assist: 0), Setting(player: 2, assist: 0), Setting(size: 8, assist: 0) })
            {
                using var browser = new Browser(_server.Address);
                await browser.Send("setSetting", Setting());
                await browser.Send("reversiPlay", square: "1,3");

                var reply = await browser.Send("resume", other);

                Assert.Equal(HttpStatusCode.OK, reply.Status);
                Assert.EndsWith(".0.", browser.Game);
                Assert.Empty(reply.Hints);
            }
        }

        [Fact]
        public async Task ARefusedSettingChangesNothing()
        {
            using var browser = new Browser(_server.Address);
            await browser.Send("setSetting", Setting());
            await browser.Send("reversiPlay", square: "1,3");
            var game = browser.Game;

            var reply = await browser.Send("resume", Setting(assist: 0, color: new string('0', 65)));

            Assert.Equal(HttpStatusCode.BadRequest, reply.Status);
            await browser.Send("redraw");
            Assert.Equal(game, browser.Game);
        }
    }
}

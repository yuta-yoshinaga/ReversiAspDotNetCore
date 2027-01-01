using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // Talks to the server like the shared page does: every command is a form with POST /FrontController.
    public class FrontControllerTest : IClassFixture<ServerFixture>
    {
        private const string TwoPlayers = "{\"mMode\":1,\"mType\":0,\"mPlayer\":1,\"mAssist\":0,\"mGameSpd\":0,\"mEndAnim\":0,\"mMasuCntMenu\":1,\"mMasuCnt\":8,\"mTheme\":\"Cosmo\"}";
        private const string NoEvents = "{\"auth\":\"\",\"callbacks\":{\"funcs\":[]}}";
        private readonly ServerFixture _server;

        public FrontControllerTest(ServerFixture server)
        {
            _server = server;
        }

        // Each client has its own cookies, and so its own game.
        private HttpClient NewPlayer() => new HttpClient { BaseAddress = _server.Address };

        private static Task<HttpResponseMessage> Send(HttpClient player, string func, string para = null, string y = null, string x = null, (string Name, string Value)? header = null)
        {
            var fields = new Dictionary<string, string> { ["func"] = func };
            if (para != null) fields["para"] = para;
            if (y != null) fields["y"] = y;
            if (x != null) fields["x"] = x;
            var request = new HttpRequestMessage(HttpMethod.Post, "/FrontController") { Content = new FormUrlEncodedContent(fields) };
            if (header != null) request.Headers.TryAddWithoutValidation(header.Value.Name, header.Value.Value);
            return player.SendAsync(request, TestContext.Current.CancellationToken);
        }

        private static async Task<List<string>> Stones(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
            var reply = JObject.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal("[SUCCESS]", (string)reply["auth"]);
            return reply["callbacks"]["funcs"]
                .Where(f => (string)f["func"] == "DrawSingle" && (string)f["param3"] != "0")
                .Select(f => $"{f["param1"]},{f["param2"]}={f["param3"]}").Distinct().OrderBy(s => s).ToList();
        }

        private static async Task<bool> Refused(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Contains("そのマスには置けません。");
        }

        private static async Task AssertNoEvents(HttpStatusCode status, HttpResponseMessage response)
        {
            Assert.Equal(status, response.StatusCode);
            Assert.True(JToken.DeepEquals(JToken.Parse(NoEvents), JToken.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))));
        }

        [Fact]
        public async Task AGameIsPlayedWithTheCommandsOfThePage()
        {
            using var player = NewPlayer();

            Assert.Equal(4, (await Stones(await Send(player, "setSetting", TwoPlayers))).Count);
            var stones = await Stones(await Send(player, "reversiPlay", y: "2", x: "4"));
            Assert.Contains("2,4=1", stones);
            Assert.Contains("3,4=1", stones);
            Assert.True(await Refused(await Send(player, "reversiPlay", y: "2", x: "4")));

            Assert.Equal(4, (await Stones(await Send(player, "reset"))).Count);
            Assert.False(await Refused(await Send(player, "reversiPlay", y: "2", x: "4")));
        }

        [Theory]
        [InlineData("reset")]
        [InlineData("reversiPlay")]
        public async Task AGameTheServerDoesNotHaveIsReportedAndNotReplaced(string func)
        {
            using var player = NewPlayer();

            await AssertNoEvents(HttpStatusCode.Conflict, await Send(player, func, y: "2", x: "4"));
            await AssertNoEvents(HttpStatusCode.Conflict, await Send(player, func, y: "2", x: "4"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("{broken")]
        [InlineData("null")]
        [InlineData("[]")]
        [InlineData("1")]
        [InlineData("{\"mMode\":\"two\"}")]
        [InlineData("{\"mMasuCnt\":-1}")]
        [InlineData("{\"mMasuCnt\":5}")]
        [InlineData("{\"mMasuCnt\":21}")]
        [InlineData("{\"mMode\":-1}")]
        [InlineData("{\"mMode\":2}")]
        [InlineData("{\"mPlayer\":0}")]
        [InlineData("{\"mPlayer\":3}")]
        public async Task SettingsThatAreNotValidLeaveTheGameAsItIs(string para)
        {
            using var player = NewPlayer();
            await Stones(await Send(player, "setSetting", TwoPlayers));
            await Stones(await Send(player, "reversiPlay", y: "2", x: "4"));

            await AssertNoEvents(HttpStatusCode.BadRequest, await Send(player, "setSetting", para));

            Assert.True(await Refused(await Send(player, "reversiPlay", y: "2", x: "4")));
        }

        // The limit is 64 bytes in UTF-8. The game keeps the colors, but only the page uses them.
        [Theory]
        [InlineData("mPlayerColor1")]
        [InlineData("mPlayerColor2")]
        [InlineData("mBackGroundColor")]
        [InlineData("mBorderColor")]
        public async Task AColorIsAShortText(string name)
        {
            using var player = NewPlayer();
            string With(string color) => $"{{\"mMode\":1,\"{name}\":{JsonConvert.ToString(color)}}}";

            await Stones(await Send(player, "setSetting", With(null)));
            await Stones(await Send(player, "setSetting", With(new string('a', 64))));
            await AssertNoEvents(HttpStatusCode.BadRequest, await Send(player, "setSetting", With(new string('a', 65))));
            await AssertNoEvents(HttpStatusCode.BadRequest, await Send(player, "setSetting", With(new string('\u3042', 22))));
        }

        [Theory]
        [InlineData(6)]
        [InlineData(20)]
        public async Task TheSmallestAndTheLargestBoardAreValid(int size)
        {
            using var player = NewPlayer();

            Assert.Equal(4, (await Stones(await Send(player, "setSetting", $"{{\"mMode\":1,\"mMasuCnt\":{size}}}"))).Count);
        }

        [Theory]
        [InlineData(null, "4")]
        [InlineData("2", null)]
        [InlineData("two", "4")]
        public async Task AMoveWithoutASquareIsNotPlayed(string y, string x)
        {
            using var player = NewPlayer();
            await Stones(await Send(player, "setSetting", TwoPlayers));

            await AssertNoEvents(HttpStatusCode.BadRequest, await Send(player, "reversiPlay", y: y, x: x));
        }

        [Theory]
        [InlineData("takeBack")]
        [InlineData("")]
        public async Task ACommandTheServerDoesNotKnowHasNoEvents(string func)
        {
            using var player = NewPlayer();

            await AssertNoEvents(HttpStatusCode.OK, await Send(player, func));
        }

        [Theory]
        [InlineData("Sec-Fetch-Site", "cross-site")]
        [InlineData("Sec-Fetch-Site", "same-site")]
        [InlineData("Origin", "https://example.com")]
        [InlineData("Origin", "null")]
        public async Task CommandsFromOtherSitesAreRefused(string name, string value)
        {
            using var player = NewPlayer();

            using var response = await Send(player, "setSetting", TwoPlayers, header: (name, value));

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie"));
        }

        [Fact]
        public async Task CommandsFromTheOwnPageAreAccepted()
        {
            using var player = NewPlayer();

            await Stones(await Send(player, "setSetting", TwoPlayers, header: ("Sec-Fetch-Site", "same-origin")));
            await Stones(await Send(player, "setSetting", TwoPlayers, header: ("Origin", _server.Address.GetLeftPart(UriPartial.Authority))));
        }

        [Theory]
        [InlineData("/FrontController?func=reset", HttpStatusCode.MethodNotAllowed)]
        [InlineData("/Reversi/reset/?func=reset", HttpStatusCode.NotFound)]
        [InlineData("/Reversi/getReversiPlay/", HttpStatusCode.NotFound)]
        public async Task NothingElseReachesTheGame(string path, HttpStatusCode status)
        {
            using var player = NewPlayer();

            using var response = await player.GetAsync(path, TestContext.Current.CancellationToken);

            Assert.Equal(status, response.StatusCode);
        }

        // Like the real session, it keeps changes to itself until they are committed.
        private sealed class FakeSession : ISession
        {
            private readonly Dictionary<string, byte[]> _pending = new Dictionary<string, byte[]>();
            public Dictionary<string, byte[]> Saved { get; private set; } = new Dictionary<string, byte[]>();

            public bool IsAvailable => true;
            public string Id => "test";
            public IEnumerable<string> Keys => _pending.Keys;
            public void Clear() => _pending.Clear();
            public void Remove(string key) => _pending.Remove(key);
            public void Set(string key, byte[] value) => _pending[key] = value;
            public bool TryGetValue(string key, out byte[] value) => _pending.TryGetValue(key, out value);
            public Task LoadAsync(CancellationToken token = default) => Task.CompletedTask;

            public async Task CommitAsync(CancellationToken token = default)
            {
                await Task.Yield();
                Saved = new Dictionary<string, byte[]>(_pending);
            }
        }

        [Fact]
        public async Task EveryCommandSavesTheGameBeforeItReplies()
        {
            var session = new FakeSession();
            var controller = new ReversiController
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { Session = session } },
            };
            ReversiPlay Saved() => JsonConvert.DeserializeObject<SavedGame>(Encoding.UTF8.GetString(session.Saved.Values.Single())).ToPlay();

            await controller.FrontController("setSetting", TwoPlayers, null, null);
            Assert.Equal(1, Saved().mSetting.mMode);
            Assert.Equal(0, Saved().mReversi.getMasuSts(2, 4));

            await controller.FrontController("reversiPlay", null, 2, 4);
            Assert.Equal(1, Saved().mReversi.getMasuSts(2, 4));
            Assert.Equal(1, Saved().mReversi.getMasuSts(3, 4));

            await controller.FrontController("reset", null, null, null);
            Assert.Equal(0, Saved().mReversi.getMasuSts(2, 4));
        }
    }
}

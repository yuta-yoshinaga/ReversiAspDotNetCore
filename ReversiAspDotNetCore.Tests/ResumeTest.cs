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
    // The mark of the last move, and the commands with which the page draws a game again.
    public class ResumeTest : IClassFixture<ServerFixture>
    {
        private readonly ServerFixture _server;

        public ResumeTest(ServerFixture server)
        {
            _server = server;
        }

        // Keeps what the page shows after the replies so far.
        private sealed class Page : IDisposable
        {
            private readonly HttpClient _client;
            public Dictionary<string, string> Stones { get; } = new Dictionary<string, string>();
            public Dictionary<string, string> Marks { get; } = new Dictionary<string, string>();
            public List<string> Events { get; private set; }
            public HttpStatusCode Status { get; private set; }

            public Page(Uri address)
            {
                _client = new HttpClient { BaseAddress = address };
            }

            public string LastMove => Events.LastOrDefault(e => e.StartsWith("LastMove "));
            public bool Ended => Events.Any(e => e.StartsWith("ViewMsgDlg ゲーム終了"));
            public string Board => string.Join(" ", Stones.Where(s => s.Value != "0").Select(s => s.Key + "=" + s.Value).OrderBy(s => s));
            public string LegalSquares => string.Join(" ", Marks.Where(m => m.Value != "0").Select(m => m.Key).OrderBy(s => s));

            public async Task Send(string func, string para = null, string square = null)
            {
                var fields = new Dictionary<string, string> { ["func"] = func };
                if (para != null) fields["para"] = para;
                if (square != null)
                {
                    fields["y"] = square.Split(',')[0];
                    fields["x"] = square.Split(',')[1];
                }
                using var response = await _client.PostAsync("/FrontController", new FormUrlEncodedContent(fields), TestContext.Current.CancellationToken);
                Status = response.StatusCode;
                Events = new List<string>();
                foreach (var f in JObject.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))["callbacks"]["funcs"])
                {
                    Events.Add($"{f["func"]} {f["param1"]} {f["param2"]} {f["param3"]}".TrimEnd());
                    if ((string)f["func"] != "DrawSingle") continue;
                    Stones[$"{f["param1"]},{f["param2"]}"] = (string)f["param3"];
                    Marks[$"{f["param1"]},{f["param2"]}"] = (string)f["param4"];
                }
            }

            public async Task PlayToTheEnd()
            {
                var choice = new Random(1);
                while (!Ended)
                {
                    var squares = LegalSquares.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    Assert.NotEmpty(squares);
                    await Send("reversiPlay", square: squares[choice.Next(squares.Length)]);
                    Assert.Equal(HttpStatusCode.OK, Status);
                }
            }

            public void Dispose() => _client.Dispose();
        }

        private Page NewPage() => new Page(_server.Address);

        private static string Setting(int mode = 1, int type = 0, int player = 1, int assist = 1, int speed = 0, int endAnim = 0, int size = 8, string color = "#000000") =>
            $"{{\"mMode\":{mode},\"mType\":{type},\"mPlayer\":{player},\"mAssist\":{assist},\"mGameSpd\":{speed},\"mEndAnim\":{endAnim},\"mMasuCnt\":{size},\"mPlayerColor1\":\"{color}\"}}";

        [Fact]
        public async Task EachMoveIsReportedOnceAfterItsStone()
        {
            using var page = NewPage();
            await page.Send("setSetting", Setting());
            Assert.Equal("LastMove -1 -1", page.LastMove);

            await page.Send("reversiPlay", square: "2,4");

            Assert.Equal("LastMove 2 4", Assert.Single(page.Events, e => e.StartsWith("LastMove")));
            Assert.True(page.Events.IndexOf("DrawSingle 2 4 1") < page.Events.IndexOf("LastMove 2 4"));

            await page.Send("reversiPlay", square: "2,4");
            Assert.Null(page.LastMove);
        }

        [Fact]
        public async Task TheMovesOfTheCpuAreReportedToo()
        {
            using var page = NewPage();
            await page.Send("setSetting", Setting(mode: 0, player: 2));
            // The CPU has made the first move.
            Assert.Equal("1", page.Stones[Square(page.LastMove)]);

            await page.Send("reversiPlay", square: page.LegalSquares.Split(' ')[0]);

            var moves = page.Events.Where(e => e.StartsWith("LastMove")).ToList();
            Assert.Equal(2, moves.Count);
            // The CPU plays black, and nobody can turn a stone after the last move.
            Assert.Equal("1", page.Stones[Square(moves[1])]);
        }

        private static string Square(string lastMove) => lastMove.Substring("LastMove ".Length).Replace(' ', ',');

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        public async Task TheMarkIsRemovedWhenTheEndAnimationSortsTheStones(int endAnim, bool removed)
        {
            using var page = NewPage();
            await page.Send("setSetting", Setting(size: 6, endAnim: endAnim));

            await page.PlayToTheEnd();

            Assert.Equal(removed, page.LastMove == "LastMove -1 -1");
        }

        [Fact]
        public async Task AReloadedPageGoesOnWithTheGame()
        {
            using var page = NewPage();
            await page.Send("setSetting", Setting());
            await page.Send("reversiPlay", square: "2,4");
            var (board, legal) = (page.Board, page.LegalSquares);
            page.Stones.Clear();
            page.Marks.Clear();

            await page.Send("resume", Setting(color: "#123456")); // only the page uses the colors

            Assert.Equal(board, page.Board);
            Assert.Equal(legal, page.LegalSquares);
            Assert.Equal("LastMove 2 4", page.LastMove);
            Assert.Contains("CurColMsg プレイヤー2の番です", page.Events);
            Assert.Contains("CurStsMsg プレイヤー1 = 4 プレイヤー2 = 1", page.Events);
            await page.Send("reversiPlay", square: "2,3");
            Assert.Equal("LastMove 2 3", page.LastMove);
        }

        [Fact]
        public async Task ResumeWithAnotherOpponentOrBoardStartsANewGame()
        {
            foreach (var other in new[]
            {
                Setting(mode: 0), Setting(type: 1), Setting(player: 2), Setting(size: 10),
            })
            {
                using var page = NewPage();
                await page.Send("setSetting", Setting());
                await page.Send("reversiPlay", square: "2,4");
                page.Stones.Clear();

                await page.Send("resume", other);

                Assert.Equal(HttpStatusCode.OK, page.Status);
                Assert.Equal(4, page.Board.Split(' ').Length);
                Assert.Equal("LastMove -1 -1", page.LastMove);
            }
        }

        [Fact]
        public async Task ResumeWithoutAGameStartsOne()
        {
            using var page = NewPage();

            await page.Send("resume", Setting());
            Assert.Equal(HttpStatusCode.OK, page.Status);
            Assert.Equal(4, page.Board.Split(' ').Length);

            await page.Send("reversiPlay", square: "2,4");
            Assert.Equal("LastMove 2 4", page.LastMove);
        }

        [Fact]
        public async Task AFinishedGameIsNotResumed()
        {
            using var page = NewPage();
            await page.Send("setSetting", Setting(size: 6));
            await page.PlayToTheEnd();
            page.Stones.Clear();

            await page.Send("resume", Setting(size: 6));

            Assert.False(page.Ended);
            Assert.Equal(4, page.Board.Split(' ').Length);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("{broken")]
        [InlineData("{\"mPlayer\":0}")]
        public async Task ResumeRefusesTheSameSettingsAsANewGame(string para)
        {
            using var page = NewPage();
            await page.Send("setSetting", Setting());
            await page.Send("reversiPlay", square: "2,4");
            var board = page.Board;

            await page.Send("resume", para);
            Assert.Equal(HttpStatusCode.BadRequest, page.Status);
            Assert.Empty(page.Events);

            page.Stones.Clear();
            await page.Send("redraw");
            Assert.Equal(board, page.Board);
        }

        [Fact]
        public async Task RedrawShowsTheGameAndChangesNothing()
        {
            using var page = NewPage();
            await page.Send("redraw");
            Assert.Equal(HttpStatusCode.Conflict, page.Status);

            await page.Send("setSetting", Setting());
            await page.Send("reversiPlay", square: "2,4");
            var (board, legal) = (page.Board, page.LegalSquares);
            page.Stones.Clear();
            page.Marks.Clear();

            await page.Send("redraw");

            Assert.Equal(board, page.Board);
            Assert.Equal(legal, page.LegalSquares);
            Assert.Equal("LastMove 2 4", page.LastMove);
            Assert.False(page.Ended);
        }

        // The page asks for this when it missed the reply with the result.
        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(0, 1)]
        [InlineData(1, 1)]
        public async Task RedrawOfAFinishedGameRepeatsTheResult(int mode, int endAnim)
        {
            using var page = NewPage();
            await page.Send("setSetting", Setting(mode: mode, size: 6, endAnim: endAnim));
            await page.PlayToTheEnd();
            var result = page.Events.Where(e => e.StartsWith("GameResult") || e.StartsWith("ViewMsgDlg ゲーム終了")).ToList();
            var stones = page.Stones.Values.GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count());
            page.Stones.Clear();
            page.Marks.Clear();

            await page.Send("redraw");

            Assert.Equal(2, result.Count);
            Assert.Equal(result, page.Events.Where(e => e.StartsWith("GameResult") || e.StartsWith("ViewMsgDlg")));
            Assert.Equal(stones, page.Stones.Values.GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count()));
            Assert.Equal("", page.LegalSquares);
            Assert.DoesNotContain(page.Events, e => e.StartsWith("Wait"));
        }
    }
}

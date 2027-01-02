using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // Plays whole games with the real server, and compares everything the page receives with a recording:
    // the status, the cookies and the bytes of the body. A failure means that the replies changed.
    // Only when that is intended, record again: set UpdateReplies to true for one run.
    public class RepliesTest
    {
        private static readonly bool UpdateReplies = false;
        private static readonly string Repository = FindRepository();
        private static readonly string Recording = Path.Combine(Repository, "ReversiAspDotNetCore.Tests", "TestData", "replies.txt");

        // The same numbers on every start. System.Random may change its algorithm with a new .NET.
        private class Sequence : Random
        {
            private long state = 1;
            public override int Next(int maxValue)
            {
                this.state = this.state * 48271 % 2147483647;
                return maxValue == 0 ? 0 : (int)(this.state % maxValue);
            }
        }

        // Keeps the cookies, and a digest of all replies.
        private sealed class Browser : IDisposable
        {
            private readonly HttpClient client;
            private readonly Dictionary<string, string> cookies = new Dictionary<string, string>();
            private readonly IncrementalHash digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            public int Requests { get; private set; }

            public Browser(Uri address)
            {
                this.client = new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = address };
            }

            public async Task<List<JToken>> Post(params (string Name, string Value)[] fields)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "/FrontController") { Content = new FormUrlEncodedContent(fields.ToDictionary(f => f.Name, f => f.Value)) };
                if (this.cookies.Count > 0) request.Headers.Add("Cookie", string.Join("; ", this.cookies.Select(c => c.Key + "=" + c.Value)));
                using var response = await this.client.SendAsync(request, TestContext.Current.CancellationToken);
                var head = $"{(int)response.StatusCode} {response.Content.Headers.ContentType}\n";
                if (response.Headers.TryGetValues("Set-Cookie", out var received))
                {
                    foreach (var cookie in received)
                    {
                        var parts = Regex.Match(cookie, "^([^=]+)=([^;]*)(.*)$").Groups;
                        var name = parts[1].Value;
                        if (parts[2].Value == "") this.cookies.Remove(name);
                        else this.cookies[name] = parts[2].Value;
                        // The id of the session is random.
                        head += $"{name}={(name == "reversi-game" ? parts[2].Value : "*")}{parts[3].Value}\n";
                    }
                }
                var body = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
                this.Requests++;
                this.digest.AppendData(Encoding.UTF8.GetBytes(head));
                this.digest.AppendData(body);
                return body.Length == 0 ? new List<JToken>() : JObject.Parse(Encoding.UTF8.GetString(body))["callbacks"]?["funcs"]?.ToList() ?? new List<JToken>();
            }

            public void LoseSession()
            {
                foreach (var name in this.cookies.Keys.Where(name => name != "reversi-game").ToList()) this.cookies.Remove(name);
            }

            public void LoseGameCookie() => this.cookies.Remove("reversi-game");

            public string Result() => $"requests={this.Requests} sha256={Convert.ToHexStringLower(this.digest.GetCurrentHash())}";

            public void Dispose()
            {
                this.client.Dispose();
                this.digest.Dispose();
            }
        }

        private static string FindRepository()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(directory.FullName, "ReversiAspDotNetCore.sln"))) directory = directory.Parent;
            return directory.FullName;
        }

        private static string Setting(int mode, int type, int player) => JsonConvert.SerializeObject(new
        {
            mMode = mode, mType = type, mPlayer = player, mAssist = 1, mGameSpd = 0, mEndAnim = 1, mMasuCntMenu = 0, mMasuCnt = 6, mTheme = "Cosmo",
        });

        private static async Task<string> PlayGame(Uri address, string para)
        {
            using var browser = new Browser(address);
            long state = 5;
            var marks = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var events = await browser.Post(("func", "setSetting"), ("para", para));
            while (!events.Any(e => (string)e["func"] == "GameResult"))
            {
                Assert.True(browser.Requests < 150, "the game does not end");
                foreach (var e in events.Where(e => (string)e["func"] == "DrawSingle")) marks[$"{e["param1"]},{e["param2"]}"] = (string)e["param4"];
                var legal = marks.Where(mark => mark.Value != "0").Select(mark => mark.Key).ToList();
                state = state * 48271 % 2147483647;
                var square = (legal.Count == 0 ? "0,0" : legal[(int)(state % legal.Count)]).Split(',');
                if (browser.Requests == 5) browser.LoseSession();
                if (browser.Requests == 6) browser.LoseGameCookie();
                if (browser.Requests == 7) await browser.Post(("func", "redraw"));
                if (browser.Requests == 8) await browser.Post(("func", "reversiPlay"), ("y", "0"), ("x", "99"));
                if (browser.Requests == 10) events = await browser.Post(("func", "undo"));
                else if (browser.Requests == 12) events = await browser.Post(("func", "resume"), ("para", para));
                else events = await browser.Post(("func", "reversiPlay"), ("y", square[0]), ("x", square[1]));
            }
            foreach (var func in new[] { "redraw", "reversiPlay", "undo", "resume", "reset" }) await browser.Post(("func", func), ("para", para), ("y", "1"), ("x", "1"));
            return browser.Result();
        }

        private static async Task<string> RefusedCommands(Uri address)
        {
            using var browser = new Browser(address);
            await browser.Post();
            foreach (var func in new[] { "redraw", "undo", "reset", "reversiPlay", "unknown" }) await browser.Post(("func", func));
            await browser.Post(("func", "reversiPlay"), ("y", "1"), ("x", "1"));
            foreach (var func in new[] { "setSetting", "resume" })
            {
                foreach (var para in new[] { "", "null", "[]", "{", "{\"mMode\":2}", "{\"mMasuCnt\":5}", "{\"mMode\":\"x\"}", "{}" }) await browser.Post(("func", func), ("para", para));
            }
            await browser.Post(("func", "resume"), ("para", Setting(1, 1, 1)));
            foreach (var y in new[] { "", "a", "1.5", "-1", "99", " 2" }) await browser.Post(("func", "reversiPlay"), ("y", y), ("x", "1"));
            await browser.Post(("func", "unknown"));
            return browser.Result();
        }

        // One test, because the numbers go on from one game to the next.
        [Fact]
        public async Task TheRepliesOfWholeGamesAreAsRecorded()
        {
            using var host = Program.CreateHostBuilder(Array.Empty<string>())
                .UseContentRoot(Path.Combine(Repository, "ReversiAspDotNetCore"))
                .ConfigureWebHost(web => web.UseUrls("http://127.0.0.1:0"))
                .ConfigureServices(services => services.AddSingleton<Random>(new Sequence()))
                .Build();
            await host.StartAsync(TestContext.Current.CancellationToken);
            var address = new Uri(host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>().Addresses.Single());
            var actual = new StringBuilder($"two players: {await PlayGame(address, Setting(1, 1, 1))}\n");
            for (var type = 0; type <= 3; type++)
            {
                for (var player = 1; player <= 2; player++) actual.Append($"player {player} against level {type}: {await PlayGame(address, Setting(0, type, player))}\n");
            }
            actual.Append($"without a game: {await RefusedCommands(address)}\n");
            await host.StopAsync(TestContext.Current.CancellationToken);

            if (UpdateReplies) await File.WriteAllTextAsync(Recording, actual.ToString(), TestContext.Current.CancellationToken);
            Assert.Equal(await File.ReadAllTextAsync(Recording, TestContext.Current.CancellationToken), actual.ToString());
        }
    }
}

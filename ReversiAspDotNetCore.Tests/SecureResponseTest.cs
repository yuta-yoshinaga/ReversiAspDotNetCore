using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    public class SecureResponseTest : IClassFixture<ServerFixture>
    {
        private const string Setting = "{\"mMode\":1,\"mPlayer\":1}";
        private readonly ServerFixture _server;

        public SecureResponseTest(ServerFixture server)
        {
            _server = server;
        }

        // The proxy of the production site speaks HTTPS with the browser and HTTP with this server.
        [Theory]
        [InlineData("https", true)]
        [InlineData("HTTPS", true)]
        [InlineData("http", false)]
        [InlineData(null, false)]
        public async Task BothCookiesAreSecureOnlyWhenTheBrowserUsesHttps(string protocol, bool secure)
        {
            using var client = NewClient();
            using var request = Command("setSetting", Setting);
            if (protocol != null) request.Headers.Add("X-Forwarded-Proto", protocol);
            using var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            foreach (var name in new[] { ".AspNetCore.Session", "reversi-game" })
            {
                var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(name + "="));
                var attributes = cookie.Split(';').Skip(1).Select(a => a.Trim().ToLowerInvariant()).ToArray();
                Assert.Equal(secure, attributes.Contains("secure"));
                Assert.Contains("httponly", attributes);
                Assert.Contains("samesite=lax", attributes);
            }
        }

        [Theory]
        [InlineData("/", HttpStatusCode.OK)]
        [InlineData("/js/func.js", HttpStatusCode.OK)]
        [InlineData("/nothing-here", HttpStatusCode.NotFound)]
        public async Task EveryPageFileHasTheProtectiveHeaders(string path, HttpStatusCode status)
        {
            using var client = NewClient();
            using var response = await client.GetAsync(path);

            Assert.Equal(status, response.StatusCode);
            AssertProtected(response);
        }

        [Fact]
        public async Task AnUnchangedPageFileHasTheProtectiveHeaders()
        {
            using var client = NewClient();
            using var first = await client.GetAsync("/js/func.js");
            using var again = new HttpRequestMessage(HttpMethod.Get, "/js/func.js");
            again.Headers.IfNoneMatch.Add(first.Headers.ETag);
            using var second = await client.SendAsync(again);

            Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
            AssertProtected(second);
        }

        [Theory]
        [InlineData("setSetting", Setting, null, HttpStatusCode.OK)]
        [InlineData("setSetting", "{broken", null, HttpStatusCode.BadRequest)]
        [InlineData("reset", null, null, HttpStatusCode.Conflict)]
        [InlineData("setSetting", Setting, "cross-site", HttpStatusCode.Forbidden)]
        public async Task EveryCommandHasTheProtectiveHeaders(string func, string para, string site, HttpStatusCode status)
        {
            using var client = NewClient();
            using var request = Command(func, para);
            if (site != null) request.Headers.Add("Sec-Fetch-Site", site);
            using var response = await client.SendAsync(request);

            Assert.Equal(status, response.StatusCode);
            AssertProtected(response);
        }

        // Each client starts without cookies, so the server makes a new session.
        private HttpClient NewClient()
        {
            return new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = _server.Address };
        }

        private static HttpRequestMessage Command(string func, string para)
        {
            var fields = new Dictionary<string, string> { ["func"] = func };
            if (para != null) fields["para"] = para;
            return new HttpRequestMessage(HttpMethod.Post, "/FrontController") { Content = new FormUrlEncodedContent(fields) };
        }

        private static void AssertProtected(HttpResponseMessage response)
        {
            Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
            Assert.Equal("same-origin", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
        }
    }
}

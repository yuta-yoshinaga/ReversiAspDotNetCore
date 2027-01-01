using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    // Runs the real server on a free port of this machine.
    public sealed class ServerFixture : IAsyncLifetime
    {
        public IHost Host { get; private set; }
        public Uri Address { get; private set; }

        public async ValueTask InitializeAsync()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ReversiAspDotNetCore.sln")))
            {
                directory = directory.Parent;
            }
            Assert.NotNull(directory);
            Host = Program.CreateHostBuilder(Array.Empty<string>())
                .UseContentRoot(Path.Combine(directory.FullName, "ReversiAspDotNetCore"))
                .ConfigureWebHost(web => web.UseUrls("http://127.0.0.1:0"))
                .Build();
            await Host.StartAsync(TestContext.Current.CancellationToken);
            var addresses = Host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>().Addresses;
            Address = new Uri(addresses.Single());
        }

        public async ValueTask DisposeAsync()
        {
            await Host.StopAsync(TestContext.Current.CancellationToken);
            Host.Dispose();
        }
    }

    public class ServerTest : IClassFixture<ServerFixture>
    {
        private readonly ServerFixture _server;

        public ServerTest(ServerFixture server)
        {
            _server = server;
        }

        [Fact]
        public void AGameIsKeptForHalfAnHourWithoutAMove()
        {
            var options = _server.Host.Services.GetRequiredService<IOptions<SessionOptions>>().Value;

            Assert.Equal(TimeSpan.FromMinutes(30), options.IdleTimeout);
        }

        [Theory]
        [InlineData("/")]
        [InlineData("/index.html")]
        [InlineData("/js/func.js")]
        [InlineData("/css/style.css")]
        public async Task BrowsersCheckEachPageFileBeforeTheyReuseIt(string path)
        {
            using var client = new HttpClient { BaseAddress = _server.Address };

            using var first = await client.GetAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            Assert.Equal("no-cache", first.Headers.CacheControl?.ToString());

            using var again = new HttpRequestMessage(HttpMethod.Get, path);
            again.Headers.IfNoneMatch.Add(first.Headers.ETag);
            using var second = await client.SendAsync(again, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
            Assert.Equal("no-cache", second.Headers.CacheControl?.ToString());
        }
    }
}

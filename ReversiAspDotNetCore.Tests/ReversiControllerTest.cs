using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    public class ReversiControllerTest
    {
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

        private const string TwoPlayers = "{\"mMode\":1,\"mPlayer\":1,\"mMasuCnt\":8}";

        private static ReversiPlay SavedGame(FakeSession session)
        {
            return JsonConvert.DeserializeObject<ReversiPlay>(Encoding.UTF8.GetString(session.Saved.Values.Single()));
        }

        [Fact]
        public async Task EveryCommandSavesTheGameBeforeItReplies()
        {
            var session = new FakeSession();
            var controller = new ReversiController
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { Session = session } },
            };

            await controller.setSetting("setSetting", TwoPlayers);
            Assert.Equal(1, SavedGame(session).mSetting.mMode);
            Assert.Equal(0, SavedGame(session).mReversi.getMasuSts(2, 4));

            var reply = Assert.IsType<ContentResult>(await controller.reversiPlay("reversiPlay", 2, 4));
            Assert.Equal("application/json", reply.ContentType);
            Assert.Contains("[SUCCESS]", reply.Content);
            Assert.Equal(1, SavedGame(session).mReversi.getMasuSts(2, 4));
            Assert.Equal(1, SavedGame(session).mReversi.getMasuSts(3, 4));

            await controller.reset("reset");
            Assert.Equal(0, SavedGame(session).mReversi.getMasuSts(2, 4));
        }
    }
}

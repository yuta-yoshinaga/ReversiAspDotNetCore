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
    // The list of moves, and taking back a move. The game is saved and restored between the commands, as on the server.
    public class MovesTest : IClassFixture<ServerFixture>
    {
        // White moves twice in a row at the end, because black has no legal square.
        private const string WithPass = "31 43 54 53 44 45 24 55 11";
        private const string WithPassMoves = "1b4 2d5 1e6 2d6 1e5 2f5 1e3 2f6 2b2";

        private readonly ServerFixture _server;

        public MovesTest(ServerFixture server)
        {
            _server = server;
        }

        private sealed class Game
        {
            private string _saved;
            public ReversiPlay Play { get; private set; }
            public List<FuncsJson> Events { get; private set; }

            public Game(int mode, int type = 0, int player = 1, int size = 6, int endAnim = 0)
            {
                Listen(new ReversiPlay { mSetting = new ReversiSetting { mMode = mode, mType = type, mPlayer = player, mMasuCnt = size, mEndAnim = endAnim, mGameSpd = 0 } });
                Play.reset();
                Finish();
            }

            private void Listen(ReversiPlay play)
            {
                var controller = new ReversiController();
                Play = play;
                Play.mCallbacks = new CallbacksJson();
                Play.viewMsgDlg = controller.ViewMsgDlg;
                Play.gameResult = controller.GameResult;
                Play.lastMove = controller.LastMove;
                Play.moves = controller.Moves;
                Play.drawSingle = controller.DrawSingle;
                Play.curColMsg = controller.CurColMsg;
                Play.curStsMsg = controller.CurStsMsg;
            }

            private void Finish()
            {
                _saved = JsonConvert.SerializeObject(SavedGame.From(Play));
                Events = Play.mCallbacks.funcs;
            }

            public void Do(Action<ReversiPlay> command)
            {
                Listen(JsonConvert.DeserializeObject<SavedGame>(_saved).ToPlay());
                command(Play);
                Finish();
            }

            public void Undo() => Do(play => play.undo());
            public void Redraw() => Do(play => play.redraw());
            public void Move(int y, int x) => Do(play =>
            {
                play.reversiPlay(y, x);
                play.sendMoves();
            });

            public void Moves(string squares)
            {
                foreach (var square in squares.Split(' ')) Move(square[0] - '0', square[1] - '0');
            }

            public void RandomMove(Random choice)
            {
                var size = Play.mSetting.mMasuCnt;
                var squares = (from y in Enumerable.Range(0, size) from x in Enumerable.Range(0, size) where Play.mReversi.getMasuStsEna(Play.mCurColor, y, x) != 0 select (y, x)).ToList();
                Assert.NotEmpty(squares);
                var (toY, toX) = squares[choice.Next(squares.Count)];
                Move(toY, toX);
            }

            // The last list of moves in the reply, and whether the page offers undo.
            public string List => Last("Moves", f => f.param1);
            public string CanUndo => Last("Moves", f => f.param2);
            public string LastMove => Last("LastMove", f => f.param1 + "," + f.param2);
            public string Result => Last("GameResult", f => f.param2 + " " + f.param3);
            public string Message => Last("ViewMsgDlg", f => f.param2);
            private string Last(string func, Func<FuncsJson, string> value) => Events.Where(f => f.func == func).Select(value).LastOrDefault();

            // Everything that the page shows and that a later command reads, except that a move was taken back.
            public string State
            {
                get
                {
                    Redraw();
                    var saved = JObject.Parse(_saved);
                    saved.Remove("undone");
                    return saved.ToString() + JsonConvert.SerializeObject(Events);
                }
            }
        }

        [Fact]
        public void TheListNamesTheColorAndTheSquareOfEachMove()
        {
            var game = new Game(mode: 1);
            Assert.Equal("", game.List);
            Assert.Equal("", game.CanUndo);

            game.Moves(WithPass);

            Assert.Equal(WithPassMoves, game.List);
            Assert.Equal("1", game.CanUndo);
            Assert.Equal("Moves", game.Events.Last().func);
            game.Redraw();
            Assert.Equal(WithPassMoves, game.List);
            Assert.Equal("1", game.CanUndo);
        }

        [Fact]
        public void ARefusedMoveIsNotInTheList()
        {
            var game = new Game(mode: 1);
            game.Move(3, 1);
            game.Move(0, 0);

            Assert.Equal("1b4", game.List);
        }

        [Fact]
        public void TheLargestBoardHasTwoDigits()
        {
            var game = new Game(mode: 1, size: 20);
            game.Move(11, 9);

            Assert.Equal("1j12", game.List);
        }

        [Fact]
        public void UndoGivesTheTurnBackToThePlayerOfTheMoveEvenAfterAPass()
        {
            var game = new Game(mode: 1);
            game.Moves(WithPass);
            var expected = new[] { (2, "2f6", "5,5"), (2, "1e3", "2,4"), (1, "2f5", "4,5") };

            foreach (var (turn, last, square) in expected)
            {
                game.Undo();
                Assert.Equal(turn, game.Play.mCurColor);
                Assert.EndsWith(last, game.List);
                Assert.Equal(square, game.LastMove);
                Assert.Contains(game.Events, f => f.func == "CurColMsg" && f.param1 == $"プレイヤー{turn}の番です ");
            }
        }

        [Fact]
        public void UndoCanTakeBackEveryMoveOfTwoPlayersButNoMore()
        {
            var game = new Game(mode: 1);
            var start = game.State;
            game.Moves(WithPass);

            for (var i = 0; i < 9; i++)
            {
                Assert.Equal("1", game.CanUndo);
                game.Undo();
            }

            Assert.Equal("", game.List);
            Assert.Equal("", game.CanUndo);
            Assert.Equal("-1,-1", game.LastMove);
            game.Undo();
            Assert.Equal(start, game.State);
        }

        // The CPU moves at random, but undo has to lead back to the same game after any answer.
        [Theory]
        [InlineData(1, 0, 1, 6)]
        [InlineData(0, 0, 1, 6)]
        [InlineData(0, 0, 2, 6)]
        [InlineData(0, 1, 1, 8)]
        [InlineData(0, 1, 2, 8)]
        [InlineData(0, 3, 1, 6)]
        [InlineData(0, 2, 2, 6)]
        public void UndoLeadsBackToTheGameBeforeTheMoveOfThePlayer(int mode, int type, int player, int size)
        {
            var choice = new Random(size);
            var game = new Game(mode, type, player, size);
            while (true)
            {
                var before = game.State;
                game.RandomMove(choice);
                if (game.Play.mGameEndSts != 0) break;
                Assert.Equal("1", game.CanUndo);
                game.Undo();
                Assert.Equal(before, game.State);
                game.RandomMove(choice);
                if (game.Play.mGameEndSts != 0) break;
            }
        }

        [Fact]
        public void TheOpeningMoveOfTheCpuCannotBeTakenBack()
        {
            var game = new Game(mode: 0, player: 2, size: 8);
            var opening = game.List;
            Assert.Matches("^1[a-h][1-8]$", opening);
            Assert.Equal("", game.CanUndo);

            game.Undo();
            Assert.Equal(opening, game.List);
            Assert.Equal(0, game.Play.mUndone);
            game.RandomMove(new Random(1));
            game.Undo();

            Assert.Equal(opening, game.List);
            Assert.Equal("", game.CanUndo);
            Assert.Equal(2, game.Play.mCurColor);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void AGameAgainstTheCpuWithUndoDoesNotCountEvenWhenItIsDrawnAgain(int endAnim)
        {
            var choice = new Random(3);
            var game = new Game(mode: 0, type: 1, endAnim: endAnim);
            game.RandomMove(choice);
            game.Undo();
            while (game.Play.mGameEndSts == 0) game.RandomMove(choice);

            Assert.Equal("0 0", game.Result);
            Assert.EndsWith("\n待ったを使ったので、戦績には数えません。", game.Message);
            game.Redraw();
            Assert.Equal("0 0", game.Result);
        }

        [Fact]
        public void AGameWithoutUndoCountsAndSoDoesTheNextGameAfterReset()
        {
            var choice = new Random(4);
            var game = new Game(mode: 0, type: 1);
            game.RandomMove(choice);
            game.Undo();
            Assert.Equal(1, game.Play.mUndone);
            game.Do(play => play.reset());
            Assert.Equal(0, game.Play.mUndone);
            while (game.Play.mGameEndSts == 0) game.RandomMove(choice);

            Assert.Equal("1 1", game.Result);
            Assert.DoesNotContain("待った", game.Message);
        }

        [Fact]
        public void TwoPlayersAreNotToldAboutTheRecord()
        {
            var choice = new Random(5);
            var game = new Game(mode: 1);
            game.RandomMove(choice);
            game.Undo();
            while (game.Play.mGameEndSts == 0) game.RandomMove(choice);

            Assert.Equal("0 0", game.Result);
            Assert.DoesNotContain("待った", game.Message);
        }

        [Fact]
        public void AnEndedGameStaysAsItIs()
        {
            var choice = new Random(6);
            var game = new Game(mode: 0, type: 1);
            while (game.Play.mGameEndSts == 0) game.RandomMove(choice);
            Assert.Equal("", game.CanUndo);
            var moves = game.List;

            game.Undo();

            Assert.Equal(moves, game.List);
            Assert.Equal("", game.CanUndo);
            Assert.Equal("1 1", game.Result);
        }

        [Fact]
        public async Task TheServerListsMovesAndTakesThemBack()
        {
            using var client = new HttpClient { BaseAddress = _server.Address };
            async Task<(HttpStatusCode Status, string Moves)> Send(string func, params string[] fields)
            {
                var form = new Dictionary<string, string> { ["func"] = func };
                for (var i = 0; i < fields.Length; i += 2) form[fields[i]] = fields[i + 1];
                using var response = await client.PostAsync("/FrontController", new FormUrlEncodedContent(form), TestContext.Current.CancellationToken);
                var funcs = JObject.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))["callbacks"]["funcs"];
                return (response.StatusCode, string.Join("|", funcs.Where(f => (string)f["func"] == "Moves").Select(f => $"{f["param1"]};{f["param2"]}")));
            }

            Assert.Equal((HttpStatusCode.Conflict, ""), await Send("undo"));
            Assert.Equal((HttpStatusCode.OK, ";"), await Send("setSetting", "para", "{\"mMode\":1,\"mMasuCnt\":6}"));
            Assert.Equal((HttpStatusCode.OK, "1b4;1"), await Send("reversiPlay", "y", "3", "x", "1"));
            Assert.Equal((HttpStatusCode.OK, "1b4 2d5;1"), await Send("reversiPlay", "y", "4", "x", "3"));
            Assert.Equal((HttpStatusCode.OK, "1b4;1"), await Send("undo"));
            Assert.Equal((HttpStatusCode.OK, "1b4;1"), await Send("redraw"));
            Assert.Equal((HttpStatusCode.OK, ";"), await Send("reset"));
        }
    }
}

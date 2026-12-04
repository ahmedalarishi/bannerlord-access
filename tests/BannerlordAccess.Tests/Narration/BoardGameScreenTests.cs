using System;
using System.Linq;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What the board game screen says beside the board itself (round 116): the controls behind
    /// Slash, the dice after the turn, the whole board on Period, and the screen's name, keys and
    /// muted messages. Every line is pinned over fakes held to the game's types. The board has
    /// been in the field since round 87; the controls, the status and the rules are not yet
    /// confirmed by ear: B2 and B3 of docs/FIELD-TESTS.md. A pinned line that differs from the
    /// screen names its open question.
    /// </summary>
    public class BoardGameScreenTests : ScreenBuilderTests
    {
        private const string BoardGameScreen = "SandBox.ViewModelCollection.BoardGame.BoardGameVM";

        private readonly FakeBoard _board = new FakeBoard(3, 3);
        private readonly FakeBoardGameViewModel _viewModel = new FakeBoardGameViewModel();
        private readonly FakeBoardLogic _logic;

        public BoardGameScreenTests()
        {
            _logic = new FakeBoardLogic(_board) { BetAmount = 50, OpposingAgent = new FakeAgent("Sarkan") };
        }

        private BoardGameAdapter Adapter() => new BoardGameAdapter(Log, () => _logic);

        private BoardGameAdapter NoGame() => new BoardGameAdapter(Log, () => null);

        private ListSource Controls() => BoardGameNarration.CreateSource(_viewModel, Log, Adapter());

        private static int IndexOf(ListSource source, string text) =>
            Array.IndexOf(Rows(source), text) is int index && index >= 0
                ? index
                : throw new InvalidOperationException($"No row reads \"{text}\".");

        // ---- the controls behind Slash ----

        /// <summary>
        /// A game without dice: the status, then the rules and forfeit, each row the screen's
        /// own. The status names the game, the opponent and the bet, which the screen does not
        /// show, and the screen's button reads "Forfeit": Q38.
        /// </summary>
        [Fact]
        public void TheControlsReadTheStatus_TheRules_AndForfeit()
        {
            ListSource controls = Controls();

            Assert.Equal(
                new[]
                {
                    "Your Turn. Tablut against Sarkan, bet 50 denars",
                    "How to play",
                    "Forfeit the game",
                },
                Spoken(controls));
            Assert.All(Enumerable.Range(0, controls.Count()), row => Assert.Same(_viewModel, controls.ItemAt!(row)));
        }

        /// <summary>
        /// The status follows the game live: whose turn it is, the game's name with its words
        /// apart, the opponent, and the bet. Before the opponent sits down it says "the host";
        /// before the first turn it leaves the turn out.
        /// </summary>
        [Fact]
        public void TheStatusFollowsTheTurn_TheGame_TheOpponentAndTheBet()
        {
            ListSource controls = Controls();

            _viewModel.TurnOwnerText = "Opponent's Turn";
            _viewModel.BoardGameType = "BaghChal";
            _logic.BetAmount = 0;
            Assert.Equal("Opponent's Turn. Bagh Chal against Sarkan, no bet", controls.TextAt(0));

            _viewModel.BoardGameType = "MuTorere";
            _logic.OpposingAgent = null;
            Assert.Equal("Opponent's Turn. Mu Torere against the host, no bet", controls.TextAt(0));

            _viewModel.TurnOwnerText = null;
            Assert.Equal("Mu Torere against the host, no bet", controls.TextAt(0));
        }

        /// <summary>While the game sets the board up, a row after the status says so. The screen shows nothing of it: Q38.</summary>
        [Fact]
        public void ABoardBeingSetUpSaysSo_AfterTheStatus()
        {
            _board.IsReady = false;

            Assert.Equal(
                new[]
                {
                    "Your Turn. Tablut against Sarkan, bet 50 denars",
                    "The board is being set up.",
                    "How to play",
                    "Forfeit the game",
                },
                Spoken(Controls()));
        }

        /// <summary>
        /// Puluc, the one game with dice: the dice row comes after the status, with the game's
        /// button text. It says whether a roll is needed, and what was rolled; Space rolls once.
        /// The screen shows the result above its button and greys the button out: Q38.
        /// </summary>
        [Fact]
        public void InADiceGame_TheDiceRowSaysWhetherToRoll_AndWhatWasRolled()
        {
            _viewModel.BoardGameType = "Puluc";
            _viewModel.IsGameUsingDice = true;
            _viewModel.CanRoll = true;
            ListSource controls = Controls();

            Assert.Equal(
                new[]
                {
                    "Your Turn. Puluc against Sarkan, bet 50 denars",
                    "Roll Dice, needed before you can move",
                    "How to play",
                    "Forfeit the game",
                },
                Spoken(controls));
            Assert.Equal("Rolling.", controls.ActivateForResultAt!(1));
            Assert.Equal(1, _viewModel.Rolls);
            Assert.Equal("Roll Dice, not now", controls.TextAt(1));
            Assert.Equal("You cannot roll now.", controls.ActivateForResultAt!(1));
            Assert.Equal(1, _viewModel.Rolls);

            _viewModel.DiceResult = "4";
            Assert.Equal("Roll Dice, rolled 4", controls.TextAt(1));
        }

        /// <summary>
        /// Space on "How to play" reads every page of the game's rules, each title before its
        /// text, the line breaks spoken as pauses. The screen shows one page at a time, with its
        /// number: Q38.
        /// </summary>
        [Fact]
        public void HowToPlayReadsEveryPageOfTheRules_EachTitleFirst()
        {
            _viewModel.BoardGameType = "MuTorere";
            _viewModel.Instructions.InstructionList.Add(new FakeBoardGameInstruction(
                "Movement",
                "You can only move a pawn that has an opposing pawn next to it, to the center tile.\n"
                    + "Every pawn can freely be moved one tile along the outer edge."));
            _viewModel.Instructions.InstructionList.Add(new FakeBoardGameInstruction(
                "Victory",
                "A player wins if his opponent has been blocked and can no longer make any moves."));
            ListSource controls = Controls();

            Assert.Equal(
                "Movement. You can only move a pawn that has an opposing pawn next to it, to the center tile. "
                    + "Every pawn can freely be moved one tile along the outer edge. "
                    + "Victory. A player wins if his opponent has been blocked and can no longer make any moves.",
                TextSanitizer.Sanitize(controls.ActivateForResultAt!(IndexOf(controls, "How to play"))));
        }

        [Fact]
        public void RulesWithoutPages_SaySo()
        {
            ListSource controls = Controls();

            Assert.Equal("No instructions available.", controls.ActivateForResultAt!(IndexOf(controls, "How to play")));
        }

        /// <summary>Space on "Forfeit the game" runs the game's own forfeit, which asks to confirm.</summary>
        [Fact]
        public void ForfeitRunsTheGamesOwn()
        {
            ListSource controls = Controls();
            int forfeit = IndexOf(controls, "Forfeit the game");

            Assert.Null(controls.ActivateForResultAt!(forfeit));
            controls.ActivateAt(forfeit);
            Assert.Equal(1, _viewModel.Forfeits);
        }

        [Fact]
        public void WithoutAGame_TheControlsSaySo()
        {
            ListSource controls = BoardGameNarration.CreateSource(_viewModel, Log, NoGame());

            Assert.Equal(new[] { "No board game is running." }, Spoken(controls));
        }

        // ---- the dice after the turn, and the whole board ----

        /// <summary>After the turn text, a dice game speaks the dice once they are rolled; other games say nothing more.</summary>
        [Fact]
        public void AfterTheTurn_ADiceGameSpeaksTheRoll()
        {
            Assert.Null(BoardGameNarration.AnnounceBody(_viewModel, Log));

            _viewModel.IsGameUsingDice = true;
            Assert.Null(BoardGameNarration.AnnounceBody(_viewModel, Log));

            _viewModel.DiceResult = "3";
            Assert.Equal("Dice 3.", BoardGameNarration.AnnounceBody(_viewModel, Log));

            _viewModel.IsGameUsingDice = false;
            Assert.Null(BoardGameNarration.AnnounceBody(_viewModel, Log));
        }

        [Fact]
        public void PeriodReadsTheWholeBoard_RowByRow()
        {
            _board.Place(new FakePawn("mine"), mine: true, 0, 0);
            _board.Place(new FakePawn("theirs"), mine: false, 2, 2);

            Assert.Equal(
                "Row 1: A1 yours. Row 2: empty. Row 3: C3 theirs.",
                BoardGameNarration.Inspect(_viewModel, Log, Adapter()));
            Assert.Equal("No board found.", BoardGameNarration.Inspect(_viewModel, Log, NoGame()));
        }

        // ---- the screen ----

        /// <summary>
        /// The screen's name, what it announces on each turn, its keys, and the game's two move
        /// messages it mutes (their ids read from the game's files, v1.5.7), each read by the
        /// board game's own builders.
        /// </summary>
        [Fact]
        public void TheScreenNamesItself_ItsKeys_AndTheMessagesItMutes()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            ScreenDescriptor screen = registry.Find(BoardGameScreen)!;

            Assert.Equal("Board game", screen.ScreenName);
            Assert.Equal(new[] { "TurnOwnerText" }, screen.AnnounceProperties);
            Assert.Equal(new[] { "TurnOwnerText", "DiceResult" }, screen.ReannounceOnPropertyChange);
            Assert.Equal(ScreenNameSpeech.NotOnChanges, screen.ScreenNameSpeech);
            Assert.True(screen.IntroductionWaitsForContent);
            Assert.Equal(
                "Arrows move over the board, each square says what is on it. "
                    + "Space on your pawn selects it and names its moves, Space on one of those squares makes the move. "
                    + "Enter rolls the dice in dice games. Period reads the whole board, Home reads the status. "
                    + "Slash switches to the controls: dice, rules, forfeit. Escape forfeits the game.",
                screen.AttachHint);
            Assert.Equal(new[] { "str_boardgame_move_piece_player", "str_boardgame_move_piece_opponent" }, screen.MutedMessageTextIds);
            Assert.Equal(new Func<object, LogService, string?>(BoardGameNarration.AnnounceLead), screen.AnnounceLead);
            Assert.Equal(new Func<object, LogService, string?>(BoardGameNarration.AnnounceBody), screen.AnnounceBody);
            Assert.Equal(new Func<object, LogService, string?>(BoardGameNarration.Inspect), screen.ItemInspect);
            Assert.Equal(new Func<object, LogService, GridSource?>(BoardGameNarration.CreateGrid), screen.CustomGridSource);
            Assert.Equal(new Func<object, LogService, ListSource?>(BoardGameNarration.CreateSource), screen.CustomListSource);
        }

        /// <summary>The setting that says a move twice brings back the game's two messages and the fuller turn line.</summary>
        [Fact]
        public void WithTheRepeatSetting_TheScreenMutesNothing_AndRepeatsTheMove()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry, ModSettings.Parse("BoardGameRepeatsMoves=true\n"));
            ScreenDescriptor screen = registry.Find(BoardGameScreen)!;

            Assert.Empty(screen.MutedMessageTextIds);
            Assert.Equal(new Func<object, LogService, string?>(BoardGameNarration.AnnounceLeadRepeatingMoves), screen.AnnounceLead);
        }
    }
}

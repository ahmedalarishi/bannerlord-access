using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What the board game screen says beside the board itself (round 116): the controls behind
    /// Slash, the dice after the turn, the whole board on Period, and the screen's name, keys and
    /// muted messages. Every line is pinned over fakes held to the game's types. The board has
    /// been in the field since round 87. Since round 117 the controls follow the screen's column,
    /// the owner's answer to Q38; they are not yet confirmed by ear: B2, B3, B7 and B8 of
    /// docs/FIELD-TESTS-SCENES.md.
    /// </summary>
    public class BoardGameScreenTests : ScreenBuilderTests
    {
        private const string BoardGameScreen = "SandBox.ViewModelCollection.BoardGame.BoardGameVM";

        private readonly FakeBoard _board = new FakeBoard(3, 3);
        private readonly FakeBoardGameViewModel _viewModel = new FakeBoardGameViewModel();
        private readonly FakeBoardLogic _logic;

        public BoardGameScreenTests()
        {
            _logic = new FakeBoardLogic(_board);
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
        /// A game without dice: the screen's column (BoardGame prefab, game version 1.5.7), whose
        /// turn it is, then its two buttons, each in the game's words. The screen names neither
        /// the opponent nor the bet: Q38.
        /// </summary>
        [Fact]
        public void TheControlsReadTheTurn_HowToPlay_AndForfeit_InTheScreensWords()
        {
            ListSource controls = Controls();

            Assert.Equal(new[] { "Your Turn", "How to Play", "Forfeit" }, Spoken(controls));
            Assert.All(Enumerable.Range(0, controls.Count()), row => Assert.Same(_viewModel, controls.ItemAt!(row)));

            _viewModel.ForfeitText = "Abandonner";
            _viewModel.Instructions.InstructionsText = "Comment jouer";
            Assert.Equal(new[] { "Your Turn", "Comment jouer", "Abandonner" }, Spoken(controls));
        }

        /// <summary>
        /// The turn row follows the turn live. The game sets its text when the first turn begins
        /// (BoardGameVM.Activate), and the screen shows nothing there before it; nor does the list.
        /// </summary>
        [Fact]
        public void TheTurnRowFollowsTheTurn_AndIsLeftOutBeforeTheFirstTurn()
        {
            ListSource controls = Controls();

            _viewModel.TurnOwnerText = "Opponent's Turn";
            Assert.Equal("Opponent's Turn", controls.TextAt(0));

            _viewModel.TurnOwnerText = null;
            Assert.Equal(new[] { "How to Play", "Forfeit" }, Spoken(controls));

            _viewModel.TurnOwnerText = string.Empty;
            Assert.Equal(new[] { "How to Play", "Forfeit" }, Spoken(controls));
        }

        /// <summary>While the game sets the board up, the screen shows nothing of it, and the list adds no row: Q38.</summary>
        [Fact]
        public void ABoardBeingSetUpAddsNoRow_AsTheScreenShowsNone()
        {
            _board.IsReady = false;

            Assert.Equal(new[] { "Your Turn", "How to Play", "Forfeit" }, Spoken(Controls()));
        }

        /// <summary>
        /// Puluc, the one game with dice: the screen shows the roll in a box, "-" until the dice
        /// land, and under it Roll Dice, greyed out while the game allows no roll (its IsEnabled
        /// binds CanRoll). The list reads the two rows in that order; the button gives no reason
        /// when it is greyed out, so the row gives none either. Space rolls once: Q38.
        /// </summary>
        [Fact]
        public void InADiceGame_TheRollComesFirst_ThenRollDice_GreyedOutWhileNoRollIsAllowed()
        {
            _viewModel.BoardGameType = "Puluc";
            _viewModel.IsGameUsingDice = true;
            _viewModel.CanRoll = true;
            ListSource controls = Controls();

            Assert.Equal(new[] { "Your Turn", "Dice, not rolled", "Roll Dice", "How to Play", "Forfeit" }, Spoken(controls));
            Assert.False(controls.IsDisabledAt(2));
            Assert.Equal("Rolling.", controls.ActivateForResultAt!(2));
            Assert.Equal(1, _viewModel.Rolls);

            Assert.True(controls.IsDisabledAt(2));
            Assert.Null(controls.DisabledReasonAt!(2));
            Assert.False(controls.IsDisabledAt(1));

            _viewModel.DiceResult = "4";
            Assert.Equal("Dice 4", controls.TextAt(1));
        }

        /// <summary>
        /// How to Play, then each page of the rules as a row of its own below it, read with Up and
        /// Down: the page's title, its number as the window writes it (Q49), then its text. The
        /// owner's verdict on B8 in round 119, in place of the arrows that turned the page. Space on How to Play reads the rules window's title, the
        /// game's name with its words apart (BoardGame prefab, game version 1.5.7); Space on a page
        /// reads it again. The page the game's own window shows does not move.
        /// </summary>
        [Fact]
        public void HowToPlayIsFollowedByItsPages_EachARowOfItsOwn()
        {
            _viewModel.BoardGameType = "MuTorere";
            _viewModel.Instructions.InstructionList.Add(new FakeBoardGameInstruction(
                "Movement",
                "You can only move a pawn that has an opposing pawn next to it, to the center tile.\n"
                    + "Every pawn can freely be moved one tile along the outer edge.")
            {
                IsEnabled = true,
            });
            _viewModel.Instructions.InstructionList.Add(new FakeBoardGameInstruction(
                "Victory",
                "A player wins if his opponent has been blocked and can no longer make any moves."));
            ListSource controls = Controls();
            const string Movement = "Movement, 1 of 2. You can only move a pawn that has an opposing pawn next to it, "
                + "to the center tile. Every pawn can freely be moved one tile along the outer edge.";
            const string Victory = "Victory, 2 of 2. A player wins if his opponent has been blocked and can no longer make any moves.";

            Assert.Equal(new[] { "Your Turn", "How to Play", Movement, Victory, "Forfeit" }, Spoken(controls));
            int rules = IndexOf(controls, "How to Play");
            Assert.Equal("Mu Torere.", controls.ActivateForResultAt!(rules));
            Assert.Equal(Victory, TextSanitizer.Sanitize(controls.ActivateForResultAt!(rules + 2)));
            Assert.All(new[] { rules, rules + 1, rules + 2 }, row => Assert.Null(controls.AdjustAt!(row, 1)));
            Assert.True(_viewModel.Instructions.InstructionList[0].IsEnabled);
            Assert.False(_viewModel.Instructions.InstructionList[1].IsEnabled);
        }

        /// <summary>A page without a title reads its number, then its text.</summary>
        [Fact]
        public void APageWithoutATitleReadsItsNumberAndItsText()
        {
            _viewModel.Instructions.InstructionList.Add(new FakeBoardGameInstruction(" ", "Move a pawn.") { IsEnabled = true });

            Assert.Equal(new[] { "Your Turn", "How to Play", "1 of 1. Move a pawn.", "Forfeit" }, Spoken(Controls()));
        }

        /// <summary>
        /// Round 132: a page's title loses a full stop at its end, the game's own in Japanese and
        /// Chinese too, before its number follows. No title of the game ends in one (counted in its
        /// language files, v1.5.7); one is put after the game's own title here to hold the rule.
        /// The page's text keeps its own.
        /// </summary>
        [Fact]
        public void APagesTitleInChinese_LosesTheGamesOwnFullStop()
        {
            _viewModel.Instructions.InstructionList.Add(
                new FakeBoardGameInstruction(Movement + FullStop, OnlyToTheCenter + FullStop) { IsEnabled = true });

            Assert.Equal(
                new[] { "Your Turn", "How to Play", Movement + ", 1 of 1. " + OnlyToTheCenter + FullStop, "Forfeit" },
                Spoken(Controls()));
        }

        [Fact]
        public void RulesWithoutPages_SaySo()
        {
            ListSource controls = Controls();
            int rules = IndexOf(controls, "How to Play");

            Assert.Equal(new[] { "Your Turn", "How to Play", "Forfeit" }, Spoken(controls));
            Assert.Equal("Tablut. No instructions available.", controls.ActivateForResultAt!(rules));
        }

        /// <summary>Space on "Forfeit" runs the game's own forfeit, which asks to confirm.</summary>
        [Fact]
        public void ForfeitRunsTheGamesOwn()
        {
            ListSource controls = Controls();
            int forfeit = IndexOf(controls, "Forfeit");

            Assert.Null(controls.ActivateForResultAt!(forfeit));
            new ListNavigator(controls).Activate(forfeit);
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
            Assert.Equal(new Func<object, LogService, string?>(BoardGameNarration.AnnounceBody), screen.AnnounceBody);
        }

        /// <summary>
        /// The screen reads the board of the game's side that its registration is handed (round
        /// 142, step 8 of docs/PLAN-2026-12.md): a square, Period, the controls behind Slash, and
        /// the changes said before the turn, which leave out the move Space has just said.
        /// </summary>
        [Fact]
        public void TheScreenReadsTheBoardOfTheGamesSideItIsHanded()
        {
            FakePawn theirs = _board.Place(new FakePawn("theirs"), mine: false, 2, 2);
            ScreenDescriptor screen = ScreenWith(new ModSettings(), Adapter());
            GridSource grid = MyPawnAtA1WithAMoveToA2(screen);

            Assert.Equal("A1, your pawn, 1 move", grid.CellText(0, 0));
            Assert.Equal("Row 1: A1 yours. Row 2: empty. Row 3: C3 theirs.", screen.ItemInspect!(_viewModel, Log));
            Assert.Equal(new[] { "Your Turn", "How to Play", "Forfeit" }, Spoken(screen.CustomListSource!(_viewModel, Log)!));
            Assert.Null(screen.AnnounceLead!(_viewModel, Log));

            grid.ActivateCell(0, 0);
            Assert.Equal("Moved to A2.", grid.ActivateCell(0, 1));
            Assert.Null(screen.AnnounceLead!(_viewModel, Log));

            _board.MovePawnToTile(theirs, _board.TileAt(2, 1), instant: true, message: false);
            Assert.Equal("Opponent moved from C3 to C2.", screen.AnnounceLead!(_viewModel, Log));
        }

        /// <summary>The setting that says a move twice brings back the game's two messages and the fuller turn line.</summary>
        [Fact]
        public void WithTheRepeatSetting_TheScreenMutesNothing_AndRepeatsTheMove()
        {
            ScreenDescriptor screen = ScreenWith(ModSettings.Parse("BoardGameRepeatsMoves=true\n"), Adapter());
            GridSource grid = MyPawnAtA1WithAMoveToA2(screen);
            Assert.Null(screen.AnnounceLead!(_viewModel, Log));

            grid.ActivateCell(0, 0);
            grid.ActivateCell(0, 1);

            Assert.Empty(screen.MutedMessageTextIds);
            Assert.Equal("You moved from A1 to A2.", screen.AnnounceLead!(_viewModel, Log));
        }

        /// <summary>
        /// What the panel key says on the board and on its controls is the board's own, handed in
        /// with its grid (round 169).
        /// </summary>
        [Fact]
        public void TheBoardsGrid_HandsInWhatThePanelKeySaysOnEitherSide()
        {
            GridSource grid = ScreenWith(ModSettings.Parse(string.Empty), Adapter()).CustomGridSource!(_viewModel, Log)!;

            Assert.Equal("Board.", grid.Name);
            Assert.Equal("Controls. Down browses them.", grid.ListName);
        }

        /// <summary>Where no game stands behind the screens, the screen finds no board and asks the game nothing.</summary>
        [Fact]
        public void WithNoGameBehindIt_TheScreenFindsNoBoard()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            ScreenDescriptor screen = registry.Find(BoardGameScreen)!;
            GridSource grid = screen.CustomGridSource!(_viewModel, Log)!;

            Assert.Equal("No board found.", grid.CellText(0, 0));
            Assert.Equal("No board game is running.", grid.ActivateCell(0, 0));
            Assert.Equal("No board found.", screen.ItemInspect!(_viewModel, Log));
            Assert.Equal(new[] { "No board game is running." }, Spoken(screen.CustomListSource!(_viewModel, Log)!));
            Assert.Null(screen.AnnounceLead!(_viewModel, Log));
        }

        /// <summary>The board game screen as the registration builds it, with these settings and this side of the game behind it.</summary>
        private static ScreenDescriptor ScreenWith(ModSettings settings, IBoardGame game)
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry, settings, new FakeItemPopup(), new FakeSmithyGame(), game, new FakeNameDialog());
            return registry.Find(BoardGameScreen)!;
        }

        /// <summary>The player's pawn on A1 with one move, to A2; then the screen's board.</summary>
        private GridSource MyPawnAtA1WithAMoveToA2(ScreenDescriptor screen)
        {
            FakePawn mine = _board.Place(new FakePawn("mine"), mine: true, 0, 0);
            _board.Moves[mine] = new List<IFakeTile> { _board.TileAt(0, 1) };
            return screen.CustomGridSource!(_viewModel, Log)!;
        }
    }
}

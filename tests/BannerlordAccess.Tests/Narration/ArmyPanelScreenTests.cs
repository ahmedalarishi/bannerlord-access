using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The panel of the player's army on the campaign map (round 160, the owner's choice): its
    /// numbers with their breakdown, its parties with their popup, and the way to its management.
    /// It is a screen of the mod's own, as the list of the notices is. These tests run it through
    /// the mod's own key tables, over a stand-in for the game's panel.
    /// </summary>
    public class ArmyPanelScreenTests : ScreenBuilderTests
    {
        private const string TheHint = "Browse the army's numbers and parties. Right reads a number's breakdown. "
            + "Space opens a party's popup, which Left closes. Period reads more. Escape closes the panel.";

        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeArmyOverlay _game = new FakeArmyOverlay();
        private readonly FakeArmyPanel _army = new FakeArmyPanel();
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private readonly OwnScreenHotkeys _ownKeys;
        private readonly ArmyPanelScreen _screen;
        private string? _inTheWay;

        public ArmyPanelScreenTests()
        {
            _army.OnTheMap = _game;
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(ArmyPanelScreen).FullName!, ArmyPanelScreen.CreateDescriptor(new FakeGameTooltips()));
            registry.Register(typeof(AScreenOfTheGames).FullName!, new ScreenDescriptor("Army dispersed"));
            _coordinator = new NarrationCoordinator(_speech, registry, Log);
            _keys = KeyTables.Navigation(_coordinator, _input);
            _screen = new ArmyPanelScreen(
                _army,
                _speech,
                Log,
                _host,
                shown => _coordinator.OnMovieLoaded("ArmyPanel", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden),
                () => _inTheWay,
                () => _coordinator.IsOnTop(_screen!));
            _ownKeys = KeyTables.MapNotices(_input, _screen);
        }

        private sealed class AScreenOfTheGames
        {
        }

        /// <summary>One frame of the game: the screens' keys, then the panel's own.</summary>
        private void Frame()
        {
            _keys.Tick(1f / 60f);
            _ownKeys.Tick();
            _screen.Tick();
            _coordinator.Tick();
        }

        /// <summary>A key goes down in one frame and comes up in the next.</summary>
        private void Press(Key key)
        {
            _input.Press(key);
            Frame();
            _input.Press();
            Frame();
        }

        /// <summary>What a press says, from the key's own frame to the one after it is up.</summary>
        private List<string> SaidBy(Key key)
        {
            int before = _speech.Announced.Count;
            Press(key);
            Frame();
            return _speech.Announced.Skip(before).Select(line => line.Text).ToList();
        }

        /// <summary>The panel is up, and the cursor stands on its n-th row.</summary>
        private void OpenAt(int row)
        {
            Press(Key.Slash);
            Assert.True(_screen.IsOpen);
            GoTo(row);
        }

        private void GoTo(int row)
        {
            Press(Key.Home);
            for (int step = 0; step < row; step++)
            {
                Press(Key.Down);
            }
        }

        private string LastSpoken => _speech.Announced.Last().Text;

        // ---- opening and closing ----

        [Fact]
        public void ItOpensWithTheKeyboardToItself_AndNamesItselfAndItsKeys()
        {
            Press(Key.Slash);

            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);
            Assert.Equal("The army panel", _host.AskedFor);
            Assert.Equal(new[] { "Army panel. " + TheHint }, _speech.Announced.Select(line => line.Text));
        }

        [Fact]
        public void WithoutAnArmy_ItSaysSo_AndTakesNothing()
        {
            _army.OnTheMap = null;

            Press(Key.Slash);

            Assert.False(_screen.IsOpen);
            Assert.Equal(0, _host.Taken);
            Assert.Equal(new[] { "You are in no army." }, _speech.Announced.Select(line => line.Text));
        }

        [Fact]
        public void SomethingElseOfTheModsMayRefuseIt()
        {
            _inTheWay = "Close the options first.";

            Press(Key.Slash);

            Assert.False(_screen.IsOpen);
            Assert.Equal("Close the options first.", LastSpoken);
        }

        [Fact]
        public void EscapeClosesIt_AndTheKeyboardIsTheGamesAgain()
        {
            Press(Key.Slash);

            Assert.Equal(new[] { "Army panel closed." }, SaidBy(Key.Escape));

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.Equal(0, _game.Closings);
        }

        // ---- the rows ----

        /// <summary>In the screen's order, from the left. The screen has pictures; what the mouse shows over each names it.</summary>
        [Fact]
        public void ItReadsTheArmysNumbers_ThenItsParties_TheLeadersFirst()
        {
            Press(Key.Slash);

            Assert.Equal(new[] { "Cohesion: 64, 1 of 6" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Army's Food: 1250, 2 of 6" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Troops in Army: 812, 34 wounded, 3 of 6" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Derthert's Party, leader, 95, 4 of 6" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Ira's Party, 120, 5 of 6" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Aldric's Party, on the way, 64, 2 ships, part of your quest: Escort the Caravan, 6 of 6" }, SaidBy(Key.Down));
        }

        [Fact]
        public void LowCohesion_IsAWarning_AsTheBarsColorIs()
        {
            _game.Cohesion = 28;
            _game.IsCohesionWarningEnabled = true;
            OpenAt(1);

            Assert.Equal("Cohesion: 28, warning, 1 of 6", LastSpoken);
        }

        [Theory]
        [InlineData(1, "Cohesion: 64.37. Number of Parties: -1.5. Expected Change: -3.5")]
        [InlineData(2, "Army's Food: 1250.4. Expected Change: -32.5. Derthert's Party: 12. Average Days Until Food Runs Out: 9")]
        [InlineData(3, "Troops in Army. Infantry: 400, 20 wounded. Ranged: 412. Total: 846")]
        public void RightOnANumber_ReadsWhatTheMouseShowsOverIt(int row, string breakdown)
        {
            OpenAt(row);

            Assert.Equal(new[] { breakdown }, SaidBy(Key.Right));
            Assert.Empty(SaidBy(Key.Left));
            Assert.Equal(new[] { "No action here." }, SaidBy(Key.Space));
        }

        /// <summary>Round 164: Period reads more of a row here too, a number's breakdown and a party's tooltip.</summary>
        [Fact]
        public void Period_ReadsWhatTheMouseShowsOverAPartyAndANumber()
        {
            _game.Leader.Party = new FakePartyBase("The king's men");
            OpenAt(4);

            Assert.Equal(new[] { "The king's men (True, False)" }, SaidBy(Key.Period));
            Assert.True(_screen.IsOpen);

            GoTo(1);
            Assert.Equal(new[] { "Cohesion: 64.37. Number of Parties: -1.5. Expected Change: -3.5" }, SaidBy(Key.Period));
        }

        [Fact]
        public void TheNumbersAreReadAgainAtEachKey()
        {
            OpenAt(1);

            _game.Cohesion = 63;
            _game.ManCountText = "811";

            GoTo(1);
            Assert.Equal("Cohesion: 63, 1 of 6", LastSpoken);
            GoTo(3);
            Assert.Equal("Troops in Army: 811, 3 of 6", LastSpoken);
        }

        /// <summary>
        /// The game takes a party that left the army out of the panel's list as it happens
        /// (ArmyMenuOverlayVM.UpdateLists, read from the game's code, v1.5.7). The cursor stays on its
        /// party, and nobody is passed by (round 179).
        /// </summary>
        [Fact]
        public void APartyThatLeavesWhileThePanelIsRead_LeavesTheCursorOnItsRow()
        {
            var gudra = new FakePortrait(_game, "Gudra's Party", FakeArmyOverlay.OnTheMarch) { PartySizeLbl = "40" };
            _game.PartyList.Insert(1, gudra);
            _game.PartyList.Add(new FakePortrait(_game, "Bryna's Party", FakeArmyOverlay.OnTheMarch) { PartySizeLbl = "31" });
            OpenAt(6);
            Assert.Equal("Ira's Party, 120, 6 of 8", LastSpoken);

            _game.PartyList.Remove(gudra);

            Assert.Equal(new[] { "Aldric's Party, on the way, 64, 2 ships, part of your quest: Escort the Caravan, 6 of 7" }, SaidBy(Key.Down));
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            _game.LedByThePlayer();
            Press(Key.Slash);

            AssertEveryRowHasAnIdentityOfItsOwn(ArmyPanelScreen.CreateDescriptor(new FakeGameTooltips()).CustomListSource!(_screen, Log)!);
        }

        // ---- a party's popup ----

        [Fact]
        public void SpaceOnAParty_OpensItsPopupInThePanelsPlace_AndLeftClosesIt()
        {
            OpenAt(6);

            Assert.Equal(
                new[]
                {
                    "Aldric's Party. Following Derthert's Army. Food: 12. Speed: 4.50. View Distance: 9. "
                    + "Distance to Army Leader: 5 hours. Show in encyclopedia, 7 of 8",
                },
                SaidBy(Key.Space));
            Assert.True(_game.TimeHeld);
            Assert.Equal(new[] { "Distance to Army Leader: 5 hours, 6 of 8" }, SaidBy(Key.Up));

            Assert.Equal(new[] { "Aldric's Party, on the way, 64, 2 ships, part of your quest: Escort the Caravan, 6 of 6" }, SaidBy(Key.Left));
            Assert.False(_game.TimeHeld);
            Assert.True(_screen.IsOpen);
        }

        /// <summary>
        /// Round 163: the third party of an army stands sixth on the panel, and so does the first
        /// action of a popup with five lines. It is another row all the same, and is read.
        /// </summary>
        [Fact]
        public void WhereTheActionHasThePlaceThatThePartyHad_ItIsReadToo()
        {
            _game.Late.IsMergedWithArmy = true;
            _game.Late.LocationText = string.Empty;
            OpenAt(6);

            Assert.Equal(
                new[] { "Aldric's Party. Following Derthert's Army. Food: 12. Speed: 4.50. View Distance: 9. Show in encyclopedia, 6 of 7" },
                SaidBy(Key.Space));
        }

        /// <summary>The way back is to the party itself, wherever its row stands by then, and not to the place it had.</summary>
        [Fact]
        public void WhereTheListChangedUnderAPopup_LeftStillLeadsBackToItsParty()
        {
            OpenAt(5);
            Press(Key.Space);
            _game.PartyList.Remove(_game.Leader);

            Assert.Equal(new[] { "Ira's Party, 120, 4 of 5" }, SaidBy(Key.Left));
        }

        /// <summary>
        /// A party that is near has no line of how far it is. For one in a battle elsewhere the game
        /// has the words, and no distance (GameMenuPartyItemVM.UpdateLocationText, v1.5.7).
        /// </summary>
        [Theory]
        [InlineData("", "View Distance: 9. Donate Troops, 6 of 9")]
        [InlineData(" ", "View Distance: 9. Donate Troops, 6 of 9")]
        [InlineData("Distance :  (battle)", "View Distance: 9. Distance: (battle). Donate Troops, 7 of 10")]
        public void HowFarAPartyIs_IsReadWhereItsPopupShowsIt(string location, string end)
        {
            _game.Leader.LocationText = location;
            OpenAt(4);

            Assert.Equal(new[] { "Derthert's Party. Following Derthert's Army. Food: 12. Speed: 4.50. " + end }, SaidBy(Key.Space));
        }

        /// <summary>The game holds the time for a popup. Whatever closes the panel lets it go.</summary>
        [Fact]
        public void EscapeOnAPopup_ClosesThePanel_AndLeavesNothingOpen()
        {
            OpenAt(4);
            Press(Key.Space);
            Assert.True(_game.TimeHeld);

            Assert.Equal(new[] { "Army panel closed." }, SaidBy(Key.Escape));

            Assert.False(_screen.IsOpen);
            Assert.False(_game.TimeHeld);
            Assert.Empty(_game.Taken);
        }

        [Fact]
        public void WhereSomethingOfTheGamesComesUpOverAPopup_ItIsClosedToo()
        {
            OpenAt(4);
            Press(Key.Space);

            _coordinator.OnMovieLoaded("EscapeMenu", new AScreenOfTheGames(), () => true, () => true);
            Frame();

            Assert.False(_screen.IsOpen);
            Assert.False(_game.TimeHeld);
        }

        // ---- what a popup's action opens ----

        /// <summary>
        /// What a talk, a gift of troops or the encyclopedia opens lies over the map, so the panel
        /// closes first. The game runs each while the portrait's popup is open and holds the time,
        /// and lets it go as its last step: here too.
        /// </summary>
        [Theory]
        [InlineData(6, "DonateTroops")]
        [InlineData(7, "ConverseWithLeader")]
        [InlineData(8, "Encyclopedia")]
        public void AnActionThatOpensSomething_RunsOnceThePanelHasClosed(int row, string action)
        {
            var asItRan = new List<bool>();
            _game.AsItIsTaken = _ => asItRan.Add(_host.IsHeld || _screen.IsOpen);
            OpenAt(4);
            Press(Key.Space);
            GoTo(row);

            _input.Hold(Key.Space);
            _input.Press(Key.Space);
            Frame();
            _input.Press();
            Frame();
            Assert.True(_screen.IsOpen);
            Assert.Empty(_game.Taken);

            _input.LetGo(Key.Space);
            Frame();
            Assert.False(_screen.IsOpen);
            Assert.Equal(new[] { action + ": Derthert's Party, the time held" }, _game.Taken);
            Assert.Equal(new[] { false }, asItRan);
            Assert.False(_game.TimeHeld);
            Assert.Equal("Army panel closed.", LastSpoken);
        }

        /// <summary>The press itself says nothing: what comes up speaks for itself.</summary>
        [Fact]
        public void ThePressOnSuchAnAction_SaysOnlyThatThePanelCloses()
        {
            OpenAt(4);
            Press(Key.Space);
            GoTo(7);

            Assert.Equal(new[] { "Army panel closed." }, SaidBy(Key.Enter));

            Frame();
            Assert.Single(_game.Taken);
        }

        /// <summary>
        /// Ctrl plus Period opens the page of a person or a party on any screen's row. The game's
        /// encyclopedia lies over the map too, so here it waits for the panel to close.
        /// </summary>
        [Fact]
        public void CtrlPeriodOnAParty_OpensItsLeadersPage_OnceThePanelHasClosed()
        {
            var asItOpened = new List<bool>();
            _game.Leader.AsItsPageOpens = () => asItOpened.Add(_host.IsHeld || _screen.IsOpen);
            OpenAt(4);
            _input.Hold(Key.LeftControl);

            Assert.Equal(new[] { "Army panel closed." }, SaidBy(Key.Period));

            Assert.Equal(new[] { false }, asItOpened);
            Assert.Equal((0, 0), (_game.Openings, _game.Closings));
        }

        /// <summary>A party without a page: the panel closed for one, and none came (round 164).</summary>
        [Fact]
        public void CtrlPeriodOnAPartyWithoutAPage_SaysSo_AndThePanelStays()
        {
            int asked = 0;
            _game.Leader.EncyclopediaCursorEffect = null;
            _game.Leader.AsItsPageOpens = () => asked++;
            OpenAt(4);
            _input.Hold(Key.LeftControl);

            Assert.Equal(new[] { "No encyclopedia entry here." }, SaidBy(Key.Period));
            Assert.True(_screen.IsOpen);
            Assert.Equal(0, asked);
        }

        /// <summary>Between the press and the key's release something of the game's came up: nothing is opened into it.</summary>
        [Fact]
        public void WhereThePanelIsClosedForAnotherReason_TheActionDoesNotRun_AndTheNextPanelForgotIt()
        {
            OpenAt(4);
            Press(Key.Space);
            GoTo(7);
            _input.Hold(Key.Space);
            _input.Press(Key.Space);
            Frame();
            var pauseMenu = new AScreenOfTheGames();
            _coordinator.OnMovieLoaded("EscapeMenu", pauseMenu, () => true, () => true);
            _input.Press();
            Frame();
            Assert.False(_screen.IsOpen);

            _input.LetGo(Key.Space);
            Frame();
            _coordinator.OnMovieReleased(pauseMenu);
            Frame();
            OpenAt(1);
            Press(Key.Escape);

            Assert.Empty(_game.Taken);
            Assert.False(_game.TimeHeld);
        }

        [Fact]
        public void WhereTheGameFails_ThePlayerHearsIt_AndNoTimeStaysHeld()
        {
            _game.AsItIsTaken = _ => throw new InvalidOperationException("planted");
            OpenAt(4);
            Press(Key.Space);
            GoTo(7);

            Assert.Equal(new[] { "Army panel closed.", "That did not work." }, SaidBy(Key.Space));

            Assert.False(_game.TimeHeld);
            Assert.Contains("ExecuteAction", Assert.Single(TakeErrors()));
        }

        // ---- a party is dismissed ----

        /// <summary>
        /// The game says it in its message log. That line is heard whole, and then the row in the
        /// place of the one that went.
        /// </summary>
        [Fact]
        public void ADismissal_KeepsThePanelOpen_AndTheRowInThePartysPlaceIsSaidBehindTheGamesLine()
        {
            _game.LedByThePlayer();
            _game.AsItIsTaken = _ =>
            {
                _game.PartyList.Remove(_game.Leader);
                _coordinator.SayMessage("Derthert's Party has left Ira's Army.");
            };
            OpenAt(5);
            Assert.Equal("Derthert's Party, 95, 5 of 7", LastSpoken);
            Press(Key.Space);
            Assert.EndsWith("Dismiss from Army, 6 of 10", LastSpoken, StringComparison.Ordinal);
            int before = _speech.Announced.Count;
            int cutOff = _speech.StopCalls;

            Press(Key.Space);

            Assert.Equal(cutOff + 1, _speech.StopCalls);
            Assert.Equal(
                new[]
                {
                    ("Derthert's Party has left Ira's Army.", AnnouncementPriority.Normal),
                    ("Aldric's Party, on the way, 64, 2 ships, part of your quest: Escort the Caravan, 5 of 6", AnnouncementPriority.High),
                },
                _speech.Announced.Skip(before));
            Assert.Equal(new[] { "ArmyDismiss: Derthert's Party, the time held" }, _game.Taken);
            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);
            Assert.False(_game.TimeHeld);
        }

        [Fact]
        public void WhereTheDismissalFails_ThePlayerHearsIt_AndThePartyIsStillThere()
        {
            _game.LedByThePlayer();
            _game.AsItIsTaken = _ => throw new InvalidOperationException("planted");
            OpenAt(5);
            Press(Key.Space);

            Assert.Equal(new[] { "That did not work. Derthert's Party, 95, 5 of 7" }, SaidBy(Key.Space));

            Assert.False(_game.TimeHeld);
            Assert.Contains("ExecuteAction", Assert.Single(TakeErrors()));
        }

        /// <summary>Where it stood last in a list of parties alone, the cursor goes to the row that is last now.</summary>
        [Fact]
        public void WhereNoRowIsLeftInThePartysPlace_TheLastOneIsSaid()
        {
            _game.LedByThePlayer();
            _game.AsItIsTaken = _ =>
            {
                _game.PartyList.Remove(_game.Late);
                _game.IsPlayerArmyLeader = false;
            };
            OpenAt(6);
            Press(Key.Space);

            Assert.Equal(new[] { "Derthert's Party, 95, 5 of 5" }, SaidBy(Key.Space));
        }

        /// <summary>The game keeps a party in the army where it cannot dismiss it, and says why on the button.</summary>
        [Fact]
        public void AGreyDismissal_SaysTheGamesReason()
        {
            _game.LedByThePlayer();
            const string Reason = "You cannot perform this action while you are in an encounter";
            _game.Late.Actions[0] = new FakePopupAction("Dismiss from Army", enabled: false, hint: Reason, identifier: "ArmyDismiss");
            OpenAt(6);
            Press(Key.Space);

            Assert.Equal(new[] { "Dismiss from Army, disabled: " + Reason }, SaidBy(Key.Space));

            Assert.Empty(_game.Taken);
            Assert.True(_game.TimeHeld);
        }

        /// <summary>
        /// The army of two ends with the dismissal: the game takes its panel off the map and brings
        /// up a menu. The mod's panel goes too, without cutting off what is being said.
        /// </summary>
        [Fact]
        public void WhereTheArmyEnds_ThePanelCloses()
        {
            _game.LedByThePlayer();
            _game.AsItIsTaken = _ => _army.OnTheMap = null;
            OpenAt(5);
            Press(Key.Space);

            Press(Key.Space);

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
            Assert.False(_game.TimeHeld);
            Assert.Equal(("Army panel closed.", AnnouncementPriority.Normal), _speech.Announced.Last());
        }

        /// <summary>The panel of another army is another panel, and its rows are not these.</summary>
        [Fact]
        public void WhereTheMapHasAnotherPanel_ThisOneCloses()
        {
            OpenAt(4);
            Press(Key.Space);

            _army.OnTheMap = new FakeArmyOverlay();
            Frame();

            Assert.False(_screen.IsOpen);
            Assert.False(_game.TimeHeld);
        }

        // ---- the army's management ----

        [Fact]
        public void WhoLeadsTheArmy_OpensItsManagementFromTheLastRow_OnceThePanelHasClosed()
        {
            var asItRan = new List<bool>();
            _game.LedByThePlayer().AsItIsTaken = _ => asItRan.Add(_host.IsHeld);
            Press(Key.Slash);

            Assert.Equal(new[] { "Army Management, 7 of 7" }, SaidBy(Key.End));
            Assert.Equal(new[] { "Army panel closed." }, SaidBy(Key.Space));

            Assert.Equal(new[] { "The army's management" }, _game.Taken);
            Assert.Equal(new[] { false }, asItRan);
        }

        [Fact]
        public void AGreyManagement_SaysTheGamesReason()
        {
            const string Reason = "You cannot manage your army while in battle";
            _game.LedByThePlayer();
            _game.CanManageArmy = false;
            _game.ManageArmyHint.HintText = Reason;
            Press(Key.Slash);

            Assert.Equal(new[] { $"Army Management, disabled: {Reason}, 7 of 7" }, SaidBy(Key.End));
            Assert.Equal(new[] { "Army Management, disabled: " + Reason }, SaidBy(Key.Space));
            Assert.True(_screen.IsOpen);
            Assert.Empty(_game.Taken);
        }
    }
}

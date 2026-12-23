using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The game puts one menu in the place of another, in the same view model: at a choice of the
    /// player's, as from a town into its keep, and by itself, as when a garrison sallies out against
    /// the besiegers (GameMenuVM.Refresh and EncounterGameMenuBehavior, read from the game's code,
    /// v1.5.7). The cursor then stands on the new menu's text, where Space presses nothing (round
    /// 163). "Surrender." is the encounter's fourth option, "Siege engines" stands fourth in the
    /// siege's menu, and the game asks nothing before a surrender.
    /// </summary>
    public class MenuTurnsIntoAnotherTests : ScreenBuilderTests
    {
        private const string Screen = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM";
        private const string Encountered = "You have encountered the Garrison of Vostrum.";

        private readonly FakeGameMenuVM _menu = new FakeGameMenuVM();
        private readonly Talk _talk = new Talk();
        private int _enginesOpened;

        /// <summary>A talk that comes up over the menu, with whoever attacks the camp.</summary>
        private sealed class Talk
        {
        }

        private ScreenInPlay Open()
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(
                registry, new ModSettings(), noGame, noGame, noGame, noGame,
                siegeEngines: new FurtherList(() => "Siege engines", () => _enginesOpened++));
            var others = new ScreenDescriptorRegistry();
            others.Register(typeof(Talk).FullName!, new ScreenDescriptor("Conversation"));
            return new ScreenInPlay(registry.Find(Screen)!, _menu, Log, others);
        }

        /// <summary>The game puts a menu in place, with the text that it writes a frame later.</summary>
        private void Put(string id, string text, bool waits, params string[] options)
        {
            _menu.MenuId = id;
            _menu.MenuContext.GameMenu.IsWaitActive = waits;
            _menu.ItemList.Clear();
            _menu.ItemList.AddRange(options.Select(option => new FakeGameMenuItemVM(option)));
            _menu.ContextText = text;
        }

        private ScreenInPlay TheSiegesMenu()
        {
            Put(FakeWaitMenu.Siege, "You are besieging Vostrum.", waits: true, "Lead an assault", "Send troops", "Leave");
            ScreenInPlay play = Open();
            Assert.Equal(new[] { "Siege engines, 4 of 4" }, play.SaidAt(Key.End));
            return play;
        }

        private void TheGarrisonSalliesOut() =>
            Put("encounter", Encountered, waits: false, "Attack!", "Send troops.", "Try to get away.", "Surrender.");

        private void AssertNothingWasPressed()
        {
            Assert.Equal(0, _enginesOpened);
            Assert.All(_menu.ItemList, option => Assert.Equal(0, option.Runs));
        }

        [Fact]
        public void ASpaceMeantForTheEngines_ComesRightBehindTheChange_AndPressesNothing()
        {
            ScreenInPlay play = TheSiegesMenu();
            TheGarrisonSalliesOut();

            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
            AssertNothingWasPressed();
        }

        /// <summary>The new menu's words name no option, so none is under the cursor.</summary>
        [Fact]
        public void OnceTheNewMenuWasSaid_SpacePressesNothing_UntilAnArrowHasNamedAnOption()
        {
            ScreenInPlay play = TheSiegesMenu();
            TheGarrisonSalliesOut();
            Assert.StartsWith(Encountered, Assert.Single(play.Said(() => play.Report("ContextText"))));

            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
            AssertNothingWasPressed();

            Assert.Equal(new[] { "Attack! 1 of 4" }, play.SaidAt(Key.Down));
            play.SaidAt(Key.Space);
            Assert.Equal(1, _menu.ItemList[0].Runs);
        }

        /// <summary>A party that comes to the town's help: a menu without an option, the talk over it, and behind the talk the encounter.</summary>
        [Fact]
        public void BehindATalkThatCameOverTheMenu_SpacePressesNothing()
        {
            ScreenInPlay play = TheSiegesMenu();
            Put("encounter_meeting", string.Empty, waits: false);
            play.Said(() => play.Report("ContextText"));
            play.Keys.OnMovieLoaded("the talk", _talk);
            TheGarrisonSalliesOut();
            play.Report("ContextText");

            Assert.Equal(new[] { Encountered }, play.Said(() => play.Keys.OnMovieReleased(_talk)));
            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
            AssertNothingWasPressed();
        }

        /// <summary>From the town into its keep, and back: each menu is browsed from its first option. In a session's log it was the fifth of ten.</summary>
        [Fact]
        public void AMenuThatThePlayerWentTo_IsBrowsedFromItsFirstOption()
        {
            void Town() => Put("town", "You have arrived at Vostrum.", waits: false, "Trade", "Enter smithy", "Go to the keep", "Leave");
            Town();
            _menu.ItemList[2].WhenRun = () => Put("town_keep", "You are in the keep.", waits: false, "Walk around", "Manage garrison", "Stash", "Back");
            ScreenInPlay play = Open();
            play.SaidAt(Key.End);
            play.SaidAt(Key.Up);
            play.SaidAt(Key.Space);
            Assert.Equal("town_keep", _menu.MenuId);

            Assert.Equal(new[] { "Walk around, 1 of 4" }, play.SaidAt(Key.Down));

            play.SaidAt(Key.End);
            _menu.ItemList[3].WhenRun = Town;
            play.SaidAt(Key.Space);
            Assert.Equal(new[] { "Trade, 1 of 4" }, play.SaidAt(Key.Down));
        }

        /// <summary>
        /// The game fills the same menu anew as well, also by itself (SiegeEventCampaignBehavior). The
        /// cursor stays with its option, wherever that one stands by then, and goes to none in its
        /// place. An option can have other words while its wait runs (GameMenuItemVM.IsWaitActive).
        /// </summary>
        [Fact]
        public void WhereTheGameFillsTheSameMenuAnew_TheCursorStaysWithItsOption()
        {
            ScreenInPlay play = TheSiegesMenu();
            Assert.Equal(new[] { "Leave, 3 of 4" }, play.SaidAt(Key.Up));

            _menu.ItemList.Insert(0, new FakeGameMenuItemVM("Request a parley"));
            _menu.ItemList[3].Item = "Leave the siege";
            Assert.Equal(new[] { "Leave the siege, 4 of 5" }, play.Said(play.Keys.ReadCurrent));

            _menu.ItemList.RemoveAt(3);
            Assert.Empty(play.SaidAt(Key.Space));
            AssertNothingWasPressed();
        }

        /// <summary>The game takes the rows of its menus from a pool: the object that was one option's row is another's later (GameMenuVM.Refresh).</summary>
        [Fact]
        public void ARowThatTheGameUsesAgain_IsNotTakenForTheOldOption()
        {
            ScreenInPlay play = TheSiegesMenu();
            play.SaidAt(Key.Up);
            _menu.MenuContext.GameMenu.IsWaitActive = false;
            _menu.ItemList[2].GameMenuOption = new FakeGameMenuOption();
            _menu.ItemList[2].Item = "Surrender.";

            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
            AssertNothingWasPressed();
        }

        /// <summary>One option can have a row for each of several people, those whom the player can ask to meet: there the row goes by its person.</summary>
        [Fact]
        public void AnOptionWithARowForEachPerson_IsToldByThePerson()
        {
            Put("request_meeting", "Whom do you want to meet?", waits: false, "Rhagaea", "Garios", "Lucon", "Back");
            var meet = new FakeGameMenuOption { IsRepeatable = true };
            _menu.ItemList.Take(3).ToList().ForEach(row => row.GameMenuOption = meet);
            ScreenInPlay play = Open();
            play.SaidAt(Key.End);
            Assert.Equal(new[] { "Lucon, 3 of 4" }, play.SaidAt(Key.Up));

            _menu.ItemList.RemoveAt(0);
            Assert.Equal(new[] { "Lucon, 2 of 3" }, play.Said(play.Keys.ReadCurrent));

            _menu.ItemList.RemoveAt(1);
            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
            AssertNothingWasPressed();
        }
    }
}

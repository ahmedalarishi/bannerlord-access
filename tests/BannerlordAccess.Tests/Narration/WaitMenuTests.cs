using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The game menu while it waits (round 152, the owner's notes on captivity). Captivity's wait
    /// has no option. The game runs time in it and reads its own time keys there, Space among
    /// them (GameMenu.StartWait, MapScreen.BeforeTick, read from the game's code, v1.5.7). So
    /// Space there is the game's alone, and the map's keys that only read reach under the menu.
    /// </summary>
    public class WaitMenuTests : ScreenBuilderTests
    {
        private const string Screen = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM";
        private const string TimeAndMap = "Space pauses or runs time. The brackets, M and Period read the map around you.";
        private const string Browse = "Up and down browse options, Space selects.";
        private const string OtherTimeKeys = "1 pauses time, 2 and 3 run it.";

        private readonly FakeGameMenuVM _menu = new FakeGameMenuVM();
        private readonly FakePlayerSiege _siege = new FakePlayerSiege();

        /// <summary>The list of the siege's engines, as the menu knows it: its name while there is something to choose, and what opens it.</summary>
        private string? _engines;
        private int _enginesOpened;
        private readonly Panel _panel = new Panel();
        private readonly Cover _cover = new Cover();

        /// <summary>The panel the game shows beside the menu, as far as the keys see it: a side panel with a row.</summary>
        private sealed class Panel
        {
        }

        /// <summary>A screen that comes up over the menu.</summary>
        private sealed class Cover
        {
        }

        private ScreenInPlay Open()
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(
                registry, new ModSettings(), noGame, noGame, noGame, noGame, readSiege: _siege.Read,
                siegeEngines: new FurtherList(() => _engines, () => _enginesOpened++));
            var others = new ScreenDescriptorRegistry();
            others.Register(
                typeof(Panel).FullName!,
                new ScreenDescriptor("Encounter panel") { SidePanelOf = "Menu", CustomListSource = (_, _) => OneRow("Attackers") });
            others.Register(typeof(Cover).FullName!, new ScreenDescriptor("Inquiry") { CustomListSource = (_, _) => OneRow("Yes") });
            return new ScreenInPlay(registry.Find(Screen)!, _menu, Log, others);
        }

        private static ListSource OneRow(string text) => new ListSource(
            count: () => 1,
            textAt: _ => text,
            isDisabledAt: _ => false,
            isHiddenAt: _ => false,
            activateAt: _ => { });

        private ScreenInPlay Captive()
        {
            _menu.ContextText = "You are taken captive by Deserters.";
            _menu.MenuContext.GameMenu.IsWaitActive = true;
            return Open();
        }

        [Fact]
        public void Captivity_OpensWithItsText_AndTheKeysThatWorkThere()
        {
            ScreenInPlay play = Captive();

            Assert.Equal($"You are taken captive by Deserters. {TimeAndMap}", Assert.Single(play.Opening));
        }

        [Fact]
        public void Space_InAWaitWithNothingToChoose_IsTheGamesTimeKeyAlone()
        {
            ScreenInPlay play = Captive();

            Assert.Empty(play.SaidAt(Key.Space));
        }

        [Fact]
        public void Space_InAMenuWithNothingToChooseThatDoesNotWait_StillSaysSo()
        {
            _menu.ContextText = "You are taken captive by Deserters.";
            ScreenInPlay play = Open();

            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
        }

        [Fact]
        public void TheMapsKeys_ReachUnderAWaitWithNothingToChoose_AndNoFurther()
        {
            ScreenInPlay play = Captive();
            Assert.Equal(MapKeysReach.TimeAndLook, play.Keys.MapKeysReach);

            _menu.ItemList.Add(new FakeGameMenuItemVM("Accept the offer."));
            Assert.Equal(MapKeysReach.Nothing, play.Keys.MapKeysReach);

            _menu.ItemList.Clear();
            _menu.MenuContext.GameMenu.IsWaitActive = false;
            Assert.Equal(MapKeysReach.Nothing, play.Keys.MapKeysReach);
        }

        // ---- a wait with something to choose (round 158, the owner's report from a siege) ----

        /// <summary>The siege's menu: a wait with options, one of them switched off, and the encounter panel beside it.</summary>
        private ScreenInPlay Siege()
        {
            _menu.MenuId = FakeWaitMenu.Siege;
            _menu.ContextText = "You are besieging Vostrum.";
            _menu.MenuContext.GameMenu.IsWaitActive = true;
            var assault = new FakeGameMenuItemVM("Lead an assault") { IsEnabled = false };
            assault.ItemHint.HintText = "You need to wait for the siege equipment to be prepared.";
            _menu.ItemList.Add(assault);
            _menu.ItemList.Add(new FakeGameMenuItemVM("Request a parley"));
            return Open();
        }

        [Fact]
        public void AWaitWithOptions_OpensWithItsText_AndNamesTheTimeKeysThatAreNoOptions()
        {
            Assert.Equal($"You are besieging Vostrum. {Browse} {OtherTimeKeys}", Assert.Single(Siege().Opening));
        }

        /// <summary>
        /// The map draws the camp as a bar with the title "Building Siege Camp", and no menu
        /// writes it. The siege menu's text ends with it, read anew each time the text is read. A
        /// bar that moves says nothing by itself.
        /// </summary>
        [Fact]
        public void TheSiegesText_EndsWithHowFarTheCampIs_AsItIsThen()
        {
            _siege.CampIsAt(0.4f);
            ScreenInPlay play = Siege();
            Assert.Equal($"You are besieging Vostrum. Building Siege Camp: 40%. {Browse} {OtherTimeKeys}", Assert.Single(play.Opening));

            Assert.Empty(play.Said(() => _siege.CampIsAt(0.55f)));
            Assert.Equal(new[] { "You are besieging Vostrum. Building Siege Camp: 55%." }, play.SaidAt(Key.Home));

            _menu.ContextText = "You are besieging Vostrum with the army.";
            Assert.Equal(
                new[] { "You are besieging Vostrum with the army. Building Siege Camp: 55%." },
                play.Said(() => play.Report("ContextText")));
        }

        /// <summary>Once the camp is ready the bar goes.</summary>
        [Fact]
        public void OnceTheCampIsReady_TheSiegesTextSaysNothingOfIt()
        {
            _siege.CampIsAt(0.9f);
            ScreenInPlay play = Siege();
            _siege.CampIsAt(1f);

            Assert.Equal(new[] { "You are besieging Vostrum." }, play.SaidAt(Key.Home));
        }

        /// <summary>The besieged are never shown the camp, and see the same menu.</summary>
        [Fact]
        public void TheBesieged_HearNothingOfTheCamp()
        {
            _siege.IsBesieged();

            Assert.Equal(new[] { "You are besieging Vostrum." }, Siege().SaidAt(Key.Home));
        }

        /// <summary>Another menu that comes up during the siege, such as an encounter's, has a text of its own.</summary>
        [Fact]
        public void AnotherMenuDuringTheSiege_SaysNothingOfTheCamp()
        {
            _siege.CampIsAt(0.4f);
            ScreenInPlay play = Siege();
            _menu.MenuId = "encounter";
            _menu.ContextText = "You have encountered a band of looters.";

            Assert.Equal(new[] { "You have encountered a band of looters." }, play.SaidAt(Key.Home));
        }

        /// <summary>The menu loads before its text (round 91), and the camp alone is no text of it: what opens the menu waits for that.</summary>
        [Fact]
        public void TheCampAlone_DoesNotOpenTheMenu()
        {
            _siege.CampIsAt(0f);
            _menu.MenuId = FakeWaitMenu.Siege;
            _menu.MenuContext.GameMenu.IsWaitActive = true;
            _menu.ItemList.Add(new FakeGameMenuItemVM("Leave"));
            ScreenInPlay play = Open();
            Assert.Empty(play.Opening);

            _menu.ContextText = "You are besieging Vostrum.";
            Assert.Equal(
                new[] { $"You are besieging Vostrum. Building Siege Camp: 0%. {Browse} {OtherTimeKeys}" },
                play.Said(() => play.Report("ContextText")));
        }

        /// <summary>A read that fails costs the camp's part and nothing else, and the log names it.</summary>
        [Fact]
        public void WhereTheCampCannotBeRead_TheTextStands()
        {
            _siege.Fails = true;

            Assert.Equal(new[] { "You are besieging Vostrum." }, Siege().SaidAt(Key.Home));
            Assert.NotEmpty(TakeErrors().Concat(TakeWarnings()));
        }

        /// <summary>Round 155's rule holds: a menu that changes in place into a wait says the keys that changed.</summary>
        [Fact]
        public void AMenuThatTurnsIntoAWait_SaysTheTimeKeysBehindItsText()
        {
            _menu.ContextText = "You have arrived at Vostrum.";
            _menu.ItemList.Add(new FakeGameMenuItemVM("Wait here for some time"));
            ScreenInPlay play = Open();

            _menu.MenuContext.GameMenu.IsWaitActive = true;
            _menu.ItemList.Clear();
            _menu.ItemList.Add(new FakeGameMenuItemVM("Stop waiting"));
            _menu.ContextText = "You are waiting in Vostrum.";

            Assert.Equal(new[] { $"You are waiting in Vostrum. {OtherTimeKeys}" }, play.Said(() => play.Report("ContextText")));
        }

        [Fact]
        public void Space_OnTheTextOfAWaitWithOptions_IsTheGamesTimeKeyAlone()
        {
            ScreenInPlay play = Siege();

            Assert.Empty(play.SaidAt(Key.Space));
            Assert.Equal(TimeKeysReach.Alone, play.Keys.TimeKeysReach);
        }

        [Fact]
        public void Space_OnTheTextOfAMenuThatDoesNotWait_StillSaysThatNothingIsFocused()
        {
            ScreenInPlay play = Siege();
            _menu.MenuContext.GameMenu.IsWaitActive = false;

            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
            Assert.Equal(TimeKeysReach.Nothing, play.Keys.TimeKeysReach);
        }

        /// <summary>An option the game has switched off says why, as ever. Space is the row's there and not the game's.</summary>
        [Fact]
        public void OnARowOfAWait_SpaceIsTheRowsKey()
        {
            ScreenInPlay play = Siege();
            play.SaidAt(Key.Down);

            Assert.Equal(TimeKeysReach.BesideARow, play.Keys.TimeKeysReach);
            Assert.Equal(
                new[] { "Lead an assault, disabled: You need to wait for the siege equipment to be prepared" },
                play.SaidAt(Key.Space));

            play.SaidAt(Key.Home);
            Assert.Equal(TimeKeysReach.Alone, play.Keys.TimeKeysReach);
        }

        /// <summary>
        /// The owner's choice (round 163): the siege's menu has one more row, behind the game's own,
        /// and Space on it opens the list of the siege's engines. It is a row like the others, so
        /// Space is the row's there and not the game's.
        /// </summary>
        [Fact]
        public void TheSiegesMenu_HasARowForItsEngines_BehindTheGames()
        {
            _engines = "Siege engines";
            ScreenInPlay play = Siege();

            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Request a parley, 2 of 3" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { "Siege engines, 3 of 3" }, play.SaidAt(Key.Down));
            Assert.Equal(TimeKeysReach.BesideARow, play.Keys.TimeKeysReach);

            play.SaidAt(Key.Space);
            Assert.Equal(1, _enginesOpened);
        }

        /// <summary>The game's view of the siege comes a moment after its menu, and goes before it: the row does as well.</summary>
        [Fact]
        public void WhileThereIsNothingToChoose_TheSiegesMenuHasTheGamesRowsAlone()
        {
            ScreenInPlay play = Siege();
            Assert.Equal(new[] { "Request a parley, 2 of 2" }, play.SaidAt(Key.End));

            _engines = "Siege engines";
            Assert.Equal(new[] { "Siege engines, 3 of 3" }, play.SaidAt(Key.Down));

            _engines = null;
            Assert.Equal(new[] { "Request a parley, 2 of 2" }, play.SaidAt(Key.Up));
        }

        /// <summary>The row is the mod's own, and there is nothing to read of it. It was silent, below options that say so (round 164).</summary>
        [Fact]
        public void PeriodOnTheEnginesRow_SaysThatThereIsNoMore_AsOnAnOptionWithoutATooltip()
        {
            _engines = "Siege engines";
            ScreenInPlay play = Siege();

            Assert.Equal(new[] { "Siege engines, 3 of 3" }, play.SaidAt(Key.End));
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
            Assert.Equal(new[] { "Request a parley, 2 of 3" }, play.SaidAt(Key.Up));
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
        }

        /// <summary>Another menu during the siege, such as an assault's encounter, has no such row.</summary>
        [Fact]
        public void AnotherMenuDuringTheSiege_HasNoRowForTheEngines()
        {
            _engines = "Siege engines";
            ScreenInPlay play = Siege();
            _menu.MenuId = "encounter";

            Assert.Equal(new[] { "Request a parley, 2 of 2" }, play.SaidAt(Key.End));
        }

        /// <summary>The map's other keys stay away from a wait with something to choose, as before.</summary>
        [Fact]
        public void UnderAWaitWithOptions_OnlyTheTimeKeysReach()
        {
            ScreenInPlay play = Siege();

            Assert.Equal(MapKeysReach.Nothing, play.Keys.MapKeysReach);
        }

        [Fact]
        public void UnderAWaitWithNothingToChoose_TheTimeKeysAreTheGamesAlone()
        {
            Assert.Equal(TimeKeysReach.Alone, Captive().Keys.TimeKeysReach);
        }

        /// <summary>
        /// The panel beside the wait: the keyboard is the map's there as well, so the game takes
        /// its time keys, and Space on a row of the panel is the row's, as on an option. On the
        /// panel's own text, and in one that is empty, Space is the game's alone.
        /// </summary>
        [Fact]
        public void InThePanelBesideAWait_TheTimeKeysReachToo()
        {
            ScreenInPlay play = Siege();
            play.Keys.OnMovieLoaded("the panel", _panel);
            play.SaidAt(Key.Slash);

            Assert.Equal(TimeKeysReach.Alone, play.Keys.TimeKeysReach);
            Assert.Empty(play.SaidAt(Key.Space));

            play.SaidAt(Key.Down);
            Assert.Equal(TimeKeysReach.BesideARow, play.Keys.TimeKeysReach);

            _menu.MenuContext.GameMenu.IsWaitActive = false;
            Assert.Equal(TimeKeysReach.Nothing, play.Keys.TimeKeysReach);
        }

        /// <summary>A screen that covers the wait has the keyboard, whatever waits behind it.</summary>
        [Fact]
        public void UnderAScreenThatCoversTheWait_NoTimeKeyReaches()
        {
            ScreenInPlay play = Siege();
            play.Keys.OnMovieLoaded("a screen over it", _cover);

            Assert.Equal(TimeKeysReach.Nothing, play.Keys.TimeKeysReach);
            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
        }

        [Fact]
        public void ANewDayInTheWait_IsReadWithoutTheHint()
        {
            ScreenInPlay play = Captive();
            _menu.ContextText = "You've been held prisoner for 1 day by Deserters.";

            Assert.Equal(
                new[] { "You've been held prisoner for 1 day by Deserters." },
                play.Said(() => play.Report("ContextText")));
        }

        /// <summary>
        /// The ransom offer comes in place of the wait (GameMenu.SwitchToMenu keeps the view model,
        /// read from the game's code, v1.5.7). Its options are filled before its text
        /// (GameMenuVM.Refresh), so the text that changes finds them there.
        /// </summary>
        [Fact]
        public void AWaitThatTurnsIntoAMenuWithOptions_SaysItsText_ThenThatTheyAreThere()
        {
            ScreenInPlay play = Captive();
            _menu.MenuContext.GameMenu.IsWaitActive = false;
            _menu.ItemList.Add(new FakeGameMenuItemVM("Accept the offer."));
            _menu.ItemList.Add(new FakeGameMenuItemVM("Refuse him, wait for a better offer."));
            _menu.ContextText = "One of your captors proposes to free you. You decide to...";

            Assert.Equal(
                new[] { $"One of your captors proposes to free you. You decide to... {Browse}" },
                play.Said(() => play.Report("ContextText")));
        }

        /// <summary>Round 153: the map's keys that the hint names under the wait are the player's.</summary>
        [Fact]
        public void TheMapsKeysTheHintNames_AreThePlayers()
        {
            var keys = new KeyBindings(KeyActions.All);
            keys.Choose(keys.Choices.With(MapActions.Spot.Slots[0], KeyChord.Ctrl(Key.F10)));
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame, keys: keys);
            _menu.ContextText = "You are taken captive by Deserters.";
            _menu.MenuContext.GameMenu.IsWaitActive = true;

            var play = new ScreenInPlay(registry.Find(Screen)!, _menu, Log);

            Assert.Equal(
                "You are taken captive by Deserters. Space pauses or runs time. Next destination: right bracket. Previous destination: left bracket. "
                + "Repeat the destination: M. Details: Ctrl plus F10.",
                Assert.Single(play.Opening));
        }
    }
}

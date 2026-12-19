using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using BannerlordAccess.Services;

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

        private readonly FakeGameMenuVM _menu = new FakeGameMenuVM();

        private ScreenInPlay Open()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return new ScreenInPlay(registry.Find(Screen)!, _menu, Log);
        }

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

        [Fact]
        public void AMenuThatChangesInPlace_WithOptionsBeforeAndAfter_KeepsItsHintToItself()
        {
            _menu.TitleText = "Town Center";
            _menu.ContextText = "You have arrived at Lycaron.";
            _menu.ItemList.Add(new FakeGameMenuItemVM("Go to the backstreet"));
            ScreenInPlay play = Open();
            _menu.TitleText = "Backstreet";
            _menu.ContextText = "You are in the backstreets.";
            _menu.ItemList.Add(new FakeGameMenuItemVM("Back to town center", leaves: true));

            Assert.Equal(
                new[] { "Backstreet. You are in the backstreets." },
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
                + "Repeat the destination: M. Details of the spot: Ctrl plus F10.",
                Assert.Single(play.Opening));
        }
    }
}

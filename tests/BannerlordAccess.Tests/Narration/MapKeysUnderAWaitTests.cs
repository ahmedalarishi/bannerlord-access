using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The keys that a prisoner's wait and the map both have (round 158): the screen's own and the
    /// map's are asked in the same frame. The menu has no row there, so the screen's Period and
    /// Ctrl plus Period say nothing, and its Home rests. The map's answer is the only one.
    /// </summary>
    public class MapKeysUnderAWaitTests : ScreenBuilderTests
    {
        private ScreenInPlay Captive()
        {
            var menu = new FakeGameMenuVM { ContextText = "You are taken captive by Deserters." };
            menu.MenuContext.GameMenu.IsWaitActive = true;
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            var play = new ScreenInPlay(
                registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM")!, menu, Log);

            Assert.Equal(MapKeysReach.TimeAndLook, play.Keys.MapKeysReach);
            return play;
        }

        [Fact]
        public void TheScreensOwnPeriodKeys_SayNothingWhereTheMenuHasNoRow()
        {
            ScreenInPlay play = Captive();

            Assert.Empty(play.SaidAt(Key.Period));
            Assert.Empty(play.SaidAt(Key.Period, Key.LeftControl));
        }

        /// <summary>By the owner's word of round 152 Home is the map's there, and says why the camera stays (MapLookupHotkeys). Up and End read the menu's text.</summary>
        [Fact]
        public void TheScreensOwnHome_RestsWhereTheMapsHomeAnswers_AndUpAndEndReadTheText()
        {
            ScreenInPlay play = Captive();

            Assert.Empty(play.SaidAt(Key.Home));
            Assert.Equal(play.Opening, play.SaidAt(Key.Up));
            Assert.Equal(play.Opening, play.SaidAt(Key.End));
        }

        /// <summary>A player can give the way back to their party another key (round 153). Then Home is the screen's alone, there as everywhere.</summary>
        [Fact]
        public void WhereThePlayerMovedTheMapsKey_HomeReadsTheTextAgain()
        {
            ScreenInPlay play = Captive();
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(MapActions.BackToParty.Slots[0], Key.F10));

            Assert.Equal(play.Opening, play.Said(() => Press(Key.Home)));
            Assert.Empty(play.Said(() => Press(Key.F10)));

            void Press(Key key)
            {
                var keyboard = new FakeInputSource();
                keyboard.Press(key);
                KeyTables.Navigation(play.Keys, keyboard, bindings, new KeyModes()).Tick(1f / 60f);
            }
        }
    }
}

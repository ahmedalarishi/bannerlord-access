using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Period and Ctrl plus Period under a prisoner's wait (round 158): the screen's own keys and
    /// the map's are both asked in the same frame. The menu has no row there, so the screen's say
    /// nothing, and the map's answer is the only one.
    /// </summary>
    public class MapKeysUnderAWaitTests : ScreenBuilderTests
    {
        [Fact]
        public void TheScreensOwnPeriodKeys_SayNothingWhereTheMenuHasNoRow()
        {
            var menu = new FakeGameMenuVM { ContextText = "You are taken captive by Deserters." };
            menu.MenuContext.GameMenu.IsWaitActive = true;
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            var play = new ScreenInPlay(
                registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM")!, menu, Log);

            Assert.Equal(MapKeysReach.TimeAndLook, play.Keys.MapKeysReach);
            Assert.Empty(play.SaidAt(Key.Period));
            Assert.Empty(play.SaidAt(Key.Period, Key.LeftControl));
        }
    }
}

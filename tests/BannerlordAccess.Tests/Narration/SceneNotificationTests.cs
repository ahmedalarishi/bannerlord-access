using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The story's full-screen notice as it comes up in play: it speaks when the game shows it,
    /// and once.
    /// </summary>
    public class SceneNotificationTests : ScreenBuilderTests
    {
        private const string Founded = "On the first day of Autumn, 1084, Furenhard declared the creation of a new realm.";

        /// <summary>
        /// Round 154, from the owner's log: a new realm's notice was said twice, the second time
        /// a second and a half after the first. The game shows the notice with its words
        /// (SceneNotificationVM.SetData), and its picture is ready later: the screen's scene
        /// widget writes IsReady back when its scene has loaded (SceneWidget.OnLateUpdate, read
        /// from the game's code, v1.5.7). The words were there from the start, over the black
        /// that the picture fades in from (SceneNotification.xml), and they did not change.
        /// </summary>
        [Fact]
        public void TheNoticeIsSaidAsItIsShown_AndNotAgainWhenItsPictureIsReady()
        {
            var notice = new FakeSceneNotification();
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            var play = new ScreenInPlay(
                registry.Find("TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM")!, notice, Log);
            Assert.Empty(play.Opening);
            notice.Tell = property => play.Report(property);

            Assert.Equal(
                new[] { $"Notice. {Founded} Press Enter to continue." },
                play.Said(() => notice.ComesUp(new FakeSceneNotification.Words { Title = Founded })));

            notice.IsReady = true;
            Assert.Empty(play.Said(() => play.Report("IsReady")));
        }
    }
}

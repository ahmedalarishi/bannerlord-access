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

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM")]
        private sealed class FakeSceneNotification
        {
            public bool IsShown { get; set; }

            public bool IsReady { get; set; }

            public string TitleText { get; set; } = string.Empty;

            public string AffirmativeDescription { get; set; } = string.Empty;

            public string CancelDescription { get; set; } = string.Empty;

            public void ExecuteClose()
            {
            }
        }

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

            notice.TitleText = Founded;
            Assert.Empty(play.Said(() => play.Report("TitleText")));
            notice.IsShown = true;
            Assert.Equal(new[] { $"Notice. {Founded} Press Enter to continue." }, play.Said(() => play.Report("IsShown")));

            notice.IsReady = true;
            Assert.Empty(play.Said(() => play.Report("IsReady")));
        }
    }
}

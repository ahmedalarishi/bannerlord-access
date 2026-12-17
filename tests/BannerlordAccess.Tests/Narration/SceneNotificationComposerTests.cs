using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A shown scene notification freezes the map until dismissed, so it must never be
    /// silent — the met-a-notable type carries no TitleText (found in the field:
    /// an invisible modal until a mouse click). The composer reads whatever texts the
    /// active type has and falls back to a generic line.
    /// </summary>
    public class SceneNotificationComposerTests
    {
        private sealed class FakeSceneNotification
        {
            public bool IsShown { get; set; }

            public string TitleText { get; set; } = string.Empty;

            public string AffirmativeDescription { get; set; } = string.Empty;

            public string CancelDescription { get; set; } = string.Empty;
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

        [Fact]
        public void HiddenNotification_ComposesNothing()
        {
            var vm = new FakeSceneNotification { IsShown = false, TitleText = "You have met Leutros." };

            Assert.Null(KnownScreens.ComposeSceneNotification(vm, _log));
        }

        [Fact]
        public void TitledNotification_SpeaksTheTitle()
        {
            var vm = new FakeSceneNotification { IsShown = true, TitleText = "You have met Leutros." };

            Assert.Equal(
                "Notice. You have met Leutros. Press Enter to continue.",
                KnownScreens.ComposeSceneNotification(vm, _log));
        }

        [Fact]
        public void ATitleThatAsks_KeepsItsMark_AndGetsNoPeriodBehindIt()
        {
            var vm = new FakeSceneNotification { IsShown = true, TitleText = "Will you follow them?" };

            Assert.Equal(
                "Notice. Will you follow them? Press Enter to continue.",
                KnownScreens.ComposeSceneNotification(vm, _log));
        }

        [Fact]
        public void TitlelessNotification_FallsBackToItsOtherTexts()
        {
            var vm = new FakeSceneNotification
            {
                IsShown = true,
                AffirmativeDescription = "You gained knowledge about the dey Gunric.",
            };

            Assert.Equal(
                "Notice. You gained knowledge about the dey Gunric. Press Enter to continue.",
                KnownScreens.ComposeSceneNotification(vm, _log));
        }

        /// <summary>
        /// Round 132: the game's Japanese ends the notice in its own full stop, which goes as a
        /// period does before the next sentence. The full stop inside the notice stays.
        /// </summary>
        [Fact]
        public void ANoticeInJapanese_LosesTheGamesOwnFullStopAtItsEnd()
        {
            var vm = new FakeSceneNotification { IsShown = true, TitleText = FoundTheArtifact + FullStop };

            Assert.Equal(
                "Notice. " + FoundTheArtifact + ". Press Enter to continue.",
                KnownScreens.ComposeSceneNotification(vm, _log));
        }

        [Fact]
        public void TextlessNotification_StillAnnouncesItself()
        {
            var vm = new FakeSceneNotification { IsShown = true };

            Assert.Equal(
                "Notice. Press Enter to continue.",
                KnownScreens.ComposeSceneNotification(vm, _log));
        }
    }
}

using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The campaign's quick-information banners (movie 'GameNotificationUI'): "you have
    /// met X", quest outcomes, towns falling — transient center-screen news the field
    /// rounds proved carries real information. The host seeds a literal "NULL"
    /// placeholder item at construction (decompile-verified), which must never speak.
    /// </summary>
    public class GameNotificationComposerTests
    {
        private sealed class FakeNotificationItem
        {
            public string GameNotificationText { get; set; } = string.Empty;

            public string CharacterNameText { get; set; } = string.Empty;
        }

        private sealed class FakeNotificationHost
        {
            public bool GotNotification { get; set; }

            public FakeNotificationItem CurrentNotification { get; set; } = new FakeNotificationItem();
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

        [Fact]
        public void NoActiveNotification_ComposesNothing()
        {
            var host = new FakeNotificationHost
            {
                GotNotification = false,
                CurrentNotification = { GameNotificationText = "Stale text" },
            };

            Assert.Null(KnownScreens.ComposeGameNotification(host, _log));
        }

        [Fact]
        public void TheConstructorPlaceholder_NeverSpeaks()
        {
            var host = new FakeNotificationHost
            {
                GotNotification = true,
                CurrentNotification = { GameNotificationText = "NULL" },
            };

            Assert.Null(KnownScreens.ComposeGameNotification(host, _log));
        }

        [Fact]
        public void ANewsBanner_SpeaksItsText()
        {
            var host = new FakeNotificationHost
            {
                GotNotification = true,
                CurrentNotification = { GameNotificationText = "Onira has fallen to the Southern Empire." },
            };

            Assert.Equal(
                "Onira has fallen to the Southern Empire.",
                KnownScreens.ComposeGameNotification(host, _log));
        }

        [Fact]
        public void AnAnnouncedBanner_LeadsWithTheSpeaker()
        {
            var host = new FakeNotificationHost
            {
                GotNotification = true,
                CurrentNotification =
                {
                    GameNotificationText = "You have met Ellea the Wanderer.",
                    CharacterNameText = "Ellea",
                },
            };

            Assert.Equal(
                "Ellea: You have met Ellea the Wanderer.",
                KnownScreens.ComposeGameNotification(host, _log));
        }
    }
}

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
        [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.GameNotificationItemVM")]
        private sealed class FakeNotificationItem
        {
            public string GameNotificationText { get; set; } = string.Empty;

            public string CharacterNameText { get; set; } = string.Empty;
        }

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.GameNotificationVM")]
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
                    GameNotificationText = "Let us ride to Pravend before the snows.",
                    CharacterNameText = "Ellea",
                },
            };

            Assert.Equal(
                "Ellea: Let us ride to Pravend before the snows.",
                KnownScreens.ComposeGameNotification(host, _log));
        }

        /// <summary>
        /// Round 150, from the owner's log: a relation's news said the person twice, the
        /// portrait's name and then the game's text, which names them too. Where the text names
        /// the person as a whole word, the portrait's name is left out; a name inside a longer
        /// word is no mention, and neither is a common word that is spelled as the name is.
        /// </summary>
        [Theory]
        [InlineData("Ellea", "Your relation is increased by 7 to 8 with Ellea.", "Your relation is increased by 7 to 8 with Ellea.")]
        [InlineData("Ellea", "You have met Ellea the Wanderer.", "You have met Ellea the Wanderer.")]
        [InlineData("Ellea", "Ellea's party has joined your army.", "Ellea's party has joined your army.")]
        [InlineData("Ira", "Iravan has fallen to the Aserai.", "Ira: Iravan has fallen to the Aserai.")]
        [InlineData("Grace", "We are out of the king's grace.", "Grace: We are out of the king's grace.")]
        public void ABannerThatNamesThePerson_SaysTheNameOnce(string person, string text, string spoken)
        {
            var host = new FakeNotificationHost
            {
                GotNotification = true,
                CurrentNotification = { GameNotificationText = text, CharacterNameText = person },
            };

            Assert.Equal(spoken, KnownScreens.ComposeGameNotification(host, _log));
        }
    }
}

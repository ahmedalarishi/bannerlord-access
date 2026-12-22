using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// A notice as it comes (round 158): in the log always, and spoken where no other line tells it.
    /// </summary>
    public class MapNoticeAnnouncerTests
    {
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly MapNoticeAnnouncer _announcer;

        public MapNoticeAnnouncerTests()
        {
            _announcer = new MapNoticeAnnouncer(_speech, new LogService(_sink));
        }

        private string Logged => Assert.Single(_sink.Entries).Message;

        /// <summary>
        /// No other line tells it, so nothing but a key may cut it off: a warning, an enemy that
        /// comes into sight, cuts off lines of the message log (AnnouncementPriority.Normal).
        /// </summary>
        [Fact]
        public void ANoticeThatNothingElseTells_IsSaidInItsTurnAndCutOffByNoWarning()
        {
            _announcer.Came(new MapNotice("PeaceOfferMapNotification", "Peace Offer", "A courier has arrived."), fromALoad: false);

            (string text, AnnouncementPriority priority) = Assert.Single(_speech.Announced);
            Assert.Equal("Peace Offer. A courier has arrived.", text);
            Assert.Equal(AnnouncementPriority.High, priority);
            Assert.Equal("Map notice [PeaceOfferMapNotification]: Peace Offer. A courier has arrived.", Logged);
        }

        [Fact]
        public void ANoticeThatAnotherLineTells_IsInTheLogWithTheReason()
        {
            _announcer.Came(new MapNotice("WarMapNotification", "Declaration of War", "War was declared."), fromALoad: false);

            Assert.Empty(_speech.Announced);
            Assert.Equal(
                "Map notice [WarMapNotification]: Declaration of War. War was declared. Not said: the message log has every declaration of war.",
                Logged);
        }

        /// <summary>After a load the notices stand as before: they are no news, and the player hears how many there are.</summary>
        [Fact]
        public void ANoticeThatALoadPutsUpAgain_IsNotSaid()
        {
            _announcer.Came(new MapNotice("PeaceOfferMapNotification", "Peace Offer", "A courier has arrived."), fromALoad: true);

            Assert.Empty(_speech.Announced);
            Assert.Equal("Map notice, put up again by the load [PeaceOfferMapNotification]: Peace Offer. A courier has arrived.", Logged);
        }

        /// <summary>In its turn behind the map's first line, which comes in the same frame.</summary>
        [Fact]
        public void AfterALoad_OneLineSaysHowManyStand()
        {
            var onTheMap = new FakeMapNotices();
            onTheMap.Add("PeaceOfferMapNotification", "Peace Offer", "A courier has arrived.");
            var keys = new KeyBindings(KeyActions.All);

            _announcer.SayHowMany(onTheMap, keys, isInAnArmy: false);
            onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            _announcer.SayHowMany(onTheMap, keys, isInAnArmy: false);

            Assert.Equal(
                new[] { ("1 notice. Slash opens it.", AnnouncementPriority.High), ("2 notices. Slash opens them.", AnnouncementPriority.High) },
                _speech.Announced);
        }

        [Fact]
        public void AfterALoadInAnArmy_TheLineNamesTheArmyToo()
        {
            var onTheMap = new FakeMapNotices();
            onTheMap.Add("PeaceOfferMapNotification", "Peace Offer", "A courier has arrived.");

            _announcer.SayHowMany(onTheMap, new KeyBindings(KeyActions.All), isInAnArmy: true);

            Assert.Equal(new[] { ("1 notice. Slash opens it or the army.", AnnouncementPriority.High) }, _speech.Announced);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WithNoneOnTheMap_NothingIsSaid(bool theyCanBeRead)
        {
            _announcer.SayHowMany(new FakeMapNotices { CanBeRead = theyCanBeRead }, new KeyBindings(KeyActions.All), isInAnArmy: false);

            Assert.Empty(_speech.Announced);
        }

        [Fact]
        public void AKindTheTableDoesNotKnow_IsSaid_AndTheLogSaysSo()
        {
            _announcer.Came(new MapNotice("SomethingNewMapNotification", "Something", "It came."), fromALoad: false);

            Assert.Equal("Something. It came.", Assert.Single(_speech.Announced).Text);
            Assert.Equal(
                "Map notice [SomethingNewMapNotification]: Something. It came. Said: the mod's table does not know this kind.",
                Logged);
        }
    }
}

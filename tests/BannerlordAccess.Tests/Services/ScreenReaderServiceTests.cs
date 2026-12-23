using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    public class ScreenReaderServiceTests
    {
        private readonly FakeSpeechProvider _provider = new FakeSpeechProvider();
        private readonly FakeLogSink _log = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();

        private ScreenReaderService CreateService()
        {
            var logService = new LogService(_log);
            var controller = new SpeechController(_provider, _clock, logService);
            controller.Initialize();
            var scheduler = new NarrationScheduler(_clock, TimeSpan.FromMilliseconds(500));
            return new ScreenReaderService(controller, scheduler, logService);
        }

        [Fact]
        public void Announce_SanitizesBeforeSpeaking()
        {
            var service = CreateService();
            service.Announce("<span>Campaign</span>");
            Assert.Equal("Campaign", _provider.Spoken[0].Text);
        }

        [Fact]
        public void Announce_TextThatSanitizesToEmpty_IsNotSpoken()
        {
            var service = CreateService();
            service.Announce("<img src=\"divider\"/>");
            Assert.Empty(_provider.Spoken);
        }

        [Fact]
        public void Announce_DuplicateWithinWindow_SpeaksOnce()
        {
            var service = CreateService();
            service.Announce("Campaign");
            service.Announce("Campaign");
            Assert.Single(_provider.Spoken);
        }

        /// <summary>
        /// Round 162: what was cut off may not have been heard. The same words right after are no
        /// repeat then, as where two quick presses bring the same line of the game's.
        /// </summary>
        [Fact]
        public void TheSameWordsAfterAStop_AreSaidAgain()
        {
            var service = CreateService();
            service.Announce("You have no influence left.");
            service.Stop();
            service.Announce("You have no influence left.");
            service.Announce("You have no influence left.");

            Assert.Equal(2, _provider.Spoken.Count);
            Assert.Equal(1, _provider.SilenceCalls);
        }

        /// <summary>Round 158: the log tells a warning that waited from one that cut in.</summary>
        [Fact]
        public void AWarningBehindAnAnswer_IsHandedOver_AndTheLogSaysThatItWaits()
        {
            var service = CreateService();
            service.Announce("Poros, southeast, about 9 hours away.", AnnouncementPriority.Interrupt);
            service.Announce("Hostile Looters in sight.", AnnouncementPriority.Warning);

            Assert.Equal(("Hostile Looters in sight.", false), _provider.Spoken[1]);
            Assert.Contains(_log.Entries, entry => entry.Message == "Spoke [Warning]: Hostile Looters in sight.");
            Assert.Single(_log.Entries, entry => entry.Message.Contains("waits"));

            _clock.Advance(TimeSpan.FromMinutes(1));
            service.Announce("Hostile Looters in sight.", AnnouncementPriority.Warning);

            Assert.Equal(("Hostile Looters in sight.", true), _provider.Spoken[2]);
            Assert.Single(_log.Entries, entry => entry.Message.Contains("waits"));
        }

        /// <summary>
        /// Round 162: a line that comes as a key is let go can tell by the count that another key has
        /// just been answered. A repeat of the last line answers a key too. What waits is no answer, and
        /// neither is what is not said at all.
        /// </summary>
        [Fact]
        public void TheAnswersToKeysAreCounted_AndNothingElse()
        {
            var service = CreateService();
            foreach (AnnouncementPriority waits in new[] { AnnouncementPriority.High, AnnouncementPriority.Normal, AnnouncementPriority.Again, AnnouncementPriority.Warning })
            {
                service.Announce("Poros besieged.", waits);
            }

            service.Announce("<img src=\"divider\"/>", AnnouncementPriority.Interrupt);
            service.Stop();
            Assert.Equal(0, service.Answers);

            service.Announce("Paused.", AnnouncementPriority.Interrupt);
            service.Announce("Paused.", AnnouncementPriority.Interrupt);
            Assert.Equal(2, service.Answers);
            service.RepeatLast();
            Assert.Equal(3, service.Answers);
        }

        [Fact]
        public void Announce_DedupComparesSanitizedText()
        {
            var service = CreateService();
            service.Announce("Campaign");
            service.Announce("<b>Campaign</b>");
            Assert.Single(_provider.Spoken);
        }
    }
}

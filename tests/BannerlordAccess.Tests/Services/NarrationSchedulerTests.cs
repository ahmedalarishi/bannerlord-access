using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    public class NarrationSchedulerTests
    {
        private readonly FakeClock _clock = new FakeClock();

        private NarrationScheduler CreateScheduler()
        {
            return new NarrationScheduler(_clock, dedupWindow: TimeSpan.FromMilliseconds(500));
        }

        [Fact]
        public void FirstAnnouncement_IsAllowed()
        {
            var scheduler = CreateScheduler();
            Assert.True(scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal));
        }

        [Fact]
        public void IdenticalText_WithinDedupWindow_IsSuppressed()
        {
            var scheduler = CreateScheduler();
            scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal);
            _clock.Advance(TimeSpan.FromMilliseconds(100));
            Assert.False(scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal));
        }

        [Fact]
        public void IdenticalText_AfterDedupWindow_IsAllowed()
        {
            var scheduler = CreateScheduler();
            scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal);
            _clock.Advance(TimeSpan.FromMilliseconds(600));
            Assert.True(scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal));
        }

        [Fact]
        public void DifferentText_WithinWindow_IsAllowed()
        {
            var scheduler = CreateScheduler();
            scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal);
            Assert.True(scheduler.ShouldAnnounce("Custom Battle", AnnouncementPriority.Normal));
        }

        [Fact]
        public void InterruptPriority_BypassesDedup()
        {
            var scheduler = CreateScheduler();
            scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal);
            Assert.True(scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Interrupt));
        }

        /// <summary>Round 149: what a held key cut off is said again, however short a while ago it was.</summary>
        [Fact]
        public void ALineThatIsSaidAgain_BypassesDedup()
        {
            var scheduler = CreateScheduler();
            scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal);
            Assert.True(scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Again));
            Assert.False(scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.High));
        }

        /// <summary>Round 158: two bands of the same name that come into sight one after the other are two.</summary>
        [Fact]
        public void AWarning_BypassesDedup()
        {
            var scheduler = CreateScheduler();
            scheduler.ShouldAnnounce("Hostile Looters in sight.", AnnouncementPriority.Warning);
            Assert.True(scheduler.ShouldAnnounce("Hostile Looters in sight.", AnnouncementPriority.Warning));
        }

        [Fact]
        public void Reset_ClearsDedupMemory()
        {
            var scheduler = CreateScheduler();
            scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal);
            scheduler.Reset();
            Assert.True(scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal));
        }

        [Fact]
        public void SuppressedAnnouncement_DoesNotExtendTheWindow()
        {
            var scheduler = CreateScheduler();
            scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal);
            _clock.Advance(TimeSpan.FromMilliseconds(400));
            scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal); // suppressed
            _clock.Advance(TimeSpan.FromMilliseconds(200)); // 600ms since the announcement that actually spoke
            Assert.True(scheduler.ShouldAnnounce("Campaign", AnnouncementPriority.Normal));
        }
    }
}

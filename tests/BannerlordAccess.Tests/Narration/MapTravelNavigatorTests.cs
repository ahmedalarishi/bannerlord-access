using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    public class MapTravelNavigatorTests
    {
        private sealed class FakeTravelProvider : IMapTravelProvider
        {
            public readonly List<MapDestination> Destinations = new List<MapDestination>();
            public MapPartyState? Party = new MapPartyState(0f, 0f, speedPerHour: 10f, isTimePaused: false);
            public readonly List<string> TravelRequests = new List<string>();
            public bool TravelSucceeds = true;
            public int StopCalls;
            public bool ThrowOnCollect;

            public MapPartyState? ReadParty() => Party;

            public void CollectDestinations(List<MapDestination> into)
            {
                if (ThrowOnCollect)
                {
                    throw new System.InvalidOperationException("boom");
                }

                into.AddRange(Destinations);
            }

            public bool TryTravelTo(string destinationId)
            {
                TravelRequests.Add(destinationId);
                return TravelSucceeds;
            }

            public void Stop() => StopCalls++;
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeTravelProvider _provider = new FakeTravelProvider();

        private MapTravelNavigator CreateNavigator()
        {
            return new MapTravelNavigator(_reader, _provider, new LogService(_logSink));
        }

        private void AddTowns()
        {
            // Party at origin: Poros 20 north (2h at speed 10), Ortysia 50 east (5h).
            _provider.Destinations.Add(new MapDestination("poros", "Poros", 0f, 20f, MapDestinationCategories.Towns));
            _provider.Destinations.Add(new MapDestination("ortysia", "Ortysia", 50f, 0f, MapDestinationCategories.Towns));
        }

        [Fact]
        public void FirstCycleSelectsNearestDestination()
        {
            AddTowns();
            CreateNavigator().CycleNext();

            var announcement = Assert.Single(_reader.Announced);
            Assert.Equal("Poros, north, about 2 hours away, 1 of 2.", announcement.Text);
            Assert.Equal(AnnouncementPriority.Interrupt, announcement.Priority);
        }

        [Fact]
        public void CycleWrapsWithinTheCategory()
        {
            AddTowns();
            var navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.CycleNext();
            navigator.CycleNext();

            Assert.Equal("Ortysia, east, about 5 hours away, 2 of 2.", _reader.Announced[1].Text);
            Assert.StartsWith("Poros", _reader.Announced[2].Text);
        }

        [Fact]
        public void CategoriesFollowFixedRankAndAnnounceCounts()
        {
            AddTowns();
            _provider.Destinations.Add(new MapDestination("v1", "Aegosca", 0f, 5f, MapDestinationCategories.Villages));
            var navigator = CreateNavigator();

            navigator.CycleCategoryNext();
            Assert.Equal("Villages: 1 destination.", _reader.Announced.Last().Text);

            navigator.CycleCategoryNext(); // wraps back to Towns
            Assert.Equal("Towns: 2 destinations.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void NewCategoriesRankAfterParties_HideoutsThenQuestTargets()
        {
            AddTowns();
            _provider.Destinations.Add(new MapDestination("p1", "Raiders", 1f, 1f, MapDestinationCategories.Parties));
            _provider.Destinations.Add(new MapDestination(
                "h1", "Radagos' Hideout", 2f, 2f, MapDestinationCategories.Hideouts));
            _provider.Destinations.Add(new MapDestination(
                "quest:h1", "Radagos' Hideout", 2f, 2f, MapDestinationCategories.QuestTargets,
                "Find the Hideout of Radagos' Gang"));
            var navigator = CreateNavigator();

            navigator.CycleCategoryNext();
            Assert.Equal("Parties: 1 destination.", _reader.Announced.Last().Text);
            navigator.CycleCategoryNext();
            Assert.Equal("Hideouts: 1 destination.", _reader.Announced.Last().Text);
            navigator.CycleCategoryNext();
            Assert.Equal("Quest targets: 1 destination.", _reader.Announced.Last().Text);
            navigator.CycleCategoryNext(); // wraps back to Towns
            Assert.Equal("Towns: 2 destinations.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void QuestTargetAnnouncementIncludesTheQuestName()
        {
            _provider.Destinations.Add(new MapDestination(
                "quest:hideout_1", "Radagos' Hideout", 0f, 20f, MapDestinationCategories.QuestTargets,
                "Find the Hideout of Radagos' Gang"));
            CreateNavigator().CycleNext();

            Assert.Equal(
                "Radagos' Hideout, north, about 2 hours away, for Find the Hideout of Radagos' Gang, 1 of 1.",
                _reader.Announced.Last().Text);
        }

        [Fact]
        public void AnnounceCurrentReReadsLiveState()
        {
            AddTowns();
            var navigator = CreateNavigator();
            navigator.CycleNext(); // Poros at 20 north

            _provider.Party = new MapPartyState(0f, 10f, 10f, isTimePaused: false);
            navigator.AnnounceCurrent();

            Assert.Equal("Poros, north, about 1 hour away, 1 of 2.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TravelRequiresASelection()
        {
            AddTowns();
            CreateNavigator().TravelToSelected();

            Assert.Equal("No destination selected.", Assert.Single(_reader.Announced).Text);
            Assert.Empty(_provider.TravelRequests);
        }

        [Fact]
        public void TravelIssuesTheGameCommandAndAnnounces()
        {
            AddTowns();
            _provider.Party = new MapPartyState(0f, 0f, 10f, isTimePaused: true);
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.TravelToSelected();

            Assert.Equal("poros", Assert.Single(_provider.TravelRequests));
            Assert.Equal(
                "Traveling to Poros, about 2 hours away. Time is paused, press Space to start.",
                _reader.Announced.Last().Text);
        }

        [Fact]
        public void RefusedTravelIsAnnouncedHonestly()
        {
            AddTowns();
            _provider.TravelSucceeds = false;
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.TravelToSelected();

            Assert.Equal("Cannot travel there.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void StopAnnouncesHolding()
        {
            CreateNavigator().StopParty();
            Assert.Equal(1, _provider.StopCalls);
            Assert.Equal("Holding position.", Assert.Single(_reader.Announced).Text);
        }

        [Fact]
        public void EmptyCatalogAndMissingPartyAreHonest()
        {
            CreateNavigator().CycleNext();
            Assert.Equal("No destinations.", _reader.Announced.Last().Text);

            _provider.Party = null;
            CreateNavigator().CycleNext();
            Assert.Equal("Travel unavailable.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TravelDuringForcedMovementTellsTheTruth()
        {
            // Post-battle escape: the game accepts move commands and overrides them every
            // tick. Claiming "Traveling to X" would be a lie.
            AddTowns();
            _provider.Party = new MapPartyState(0f, 0f, 10f, isTimePaused: false, isTimeLocked: false,
                isMovementForced: true);
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.TravelToSelected();

            Assert.Equal(
                "Your party is not under your control right now. Try again when it moves freely.",
                _reader.Announced.Last().Text);
        }

        [Fact]
        public void TimeStateDuringForcedMovementSaysCannotPause()
        {
            _provider.Party = new MapPartyState(0f, 0f, 10f, isTimePaused: false, isTimeLocked: false,
                isMovementForced: true);
            CreateNavigator().AnnounceTimeState();

            Assert.Equal(
                "Time flowing. It cannot be paused right now.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TimeStateAnnouncesPausedFlowingAndLocked()
        {
            var navigator = CreateNavigator();

            _provider.Party = new MapPartyState(0f, 0f, 10f, isTimePaused: true);
            navigator.AnnounceTimeState();
            Assert.Equal("Paused.", _reader.Announced.Last().Text);

            _provider.Party = new MapPartyState(0f, 0f, 10f, isTimePaused: false);
            navigator.AnnounceTimeState();
            Assert.Equal("Time flowing.", _reader.Announced.Last().Text);

            _provider.Party = new MapPartyState(0f, 0f, 10f, isTimePaused: true, isTimeLocked: true);
            navigator.AnnounceTimeState();
            Assert.Equal("Time is locked by the game.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ProviderFailureIsContainedAndLogged()
        {
            _provider.ThrowOnCollect = true;
            CreateNavigator().CycleNext();

            Assert.Equal("No destinations.", _reader.Announced.Last().Text);
            Assert.Contains(_logSink.Entries, e => e.Level == LogLevel.Error);
        }
    }
}

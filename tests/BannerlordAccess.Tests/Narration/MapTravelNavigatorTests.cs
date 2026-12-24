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
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeMapTravelProvider _provider = new FakeMapTravelProvider();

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

        /// <summary>
        /// Round 162: a place that the game turned its camera to is chosen as if a bracket had named
        /// it, without a word of its own. The brackets go on from there, in that place's category.
        /// </summary>
        [Fact]
        public void APlaceTurnedToByItsId_IsChosen_AndTheBracketsGoOnFromIt()
        {
            AddTowns();
            _provider.Destinations.Add(new MapDestination("castle_1", "Sestadaim Castle", 0f, 30f, MapDestinationCategories.Castles));
            _provider.Destinations.Add(new MapDestination("castle_2", "Mecalovea Castle", 0f, 40f, MapDestinationCategories.Castles));
            var navigator = CreateNavigator();
            navigator.CycleNext();

            MapChoice? turnedTo = navigator.TurnTo("castle_1");

            Assert.Same(navigator.Choice, turnedTo);
            Assert.Equal("Sestadaim Castle", turnedTo?.Destination.Name);
            Assert.True(navigator.IsChoiceInFocus);
            Assert.Single(_reader.Announced);

            navigator.CycleNext();
            Assert.Equal("Mecalovea Castle, north, about 4 hours away, 2 of 2.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void APlaceThatIsInNoList_IsNotTurnedTo_AndTheChoiceStays()
        {
            AddTowns();
            var navigator = CreateNavigator();
            navigator.CycleNext();
            MapChoice? before = navigator.Choice;
            navigator.LookAtTheGround();

            Assert.Null(navigator.TurnTo("castle_1"));

            Assert.Same(before, navigator.Choice);
            Assert.False(navigator.IsChoiceInFocus);
        }

        /// <summary>
        /// Round 147: what was chosen belongs to the campaign it was chosen in. After a load the
        /// cursor had stood where it stood in the game before, and G would have set off for it.
        /// A town stands in the first category, where the cursor begins anew; a village in another.
        /// </summary>
        [Theory]
        [InlineData(0, "Poros")]
        [InlineData(1, "Aegosca")]
        public void WhenACampaignsMapComesUp_NothingIsChosenYet(int categoriesOn, string chosen)
        {
            AddTowns();
            _provider.Destinations.Add(new MapDestination("v1", "Aegosca", 0f, 5f, MapDestinationCategories.Villages));
            var navigator = CreateNavigator();
            for (int turn = 0; turn < categoriesOn; turn++)
            {
                navigator.CycleCategoryNext();
            }

            navigator.CycleNext();
            Assert.StartsWith(chosen, _reader.Announced.Last().Text);

            navigator.Forget();

            navigator.TravelToSelected();
            Assert.Equal("No destination selected.", _reader.Announced.Last().Text);
            Assert.Empty(_provider.TravelRequests);
            navigator.CycleNext();
            Assert.Equal("Poros, north, about 2 hours away, 1 of 2.", _reader.Announced.Last().Text);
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

        /// <summary>
        /// Round 158: what the name plate on the screen shows is in the row, and is read anew each
        /// time. A party's stands after its name, a settlement's after the way to it.
        /// </summary>
        [Fact]
        public void ARowSaysWhatTheNamePlateShows()
        {
            _provider.Destinations.Add(new MapDestination(
                "sagora", "Sagora", -140f, 0f, MapDestinationCategories.Villages, note: "Sheep, Southern Empire"));
            _provider.Destinations.Add(new MapDestination(
                "party:l1", "Looters", -20f, 0f, MapDestinationCategories.Parties, plate: "hostile, 12 troops"));
            var navigator = CreateNavigator();

            navigator.CycleNext();
            Assert.Equal("Sagora, west, about 14 hours away, Sheep, Southern Empire, 1 of 1.", _reader.Announced.Last().Text);

            navigator.CycleCategoryNext();
            navigator.CycleNext();
            Assert.Equal("Looters, hostile, 12 troops, west, about 2 hours away, 1 of 1.", _reader.Announced.Last().Text);

            _provider.Destinations[1] = new MapDestination(
                "party:l1", "Looters", -10f, 0f, MapDestinationCategories.Parties, plate: "hostile, 9 troops");
            navigator.AnnounceCurrent();
            Assert.Equal("Looters, hostile, 9 troops, west, about 1 hour away, 1 of 1.", _reader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 158: whose side a settlement is on stands right after its name, as "hostile" does
        /// for a party, and its kingdom at the end of its words. A quest's target says both too.
        /// </summary>
        [Fact]
        public void ASettlementsSide_StandsRightAfterItsName()
        {
            _provider.Destinations.Add(new MapDestination(
                "poros", "Poros", 0f, 20f, MapDestinationCategories.Towns, note: "Southern Empire", plate: "hostile"));
            _provider.Destinations.Add(new MapDestination(
                "quest:poros", "Poros", 0f, 20f, MapDestinationCategories.QuestTargets,
                "Art of the Trade", "Southern Empire", "hostile"));
            var navigator = CreateNavigator();

            navigator.CycleNext();
            Assert.Equal("Poros, hostile, north, about 2 hours away, Southern Empire, 1 of 1.", _reader.Announced.Last().Text);

            navigator.CycleCategoryNext();
            navigator.CycleNext();
            Assert.Equal(
                "Poros, hostile, north, about 2 hours away, for Art of the Trade, Southern Empire, 1 of 1.",
                _reader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 160: the row of the place where the party stands, with a bracket, with M, and with
        /// Period where the game shows no tooltip. Once the party has gone on, the way is there again.
        /// </summary>
        [Fact]
        public void WhereThePartyStands_EveryKeyThatReadsTheRowSaysSo_UntilItHasGoneOn()
        {
            const string here = "Poros, yours, your party is here, Southern Empire, 1 of 1.";
            _provider.Destinations.Add(new MapDestination(
                "poros", "Poros", 0f, 0f, MapDestinationCategories.Towns, note: "Southern Empire", plate: "yours", isHere: true));
            var navigator = CreateNavigator();

            navigator.CycleNext();
            Assert.Equal(here, _reader.Announced.Last().Text);
            navigator.AnnounceCurrent();
            Assert.Equal(here, _reader.Announced.Last().Text);
            navigator.AnnounceDetails();
            Assert.Equal(here, _reader.Announced.Last().Text);
            Assert.Equal(3, _reader.Announced.Count);

            _provider.Party = FakeMapTravelProvider.PartyAt(0f, -20f);
            _provider.Destinations[0] = new MapDestination(
                "poros", "Poros", 0f, 0f, MapDestinationCategories.Towns, note: "Southern Empire", plate: "yours");
            navigator.AnnounceCurrent();
            Assert.Equal("Poros, yours, north, about 2 hours away, Southern Empire, 1 of 1.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void AnnounceCurrentReReadsLiveState()
        {
            AddTowns();
            var navigator = CreateNavigator();
            navigator.CycleNext(); // Poros at 20 north

            _provider.Party = FakeMapTravelProvider.PartyAt(0f, 10f);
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

        /// <summary>
        /// Round 121, from the field: at a town's gate with time paused, G said "press Space to
        /// start", the town's menu opened by itself, and the Space then landed on that menu.
        /// Round 162: the line was "Already there.", which sounds as if nothing followed.
        /// </summary>
        [Theory]
        [InlineData(true, false)]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public void WhereTheGameStartsTheEncounterAtOnceTheLineIsArriving(bool timePaused, bool timeLocked)
        {
            AddTowns();
            _provider.Party = FakeMapTravelProvider.PartyAt(0f, 20f, timePaused, timeLocked);
            _provider.Verdict = TravelVerdict.AlreadyThere;
            var navigator = CreateNavigator();
            navigator.CycleNext();
            _reader.Announced.Clear();

            navigator.TravelToSelected();

            Assert.Equal("poros", Assert.Single(_provider.TravelRequests));
            var announcement = Assert.Single(_reader.Announced);
            Assert.Equal("Arriving.", announcement.Text);
            Assert.Equal(AnnouncementPriority.Interrupt, announcement.Priority);
        }

        [Fact]
        public void ATravelCommandThatFailsReadsAsRefusedAndIsLogged()
        {
            AddTowns();
            _provider.ThrowOnTravel = true;
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.TravelToSelected();

            Assert.Equal("Cannot travel there.", _reader.Announced.Last().Text);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error);
        }

        [Fact]
        public void TravelIssuesTheGameCommandAndAnnounces()
        {
            AddTowns();
            _provider.Party = FakeMapTravelProvider.PartyAt(0f, 0f, paused: true);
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
            _provider.Verdict = TravelVerdict.Refused;
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.TravelToSelected();

            Assert.Equal("Cannot travel there.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TravelToAPointIssuesTheClickCommandAndSaysThere()
        {
            // Round 85: Enter on the point the camera reads — 20 units north at speed 10.
            _provider.Party = FakeMapTravelProvider.PartyAt(0f, 0f, paused: true);

            Assert.True(CreateNavigator().TravelToPoint(0f, 20f));

            Assert.Equal((0f, 20f), Assert.Single(_provider.PointTravelRequests));
            Assert.Equal(
                "Traveling there, about 2 hours away. Time is paused, press Space to start.",
                _reader.Announced.Last().Text);
        }

        [Fact]
        public void TravelToAPointSpeaksEachRefusal()
        {
            var navigator = CreateNavigator();

            _provider.PointVerdict = PointTravelVerdict.Unreachable;
            Assert.False(navigator.TravelToPoint(0f, 20f));
            Assert.Equal("Cannot travel there.", _reader.Announced.Last().Text);

            _provider.PointVerdict = PointTravelVerdict.InEncounter;
            Assert.False(navigator.TravelToPoint(0f, 20f));
            Assert.Equal("Your party is in an encounter.", _reader.Announced.Last().Text);

            _provider.PointVerdict = PointTravelVerdict.Unavailable;
            Assert.False(navigator.TravelToPoint(0f, 20f));
            Assert.Equal("Travel unavailable.", _reader.Announced.Last().Text);
            Assert.Equal(3, _provider.PointTravelRequests.Count);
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

        /// <summary>
        /// The game's Unstoppable modes only keep time running while the party stands still
        /// (Campaign.TickMapTime, read from the game's code, v1.5.7), and the game's Space
        /// pauses them (MapScreen). The party stays the player's: G travels, and the time state
        /// says how fast time runs, in the words of F1 (round 158; it had said "Time flowing."
        /// for both speeds). Round 119: after Space let time flow, the map said time could not be
        /// paused, and the next Space paused it.
        /// </summary>
        [Theory]
        [InlineData("UnstoppablePlay", "Playing.")]
        [InlineData("UnstoppableFastForward", "Fast forward.")]
        [InlineData("StoppablePlay", "Playing.")]
        [InlineData("StoppableFastForward", "Fast forward.")]
        public void WhileTimeFlows_GTravels_AndTheTimeStateSaysHowFast(string timeMode, string spoken)
        {
            AddTowns();
            _provider.Party = CampaignStatusComposer.PartyStateOf(0f, 0f, 10f, timeMode, timeMode, isTimeLocked: false);
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.TravelToSelected();
            Assert.Equal("Traveling to Poros, about 2 hours away.", _reader.Announced.Last().Text);
            Assert.True(navigator.TravelToPoint(0f, 20f));
            Assert.Equal("Traveling there, about 2 hours away.", _reader.Announced.Last().Text);

            navigator.AnnounceTimeState();
            Assert.Equal(spoken, _reader.Announced.Last().Text);
            Assert.Equal(AnnouncementPriority.Interrupt, _reader.Announced.Last().Priority);
        }

        /// <summary>
        /// Round 158: a party that lost the one it chased, or came to the spot it was sent to, waits.
        /// The clock then stands in a play mode, and the screen shows PAUSED (MapTimeControlVM.Tick,
        /// read from the game's code, v1.5.7). An order sets the party going, and time runs again by
        /// itself: G asks for no Space there.
        /// </summary>
        [Theory]
        [InlineData("StoppablePlay")]
        [InlineData("StoppableFastForward")]
        public void WhereTheClockWaitsForTheParty_TheTimeIsPaused_AndAnOrderNeedsNoSpace(string timeMode)
        {
            AddTowns();
            _provider.Party = CampaignStatusComposer.PartyStateOf(0f, 0f, 10f, timeMode, "Stop", isTimeLocked: false);
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.AnnounceTimeState();
            Assert.Equal("Paused.", _reader.Announced.Last().Text);

            navigator.TravelToSelected();
            Assert.Equal("Traveling to Poros, about 2 hours away.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void TimeState_InATrueStop_AndUnderTheGamesLock()
        {
            var navigator = CreateNavigator();

            _provider.Party = FakeMapTravelProvider.PartyAt(0f, 0f, paused: true);
            navigator.AnnounceTimeState();
            Assert.Equal("Paused.", _reader.Announced.Last().Text);

            _provider.Party = FakeMapTravelProvider.PartyAt(0f, 0f, paused: true, locked: true);
            navigator.AnnounceTimeState();
            Assert.Equal("Time is locked by the game.", _reader.Announced.Last().Text);
        }

        /// <summary>Round 158, the owner's word: Period reads all that the game's tooltip has over what was chosen, read anew at each press.</summary>
        [Fact]
        public void Details_AreTheGamesTooltipOverTheChosen()
        {
            AddTowns();
            _provider.Tooltips["ortysia"] = "Ortysia. Owner. Clan: Neretzes";
            var navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.CycleNext();

            navigator.AnnounceDetails();
            Assert.Equal("Ortysia. Owner. Clan: Neretzes.", _reader.Announced.Last().Text);
            Assert.Equal(AnnouncementPriority.Interrupt, _reader.Announced.Last().Priority);

            _provider.Tooltips["ortysia"] = "Ortysia's Siege. Attackers: Vlandia";
            navigator.AnnounceDetails();
            Assert.Equal("Ortysia's Siege. Attackers: Vlandia.", _reader.Announced.Last().Text);
        }

        /// <summary>After a category key nothing is chosen there yet: Period takes the nearest, as M does, and it is the chosen one then.</summary>
        [Fact]
        public void Details_WithNothingChosen_AreTheNearests_WhichIsChosenThen()
        {
            AddTowns();
            _provider.Tooltips["poros"] = "Poros. Owner. Clan: Leonipardes";
            var navigator = CreateNavigator();

            navigator.AnnounceDetails();
            Assert.Equal("Poros. Owner. Clan: Leonipardes.", _reader.Announced.Last().Text);

            navigator.TravelToSelected();
            Assert.Equal("poros", Assert.Single(_provider.TravelRequests));
        }

        /// <summary>A quest's target that is out of sight has no tooltip: its row is read again, and the log says why.</summary>
        [Theory]
        [InlineData(false, LogLevel.Debug)]
        [InlineData(true, LogLevel.Error)]
        public void WhereTheGameShowsNoTooltip_TheRowIsReadAgain(bool fails, LogLevel logged)
        {
            AddTowns();
            _provider.ThrowOnDescribe = fails;
            var navigator = CreateNavigator();
            navigator.CycleNext();
            _logSink.Entries.Clear();
            _reader.Announced.Clear();

            navigator.AnnounceDetails();

            Assert.Equal("Poros, north, about 2 hours away, 1 of 2.", Assert.Single(_reader.Announced).Text);
            Assert.Contains(_logSink.Entries, entry => entry.Level == logged && entry.Message.Contains("details"));
        }

        /// <summary>Round 158, the owner's word: Ctrl plus Period opens the page of what Period reads.</summary>
        [Fact]
        public void ThePage_IsTheChosens_AndTheNearestsWhereNothingIsChosen()
        {
            AddTowns();
            _provider.Links["poros"] = "Settlement-poros";
            _provider.Links["ortysia"] = "Settlement-ortysia";
            var navigator = CreateNavigator();

            Assert.True(navigator.TryFindPage(out string? link));
            Assert.Equal("Settlement-poros", link);

            navigator.CycleNext();
            Assert.True(navigator.TryFindPage(out link));
            Assert.Equal("Settlement-ortysia", link);
            navigator.TravelToSelected();
            Assert.Equal("ortysia", Assert.Single(_provider.TravelRequests));
        }

        /// <summary>A hideout, a caravan and bandits have no page. Whoever opens pages says so, as on a screen's rows.</summary>
        [Fact]
        public void WhatHasNoPage_GivesNoLink_AndSaysNothingItself()
        {
            AddTowns();
            var navigator = CreateNavigator();

            Assert.True(navigator.TryFindPage(out string? link));

            Assert.Null(link);
            Assert.Empty(_reader.Announced);
            Assert.DoesNotContain(_logSink.Entries, entry => entry.Level >= LogLevel.Warning);
        }

        [Fact]
        public void AFailureToFindThePage_IsNoPage_AndLogged()
        {
            AddTowns();
            _provider.ThrowOnLink = true;

            Assert.True(CreateNavigator().TryFindPage(out string? link));

            Assert.Null(link);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("page"));
        }

        // ---- a chosen party that is out of sight (round 158) ----

        private const string TemionIsGone = "Temion's Party out of sight.";

        /// <summary>Temion's Party is chosen, 20 to the north, and then gets out of sight. Looters stay in sight, 50 to the east.</summary>
        private MapTravelNavigator TemionIsChosenAndGetsOutOfSight()
        {
            _provider.Parties["temion"] = new MapParty("Temion's Party", PartyType.LordOrArmy, isInAnArmy: false);
            _provider.Destinations.Add(new MapDestination(
                "party:temion", "Temion's Party", 0f, 20f, MapDestinationCategories.Parties, plate: "60 troops", partyId: "temion"));
            _provider.Destinations.Add(new MapDestination(
                "party:looters", "Looters", 50f, 0f, MapDestinationCategories.Parties, plate: "hostile, 12 troops", partyId: "looters"));
            var navigator = CreateNavigator();
            navigator.CycleNext();
            Assert.Equal("Temion's Party, 60 troops, north, about 2 hours away, 1 of 2.", _reader.Announced.Last().Text);
            _provider.Destinations.RemoveAt(0);
            return navigator;
        }

        /// <summary>M and a bracket begin anew at the nearest then. Without a word about it, that would pass for the chosen one.</summary>
        [Theory]
        [InlineData("M")]
        [InlineData("next")]
        [InlineData("previous")]
        public void MAndTheBrackets_SayFirstThatTheChosenPartyIsOutOfSight(string key)
        {
            var navigator = TemionIsChosenAndGetsOutOfSight();

            System.Action press = key == "M" ? navigator.AnnounceCurrent : key == "next" ? navigator.CycleNext : (System.Action)navigator.CyclePrevious;
            press();
            Assert.Equal(TemionIsGone + " Looters, hostile, 12 troops, east, about 5 hours away, 1 of 1.", _reader.Announced.Last().Text);
            Assert.Equal(AnnouncementPriority.Interrupt, _reader.Announced.Last().Priority);

            press();
            Assert.Equal("Looters, hostile, 12 troops, east, about 5 hours away, 1 of 1.", _reader.Announced.Last().Text);
        }

        /// <summary>With no party in sight any more, the brackets go back to the first category.</summary>
        [Fact]
        public void WhereItWasTheLastPartyInSight_TheNearestTownFollows()
        {
            var navigator = TemionIsChosenAndGetsOutOfSight();
            _provider.Destinations.Clear();
            AddTowns();

            navigator.CycleNext();

            Assert.Equal(TemionIsGone + " Poros, north, about 2 hours away, 1 of 2.", _reader.Announced.Last().Text);
        }

        /// <summary>
        /// The keys that do something with the chosen one take no other in its place: they say that
        /// it is out of sight. It stays chosen, and when it is back they do their work.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Period_ThePageAndG_SayThatItIsOutOfSight_AndTakeNoOther(bool itWasTheLastInSight)
        {
            var navigator = TemionIsChosenAndGetsOutOfSight();
            if (itWasTheLastInSight)
            {
                _provider.Destinations.Clear();
                AddTowns();
            }

            foreach (string other in new[] { "party:looters", "poros" })
            {
                _provider.Tooltips[other] = "Another.";
                _provider.Links[other] = "another";
            }

            _reader.Announced.Clear();

            navigator.AnnounceDetails();
            bool hasPage = navigator.TryFindPage(out string? link);
            navigator.TravelToSelected();

            Assert.False(hasPage); // that has been said
            Assert.Null(link);
            Assert.Empty(_provider.TravelRequests);
            Assert.Equal(new[] { TemionIsGone, TemionIsGone, TemionIsGone }, _reader.Announced.Select(line => line.Text));
            Assert.All(_reader.Announced, line => Assert.Equal(AnnouncementPriority.Interrupt, line.Priority));

            _provider.Destinations.Add(new MapDestination(
                "party:temion", "Temion's Party", 0f, 90f, MapDestinationCategories.Parties, partyId: "temion"));
            navigator.TravelToSelected();
            Assert.Equal("party:temion", Assert.Single(_provider.TravelRequests));
        }

        /// <summary>
        /// A party that is no more, as after a battle the player won, is not out of sight: M and
        /// the brackets begin anew without a word, as they did. But whoever was told that it is out
        /// of sight hears the same later on, for its end somewhere unseen is not theirs to know.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void APartyThatIsNoMore_IsOutOfSightOnlyWhereThatWasSaidBefore(bool saidBefore)
        {
            var navigator = TemionIsChosenAndGetsOutOfSight();
            if (saidBefore)
            {
                navigator.AnnounceDetails();
                Assert.Equal(TemionIsGone, _reader.Announced.Last().Text);
            }

            _provider.Parties.Remove("temion");
            navigator.CycleNext();

            string looters = "Looters, hostile, 12 troops, east, about 5 hours away, 1 of 1.";
            Assert.Equal(saidBefore ? TemionIsGone + " " + looters : looters, _reader.Announced.Last().Text);
        }

        [Fact]
        public void WhereItCannotBeAskedWhetherThePartyIsStillThere_ItIsSaid_AndLogged()
        {
            var navigator = TemionIsChosenAndGetsOutOfSight();
            _provider.ThrowOnParty = true;

            navigator.AnnounceCurrent();

            Assert.StartsWith(TemionIsGone, _reader.Announced.Last().Text);
            Assert.Single(_logSink.Entries, entry => entry.Level == LogLevel.Error);
        }

        /// <summary>A quest that is over, or a hideout that was cleared, takes its row along. That is no party out of sight.</summary>
        [Theory]
        [InlineData(MapDestinationCategories.QuestTargets)]
        [InlineData(MapDestinationCategories.Hideouts)]
        public void AnyOtherRowThatIsGone_IsNotSaidToBeOutOfSight(string category)
        {
            _provider.Parties["radagos"] = new MapParty("Radagos", PartyType.Enemy, isInAnArmy: false);
            _provider.Destinations.Add(new MapDestination("a", "Radagos", 0f, 20f, category, partyId: "radagos"));
            _provider.Destinations.Add(new MapDestination("b", "Tacteos", 50f, 0f, category));
            var navigator = CreateNavigator();
            navigator.CycleNext();
            _provider.Destinations.RemoveAt(0);

            navigator.AnnounceCurrent();
            Assert.Equal("Tacteos, east, about 5 hours away, 1 of 1.", _reader.Announced.Last().Text);
        }

        /// <summary>
        /// Quest targets list a quest's party at any distance, and the game gives up the chase of
        /// one that is out of sight at once: G says so, where it had told of a travel that never was.
        /// </summary>
        [Fact]
        public void GOnAQuestsPartyThatIsOutOfSight_SaysSo()
        {
            _provider.Destinations.Add(new MapDestination(
                "quest:party:radagos", "Radagos's Party", 70f, 0f, MapDestinationCategories.QuestTargets, partyId: "radagos"));
            _provider.Verdict = TravelVerdict.OutOfSight;
            var navigator = CreateNavigator();
            navigator.CycleNext();

            navigator.TravelToSelected();

            Assert.Equal(("Radagos's Party out of sight.", AnnouncementPriority.Interrupt), _reader.Announced.Last());
        }

        [Fact]
        public void WithNoDestination_ItIsSaid_AndThereIsNoPageToOpen()
        {
            Assert.False(CreateNavigator().TryFindPage(out string? link));

            Assert.Null(link);
            Assert.Equal("No destinations.", Assert.Single(_reader.Announced).Text);
        }

        /// <summary>
        /// Which of the two Period reads: the chosen place, or the ground under the camera. A
        /// bracket, a category key and M turn to the first. The keys that travel, stop or tell the
        /// time turn to nothing, and a campaign that comes up begins with the ground.
        /// </summary>
        [Fact]
        public void ABracket_ACategoryKeyAndM_TurnToTheChosen_AndNoOtherKeyDoes()
        {
            AddTowns();
            var navigator = CreateNavigator();
            Assert.False(navigator.IsChoiceInFocus);

            foreach (System.Action key in new System.Action[]
                { navigator.CycleNext, navigator.CyclePrevious, navigator.CycleCategoryNext, navigator.CycleCategoryPrevious, navigator.AnnounceCurrent })
            {
                key();
                Assert.True(navigator.IsChoiceInFocus);
                navigator.LookAtTheGround();
                Assert.False(navigator.IsChoiceInFocus);
            }

            foreach (System.Action key in new System.Action[]
                { navigator.TravelToSelected, () => navigator.TravelToPoint(0f, 20f), navigator.StopParty, () => navigator.AnnounceTimeState() })
            {
                key();
                Assert.False(navigator.IsChoiceInFocus);
            }

            navigator.AnnounceCurrent();
            navigator.TravelToSelected();
            Assert.True(navigator.IsChoiceInFocus);

            navigator.Forget();
            Assert.False(navigator.IsChoiceInFocus);
        }

        /// <summary>A key that found nothing to say about a place has not turned to one.</summary>
        [Fact]
        public void AKeyThatFindsNoDestination_TurnsToNone()
        {
            var navigator = CreateNavigator();
            navigator.CycleNext();
            navigator.CycleCategoryNext();
            navigator.AnnounceCurrent();
            navigator.AnnounceDetails();

            Assert.False(navigator.IsChoiceInFocus);
            Assert.Equal(Enumerable.Repeat("No destinations.", 4), _reader.Announced.Select(line => line.Text));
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

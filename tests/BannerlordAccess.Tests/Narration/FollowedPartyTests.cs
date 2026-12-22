using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 158, the owner's word: that a party is out of sight is said of the one the player
    /// follows only, which is the one their own rides after or the one chosen last with the
    /// brackets, and once. Driven through the brackets' own navigator, whose choice it is.
    /// </summary>
    public class FollowedPartyTests
    {
        private const float Frame = 0.016f;
        private const string Lost = "Temion's Party out of sight.";

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeMapTravelProvider _map = new FakeMapTravelProvider();
        private readonly FakeGameLocation _location = new FakeGameLocation { IsOnCampaignMap = true };
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly MapTravelNavigator _brackets;
        private readonly PartiesInSight _sight;
        private MapKeysReach _reach = MapKeysReach.Everything;

        public FollowedPartyTests()
        {
            var log = new LogService(_logSink);
            _brackets = new MapTravelNavigator(_reader, _map, log);
            // The game's time runs all the while, as in a menu that waits: only whether the player is at the map counts here.
            _sight = new PartiesInSight(
                _reader, _map, () => TimeKeysReach.Alone, () => _reach, _location, type => false, () => _brackets.Choice, log);
            _map.Destinations.Add(new MapDestination("poros", "Poros", 0f, 90f, MapDestinationCategories.Towns));
            IsInSight("temion", "Temion's Party", 0f, 20f);
            IsInSight("looters", "Looters", 50f, 0f);
        }

        /// <summary>So many seconds pass on the map.</summary>
        private void Ride(float seconds)
        {
            for (float ridden = 0f; ridden < seconds; ridden += Frame)
            {
                _sight.Tick(Frame);
            }
        }

        private void IsInSight(string id, string name, float x = 0f, float y = 20f)
        {
            _map.Parties[id] = new MapParty(name, PartyType.Enemy, isInAnArmy: false);
            _map.InSight.Add(id);
            _map.Destinations.Add(new MapDestination("party:" + id, name, x, y, MapDestinationCategories.Parties, partyId: id));
        }

        private void GetsOutOfSight(string id)
        {
            _map.InSight.Remove(id);
            _map.Destinations.RemoveAll(row => row.Id == "party:" + id);
        }

        /// <summary>Temion's Party is chosen with the brackets, and what the brackets said is forgotten.</summary>
        private void TemionIsChosen()
        {
            _brackets.CycleCategoryNext();
            _brackets.CycleNext();
            Assert.StartsWith("Temion's Party", _reader.Announced.Last().Text);
            Ride(0.1f);
            _reader.Announced.Clear();
        }

        /// <summary>The order that G or a click gives: the player's party rides after Temion's.</summary>
        private void TemionIsChased()
        {
            _map.ChasedPartyId = "temion";
            Ride(0.1f);
        }

        [Fact]
        public void TheChosenParty_IsSaidOnce_AfterItHasBeenGoneForASecond()
        {
            TemionIsChosen();

            GetsOutOfSight("temion");
            Ride(0.9f);
            Assert.Empty(_reader.Announced);
            Ride(0.2f);
            Assert.Equal((Lost, AnnouncementPriority.High), Assert.Single(_reader.Announced));

            Ride(10f);
            Assert.Single(_reader.Announced);
        }

        [Fact]
        public void AFlickerAtTheEdgeOfSight_SaysNothing()
        {
            TemionIsChosen();

            for (int times = 0; times < 5; times++)
            {
                GetsOutOfSight("temion");
                Ride(0.6f);
                IsInSight("temion", "Temion's Party");
                Ride(0.6f);
            }

            Assert.Empty(_reader.Announced);
        }

        /// <summary>
        /// The game looks from time to time whether the chased party is still in sight, and gives
        /// the chase up where it is not: the player's own party stands still from then on.
        /// </summary>
        [Fact]
        public void TheChasedParty_IsSaidAsSoonAsTheGameGivesTheChaseUp_AlsoWhereAnotherIsChosen()
        {
            _brackets.CycleNext();
            _reader.Announced.Clear();
            TemionIsChased();

            GetsOutOfSight("temion");
            Ride(0.3f);
            Assert.Empty(_reader.Announced);

            _map.ChasedPartyId = null;
            _sight.Tick(Frame);
            Assert.Equal((Lost, AnnouncementPriority.High), Assert.Single(_reader.Announced));

            Ride(10f);
            Assert.Single(_reader.Announced);
        }

        [Fact]
        public void ChasedAndChosen_ItIsOneLine()
        {
            TemionIsChosen();
            TemionIsChased();

            GetsOutOfSight("temion");
            _map.ChasedPartyId = null;
            Ride(10f);

            Assert.Equal(Lost, Assert.Single(_reader.Announced).Text);
        }

        /// <summary>The player orders something else, or stops: nobody was lost.</summary>
        [Fact]
        public void AChaseThatEndsWithThePartyInSight_SaysNothing()
        {
            TemionIsChased();
            _map.ChasedPartyId = "looters";
            Ride(1f);
            _map.ChasedPartyId = null;
            Ride(1f);

            Assert.Empty(_reader.Announced);
        }

        /// <summary>A party the game has ended, as another lord's victory does before the player's eyes, has no name to ask for any more.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void APartyThatIsNoMore_IsSaidByTheNameThePlayerKnows(bool chased)
        {
            if (chased)
            {
                TemionIsChased();
            }
            else
            {
                TemionIsChosen();
            }

            GetsOutOfSight("temion");
            _map.Parties.Remove("temion");
            _map.ChasedPartyId = null;
            Ride(2f);

            Assert.Equal(Lost, Assert.Single(_reader.Announced).Text);
        }

        /// <summary>
        /// Under a menu, a talk or another screen, and in a battle's scene, whoever goes is not
        /// said, and back on the map neither: after a battle won, the player knows.
        /// </summary>
        [Theory]
        [InlineData(MapKeysReach.Nothing, true, MapKeysReach.Everything)]
        [InlineData(MapKeysReach.TimeAndLook, true, MapKeysReach.Everything)]
        [InlineData(MapKeysReach.Nothing, false, MapKeysReach.Everything)]
        [InlineData(MapKeysReach.Nothing, true, MapKeysReach.TurnedTo)] // from the menu to the map behind it (round 159)
        public void WhoGoesWhileTheMapIsNotThePlayers_IsNotSaid(MapKeysReach reach, bool onTheMap, MapKeysReach then)
        {
            TemionIsChosen();
            TemionIsChased();

            _reach = reach;
            _location.IsOnCampaignMap = onTheMap;
            Ride(1f);
            GetsOutOfSight("temion");
            _map.ChasedPartyId = null;
            Ride(3f);
            _reach = then;
            _location.IsOnCampaignMap = true;
            Ride(3f);

            Assert.Empty(_reader.Announced);
        }

        /// <summary>Once for each choice: a key that finds the party again makes it worth another line. Its mere return does not.</summary>
        [Theory]
        [InlineData("M", 2)]
        [InlineData("G", 2)]
        [InlineData("", 1)]
        public void BackInSight_ItIsSaidAgain_OnlyWhereAKeyTurnedToItSince(string key, int said)
        {
            TemionIsChosen();
            GetsOutOfSight("temion");
            Ride(2f);
            IsInSight("temion", "Temion's Party");
            Ride(2f);

            if (key == "M")
            {
                _brackets.AnnounceCurrent();
            }
            else if (key == "G")
            {
                _brackets.TravelToSelected();
            }

            Ride(1f);
            GetsOutOfSight("temion");
            Ride(2f);

            Assert.Equal(said, _reader.Announced.Count(line => line.Text == Lost));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WhereSomethingElseWasChosenSince_NothingIsSaid(bool byTheCategoryKeyAlone)
        {
            TemionIsChosen();
            _brackets.CycleCategoryNext();
            if (!byTheCategoryKeyAlone)
            {
                _brackets.CycleNext();
            }

            _reader.Announced.Clear();
            GetsOutOfSight("temion");
            Ride(3f);

            Assert.Empty(_reader.Announced);
        }

        /// <summary>Period or G in the second before said it already.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WhatAKeySaidAlready_IsNotSaidAgain(bool chased)
        {
            TemionIsChosen();
            if (chased)
            {
                TemionIsChased();
            }

            GetsOutOfSight("temion");
            Ride(0.2f);
            _brackets.AnnounceDetails();
            _map.ChasedPartyId = null;
            Ride(3f);

            Assert.Equal((Lost, AnnouncementPriority.Interrupt), Assert.Single(_reader.Announced));
        }

        /// <summary>A quest's party is listed at any distance. It can only be lost once it has been in sight.</summary>
        [Fact]
        public void AQuestsPartyIsLost_OnlyAfterItWasInSight()
        {
            _map.Destinations.Add(new MapDestination(
                "quest:party:radagos", "Radagos's Party", 70f, 0f, MapDestinationCategories.QuestTargets, partyId: "radagos"));
            _map.Parties["radagos"] = new MapParty("Radagos's Party", PartyType.Enemy, isInAnArmy: false);
            _brackets.CycleCategoryPrevious();
            _brackets.CycleNext();
            Assert.StartsWith("Radagos's Party", _reader.Announced.Last().Text);
            _reader.Announced.Clear();
            Ride(3f);
            Assert.Empty(_reader.Announced);

            _map.InSight.Add("radagos");
            Ride(1f);
            _map.InSight.Remove("radagos");
            Ride(3f);
            Assert.Equal("Radagos's Party out of sight.", Assert.Single(_reader.Announced).Text);
        }

        /// <summary>A campaign's map that comes up knows nothing of the chase in the game before.</summary>
        [Fact]
        public void AfterALoad_TheChaseBeforeIsNotLost()
        {
            TemionIsChased();

            GetsOutOfSight("temion");
            _map.ChasedPartyId = null;
            _sight.Forget();
            Ride(3f);

            Assert.Empty(_reader.Announced);
        }
    }
}

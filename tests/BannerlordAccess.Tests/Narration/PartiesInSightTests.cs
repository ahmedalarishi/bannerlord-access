using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 158, the owner's word: on the campaign map the mod says by itself when an enemy comes
    /// into sight, in one short line, and other types of parties where the player switched them on.
    /// Once for each party, until it has been gone for a while.
    /// </summary>
    public class PartiesInSightTests
    {
        private const float Frame = 0.016f;

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeMapTravelProvider _map = new FakeMapTravelProvider();
        private readonly FakeGameLocation _location = new FakeGameLocation { IsOnCampaignMap = true };
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly HashSet<PartyType> _wanted = new HashSet<PartyType> { PartyType.Enemy };
        private readonly PartiesInSight _sight;
        private MapKeysReach _reach = MapKeysReach.Everything;
        private TimeKeysReach _timeReach = TimeKeysReach.Alone;

        public PartiesInSightTests()
        {
            _sight = new PartiesInSight(
                _reader, _map, () => _timeReach, () => _reach, _location, _wanted.Contains, () => null, new LogService(_logSink));
        }

        /// <summary>A town's own menu, a talk or another screen: the game's time keys do nothing there, and the map's are not reached.</summary>
        private void AScreenIsInFront()
        {
            _timeReach = TimeKeysReach.Nothing;
            _reach = MapKeysReach.Nothing;
        }

        private void TheMapIsOpen()
        {
            _timeReach = TimeKeysReach.Alone;
            _reach = MapKeysReach.Everything;
        }

        /// <summary>The campaign goes on for so many hours, frame by frame, in fast forward: 0.02 hours a frame.</summary>
        private void Ride(double hours)
        {
            for (double ridden = 0; ridden < hours; ridden += 0.02)
            {
                _map.CampaignHours += 0.02;
                _sight.Tick(Frame);
            }
        }

        /// <summary>So many seconds pass with the campaign's time stopped.</summary>
        private void Stand(float seconds)
        {
            for (float stood = 0f; stood < seconds; stood += Frame)
            {
                _sight.Tick(Frame);
            }
        }

        private void ComesIntoSight(string id, string name, PartyType type = PartyType.Enemy, bool isInAnArmy = false)
        {
            _map.Parties[id] = new MapParty(name, type, isInAnArmy);
            _map.InSight.Add(id);
        }

        private void GetsOutOfSight(string id) => _map.InSight.Remove(id);

        private IEnumerable<string> Said => _reader.Announced.Select(line => line.Text);

        /// <summary>The map is up and the player has ridden on for a while: from here on, whoever comes is new.</summary>
        private void OnTheWay()
        {
            Ride(1);
            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void AnEnemyThatComesIntoSight_IsSaidInTheSameFrame_AsAWarning()
        {
            OnTheWay();

            ComesIntoSight("looters_1", "Looters");
            _sight.Tick(Frame);

            Assert.Equal(("Hostile Looters in sight.", AnnouncementPriority.Warning), Assert.Single(_reader.Announced));
        }

        /// <summary>As at the end of the night, when the party sees twice as far from one moment to the next.</summary>
        [Fact]
        public void SeveralAtOnce_AreCounted()
        {
            OnTheWay();

            ComesIntoSight("looters_1", "Looters");
            ComesIntoSight("looters_2", "Looters");
            ComesIntoSight("sea_raiders_1", "Sea Raiders");
            _sight.Tick(Frame);

            Assert.Equal("3 hostile parties in sight.", Assert.Single(_reader.Announced).Text);
        }

        [Fact]
        public void OneAfterTheOther_EachIsSaid()
        {
            OnTheWay();

            ComesIntoSight("looters_1", "Looters");
            _sight.Tick(Frame);
            ComesIntoSight("looters_2", "Looters");
            _sight.Tick(Frame);

            Assert.Equal(new[] { "Hostile Looters in sight.", "Hostile Looters in sight." }, Said);
        }

        /// <summary>Who is there when the map comes up, after a load, has not come into sight: the brackets list them.</summary>
        [Fact]
        public void WhoIsInSightAsTheMapComesUp_IsNotSaid_AfterAnotherLoadEither()
        {
            ComesIntoSight("looters_1", "Looters");
            Ride(1);
            Assert.Empty(_reader.Announced);

            _sight.Forget();
            ComesIntoSight("looters_2", "Looters");
            Ride(1);

            Assert.Empty(_reader.Announced);
        }

        /// <summary>At the edge of sight a party comes and goes many times: it is said once.</summary>
        [Fact]
        public void AFlickerAtTheEdgeOfSight_SaysNothingMore()
        {
            OnTheWay();
            ComesIntoSight("looters_1", "Looters");
            Ride(0.1);

            for (int times = 0; times < 20; times++)
            {
                GetsOutOfSight("looters_1");
                Ride(1);
                ComesIntoSight("looters_1", "Looters");
                Ride(1);
            }

            Assert.Single(_reader.Announced);
        }

        [Theory]
        [InlineData(5.5, 1)]
        [InlineData(6.5, 2)]
        public void GoneForSixHours_ItIsNewAgain_HoweverLongItWasInSightBefore(double hoursGone, int said)
        {
            OnTheWay();
            ComesIntoSight("looters_1", "Looters");
            Ride(10);

            GetsOutOfSight("looters_1");
            Ride(hoursGone);
            ComesIntoSight("looters_1", "Looters");
            Ride(0.1);

            Assert.Equal(said, _reader.Announced.Count);
        }

        // ---- where the mod keeps quiet ----

        /// <summary>
        /// The owner's answer to Q100: in every menu that waits it is said as on the open map, for
        /// the campaign goes on behind it. On an option of a siege's menu or a town's, on the
        /// menu's own text, as a prisoner, and where the player turned from such a menu to the map.
        /// </summary>
        [Theory]
        [InlineData(TimeKeysReach.BesideARow, MapKeysReach.Nothing)]
        [InlineData(TimeKeysReach.Alone, MapKeysReach.Nothing)]
        [InlineData(TimeKeysReach.Alone, MapKeysReach.TimeAndLook)]
        [InlineData(TimeKeysReach.Alone, MapKeysReach.TurnedTo)]
        public void InEveryMenuThatWaits_AnEnemyIsSaid_AsOnTheMap(TimeKeysReach timeReach, MapKeysReach reach)
        {
            OnTheWay();
            _timeReach = timeReach;
            _reach = reach;
            Ride(1);

            ComesIntoSight("derthert", "Derthert's Army");
            _sight.Tick(Frame);

            Assert.Equal(("Hostile Derthert's Army in sight.", AnnouncementPriority.Warning), Assert.Single(_reader.Announced));
        }

        /// <summary>The wait goes on while the cursor moves between the menu's text and its options, and from the map into the wait: nobody is said a second time.</summary>
        [Fact]
        public void WhoWasSaidOnTheMap_IsNotSaidAgainInTheWait()
        {
            OnTheWay();
            ComesIntoSight("looters_1", "Looters");
            Ride(0.1);
            _reach = MapKeysReach.Nothing;
            _timeReach = TimeKeysReach.BesideARow;
            Ride(3);
            _timeReach = TimeKeysReach.Alone;
            Ride(3);
            TheMapIsOpen();
            Ride(3);

            Assert.Single(_reader.Announced);
        }

        /// <summary>
        /// Under a menu that does not wait, a talk or another screen nothing is said. Back on the
        /// map, or in a menu that waits, whoever came meanwhile and is still there is said; whoever
        /// was there before is not, however long the stay.
        /// </summary>
        [Theory]
        [InlineData(TimeKeysReach.Alone, MapKeysReach.Everything)]
        [InlineData(TimeKeysReach.BesideARow, MapKeysReach.Nothing)]
        public void UnderAScreen_ItWaits_AndSaysLaterWhoIsStillThere(TimeKeysReach timeReachThen, MapKeysReach reachThen)
        {
            OnTheWay();
            ComesIntoSight("looters_1", "Looters");
            Ride(0.1);
            _reader.Announced.Clear();

            AScreenIsInFront();
            ComesIntoSight("sea_raiders_1", "Sea Raiders");
            ComesIntoSight("deserters_1", "Deserters");
            Ride(8);
            GetsOutOfSight("deserters_1");
            Ride(1);
            Assert.Empty(_reader.Announced);

            _timeReach = timeReachThen;
            _reach = reachThen;
            Stand(1f);
            Assert.Equal("Hostile Sea Raiders in sight.", Assert.Single(_reader.Announced).Text);
        }

        /// <summary>
        /// Round 159: the player can turn to the map from a menu that does not wait too. Time
        /// stands still there, so nobody comes into sight, and who came under the menu before is
        /// for the brackets. It is said once the campaign can go on.
        /// </summary>
        [Fact]
        public void OnTheMapBehindAMenuWhereTimeStands_ItWaitsAsUnderTheMenu()
        {
            OnTheWay();
            AScreenIsInFront();
            ComesIntoSight("sea_raiders_1", "Sea Raiders");
            Stand(1f);

            _timeReach = TimeKeysReach.TimeStands;
            _reach = MapKeysReach.TurnedTo;
            Stand(5f);
            Assert.Empty(_reader.Announced);

            TheMapIsOpen();
            Stand(1f);
            Assert.Equal("Hostile Sea Raiders in sight.", Assert.Single(_reader.Announced).Text);
        }

        /// <summary>Between two menus of one encounter the map is bare for a moment, and that is no place to speak.</summary>
        [Fact]
        public void ABareMomentBetweenTwoMenus_IsNoTimeToSpeak()
        {
            OnTheWay();
            AScreenIsInFront();
            ComesIntoSight("looters_1", "Looters");
            Ride(1);

            for (int times = 0; times < 5; times++)
            {
                TheMapIsOpen();
                Stand(0.2f);
                AScreenIsInFront();
                Stand(0.2f);
            }

            Assert.Empty(_reader.Announced);
        }

        /// <summary>In a battle's scene, or on a screen that is not the map, nobody is looked for.</summary>
        [Fact]
        public void AwayFromTheMap_NothingIsReadAndNothingSaid()
        {
            OnTheWay();
            _location.IsOnCampaignMap = false;
            _map.ThrowOnSight = true;
            ComesIntoSight("looters_1", "Looters");
            Stand(1f);
            Assert.Empty(_reader.Announced);
            Assert.DoesNotContain(_logSink.Entries, entry => entry.Level >= LogLevel.Warning);

            _location.IsOnCampaignMap = true;
            _map.ThrowOnSight = false;
            _sight.Tick(Frame);
            Assert.Empty(_reader.Announced);
            Stand(1f);
            Assert.Equal("Hostile Looters in sight.", Assert.Single(_reader.Announced).Text);
        }

        // ---- the types ----

        [Theory]
        [InlineData(PartyType.LordOrArmy, "Derthert's Army")]
        [InlineData(PartyType.Caravan, "Caravan of Zimena the Freedwoman")]
        [InlineData(PartyType.Villagers, "Villagers of Sagora")]
        [InlineData(PartyType.Other, "Patrol of Poros")]
        public void AnotherTypeOfParty_IsSaidWhereThePlayerWantsIt_AndWaitsItsTurn(PartyType type, string name)
        {
            OnTheWay();
            ComesIntoSight("first", name, type);
            Ride(0.1);
            Assert.Empty(_reader.Announced);

            _wanted.Add(type);
            ComesIntoSight("second", name, type);
            _sight.Tick(Frame);
            Assert.Equal((name + " in sight.", AnnouncementPriority.Normal), Assert.Single(_reader.Announced));
        }

        [Fact]
        public void Enemies_CanBeSwitchedOff()
        {
            OnTheWay();
            _wanted.Clear();
            ComesIntoSight("looters_1", "Looters");
            Ride(1);

            Assert.Empty(_reader.Announced);
        }

        /// <summary>
        /// Near a busy town, in fast forward, others come faster than a voice can say them. A line
        /// that waits long is no longer true, so they come at most every three seconds, together,
        /// and only those that are still there.
        /// </summary>
        [Fact]
        public void OthersThatComeCloseTogether_AreCountedInOneLine()
        {
            _wanted.Add(PartyType.Villagers);
            OnTheWay();

            ComesIntoSight("v1", "Villagers of Sagora", PartyType.Villagers);
            _sight.Tick(Frame);
            ComesIntoSight("v2", "Villagers of Canoros", PartyType.Villagers);
            _sight.Tick(Frame);
            ComesIntoSight("v3", "Villagers of Tevea", PartyType.Villagers);
            ComesIntoSight("v4", "Villagers of Zestea", PartyType.Villagers);
            _sight.Tick(Frame);
            GetsOutOfSight("v2");
            Stand(2.5f);
            Assert.Equal(new[] { "Villagers of Sagora in sight." }, Said);

            Stand(1f);
            Assert.Equal(new[] { "Villagers of Sagora in sight.", "2 parties in sight." }, Said);

            GetsOutOfSight("v3");
            Stand(4f);
            Assert.Equal(2, _reader.Announced.Count);
        }

        [Fact]
        public void AnEnemyAmongOthers_HasALineOfItsOwn_AndTheFirst()
        {
            _wanted.Add(PartyType.Caravan);
            OnTheWay();

            ComesIntoSight("caravan_1", "Caravan of Zimena the Freedwoman", PartyType.Caravan);
            ComesIntoSight("looters_1", "Looters");
            _sight.Tick(Frame);

            Assert.Equal(new[] { "Hostile Looters in sight.", "Caravan of Zimena the Freedwoman in sight." }, Said);
        }

        /// <summary>An army is the party that leads it. Its members are not said, and not when it breaks up in sight either.</summary>
        [Fact]
        public void TheMembersOfAnArmy_AreLeftOut_AlsoAfterItBreaksUp()
        {
            OnTheWay();
            ComesIntoSight("derthert", "Derthert's Army");
            ComesIntoSight("member_1", "Aldric's Party", isInAnArmy: true);
            ComesIntoSight("member_2", "Ergeon's Party", isInAnArmy: true);
            Ride(0.1);
            Assert.Equal("Hostile Derthert's Army in sight.", Assert.Single(_reader.Announced).Text);

            _map.Parties["member_1"] = new MapParty("Aldric's Party", PartyType.Enemy, isInAnArmy: false);
            _map.Parties["member_2"] = new MapParty("Ergeon's Party", PartyType.Enemy, isInAnArmy: false);
            Ride(1);
            Assert.Single(_reader.Announced);
        }

        [Fact]
        public void APartyTheGameHasNoNameFor_IsLeftOut()
        {
            OnTheWay();
            _map.InSight.Add("nameless");
            Ride(1);

            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void WithoutACampaign_NothingIsLookedFor()
        {
            _map.CampaignHours = null;
            ComesIntoSight("looters_1", "Looters");
            _sight.Tick(Frame);

            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void AFailure_IsLoggedOnce_AndTheMapGoesOn()
        {
            _map.ThrowOnSight = true;
            Stand(1f);

            Assert.Empty(_reader.Announced);
            Assert.Single(_logSink.Entries, entry => entry.Level == LogLevel.Error);
        }
    }
}

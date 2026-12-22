using System.Collections.Generic;
using BannerlordAccess.Services;
using Xunit;
// The seven CampaignTimeControlMode names are decompile-verified; "StoppablePlay" is the
// NORMAL play mode and contains the word "Stop" — the trap that made everything announce
// "Paused" until this mapping existed.

namespace BannerlordAccess.Tests.Services
{
    public class CampaignStatusComposerTests
    {
        [Fact]
        public void DateTime_ComposesDaySeasonYearAndState()
        {
            Assert.Equal(
                "Day 12 of Summer, year 1084. Paused.",
                CampaignStatusComposer.ComposeDateTime(12, "Summer", 1084, "Paused"));
        }

        [Fact]
        public void DateTime_WithoutState_OmitsIt()
        {
            Assert.Equal(
                "Day 3 of Spring, year 1084.",
                CampaignStatusComposer.ComposeDateTime(3, "Spring", 1084, null));
        }

        [Fact]
        public void Resources_WithWounded_ReportsThem()
        {
            Assert.Equal(
                "Gold 1200. Influence 15. Party 34 of 40, 2 wounded.",
                CampaignStatusComposer.ComposeResources(1200, 15, 32, 34, 40));
        }

        [Fact]
        public void Resources_AllHealthy_OmitsWounded()
        {
            Assert.Equal(
                "Gold 50. Influence 0. Party 5 of 20.",
                CampaignStatusComposer.ComposeResources(50, 0, 5, 5, 20));
        }

        [Fact]
        public void Resources_WithMorale_ReportsIt()
        {
            // Round 66 (user 5): party morale joins F7 — the map bar number.
            Assert.Equal(
                "Gold 50. Influence 0. Party 5 of 20. Morale 67.",
                CampaignStatusComposer.ComposeResources(50, 0, 5, 5, 20, morale: 67));
        }

        [Fact]
        public void Resources_WithSpeed_ReportsTheMapBarNumber()
        {
            // Round 85 (user 1.1): the party's speed as the map bar shows it, one decimal.
            Assert.Equal(
                "Gold 50. Influence 0. Party 5 of 20. Morale 67. Speed 4.3.",
                CampaignStatusComposer.ComposeResources(50, 0, 5, 5, 20, morale: 67, speed: 4.26f));
            Assert.Equal(
                "Gold 50. Influence 0. Party 5 of 20. Speed 0.0.",
                CampaignStatusComposer.ComposeResources(50, 0, 5, 5, 20, speed: 0f));
        }

        [Fact]
        public void Location_Settlement_Traveling_Holding()
        {
            Assert.Equal("At Pravend.", CampaignStatusComposer.ComposeLocation("Pravend", isMoving: false));
            Assert.Equal("Traveling.", CampaignStatusComposer.ComposeLocation(null, isMoving: true));
            Assert.Equal("Holding position.", CampaignStatusComposer.ComposeLocation(string.Empty, isMoving: false));
        }

        /// <summary>
        /// Round 152, from the owner's log: F3 said "Holding position." while the hero was held. A
        /// prisoner is where the game says, in the clan screen's words: "Prisoner of" the party,
        /// or "Prisoner at" the settlement in a dungeon (CampaignUIHelper.GetHeroBehaviorText,
        /// read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void Location_OfAPrisoner_IsInTheGamesWords()
        {
            Assert.Equal(
                "Prisoner of Deserters.",
                CampaignStatusComposer.ComposeLocation(null, isMoving: true, heldWhere: "Prisoner of Deserters"));
            Assert.Equal(
                "Prisoner at Pravend.",
                CampaignStatusComposer.ComposeLocation("Pravend", isMoving: false, heldWhere: "Prisoner at Pravend"));
        }

        [Fact]
        public void CharacterStats_ComposesAttributesAndTopSkills()
        {
            var attributes = new List<KeyValuePair<string, int>>
            {
                new KeyValuePair<string, int>("Vigor", 4),
                new KeyValuePair<string, int>("Social", 2),
            };
            var skills = new List<KeyValuePair<string, int>>
            {
                new KeyValuePair<string, int>("Riding", 75),
                new KeyValuePair<string, int>("Polearm", 60),
            };

            Assert.Equal(
                "Aldric, level 5. Attributes: Vigor 4, Social 2. Top skills: Riding 75, Polearm 60.",
                CampaignStatusComposer.ComposeCharacterStats("Aldric", 5, attributes, skills));
        }

        [Fact]
        public void CharacterStats_EmptyLists_StayMinimal()
        {
            Assert.Equal(
                "Aldric, level 1.",
                CampaignStatusComposer.ComposeCharacterStats(
                    "Aldric", 1,
                    new List<KeyValuePair<string, int>>(),
                    new List<KeyValuePair<string, int>>()));
        }

        [Theory]
        [InlineData("Stop", "Paused")]
        [InlineData("FastForwardStop", "Paused")]
        [InlineData("UnstoppablePlay", "Playing")]
        [InlineData("StoppablePlay", "Playing")] // contains "Stop" — the substring trap
        [InlineData("UnstoppableFastForward", "Fast forward")]
        [InlineData("StoppableFastForward", "Fast forward")]
        [InlineData("UnstoppableFastForwardForPartyWaitTime", "Fast forward")]
        public void TimeModeWordsMatchTheRealEnumNames(string modeName, string expected)
        {
            Assert.Equal(expected, CampaignStatusComposer.DescribeTimeMode(modeName));
        }

        [Theory]
        [InlineData("Stop", true)]
        [InlineData("FastForwardStop", true)]
        [InlineData("StoppablePlay", false)]
        [InlineData("StoppableFastForward", false)]
        public void PausedPredicateMatchesOnlyTrueStops(string modeName, bool expected)
        {
            Assert.Equal(expected, CampaignStatusComposer.IsPausedMode(modeName));
        }

        /// <summary>
        /// The party's state on the map keeps the game's position, speed and lock. An order waits for
        /// a time key only in a true stop. Whether time runs is said as the map bar shows it: its
        /// PAUSED stands in a play mode too, while the clock waits for a party with nothing to do.
        /// </summary>
        [Theory]
        [InlineData("Stop", "Stop", false, true, "Paused")]
        [InlineData("FastForwardStop", "Stop", true, true, "Paused")]
        [InlineData("StoppablePlay", "StoppablePlay", false, false, "Playing")]
        [InlineData("StoppablePlay", "Stop", false, false, "Paused")]
        [InlineData("StoppableFastForward", "Stop", false, false, "Paused")]
        [InlineData("UnstoppableFastForwardForPartyWaitTime", "UnstoppableFastForward", true, false, "Fast forward")]
        public void ThePartysState_KnowsWhetherAnOrderWaits_AndWhatTheMapBarShows(
            string modeName, string shownModeName, bool locked, bool paused, string shown)
        {
            var state = CampaignStatusComposer.PartyStateOf(3f, 4f, 5.5f, modeName, shownModeName, locked);

            Assert.Equal((3f, 4f, 5.5f), (state.X, state.Y, state.SpeedPerHour));
            Assert.Equal(paused, state.IsTimePaused);
            Assert.Equal(shown, state.TimeShown);
            Assert.Equal(locked, state.IsTimeLocked);
        }
    }
}

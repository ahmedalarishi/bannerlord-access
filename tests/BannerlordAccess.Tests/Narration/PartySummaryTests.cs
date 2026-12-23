using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// F1 on the party screen (round 164): what a sighted player has in view beside the lists.
    /// The four lines over the buttons, which say what the changes do to the party's morale, gold,
    /// horses and influence; the bar of a mission that wants troops; and under each side's name how
    /// many of its troops are infantry, archers, cavalry and mounted archers. The mod said none of
    /// it. The sentences and the pictures in them are the game's (PartyVM and module_strings.xml,
    /// read from the game's code and files, v1.5.7).
    /// </summary>
    public class PartySummaryTests : ScreenBuilderTests
    {
        private const string Coin = "<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">";
        private const string Influence = "<img src=\"General\\Icons\\Influence@2x\" extend=\"5\">";
        private const string Morale = "<img src=\"General\\Icons\\Morale@2x\" extend=\"4\">";

        private readonly FakePartyScreen _screen = new FakePartyScreen();

        /// <summary>The screen as the map opens it: a party of 32, and nobody on the other side.</summary>
        public PartySummaryTests()
        {
            _screen.MainPartyTroops.Add(new FakePartyRow("Imperial Recruit", 20) { Screen = _screen });
            _screen.MainPartyTroops.Add(new FakePartyRow("Imperial Archer", 12) { Screen = _screen });
            _screen.MainPartyComposition.InfantryCount = 20;
            _screen.MainPartyComposition.RangedCount = 12;
        }

        /// <summary>What F1 says, as speech gets it.</summary>
        private string AtF1()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            ScreenDescriptor party = registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM")!;
            return TextSanitizer.Sanitize(Assert.Single(new ScreenInPlay(party, _screen, Log).SaidAt(Key.F1)));
        }

        /// <summary>By the names the mouse shows over the four pictures. A kind nobody belongs to is left out, and so is a side without troops.</summary>
        [Fact]
        public void F1SaysHowManyOfEachKindThereAre()
        {
            Assert.Equal("Your troops: Infantry 20, Archers 12", AtF1());

            _screen.MainPartyComposition.CavalryCount = 5;
            _screen.MainPartyComposition.HorseArcherCount = 1;
            _screen.OtherPartyComposition.RangedCount = 3;
            Assert.Equal("Dismiss, troops: Archers 3. Your troops: Infantry 20, Archers 12, Cavalry 5, Mounted Archers 1", AtF1());
        }

        /// <summary>
        /// What the changes do comes first, in the screen's order. A line shows only while it has
        /// something to say. Which horses are used is the tooltip over their line.
        /// </summary>
        [Fact]
        public void WhatTheChangesDo_ComesFirst()
        {
            _screen.GoldChangeText = "You will pay 120" + Coin;
            Assert.Equal("You will pay 120 Denars. Your troops: Infantry 20, Archers 12", AtF1());

            _screen.MoraleChangeText = "You will lose 3" + Morale;
            _screen.HorseChangeText = "You will use 2 horses for upgrades.";
            _screen.UsedHorsesHint = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow("Sumpter Horse", "1"),
                new FakeTooltipRow("Steppe Horse", "1"),
                new FakeTooltipRow(string.Empty, string.Empty),
                new FakeTooltipRow("Total", "2"),
            });
            _screen.InfluenceChangeText = "You will gain 1" + Influence;
            Assert.Equal(
                "You will lose 3 Morale. You will pay 120 Denars. "
                + "You will use 2 horses for upgrades. Sumpter Horse: 1. Steppe Horse: 1. Total: 2. "
                + "You will gain 1 Influence. Your troops: Infantry 20, Archers 12",
                AtF1());
        }

        /// <summary>
        /// The bar over a mission's troops, and over those of an alley, counts the healthy ones of
        /// as many as are wanted, or as there is room for. It has no words on the screen.
        /// </summary>
        [Fact]
        public void TheBarOfAMission_IsSaidInNumbers()
        {
            _screen.OtherPartyNameLbl = "Select troops for mission";
            _screen.PartyScreenLogic.LeftPartyName = new FakeTextObject("Select troops for mission");
            _screen.ArePrisonersRelevantOnCurrentMode = false;
            _screen.OtherPartyComposition.InfantryCount = 4;
            _screen.QuestProgressCurrentCount = 3;
            _screen.QuestProgressRequiredCount = 11;
            Assert.Equal("Select troops for mission: Infantry 4. Your troops: Infantry 20, Archers 12", AtF1());

            _screen.ShowQuestProgress = true;
            Assert.Equal("Progress bar: 3 of 11. Select troops for mission: Infantry 4. Your troops: Infantry 20, Archers 12", AtF1());
        }
    }
}

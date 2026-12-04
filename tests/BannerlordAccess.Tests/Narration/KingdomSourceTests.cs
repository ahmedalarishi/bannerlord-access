using System;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The kingdom screen against game version 1.5.7 (K on the map): one list, the category row
    /// first, then the leader, the shown tab's entries and their actions, and the kingdom's own
    /// two buttons. Browsing an entry selects it in the game, so the action rows act on the entry
    /// last focused. Round 116, step 4 of the plan: every row is pinned over fakes that stand for
    /// the game's own view models, with the game's own texts. The screen has not been in the
    /// field yet: X2 of docs/FIELD-TESTS.md waits for a kingdom. Where a pinned line differs from
    /// what the screen shows, the line names the open question that holds it.
    /// </summary>
    public class KingdomSourceTests : ScreenBuilderTests
    {
        private const string Screen = KingdomTypes.Management + "KingdomManagementVM";

        private readonly FakeKingdomScreen _kingdom = new FakeKingdomScreen();

        /// <summary>
        /// A fief's row reads what the screen's row shows and the game fills: the prosperity and
        /// the defenders, the men of the garrison. The game's view model also has a garrison, a
        /// militia and a governor for the row, and never fills them (read from the game's code,
        /// v1.5.7): read, they said 0 for every fief.
        /// </summary>
        [Fact]
        public void AFiefReadsItsProsperityAndItsDefenders_TheNumbersOfTheScreensRow()
        {
            _kingdom.SetSelectedCategory(1);
            _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220, "Ryibelet", "Hertogea");
            _kingdom.Settlement.Add("Sargot", "Aldric", 1850, 120);

            Assert.Equal(
                new[]
                {
                    "Fiefs tab, 2 of 5",
                    "Leader: Derthert",
                    "Pravend, owner Derthert, prosperity 5200, defenders 220, 2 villages, selected",
                    "Sargot, owner Aldric, prosperity 1850, defenders 120",
                    "Propose: Pravend, costs 100 influence. "
                        + "Bring forward the proposal to give this settlement to someone else (Low support)",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(Source()));
        }

        /// <summary>
        /// A clan's row reads its tier as the game words it, without the space the game's text
        /// ends with ("Clan Tier: {TIER} ", read from the game's strings, v1.5.7): no space
        /// stands before the comma that follows it.
        /// </summary>
        [Fact]
        public void AClansTierStandsWithoutTheSpaceTheGamesTextEndsWith()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650);

            Assert.Equal(
                "dey Meroc, ruling clan, Clan Tier: 6, influence 1650, members 9, fiefs 4, selected",
                Spoken(Source())[2]);
        }

        /// <summary>
        /// A clan reads its numbers in the order of the screen's columns, Influence, Members and
        /// Fiefs, each after its column's word. The Clans tab and the gift popup show the same
        /// clan row, so both lists read it alike (read from the screen's prefabs, v1.5.7).
        /// </summary>
        [Fact]
        public void AClanReadsItsNumbersInTheOrderOfTheScreensColumns_InBothLists()
        {
            _kingdom.Clan.Add("dey Tervagne", 0, 4, 7, 2, 610);
            _kingdom.GiftFief.Add("dey Tervagne", 2, 7, 610);

            Assert.Equal("dey Tervagne, Clan Tier: 4, influence 610, members 7, fiefs 2, selected", Spoken(Source())[2]);
            Assert.Equal("dey Tervagne, influence 610, members 7, fiefs 2", Spoken(GiftPopup())[0]);
        }

        /// <summary>
        /// An army reads the columns of the screen's row in their order, Army Name, Leader,
        /// Strength, Parties and Location, then what the selected army's panel adds: its cohesion
        /// and what it does, which the game writes with a link (read from the screen's prefabs and
        /// the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void AnArmyReadsTheColumnsOfTheScreensRowInTheirOrder()
        {
            _kingdom.SetSelectedCategory(3);
            _kingdom.Army.Add(
                "Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend",
                "Besieging <a style=\"Link.Settlement\" href=\"event:Settlement.castle_V1\"><b>Sargot</b></a>");

            Assert.Equal(
                "Derthert's Army, leader Derthert, 450 men, 4 parties, Near Pravend, cohesion 80, Besieging Sargot, selected",
                Spoken(Source())[2]);
        }

        /// <summary>
        /// A kingdom at peace reads its agreements as the screen shows them: each an icon named
        /// on hover, "Trade Agreement" or "Alliance", with the game's "Expires in 12 days." beside
        /// it, the trade agreement first (read from the game's code and the screen's prefab,
        /// v1.5.7). The mod's own "until" before the game's text read "alliance until Expires in
        /// 30 days.".
        /// </summary>
        [Fact]
        public void AKingdomAtPeaceReadsItsAgreementsInTheGamesWords()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomTruce truce = _kingdom.Diplomacy.AddTruce("Sturgia");
            truce.HasAlliance = true;
            truce.AllianceEndTimeStr = "Expires in 30 days.";
            truce.HasTradeAgreement = true;
            truce.TradeAgreementEndTimeStr = "Expires in 12 days.";

            Assert.Equal(
                "Sturgia, Trade Agreement: Expires in 12 days., Alliance: Expires in 30 days., selected",
                Spoken(Source())[4]);
        }

        /// <summary>
        /// The leader row and the war strategy row join the game's label and its value through
        /// the shared joiner, as every screen does: a label that arrives ending in a colon, as
        /// the game's labels do on other screens, still gives one colon.
        /// </summary>
        [Fact]
        public void TheLeaderAndTheWarStrategyJoinTheGamesLabelsThroughTheSharedJoiner()
        {
            _kingdom.LeaderText = "Leader:";
            _kingdom.SetSelectedCategory(4);
            _kingdom.Diplomacy.AddWar("Battania", "For 32 days", 3, 420, 380);
            _kingdom.Diplomacy.BehaviorSelectionTitle = "War Strategy:";

            string[] spoken = Spoken(Source());
            Assert.Equal("Leader: Derthert", spoken[1]);
            Assert.Contains("War Strategy: Balanced, 1 of 3", spoken);
        }

        /// <summary>
        /// The leave or abdicate button, when the game has disabled it, says the game's reason:
        /// the text its hover shows (KingdomManagementVM.KingdomActionHint, a tooltip built from a
        /// text delegate, read from the game's code and the screen's prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void TheLeaveButtonSaysTheGamesReasonWhenItIsDisabled()
        {
            _kingdom.IsKingdomActionEnabled = false;
            _kingdom.KingdomActionHint = new FakeBasicTooltip(() => "You can't leave the kingdom while in an army");
            ListSource source = Source();
            int leave = Array.IndexOf(Spoken(source), "Leave Kingdom");

            Assert.True(source.IsDisabledAt(leave));
            Assert.Equal("You can't leave the kingdom while in an army", source.DisabledReasonAt!(leave));
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Screen)!;
        }

        private static ScreenDescriptor Popup(string property) =>
            Descriptor().AutoPopups!.Single(popup => popup.PopupProperty == property).Descriptor;

        private ListSource Source() => Descriptor().CustomListSource!(_kingdom, Log)!;

        private ListSource GiftPopup() => ViewModelListSourceFactory.TryCreate(_kingdom.GiftFief, Popup("GiftFief"), Log)!;
    }
}

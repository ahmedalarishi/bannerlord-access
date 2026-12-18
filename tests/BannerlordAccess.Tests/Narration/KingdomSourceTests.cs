using System;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The kingdom screen against game version 1.5.7 (K on the map): one list, the category row
    /// first, then the leader, the shown tab's entries and their actions, and the kingdom's own
    /// two buttons. Browsing an entry selects it in the game, so the action rows act on the entry
    /// last focused. Round 116, step 4 of the plan: every row is pinned over fakes that stand for
    /// the game's own view models, with the game's own texts. The screen has not been in the
    /// field yet: X2 and X17 to X19 of docs/FIELD-TESTS-SPECIAL.md wait for a kingdom. Where a
    /// pinned line says words of the mod's own, the line names the owner's ruling that keeps
    /// them, which docs/DECISIONS.md holds.
    /// </summary>
    public class KingdomSourceTests : ScreenBuilderTests
    {
        private const string Screen = KingdomTypes.Management + "KingdomManagementVM";

        private readonly FakeKingdomScreen _kingdom = new FakeKingdomScreen();

        /// <summary>
        /// A fief's row reads what the screen's row shows and the game fills: its name, its
        /// owner's portrait by name, the prosperity and the defenders, the men of the garrison.
        /// The row's box for villages is bound to a number the game's view model does not have,
        /// so it shows none; the view model's garrison, militia and governor for the row are never
        /// filled (FiefTuple and KingdomSettlementItemVM, read from the screen's prefab and the
        /// game's code, v1.5.7). The selected fief's panel follows as rows of its own, in the
        /// screen's order: its name, its owner, its stats as the clan screen reads them, its
        /// villages, then the action. The owner's answer to Q42.
        /// </summary>
        [Fact]
        public void AFiefReadsTheColumnsOfTheScreensRow_ThenTheSelectedFiefsPanel()
        {
            _kingdom.SetSelectedCategory(1);
            FakeKingdomFief pravend = _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220, "Ryibelet", "Hertogea");
            pravend.ItemProperties.Add(new FakeFiefStat { Name = "Walls", Value = "3" });
            pravend.ItemProperties.Add(new FakeFiefStat { Name = "Garrison", Value = "220", ChangeAmount = 2 });
            pravend.ItemProperties.Add(new FakeFiefStat { Name = "Loyalty", Value = "22", ChangeAmount = -1, IsWarning = true });
            _kingdom.Settlement.Add("Sargot", "Aldric", 1850, 120);
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Fiefs tab, 2 of 5",
                    "Leader: Derthert",
                    "Pravend, owner Derthert, prosperity 5200, defenders 220, selected",
                    "Sargot, owner Aldric, prosperity 1850, defenders 120",
                    "Pravend",
                    "Owner: Derthert",
                    "Walls: 3",
                    "Garrison: 220 (+2)",
                    "Loyalty: 22 (-1), warning",
                    "Villages: Ryibelet, Hertogea",
                    "Propose: Pravend, costs 100 influence. "
                        + "Bring forward the proposal to give this settlement to someone else (Low support)",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(source));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(4));
            Assert.Equal(
                new[] { "No action here.", "No action here.", "No action here." },
                new[] { 5, 8, 9 }.Select(source.ActivationRefusalAt!));
        }

        /// <summary>
        /// The selected clan's panel opens with its name and its tier as the game words it,
        /// without the space the game's text ends with ("Clan Tier: {TIER} ", read from the
        /// game's strings, v1.5.7): no space stands before the comma.
        /// </summary>
        [Fact]
        public void TheClansPanelReadsItsTier_WithoutTheSpaceTheGamesTextEndsWith()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650);
            ListSource source = Source();

            Assert.Equal("dey Meroc, Clan Tier: 6", source.TextAt(3));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(3));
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

            Assert.Equal("dey Tervagne, influence 610, members 7, fiefs 2, selected", Spoken(Source())[2]);
            Assert.Equal("dey Tervagne, influence 610, members 7, fiefs 2", Spoken(GiftPopup())[0]);
        }

        /// <summary>
        /// An army reads the columns of the screen's row in their order: Army Name, Leader,
        /// Strength, Parties and Location, the Parties column with the game's count of them
        /// (ArmyTuple, read from the screen's prefab, v1.5.7). Its cohesion and what it does are
        /// the panel's: the owner's answer to Q42.
        /// </summary>
        [Fact]
        public void AnArmyReadsTheColumnsOfTheScreensRowInTheirOrder()
        {
            _kingdom.SetSelectedCategory(3);
            _kingdom.Army.Add("Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend", "Besieging Sargot");

            Assert.Equal(
                "Derthert's Army, leader Derthert, 450 men, 4 parties, Near Pravend, selected",
                Spoken(Source())[2]);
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
            _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days").IsBehaviorSelectionEnabled = true;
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

        // ---- the screen and its first two rows ----

        /// <summary>
        /// The screen names itself and its keys. Browsing selects through the game's OnSelect;
        /// the game's own Enter and Escape close the screen, and its tab keys switch the tabs
        /// (GauntletKingdomScreen, read from the game's code, v1.5.7). The election and gift
        /// popups open on the game's schedule, inside the screen.
        /// </summary>
        [Fact]
        public void TheScreenNamesItself_ItsKeys_ItsTabs_AndItsTwoPopups()
        {
            ScreenDescriptor descriptor = Descriptor();

            Assert.Equal("Kingdom", descriptor.ScreenName);
            Assert.Equal(new[] { "Name" }, descriptor.AnnounceProperties);
            Assert.Equal(
                "The top row switches tabs with Left and Right; Tab works anywhere. "
                    + "Up and down browse; browsing selects. Space acts on the focused row. "
                    + "Enter or Escape closes the screen.",
                descriptor.AttachHint);
            Assert.Equal("OnSelect", descriptor.ItemFocusMethod);
            Assert.True(descriptor.SuppressEnterActivation);
            Assert.True(descriptor.AnnounceCurrentAfterActivate);
            Assert.Equal("SelectNextCategory", descriptor.TabNextMethod);
            Assert.Equal("SelectPreviousCategory", descriptor.TabPreviousMethod);
            Assert.Equal("Clans tab, 1 of 5", descriptor.TabAnnounce!(_kingdom, Log));
            Assert.Equal("Show", descriptor.TabChangeProperty);
            Assert.Equal(
                new[] { "Clan", "Settlement", "Policy", "Army", "Diplomacy", "Decision", "GiftFief" },
                descriptor.ChildViewModelProperties);
            Assert.Equal(
                new[] { ("Decision", "IsActive", "Decision"), ("GiftFief", "IsOpen", "Give settlement") },
                descriptor.AutoPopups!.Select(popup => (popup.PopupProperty, popup.VisibleProperty, popup.Descriptor.ScreenName)));
        }

        /// <summary>
        /// The first row is the category: Left and Right go round the game's five tabs both
        /// ways, as the game's own tab keys do, and the rows below follow the tab shown. The
        /// row itself says nothing: a tab that turned is said in one place, whatever turned it.
        /// </summary>
        [Fact]
        public void TheCategoryRowGoesRoundTheFiveTabsBothWays()
        {
            ListSource source = Source();
            string Turn(int direction)
            {
                Assert.Null(source.AdjustAt!(0, direction));
                return source.TextAt(0);
            }

            Assert.Equal("Clans tab, 1 of 5", source.TextAt(0));
            Assert.Equal("Fiefs tab, 2 of 5", Turn(1));
            Assert.True(_kingdom.Settlement.Show);
            Assert.Equal("Clans tab, 1 of 5", Turn(-1));
            Assert.Equal("Diplomacy tab, 5 of 5", Turn(-1));
            Assert.Equal("At War (0)", Spoken(source)[2]);
            Assert.Equal("Clans tab, 1 of 5", Turn(1));
        }

        /// <summary>
        /// Round 147: the game's own Q and E turn the tabs too, and nothing was said then.
        /// Whatever turned the tab, it is said once, when the game has finished the switch, and
        /// the cursor stands on the tab row, as in the smithy.
        /// </summary>
        [Fact]
        public void ATabThatTurned_IsSaidOnce_WhateverTurnedIt_AndDownReadsItFromItsTop()
        {
            var play = new ScreenInPlay(Descriptor(), _kingdom, Log);
            _kingdom.Reports = play.Report;
            play.Said(play.Keys.MoveNext);
            play.Said(play.Keys.MoveNext);
            play.Said(play.Keys.MoveNext);

            Assert.Equal(new[] { "Fiefs tab, 2 of 5" }, play.Said(_kingdom.SelectNextCategory)); // the game's E
            Assert.StartsWith("Leader: Derthert, 2 of ", Assert.Single(play.Said(play.Keys.MoveNext)));

            Assert.Equal(new[] { "Policies tab, 3 of 5" }, play.Said(play.Keys.NextTab));
            Assert.StartsWith("Leader: Derthert, 2 of ", Assert.Single(play.Said(play.Keys.MoveNext)));

            play.Said(play.Keys.MovePrevious);
            Assert.Equal(new[] { "Fiefs tab, 2 of 5" }, play.Said(() => play.Keys.AdjustCurrent(-1)));
            Assert.Equal(new[] { "Clans tab, 1 of 5" }, play.Said(() => play.Keys.AdjustCurrent(-1)));
        }

        /// <summary>A tab whose label the game leaves empty reads the mod's word for it, each tab its own.</summary>
        [Theory]
        [InlineData(0, "Clans tab, 1 of 5")]
        [InlineData(1, "Fiefs tab, 2 of 5")]
        [InlineData(2, "Policies tab, 3 of 5")]
        [InlineData(3, "Armies tab, 4 of 5")]
        [InlineData(4, "Diplomacy tab, 5 of 5")]
        public void ATabWithoutTheGamesLabelReadsTheModsWord(int tab, string expected)
        {
            _kingdom.ClansText = string.Empty;
            _kingdom.FiefsText = string.Empty;
            _kingdom.PoliciesText = string.Empty;
            _kingdom.ArmiesText = string.Empty;
            _kingdom.DiplomacyText = string.Empty;
            _kingdom.SetSelectedCategory(tab);

            Assert.Equal(expected, Source().TextAt(0));
        }

        /// <summary>
        /// The game always shows one tab, and opens on the one shown last (KingdomManagementVM,
        /// read from the game's code, v1.5.7). Should no tab read as shown, the first stands in,
        /// as it does in the game's own fallback for a tab it cannot open.
        /// </summary>
        [Fact]
        public void WithNoTabShownTheFirstStandsIn_AsInTheGamesOwnFallback()
        {
            _kingdom.Clan.Show = false;
            _kingdom.Settlement.Show = false;
            _kingdom.Policy.Show = false;
            _kingdom.Army.Show = false;
            _kingdom.Diplomacy.Show = false;

            Assert.Equal("Clans tab, 1 of 5", Source().TextAt(0));
        }

        // ---- Clans ----

        /// <summary>
        /// The Clans tab reads each clan as the screen's row shows it: its kind, its name and the
        /// columns Influence, Members and Fiefs. The selected clan's panel follows as rows of its
        /// own, in the screen's order: its name with its tier, its members and its fiefs under
        /// the game's words, then Support and Expel, each with its cost and the game's
        /// explanation (ClanTuple and ClansPanel, read from the screen's prefabs, v1.5.7). The
        /// owner's answer to Q42. Q43 kept the words for the clan's kind, an icon on the screen.
        /// </summary>
        [Fact]
        public void TheClansTabReadsEachClansColumns_ThenTheSelectedClansPanel()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650).WithMembers("Derthert", "Aldric").WithFiefs("Pravend", "Sargot");
            _kingdom.Clan.Add("dey Tervagne", 0, 4, 7, 2, 610);
            _kingdom.Clan.Add("Company of the Golden Boar", 2, 3, 5, 0, 120);
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Clans tab, 1 of 5",
                    "Leader: Derthert",
                    "dey Meroc, ruling clan, influence 1650, members 9, fiefs 4, selected",
                    "dey Tervagne, influence 610, members 7, fiefs 2",
                    "Company of the Golden Boar, mercenary, influence 120, members 5, fiefs 0",
                    "dey Meroc, Clan Tier: 6",
                    "Members: Derthert, Aldric",
                    "Fiefs: Pravend, Sargot",
                    "Support dey Meroc: costs 50 influence. "
                        + "Spend your own influence to increase the influence of the selected clan",
                    "Propose: expel dey Meroc, costs 200 influence. "
                        + "Propose to expel this clan from the kingdom (Low support)",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(source));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(5));
            Assert.Equal(
                new[] { "No action here.", "No action here.", "No action here." },
                new[] { 5, 6, 7 }.Select(source.ActivationRefusalAt!));
        }

        /// <summary>
        /// A clan without fiefs has no fiefs line in its panel: the screen shows the heading over
        /// an empty grid, and the clan's row already says "fiefs 0". The game's labels are read,
        /// as "Membres" in another language.
        /// </summary>
        [Fact]
        public void AClanWithoutFiefsHasNoFiefsLine_AndTheLabelsAreTheGames()
        {
            _kingdom.Clan.MembersText = "Membres";
            _kingdom.Clan.Add("Company of the Golden Boar", 2, 3, 5, 0, 120).WithMembers("Ira");

            Assert.Equal(
                new[] { "Company of the Golden Boar, Clan Tier: 3", "Membres: Ira" },
                Spoken(Source()).Skip(3).Take(2));
            Assert.DoesNotContain(Spoken(Source()), line => line.StartsWith("Fiefs", StringComparison.Ordinal));
        }

        /// <summary>Browsing a clan selects it in the game, so Support and Expel act on the clan last browsed.</summary>
        [Fact]
        public void BrowsingAClanSelectsItInTheGame_AndSupportAndExpelActOnIt()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650);
            _kingdom.Clan.Add("dey Tervagne", 0, 4, 7, 2, 610);
            ListSource source = Source();

            Focus(source, 3);
            new ListNavigator(source).Activate(5);
            new ListNavigator(source).Activate(6);

            string[] spoken = Spoken(source);
            Assert.Equal("dey Meroc, ruling clan, influence 1650, members 9, fiefs 4", spoken[2]);
            Assert.Equal("dey Tervagne, influence 610, members 7, fiefs 2, selected", spoken[3]);
            Assert.Equal("dey Tervagne, Clan Tier: 4", spoken[4]);
            Assert.StartsWith("Support dey Tervagne: ", spoken[5], StringComparison.Ordinal);
            Assert.Equal(new[] { "Support dey Tervagne", "Expel dey Tervagne" }, _kingdom.Clan.Pressed);
        }

        /// <summary>
        /// Support and Expel, when the game greys them out, say the game's reason: the button's
        /// hover. Each is greyed out by its own gate, so the other stays open.
        /// </summary>
        [Fact]
        public void SupportAndExpelSayTheGamesReasonWhenTheGameGreysThemOut()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650);
            _kingdom.Clan.SupportHint.HintText = "Mercenaries cannot support other clans.";
            _kingdom.Clan.ExpelHint.HintText = "You cannot expel a ruling clan.";
            ListSource source = Source();

            _kingdom.Clan.CanSupportCurrentClan = false;
            Assert.True(source.IsDisabledAt(4));
            Assert.Equal("Mercenaries cannot support other clans.", source.DisabledReasonAt!(4));
            Assert.False(source.IsDisabledAt(5));

            _kingdom.Clan.CanSupportCurrentClan = true;
            _kingdom.Clan.CanExpelCurrentClan = false;
            Assert.False(source.IsDisabledAt(4));
            Assert.True(source.IsDisabledAt(5));
            Assert.Equal("You cannot expel a ruling clan.", source.DisabledReasonAt!(5));
        }

        /// <summary>
        /// With nothing selected, as with no clan in the list, a tab says the screen's words in
        /// place of the selected entry's panel and its buttons, as "No Clan Selected"
        /// (KingdomCategoryVM and the tabs' prefabs, read from the game's code and the screen's
        /// prefabs, v1.5.7). Create Army stays: it stands under the list, not in the panel. Space
        /// on the words says there is no action. The owner's answer to Q44.
        /// </summary>
        [Theory]
        [InlineData(0, "No Clan Selected", "Leader: Derthert")]
        [InlineData(1, "No Settlement Selected", "Leader: Derthert")]
        [InlineData(2, "No Policy Selected", "Other Policies (0)")]
        [InlineData(3, "No Army Selected", "Create Army")]
        [InlineData(4, "No War Selected", "At Peace (0)")]
        public void WithNothingSelected_ATabSaysTheScreensWords_InPlaceOfThePanel(int tab, string words, string before)
        {
            _kingdom.SetSelectedCategory(tab);
            ListSource source = Source();
            string[] spoken = Spoken(source);
            int index = Array.IndexOf(spoken, words);

            Assert.Equal(before, spoken[index - 1]);
            Assert.Equal(new[] { "Leave Kingdom", "Change kingdom name" }, spoken.Skip(index + 1));
            Assert.Equal("No action here.", source.ActivationRefusalAt!(index));
        }

        /// <summary>
        /// The words are the game's, read again on every call, and follow the game's own flag:
        /// the game can hold a clan as selected and still show "No Clan Selected", as it does
        /// while a vote to expel that clan waits (KingdomClanVM.SetCurrentSelectedClan, read from
        /// the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void TheWordsAreTheGames_AndFollowTheGamesOwnFlag()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650);
            _kingdom.Clan.IsAcceptableItemSelected = false;
            _kingdom.Clan.NoItemSelectedText = "Aucun clan choisi";

            Assert.Equal(
                new[]
                {
                    "Clans tab, 1 of 5",
                    "Leader: Derthert",
                    "dey Meroc, ruling clan, influence 1650, members 9, fiefs 4, selected",
                    "Aucun clan choisi",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(Source()));
        }

        // ---- Fiefs ----

        /// <summary>
        /// The fief action acts on the fief last browsed, and reads by the case as the game words
        /// it: a fief of your own is gifted, without a cost (KingdomSettlementVM, read from the
        /// game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void TheFiefActionActsOnTheFiefLastBrowsed_AndAGiftHasNoCost()
        {
            _kingdom.SetSelectedCategory(1);
            _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220);
            _kingdom.Settlement.Add("Sargot", "Aldric", 1850, 120);
            ListSource source = Source();

            Focus(source, 3);
            _kingdom.Settlement.AnnexText = "Gift";
            _kingdom.Settlement.HasCost = false;
            _kingdom.Settlement.AnnexActionExplanationText = "Gift this settlement to a clan in your kingdom.";
            new ListNavigator(source).Activate(6);

            Assert.Equal(new[] { "Sargot", "Owner: Aldric" }, Spoken(source).Skip(4).Take(2));
            Assert.Equal("Gift: Sargot. Gift this settlement to a clan in your kingdom.", Spoken(source)[6]);
            Assert.Equal(new[] { "Gift Sargot" }, _kingdom.Settlement.Pressed);
        }

        /// <summary>The fief action, when the game greys it out, says the game's reason.</summary>
        [Fact]
        public void TheFiefActionSaysTheGamesReasonWhenTheGameGreysItOut()
        {
            _kingdom.SetSelectedCategory(1);
            _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220);
            _kingdom.Settlement.CanAnnexCurrentSettlement = false;
            _kingdom.Settlement.AnnexHint.HintText = "Mercenaries cannot annex settlements.";
            ListSource source = Source();

            Assert.True(source.IsDisabledAt(5));
            Assert.Equal("Mercenaries cannot annex settlements.", source.DisabledReasonAt!(5));
        }

        // ---- Policies ----

        /// <summary>
        /// The Policies tab reads both lists, each under its heading with its count, as the
        /// screen shows them side by side: the active policies, then the others
        /// (PoliciesPanel, read from the screen's prefab, v1.5.7). The game selects the first
        /// active policy when the tab opens (KingdomPoliciesVM, read from the game's code,
        /// v1.5.7). No row switches between the lists: the screen has none. The owner's answer
        /// to Q39. A policy's row reads its name, then what the policy is: the screen's row shows
        /// the name alone, and the owner ruled in round 152 that the row explains itself (note
        /// 6.1). The description is the policy's own (KingdomPolicyItemVM.Explanation).
        /// </summary>
        [Fact]
        public void ThePoliciesTabReadsBothLists_EachUnderItsHeading()
        {
            _kingdom.SetSelectedCategory(2);
            _kingdom.Policy.Add(true, "Feudal Inheritance", "Fiefs pass to the clan's heirs.", "Clans gain more influence");
            _kingdom.Policy.Add(false, "Land Tax", "Landowners pay a tax on their lands.", "More tax from villages", "Less loyalty in towns");
            _kingdom.Policy.Add(false, "Serfdom", "Peasants are bound to the land.", "More food from villages");
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Policies tab, 3 of 5",
                    "Leader: Derthert",
                    "Active Policies (1)",
                    "Feudal Inheritance, selected. Fiefs pass to the clan's heirs.",
                    "Other Policies (2)",
                    "Land Tax. Landowners pay a tax on their lands.",
                    "Serfdom. Peasants are bound to the land.",
                },
                Spoken(source).Take(7));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(2));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(4));
        }

        /// <summary>
        /// The selected policy's panel follows the lists as rows of its own, in the screen's
        /// order: its name, its description, its effects one to a line, the support for it in
        /// the game's words with the percentage the bar carries, then the button with its cost and
        /// the game's explanation (PoliciesPanel, read from the screen's prefab, v1.5.7). The
        /// owner's answer to Q42. Q43 kept the word "likelihood" after the percentage.
        /// </summary>
        [Fact]
        public void TheSelectedPolicysPanelFollowsTheLists()
        {
            _kingdom.SetSelectedCategory(2);
            _kingdom.Policy.Add(true, "Feudal Inheritance", "Fiefs pass to the clan's heirs.", "Clans gain more influence");
            _kingdom.Policy.Add(false, "Land Tax", "Landowners pay a tax on their lands.", "More tax from villages", "Less loyalty in towns");
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Feudal Inheritance",
                    "Fiefs pass to the clan's heirs.",
                    "Clans gain more influence",
                    "Support for abolishing: 45% likelihood",
                    "Propose: Feudal Inheritance, costs 100 influence. Consider abolishing this policy",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(source).Skip(6));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(6));
            Assert.Equal(
                new[] { "No action here.", "No action here.", "No action here." },
                new[] { 7, 8, 9 }.Select(source.ActivationRefusalAt!));
        }

        /// <summary>
        /// The game splits a policy's effects at its line breaks (KingdomPolicyItemVM, read from
        /// the game's code, v1.5.7), so a text that ends in one leaves an empty line, which the
        /// screen shows as a bullet without words (PoliciesPanel, v1.5.7). The panel leaves such
        /// a line out: a row that says nothing tells the player nothing.
        /// </summary>
        [Fact]
        public void AnEmptyLineOfAPolicysEffectsIsLeftOut()
        {
            _kingdom.SetSelectedCategory(2);
            _kingdom.Policy.Add(true, "Feudal Inheritance", "Fiefs pass to the clan's heirs.", "Clans gain more influence", " ");
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Feudal Inheritance",
                    "Fiefs pass to the clan's heirs.",
                    "Clans gain more influence",
                    "Support for abolishing: 45% likelihood",
                },
                Spoken(source).Skip(5).Take(4));
        }

        /// <summary>
        /// Browsing a policy of either list selects it in the game, and the one button acts on
        /// it: on a policy that is not active it proposes to enact it.
        /// </summary>
        [Fact]
        public void BrowsingAPolicyOfEitherListSelectsIt_AndTheButtonActsOnIt()
        {
            _kingdom.SetSelectedCategory(2);
            _kingdom.Policy.Add(true, "Feudal Inheritance", "Fiefs pass to the clan's heirs.", "Clans gain more influence");
            _kingdom.Policy.Add(false, "Land Tax", "Landowners pay a tax on their lands.", "More tax from villages", "Less loyalty in towns");
            ListSource source = Source();

            Focus(source, 5);
            new ListNavigator(source).Activate(11);

            string[] spoken = Spoken(source);
            Assert.Equal("Feudal Inheritance. Fiefs pass to the clan's heirs.", spoken[3]);
            Assert.Equal("Land Tax, selected. Landowners pay a tax on their lands.", spoken[5]);
            Assert.Equal(
                new[]
                {
                    "Land Tax",
                    "Landowners pay a tax on their lands.",
                    "More tax from villages",
                    "Less loyalty in towns",
                    "Support for enacting: 45% likelihood",
                    "Propose: Land Tax, costs 100 influence. Consider enacting this policy",
                },
                spoken.Skip(6).Take(6));
            Assert.Equal(new[] { "Propose Land Tax" }, _kingdom.Policy.Pressed);
        }

        /// <summary>The policy button, when the game greys it out, says the game's reason.</summary>
        [Fact]
        public void ThePolicyButtonSaysTheGamesReasonWhenTheGameGreysItOut()
        {
            _kingdom.SetSelectedCategory(2);
            _kingdom.Policy.Add(true, "Feudal Inheritance", "Fiefs pass to the clan's heirs.");
            _kingdom.Policy.CanProposeOrDisavowPolicy = false;
            _kingdom.Policy.DoneHint.HintText = "You don't have enough influence.";
            ListSource source = Source();

            Assert.True(source.IsDisabledAt(8));
            Assert.Equal("You don't have enough influence.", source.DisabledReasonAt!(8));
        }

        // ---- Armies ----

        /// <summary>
        /// The Armies tab reads each army's row, then Create Army, which stands under the list,
        /// then the selected army's panel as rows of its own, in the screen's order: its name as
        /// a heading; its men and its cohesion in the game's words; what it does, which the game
        /// writes with a link, and the map button beside it; its parties by name under the
        /// game's heading; then the buttons (ArmiesPanel, read from the screen's prefab, v1.5.7).
        /// The owner's answer to Q42. Q43 kept "your army", where the screen shows the player's
        /// portrait.
        /// </summary>
        [Fact]
        public void TheArmiesTabReadsEachArmysColumns_ThenTheSelectedArmysPanel()
        {
            _kingdom.SetSelectedCategory(3);
            _kingdom.Army.Add(
                    "Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend",
                    "Besieging <a style=\"Link.Settlement\" href=\"event:Settlement.castle_V1\"><b>Sargot</b></a>")
                .WithParties("Derthert's Party", "Aldric's Party");
            _kingdom.Army.Add("Polmarc's Army", "Polmarc", 2, 120, 100, "Pravend", "Waiting").IsMainArmy = true;
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Armies tab, 4 of 5",
                    "Leader: Derthert",
                    "Derthert's Army, leader Derthert, 450 men, 2 parties, Near Pravend, selected",
                    "Polmarc's Army, leader Polmarc, 120 men, 2 parties, Pravend, your army",
                    "Create Army",
                    "Derthert's Army",
                    "Men Count: 450",
                    "Cohesion: 80",
                    "Besieging Sargot",
                    "Show on map",
                    "Parties: Derthert's Party, Aldric's Party",
                    "Disband: Derthert's Army, costs 100 influence. Force this army to disband",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(source));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(5));
            Assert.Equal(
                new[] { "No action here.", "No action here.", "No action here.", "No action here." },
                new[] { 6, 7, 8, 10 }.Select(source.ActivationRefusalAt!));
        }

        /// <summary>
        /// The panel's one button goes by whose army it is, as the screen shows one at a time:
        /// Manage for your own army, Disband for another's, each with the game's line over it
        /// (ArmiesPanel, read from the screen's prefab, v1.5.7). The map button is an icon, and
        /// reads the game's name for it alone. The owner's answer to Q40.
        /// </summary>
        [Fact]
        public void YourOwnArmyHasManage_AnotherHasDisband_EachWithTheGamesLine()
        {
            _kingdom.SetSelectedCategory(3);
            _kingdom.Army.Add("Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend", "Besieging Sargot");
            _kingdom.Army.Add("Polmarc's Army", "Polmarc", 2, 120, 100, "Pravend", "Waiting").IsMainArmy = true;
            _kingdom.Army.ShowOnMapHint.HintText = "Montrer sur la carte";
            ListSource source = Source();

            Focus(source, 3);

            Assert.Equal(
                new[]
                {
                    "Montrer sur la carte",
                    "Parties: party 1, party 2",
                    "Manage: Polmarc's Army. Manage your army",
                    "Leave Kingdom",
                },
                Spoken(source).Skip(9).Take(4));
        }

        /// <summary>
        /// The panel shows the army's ships beside its men and its cohesion only while it has
        /// any (ArmiesPanel, read from the screen's prefab, v1.5.7). Without the naval expansion
        /// no party has a ship (read from the game's code, v1.5.7), so there the line never shows.
        /// </summary>
        [Fact]
        public void AnArmysShipsAreReadOnlyWhileItHasAny()
        {
            _kingdom.SetSelectedCategory(3);
            FakeKingdomArmy army = _kingdom.Army.Add("Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend", "Waiting");
            army.ShipCount = 3;
            ListSource source = Source();

            Assert.Equal(new[] { "Men Count: 450", "Cohesion: 80", "Ships: 3", "Waiting" }, Spoken(source).Skip(5).Take(4));

            army.ShipCount = 0;
            Assert.Equal(new[] { "Men Count: 450", "Cohesion: 80", "Waiting" }, Spoken(source).Skip(5).Take(3));
        }

        /// <summary>
        /// What the army does and the map button beside it show only while the game can show
        /// the army on the map, that is while what it does concerns a settlement or a party
        /// (KingdomArmyVM and ArmiesPanel, read from the game's code and the screen's prefab,
        /// v1.5.7). Otherwise the panel leaves both out.
        /// </summary>
        [Fact]
        public void WhereTheGameCannotShowTheArmy_ThePanelLeavesOutWhatItDoesAndTheMapButton()
        {
            _kingdom.SetSelectedCategory(3);
            _kingdom.Army.Add("Derthert's Army", "Derthert", 2, 450, 80, "Near Pravend", "Waiting");
            _kingdom.Army.CanShowLocationOfCurrentArmy = false;

            Assert.Equal(new[] { "Cohesion: 80", "Parties: party 1, party 2" }, Spoken(Source()).Skip(6).Take(2));
        }

        /// <summary>
        /// The army buttons act through the game's own methods, on the army last browsed. Create
        /// Army calls the same method as Manage, as the screen's button does (ArmiesPanel, read
        /// from the screen's prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void TheArmyButtonsActOnTheArmyLastBrowsed()
        {
            _kingdom.SetSelectedCategory(3);
            _kingdom.Army.Add("Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend", "Besieging Sargot");
            _kingdom.Army.Add("Polmarc's Army", "Polmarc", 3, 300, 60, "Sargot", "Waiting").IsMainArmy = true;
            _kingdom.Army.CanManageCurrentArmy = true;
            ListSource source = Source();

            Focus(source, 3);
            new ListNavigator(source).Activate(4);
            new ListNavigator(source).Activate(11);
            new ListNavigator(source).Activate(9);
            Focus(source, 2);
            new ListNavigator(source).Activate(11);

            Assert.Equal(
                new[] { "Manage Polmarc's Army", "Manage Polmarc's Army", "Show Polmarc's Army", "Disband Derthert's Army" },
                _kingdom.Army.Pressed);
        }

        /// <summary>
        /// A greyed-out army button says the game's reason. Each is greyed out by its own gate:
        /// opened one at a time, only that one opens.
        /// </summary>
        [Fact]
        public void TheArmyButtonsSayTheGamesReason()
        {
            _kingdom.SetSelectedCategory(3);
            FakeKingdomArmy army = _kingdom.Army.Add("Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend", "Besieging Sargot");
            _kingdom.Army.CanCreateArmy = false;
            _kingdom.Army.CreateArmyHint.HintText = "You don't have enough influence.";
            _kingdom.Army.ManageArmyHint.HintText = "You cannot manage an army during a battle.";
            _kingdom.Army.CanDisbandCurrentArmy = false;
            _kingdom.Army.DisbandHint.HintText = "You cannot disband an army while you're in that army.";
            ListSource source = Source();
            int[] buttons = { 3, 10 };

            Assert.Equal(new[] { true, true }, buttons.Select(source.IsDisabledAt));
            Assert.Equal(
                new[] { "You don't have enough influence.", "You cannot disband an army while you're in that army." },
                buttons.Select(source.DisabledReasonAt!));
            army.IsMainArmy = true;
            Assert.True(source.IsDisabledAt(10));
            Assert.Equal("You cannot manage an army during a battle.", source.DisabledReasonAt!(10));

            _kingdom.Army.CanCreateArmy = true;
            Assert.Equal(new[] { false, true }, buttons.Select(source.IsDisabledAt));
            _kingdom.Army.CanManageCurrentArmy = true;
            Assert.Equal(new[] { false, false }, buttons.Select(source.IsDisabledAt));
            army.IsMainArmy = false;
            Assert.True(source.IsDisabledAt(10));
            _kingdom.Army.CanDisbandCurrentArmy = true;
            Assert.False(source.IsDisabledAt(10));
        }

        // ---- Diplomacy ----

        /// <summary>
        /// The Diplomacy tab reads its two lists, each under its heading with its count, and each
        /// row as the screen's row shows it: a war its enemy's name; a kingdom at peace its name,
        /// then its icons by the names their hovers give (WarTuple and TruceTuple, read from the
        /// screen's prefabs, v1.5.7). The war and peace icons on every row say what the list's
        /// heading says. Then the selected kingdom's panel, as rows of its own in the screen's
        /// order: the title; your kingdom and the other on either side of it, each with its
        /// leader and its clans, the war's days between them; under it the war strategy on the
        /// left and the other kingdom's other wars on the right; the bars, each with the number
        /// at either end; the two toggles beside them; then the proposals (DiplomacyPanel,
        /// v1.5.7). The owner's answers to Q42 and Q41: no war score, which the screen does not
        /// show, and the casualties as the numbers at the ends of their bar.
        /// </summary>
        [Fact]
        public void TheDiplomacyTabReadsItsRows_ThenTheSelectedWarsPanel()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomWar war = _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days");
            war.IsBehaviorSelectionEnabled = true;
            war.Faction1OwnedClans.Add(new FakeDiplomacyFaction("dey Meroc"));
            war.Faction1OwnedClans.Add(new FakeDiplomacyFaction("dey Tervagne"));
            war.Faction2OwnedClans.Add(new FakeDiplomacyFaction("fen Derngil"));
            war.Faction2OtherWars.Add(new FakeDiplomacyFaction("Sturgia"));
            war.Stats.Add(new FakeWarStat("Total Strength", 5200, 4100));
            war.Stats.Add(new FakeWarStat("Casualties Inflicted", 380, 420));
            _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad").TributePaid = 50;
            _kingdom.Diplomacy.Actions.Add(new FakeDiplomacyAction("Propose", "Consider making peace (Low support)", 150));
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Diplomacy tab, 5 of 5",
                    "Leader: Derthert",
                    "At War (1)",
                    "Battania, selected",
                    "At Peace (1)",
                    "Sturgia, Receiving Tribute from Vlandia",
                    "Vlandia, At War, Battania",
                    "Vlandia, leader Derthert",
                    "Clans: dey Meroc, dey Tervagne",
                    "For 32 days",
                    "Battania, leader Caladog",
                    "Clans: fen Derngil",
                    "War Strategy: Balanced, 1 of 3",
                    "Battania, At War: Sturgia",
                    "Total Strength: Vlandia 5200, Battania 4100",
                    "Casualties Inflicted: Vlandia 380, Battania 420",
                    "Show kingdom comparison bars, selected",
                    "Show recent events in this war",
                    "Consider making peace (Low support), Propose, costs 150 influence",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(source));
            Assert.Equal(new[] { RowMarks.Heading, RowMarks.Heading, RowMarks.Heading }, new[] { 2, 4, 6 }.Select(source.MarksAt!));
            Assert.Equal(
                Enumerable.Repeat("No action here.", 8),
                new[] { 7, 8, 9, 10, 11, 13, 14, 15 }.Select(source.ActivationRefusalAt!));
        }

        /// <summary>
        /// A kingdom at peace reads its row's icons by their hovers' names, in the row's order:
        /// the tribute, by who pays it, then the trade agreement and the alliance. Its panel reads
        /// the tribute under the kingdom that pays it, each agreement with the game's "Expires in
        /// 12 days." beside it, and the bars (read from the screen's prefabs and the game's code,
        /// v1.5.7). The owner's answers to Q42 and Q41.
        /// </summary>
        [Fact]
        public void AKingdomAtPeaceReadsItsRowsIcons_ThenItsPanel()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomTruce truce = _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad");
            truce.TributePaid = 50;
            truce.Faction1TributeText = "Paying 50 per day, 20 days remaining.";
            truce.HasTradeAgreement = true;
            truce.TradeAgreementEndTimeStr = "Expires in 12 days.";
            truce.HasAlliance = true;
            truce.AllianceEndTimeStr = "Expires in 30 days.";
            truce.Stats.Add(new FakeWarStat("Tribute Received", 0, 1000));

            Assert.Equal(
                new[]
                {
                    "Sturgia, Receiving Tribute from Vlandia, Trade Agreement, Alliance, selected",
                    "Vlandia, At Peace, Sturgia",
                    "Vlandia, leader Derthert, Paying 50 per day, 20 days remaining.",
                    "Sturgia, leader Raganvad",
                    "Trade Agreement: Expires in 12 days.",
                    "Alliance: Expires in 30 days.",
                    "Tribute Received: Vlandia 0, Sturgia 1000",
                    "Leave Kingdom",
                },
                Spoken(Source()).Skip(4).Take(8));
        }

        /// <summary>
        /// Where the other kingdom pays the tribute, its row's icon says so, and the panel reads
        /// the tribute under that kingdom, where the screen shows it (Q41).
        /// </summary>
        [Fact]
        public void ATributeTheOtherKingdomPaysIsReadUnderIt()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomTruce truce = _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad");
            truce.TributePaid = -50;
            truce.Faction2TributeText = "Paying 50 per day, 20 days remaining.";

            Assert.Equal(
                new[]
                {
                    "Sturgia, Paying Tribute to Vlandia, selected",
                    "Vlandia, At Peace, Sturgia",
                    "Vlandia, leader Derthert",
                    "Sturgia, leader Raganvad, Paying 50 per day, 20 days remaining.",
                },
                Spoken(Source()).Skip(4).Take(4));
        }

        /// <summary>
        /// Under the title on the right, the screen lists the other kingdom's other trade
        /// agreements, wars and alliances, each under its icon, each kingdom a banner named on
        /// hover, each list only while it has any (DiplomacyPanel and KingdomDiplomacyItemVM,
        /// read from the screen's prefab and the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void TheOtherKingdomsOtherAgreementsAndWarsAreReadByTheirIconsNames()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomWar war = _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days");
            war.Faction2OtherTradeAgreements.Add(new FakeDiplomacyFaction("Aserai"));
            war.Faction2OtherWars.Add(new FakeDiplomacyFaction("Sturgia"));
            war.Faction2OtherWars.Add(new FakeDiplomacyFaction("Khuzait Khanate"));
            war.Faction2OtherAlliances.Add(new FakeDiplomacyFaction("Western Empire"));

            Assert.Equal(
                new[]
                {
                    "Battania, Trade Agreement: Aserai",
                    "Battania, At War: Sturgia, Khuzait Khanate",
                    "Battania, Alliance: Western Empire",
                },
                Spoken(Source()).Skip(9).Take(3));
        }

        /// <summary>
        /// The second toggle shows the war's recent events in place of the bars, each with when
        /// it happened; the first brings the bars back (DiplomacyPanel and KingdomDiplomacyVM,
        /// read from the screen's prefab and the game's code, v1.5.7). The choice stays while
        /// another kingdom is browsed: a kingdom at peace has no war log, so its panel then
        /// shows neither the log nor the bars, as the screen's does.
        /// </summary>
        [Fact]
        public void TheTogglesSwitchBetweenTheBarsAndTheWarsRecentEvents()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomWar war = _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days");
            war.Stats.Add(new FakeWarStat("Casualties Inflicted", 380, 420));
            war.WarLog.Add(new FakeWarLogEntry("Battania captured Sargot.", "Summer 3, 1085"));
            _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad").Stats.Add(new FakeWarStat("Tribute Received", 0, 1000));
            ListSource source = Source();

            new ListNavigator(source).Activate(12);

            Assert.Equal(
                new[]
                {
                    "Battania captured Sargot, Summer 3, 1085",
                    "Show kingdom comparison bars",
                    "Show recent events in this war, selected",
                },
                Spoken(source).Skip(10).Take(3));

            new ListNavigator(source).Activate(11);
            Assert.Equal("Casualties Inflicted: Vlandia 380, Battania 420", Spoken(source)[10]);

            new ListNavigator(source).Activate(12);
            Focus(source, 5);
            Assert.DoesNotContain(Spoken(source), line => line.StartsWith("Tribute Received", StringComparison.Ordinal));
        }

        /// <summary>
        /// Round 132: the game's Chinese ends a line of the war's log in its own full stop, which
        /// goes as a period does before the line's date.
        /// </summary>
        [Fact]
        public void ALineOfTheWarsLogInChinese_LosesTheGamesOwnFullStop()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomWar war = _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days");
            war.Stats.Add(new FakeWarStat("Casualties Inflicted", 380, 420));
            war.WarLog.Add(new FakeWarLogEntry(NewOwnerOfSargot + FullStop, Summer3));
            _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad").Stats.Add(new FakeWarStat("Tribute Received", 0, 1000));
            ListSource source = Source();

            new ListNavigator(source).Activate(12);

            Assert.Equal(NewOwnerOfSargot + ", " + Summer3, Spoken(source)[10]);
        }

        /// <summary>
        /// The war strategy goes round the game's three both ways, through the game's own
        /// selector. The screen shows it only where the game lets you set it, which only the
        /// ruler may (DiplomacyPanel and KingdomWarItemVM, read from the screen's prefab and the
        /// game's code, v1.5.7): elsewhere the row is not there.
        /// </summary>
        [Fact]
        public void TheWarStrategyGoesRoundBothWays_AndShowsOnlyWhereTheRulerMaySetIt()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomWar war = _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days");
            war.IsBehaviorSelectionEnabled = true;
            ListSource source = Source();

            Assert.Equal("Defensive", source.AdjustAt!(9, 1));
            Assert.Equal("Balanced", source.AdjustAt!(9, -1));
            Assert.Equal("Offensive", source.AdjustAt!(9, -1));
            Assert.Equal("War Strategy: Offensive, 3 of 3", Spoken(source)[9]);
            war.IsBehaviorSelectionEnabled = false;
            Assert.DoesNotContain(Spoken(source), line => line.StartsWith("War Strategy", StringComparison.Ordinal));
        }

        /// <summary>A kingdom at peace, once browsed, has no war strategy: the row goes, as on the screen.</summary>
        [Fact]
        public void BrowsingAKingdomAtPeaceTakesTheWarStrategyAway()
        {
            _kingdom.SetSelectedCategory(4);
            _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days").IsBehaviorSelectionEnabled = true;
            _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad");
            ListSource source = Source();
            Assert.Contains(Spoken(source), line => line.StartsWith("War Strategy", StringComparison.Ordinal));

            Focus(source, 5);

            Assert.DoesNotContain(Spoken(source), line => line.StartsWith("War Strategy", StringComparison.Ordinal));
            Assert.Equal("Sturgia, selected", Spoken(source)[5]);
        }

        /// <summary>
        /// A proposal acts through the game's own method, and says the game's reason when greyed
        /// out. Its words come in the screen's order (round 152, from the owner's log, where three
        /// rows in a row began "Enact, Consider"): the line above the button, the button, then the
        /// cost under it (DiplomacyPanel.xml, read from the game's files, v1.5.7).
        /// </summary>
        [Fact]
        public void AProposalActs_AndSaysTheGamesReasonWhenGreyedOut()
        {
            _kingdom.SetSelectedCategory(4);
            _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad");
            var peace = new FakeDiplomacyAction("Propose", "Consider declaring war (Low support)", 0);
            var alliance = new FakeDiplomacyAction("Propose", "Consider an alliance (Low support)", 200) { IsEnabled = false };
            alliance.Hint.HintText = "You don't have enough influence.";
            _kingdom.Diplomacy.Actions.Add(peace);
            _kingdom.Diplomacy.Actions.Add(alliance);
            ListSource source = Source();

            new ListNavigator(source).Activate(8);

            Assert.Equal("Consider declaring war (Low support), Propose", Spoken(source)[8]);
            Assert.Equal(1, peace.Runs);
            Assert.True(source.IsDisabledAt(9));
            Assert.Equal("You don't have enough influence.", source.DisabledReasonAt!(9));
        }

        // ---- the kingdom's own two buttons ----

        /// <summary>
        /// The leave button acts through the game's own method, and reads "Abdicate Leadership"
        /// for the ruler, in the game's words. Outside a kingdom the game leaves its text empty,
        /// and the row goes.
        /// </summary>
        [Fact]
        public void TheLeaveButtonActs_ReadsAbdicateForTheRuler_AndGoesOutsideAKingdom()
        {
            ListSource source = Source();
            new ListNavigator(source).Activate(3);
            Assert.Equal(new[] { "Leave Kingdom" }, _kingdom.Pressed);

            _kingdom.KingdomActionText = "Abdicate Leadership";
            Assert.Equal("Abdicate Leadership", Spoken(Source())[3]);

            _kingdom.KingdomActionText = string.Empty;
            Assert.Equal(
                new[] { "Clans tab, 1 of 5", "Leader: Derthert", "No Clan Selected", "Change kingdom name" },
                Spoken(Source()));
        }

        /// <summary>
        /// The rename button, an icon on the screen, reads the words of the game's own rename
        /// window. Only the ruler may use it; for anyone else it says the game's reason.
        /// </summary>
        [Fact]
        public void TheRenameButtonActsForTheRuler_AndSaysTheGamesReasonForAnyoneElse()
        {
            ListSource source = Source();
            int rename = Array.IndexOf(Spoken(source), "Change kingdom name");

            Assert.True(source.IsDisabledAt(rename));
            Assert.Equal("Only the ruler of the kingdom can change its name.", source.DisabledReasonAt!(rename));

            _kingdom.PlayerCanChangeKingdomName = true;
            Assert.False(source.IsDisabledAt(rename));
            new ListNavigator(source).Activate(rename);
            Assert.Equal(new[] { "Change Kingdom Name" }, _kingdom.Pressed);
        }

        // ---- the gift popup ----

        /// <summary>
        /// The gift popup names itself and its keys, and reads the clans as the Clans tab does.
        /// Browsing a clan chooses it as the receiver, through the game's OnSelect; the game's own
        /// Enter gives the fief once a clan is chosen, and Escape closes the popup
        /// (GauntletKingdomScreen, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void TheGiftPopupReadsTheClans_AndBrowsingChoosesTheReceiver()
        {
            ScreenDescriptor popup = Popup("GiftFief");
            _kingdom.GiftFief.Add("dey Meroc", 4, 9, 1650);
            _kingdom.GiftFief.Add("dey Tervagne", 2, 7, 610);
            ListSource source = GiftPopup();

            Assert.Equal("Give settlement", popup.ScreenName);
            Assert.Equal(new[] { "TitleText" }, popup.AnnounceProperties);
            Assert.Equal(
                "Up and down browse clans; browsing selects the receiver. Enter gives the settlement, Escape cancels.",
                popup.AttachHint);
            Assert.Equal("OnSelect", popup.ItemFocusMethod);
            Assert.True(popup.SuppressEnterActivation);
            Assert.Equal(
                new[] { "dey Meroc, influence 1650, members 9, fiefs 4", "dey Tervagne, influence 610, members 7, fiefs 2" },
                Spoken(source));

            ReflectionAccess.TryInvokeParameterlessMethod(source.ItemAt!(1)!, popup.ItemFocusMethod!, Log);

            Assert.Equal("dey Tervagne, influence 610, members 7, fiefs 2, selected", Spoken(source)[1]);
            Assert.Same(_kingdom.GiftFief.Clans[1], _kingdom.GiftFief.CurrentSelectedClan);
        }

        /// <summary>As the coordinator does when the cursor lands on a row: the screen's focus method on the row's entry.</summary>
        private void Focus(ListSource source, int index)
        {
            object? item = source.ItemAt!(index);
            Assert.NotNull(item);
            ReflectionAccess.TryInvokeParameterlessMethod(item!, Descriptor().ItemFocusMethod!, Log);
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

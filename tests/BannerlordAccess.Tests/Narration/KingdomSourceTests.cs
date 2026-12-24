using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The kingdom screen against game version 1.5.7 (K on the map): one list, the category row
    /// first, then the leader, the shown tab's entries as one selector (round 158), the panel and
    /// the actions of the entry chosen, and the kingdom's own two buttons. Left and Right on the
    /// selector choose in the game, so the action rows act on the entry it names. Round 116, step
    /// 4 of the plan: every row is pinned over fakes that stand for the game's own view models,
    /// with the game's own texts. Where a pinned line says words of the mod's own, the line names
    /// the owner's ruling that keeps them, which docs/DECISIONS.md holds.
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
        /// game's code, v1.5.7). The chosen fief's panel follows as rows of its own, in the
        /// screen's order: its name, its owner, its stats as the clan screen reads them, its
        /// villages under their title, then the action. The owner's answers to Q42 and Q126.
        /// </summary>
        [Fact]
        public void AFiefReadsTheColumnsOfTheScreensRow_ThenTheChosenFiefsPanel()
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
                    "Fiefs, selector, Pravend, owner Derthert, prosperity 5200, defenders 220, 1 of 2",
                    "Pravend",
                    "Owner: Derthert",
                    "Walls: 3",
                    "Garrison: 220 (+2)",
                    "Loyalty: 22 (-1), warning",
                    "Villages",
                    "Ryibelet",
                    "Hertogea",
                    "Propose: Pravend, costs 100 influence. "
                        + "Bring forward the proposal to give this settlement to someone else (Low support)",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(source));
            Assert.Equal(
                Enumerable.Repeat("No action here.", 8),
                Enumerable.Range(3, 8).Select(source.ActivationRefusalAt!));
            Assert.Equal("Sargot, owner Aldric, prosperity 1850, defenders 120, 2 of 2", Step(source, 1));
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

            Assert.Equal("Clans, selector, dey Tervagne, influence 610, members 7, fiefs 2, 1 of 1", Spoken(Source())[2]);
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
                "Armies, selector, Derthert's Army, leader Derthert, 450 men, 4 parties, Near Pravend, 1 of 1",
                Spoken(Source())[2]);
        }

        /// <summary>
        /// The leader row and the war strategy row take the game's label through the shared
        /// joiner, as every screen does: a label that arrives ending in a colon, as the game's
        /// labels do on other screens, still gives one colon, and none before "selector".
        /// </summary>
        [Fact]
        public void TheLeaderAndTheWarStrategyTakeTheGamesLabelsThroughTheSharedJoiner()
        {
            _kingdom.LeaderText = "Leader:";
            _kingdom.SetSelectedCategory(4);
            _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days").IsBehaviorSelectionEnabled = true;
            _kingdom.Diplomacy.BehaviorSelectionTitle = "War Strategy:";

            string[] spoken = Spoken(Source());
            Assert.Equal("Leader: Derthert", spoken[1]);
            Assert.Contains("War Strategy, selector, Balanced, 1 of 3", spoken);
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
        /// The screen names itself and its keys. What is chosen is chosen on the tab's selector, so
        /// no row asks the game for more as the cursor lands on it (ListSelector). The
        /// game's own Enter and Escape close the screen, and its tab keys switch the tabs
        /// (GauntletKingdomScreen, read from the game's code, v1.5.7). Enter is taken from it for
        /// the row (round 162), and not over the election and gift popups, which open on the
        /// game's schedule, inside the screen: there it is the game's Done.
        /// </summary>
        [Fact]
        public void TheScreenNamesItself_ItsKeys_ItsTabs_AndItsTwoPopups()
        {
            ScreenDescriptor descriptor = Descriptor();

            Assert.Equal("Kingdom", descriptor.ScreenName);
            Assert.Equal(new[] { "Name" }, descriptor.AnnounceProperties);
            Assert.Equal(
                "The top row switches tabs with Left and Right; Tab works anywhere. "
                    + "Up and down browse; Left and Right on a selector choose another entry. "
                    + "Space acts on the focused row. Period reads more. "
                    + "Escape closes the screen.",
                descriptor.AttachHint);
            Assert.Null(descriptor.ItemFocusMethod);
            Assert.True(descriptor.SuppressEnterActivation);
            Assert.True(descriptor.TakesScreenKeys);
            Assert.All(descriptor.AutoPopups!, popup => Assert.Equal((true, false), (popup.Descriptor.SuppressEnterActivation, popup.Descriptor.TakesScreenKeys)));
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
        /// Round 162, the owner's choice: Enter presses the row in focus, as Space does. Until then
        /// it was the game's and closed the screen, with the button under the cursor unpressed.
        /// </summary>
        [Fact]
        public void EnterPressesTheRow_AsSpaceDoes()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650);
            var play = new ScreenInPlay(Descriptor(), _kingdom, Log);
            int support = Array.FindIndex(Spoken(Source()), row => row.StartsWith("Support dey Meroc", StringComparison.Ordinal));
            for (int row = 0; row <= support; row++)
            {
                play.Said(play.Keys.MoveNext);
            }

            Assert.StartsWith("Support dey Meroc", Assert.Single(play.SaidAtEnter()));

            Assert.Equal(new[] { "Support dey Meroc" }, _kingdom.Clan.Pressed);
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
        /// Round 162: Enter is the row's on this screen, as Space is. The first two rows have
        /// nothing to press, and they read themselves again as if they had been pressed.
        /// </summary>
        [Fact]
        public void OnTheTabRowAndTheLeader_EnterAndSpaceSayThatNothingIsPressed()
        {
            var play = new ScreenInPlay(Descriptor(), _kingdom, Log);

            Assert.StartsWith("Clans tab, 1 of 5", Assert.Single(play.Said(play.Keys.MoveNext)));
            Assert.Equal(new[] { "Left and Right change it." }, play.SaidAtEnter());
            Assert.Equal(new[] { "Left and Right change it." }, play.Said(play.Keys.ActivateCurrentItem));

            Assert.StartsWith("Leader: Derthert, 2 of ", Assert.Single(play.Said(play.Keys.MoveNext)));
            Assert.Equal(new[] { "No action here." }, play.SaidAtEnter());
            Assert.Equal(new[] { "No action here." }, play.Said(play.Keys.ActivateCurrentItem));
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

        // ---- the tab's list as one selector ----

        /// <summary>
        /// Round 158, the owner's wish: on each of the five tabs the list is one row, named by the
        /// tab, in the game's word for it, or in the mod's where the game leaves the label empty.
        /// H stops there, and Space names the row's keys.
        /// </summary>
        [Theory]
        [InlineData(0, "Clans, selector, dey Meroc, influence 1650, members 9, fiefs 4, 1 of 1")]
        [InlineData(1, "Fiefs, selector, Pravend, owner Derthert, prosperity 5200, defenders 220, 1 of 1")]
        [InlineData(2, "Policies, selector, Active Policies (1): Serfdom, 1 of 1. Peasants are bound to the land.")]
        [InlineData(3, "Armies, selector, Derthert's Army, leader Derthert, 450 men, 2 parties, Near Pravend, 1 of 1")]
        [InlineData(4, "Diplomacy, selector, At War (1): Battania, 1 of 1")]
        public void EachTabsListIsOneSelector_NamedByItsTab(int tab, string expected)
        {
            _kingdom.Clan.Add("dey Meroc", 0, 6, 9, 4, 1650);
            _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220);
            _kingdom.Policy.Add(true, "Serfdom", "Peasants are bound to the land.");
            _kingdom.Army.Add("Derthert's Army", "Derthert", 2, 450, 80, "Near Pravend", "Waiting");
            _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days");
            _kingdom.SetSelectedCategory(tab);
            ListSource source = Source();

            Assert.Equal(expected, Spoken(source)[2]);
            Assert.Equal(new[] { expected }, RowsThatGoOn(source));
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(2) & RowMarks.SectionStart);
            Assert.Equal("Left and Right change it.", source.ActivationRefusalAt!(2));

            _kingdom.ClansText = string.Empty;
            _kingdom.FiefsText = string.Empty;
            _kingdom.PoliciesText = string.Empty;
            _kingdom.ArmiesText = string.Empty;
            _kingdom.DiplomacyText = string.Empty;
            Assert.Equal(expected, Spoken(source)[2]);

            string[] another = { "Clanes", "Feudos", "Politicas", "Ejercitos", "Diplomacia" };
            _kingdom.ClansText = another[0];
            _kingdom.FiefsText = another[1];
            _kingdom.PoliciesText = another[2];
            _kingdom.ArmiesText = another[3];
            _kingdom.DiplomacyText = another[4];
            Assert.StartsWith(another[tab] + ", selector, ", Spoken(source)[2], StringComparison.Ordinal);
        }

        /// <summary>
        /// As a player meets it: Down comes to the selector and reads it whole, with its own place
        /// among the rows. Right says the next entry and no more. Down then goes to the panel of
        /// that entry.
        /// </summary>
        [Fact]
        public void RightOnTheSelectorSaysTheNextEntry_AndDownGoesOnToItsPanel()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650);
            _kingdom.Clan.Add("dey Tervagne", 0, 4, 7, 2, 610);
            var play = new ScreenInPlay(Descriptor(), _kingdom, Log);
            play.Said(play.Keys.MoveNext);
            play.Said(play.Keys.MoveNext);

            Assert.Equal(
                new[] { "Clans, selector, dey Meroc, ruling clan, influence 1650, members 9, fiefs 4, 1 of 2, 3 of 8" },
                play.Said(play.Keys.MoveNext));
            Assert.Equal(
                new[] { "dey Tervagne, influence 610, members 7, fiefs 2, 2 of 2" },
                play.Said(() => play.Keys.AdjustCurrent(1)));
            Assert.Equal(new[] { "dey Tervagne, Clan Tier: 4, heading, 4 of 8" }, play.Said(play.Keys.MoveNext));
            Assert.Equal(new[] { "Left and Right change it." }, play.Said(() =>
            {
                play.Keys.MovePrevious();
                play.Keys.ActivateCurrentItem();
            }).Skip(1));
        }

        /// <summary>
        /// An arrow that is held goes on through the entries, as it did through the rows. It ends
        /// at the list's end, and once it is let go the row is read whole.
        /// </summary>
        [Fact]
        public void AHeldArrowGoesThroughTheEntries_AndEndsAtTheLast()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650);
            _kingdom.Clan.Add("dey Tervagne", 0, 4, 7, 2, 610);
            _kingdom.Clan.Add("dey Fortes", 0, 3, 5, 1, 300);
            var play = new ScreenInPlay(Descriptor(), _kingdom, Log);
            play.Said(play.Keys.MoveNext);
            play.Said(play.Keys.MoveNext);
            play.Said(play.Keys.MoveNext);

            play.Said(() => play.Keys.AdjustCurrent(1));
            Assert.True(play.Keys.GoOnAdjusting(1, 1));
            Assert.False(play.Keys.GoOnAdjusting(1, 1));

            Assert.Equal(
                new[] { "Clans, selector, dey Fortes, influence 300, members 5, fiefs 1, 3 of 3, 3 of 8" },
                play.Said(() => play.Keys.ArrowIsOver(toRead: true)));
        }

        /// <summary>
        /// The game rebuilds its lists after a decision and chooses anew. The selector keeps
        /// nothing: it stands on what the game has chosen then.
        /// </summary>
        [Fact]
        public void AfterTheGameRebuiltItsLists_TheSelectorStandsOnWhatTheGameHasChosen()
        {
            _kingdom.SetSelectedCategory(2);
            _kingdom.Policy.Add(true, "Feudal Inheritance", "Fiefs pass to the clan's heirs.");
            _kingdom.Policy.Add(false, "Serfdom", "Peasants are bound to the land.");
            ListSource source = Source();
            Step(source, 1);

            _kingdom.Policy.ActivePolicies.Clear();
            _kingdom.Policy.OtherPolicies.Clear();
            _kingdom.Policy.CurrentSelectedPolicy = null;
            _kingdom.Policy.Add(true, "Serfdom", "Peasants are bound to the land.");
            _kingdom.Policy.Add(true, "Feudal Inheritance", "Fiefs pass to the clan's heirs.");

            Assert.Equal(
                "Policies, selector, Active Policies (2): Serfdom, 1 of 2. Peasants are bound to the land.",
                Spoken(source)[2]);
        }

        // ---- which row is which ----

        /// <summary>
        /// Round 165: the game makes its lists and the panel under them anew, at Support and after
        /// every vote (KingdomClanVM and KingdomManagementVM.OnRefresh, read from the game's code,
        /// v1.5.7), and the cursor is told by its row. So every row of every tab says which one it
        /// is, with nothing in the lists and with all that a panel can show.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void EveryRowOfATabSaysWhichOneItIs(int tab)
        {
            _kingdom.SetSelectedCategory(tab);
            ListSource source = Source();
            AssertEveryRowHasAnIdentityOfItsOwn(source);

            FillEveryTab();
            AssertEveryRowHasAnIdentityOfItsOwn(source);
            Step(source, 1);
            AssertEveryRowHasAnIdentityOfItsOwn(source);

            _kingdom.Diplomacy.IsDisplayingWarLogs = true;
            Step(source, -1);
            AssertEveryRowHasAnIdentityOfItsOwn(source);
        }

        /// <summary>
        /// After a vote the game has made all of it anew and has chosen the first clan, whose panel
        /// can have a row more. The cursor is on the row it was on, and not on the one that has come
        /// to its place.
        /// </summary>
        [Fact]
        public void AfterAVote_TheCursorIsOnTheRowItWasOn_ThoughThePanelHasARowMore()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650).WithFiefs("Pravend");
            _kingdom.Clan.Add("dey Tervagne", 0, 4, 7, 0, 610);
            ScreenInPlay play = On("Clans, selector");
            play.Said(() => play.Keys.AdjustCurrent(1));
            play.Said(play.Keys.MoveNext);
            Assert.StartsWith("Support dey Tervagne: ", Assert.Single(play.Said(play.Keys.MoveNext)), StringComparison.Ordinal);

            _kingdom.Clan.RefreshClan();

            Assert.StartsWith("Support dey Meroc: ", Assert.Single(play.Said(play.Keys.ReadCurrent)), StringComparison.Ordinal);
        }

        /// <summary>
        /// A toggle changes how many rows stand above it: the bars go, and the war's events come.
        /// What is said at its press is the toggle, and not the row that has come to its place.
        /// </summary>
        [Fact]
        public void AToggleIsSaidAtItsPress_ThoughTheRowsAboveItHaveChanged()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomWar war = _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days");
            war.Stats.Add(new FakeWarStat("Total Strength", 5200, 4100));
            war.Stats.Add(new FakeWarStat("Casualties Inflicted", 380, 420));
            war.Stats.Add(new FakeWarStat("Captured Towns", 1, 0));
            war.WarLog.Add(new FakeWarLogEntry("Battania captured Sargot.", "Summer 3, 1085"));

            Assert.Equal(
                new[] { "Show recent events in this war, selected, 11 of 13" },
                On("Show recent events in this war").SaidAt(Key.Space));
        }

        /// <summary>Two entries in the list of every tab, the first one chosen, with all that the game can show of either.</summary>
        private void FillEveryTab()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650).WithMembers("Derthert", "Aldric", "Aldric").WithFiefs("Pravend", "Sargot");
            _kingdom.Clan.Add("Company of the Golden Boar", 2, 3, 5, 0, 120).WithMembers("Ira");

            foreach (string name in new[] { "Pravend", "Sargot" })
            {
                FakeKingdomFief fief = _kingdom.Settlement.Add(name, "Derthert", 5200, 220, "Ryibelet", "Hertogea");
                fief.ItemProperties.Add(new FakeFiefStat { Name = "Walls", Value = "3" });
                fief.ItemProperties.Add(new FakeFiefStat { Name = "Garrison", Value = "220" });
            }

            _kingdom.Policy.Add(true, "Feudal Inheritance", "Fiefs pass to the clan's heirs.", "Clans gain more influence", "Less loyalty in towns");
            _kingdom.Policy.Add(false, "Land Tax", "Landowners pay a tax on their lands.", "More tax from villages", "Less loyalty in towns");

            _kingdom.Army.Add("Derthert's Army", "Derthert", 2, 450, 80, "Near Pravend", "Besieging Sargot").ShipCount = 3;
            _kingdom.Army.Add("Polmarc's Army", "Polmarc", 3, 120, 100, "Pravend", "Waiting").IsMainArmy = true;

            FakeKingdomWar war = _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days");
            war.IsBehaviorSelectionEnabled = true;
            war.WarLog.Add(new FakeWarLogEntry("Battania captured Sargot.", "Summer 3, 1085"));
            war.WarLog.Add(new FakeWarLogEntry("Vlandia raided Glenlithrig.", "Summer 1, 1085"));
            FakeKingdomTruce truce = _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad");
            truce.HasAlliance = true;
            truce.HasTradeAgreement = true;
            foreach (FakeKingdomDiplomacyItem kingdom in new FakeKingdomDiplomacyItem[] { war, truce })
            {
                kingdom.Faction1OwnedClans.Add(new FakeDiplomacyFaction("dey Meroc"));
                kingdom.Faction2OwnedClans.Add(new FakeDiplomacyFaction("fen Derngil"));
                kingdom.Faction2OtherTradeAgreements.Add(new FakeDiplomacyFaction("Aserai"));
                kingdom.Faction2OtherWars.Add(new FakeDiplomacyFaction("Khuzait Khanate"));
                kingdom.Faction2OtherAlliances.Add(new FakeDiplomacyFaction("Western Empire"));
                kingdom.Stats.Add(new FakeWarStat("Total Strength", 5200, 4100));
                kingdom.Stats.Add(new FakeWarStat("Towns", 2, 1));
            }

            _kingdom.Diplomacy.Actions.Add(new FakeDiplomacyAction("Propose", "Consider an alliance (Low support)", 200));
            _kingdom.Diplomacy.Actions.Add(new FakeDiplomacyAction("Propose", "Consider declaring war (Low support)", 150));
        }

        // ---- the names in a panel ----

        /// <summary>
        /// Round 165, the owner's answer to Q126: each name of a list has a row. H passes over them,
        /// however many there are: it goes from title to title, and from the last list to the
        /// button that stands behind it.
        /// </summary>
        [Theory]
        [InlineData(0, "Clans, selector", "dey Meroc, Clan Tier: 6, heading", "Members, heading", "Fiefs, heading", "Support dey Meroc")]
        [InlineData(1, "Fiefs, selector", "Pravend, heading", "Villages, heading", "Propose: Pravend")]
        [InlineData(3, "Armies, selector", "Derthert's Army, heading", "Parties, heading", "Disband: Derthert's Army")]
        public void HGoesFromTitleToTitle_AndFromTheLastNamesToTheButtonBehindThem(int tab, params string[] stops)
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650).WithMembers("Derthert", "Aldric").WithFiefs("Pravend", "Sargot");
            _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220, "Ryibelet", "Hertogea");
            _kingdom.Army.Add("Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend", "Besieging Sargot");
            _kingdom.SetSelectedCategory(tab);
            var play = new ScreenInPlay(Descriptor(), _kingdom, Log);

            foreach (string stop in stops)
            {
                Assert.StartsWith(stop, Assert.Single(play.SaidAt(Key.H)), StringComparison.Ordinal);
            }

            Assert.Equal(new[] { "No more headings." }, play.SaidAt(Key.H));
        }

        /// <summary>
        /// A name's row is that person's, wherever it stands: when the game makes the panel anew and
        /// somebody has come in above, the cursor is still on the same one. The name is read again
        /// at every reading.
        /// </summary>
        [Fact]
        public void TheCursorStaysOnItsName_WhenTheGameMakesThePanelAnew()
        {
            FakeKingdomClan clan = _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650).WithMembers("Derthert", "Aldric", "Ira");
            ScreenInPlay play = On("Aldric, 7 of ");

            clan.Members.Insert(0, new FakeHeroVM("Erdurand"));
            clan.Members[2].NameText = "Aldric the Old";
            _kingdom.Clan.RefreshClan();

            Assert.StartsWith("Aldric the Old, 8 of ", Assert.Single(play.Said(play.Keys.ReadCurrent)), StringComparison.Ordinal);
            Assert.StartsWith("Ira, 9 of ", Assert.Single(play.Said(play.Keys.MoveNext)), StringComparison.Ordinal);
        }

        /// <summary>
        /// Left and Right on the selector change how many names stand below it. The cursor stays on
        /// the selector, and Down goes through the names of the clan that was chosen.
        /// </summary>
        [Fact]
        public void WhileTheClansChange_TheCursorStaysOnTheSelector_AndTheNamesBelowAreTheChosenClans()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650).WithMembers("Derthert", "Aldric", "Ira").WithFiefs("Pravend", "Sargot");
            _kingdom.Clan.Add("dey Tervagne", 0, 4, 7, 2, 610).WithMembers("Bortun");
            ScreenInPlay play = On("Clans, selector");

            play.Said(() => play.Keys.AdjustCurrent(1));

            Assert.StartsWith("Clans, selector, dey Tervagne", Assert.Single(play.Said(play.Keys.ReadCurrent)), StringComparison.Ordinal);
            Assert.Equal(
                new[] { "dey Tervagne, Clan Tier: 4, heading, 4 of 10", "Members, heading, 5 of 10", "Bortun, 6 of 10" },
                Enumerable.Range(0, 3).SelectMany(_ => play.Said(play.Keys.MoveNext)));
        }

        /// <summary>A picture that the game shows without a name is left out, and with no name at all there is no title.</summary>
        [Fact]
        public void APictureWithoutAName_HasNoRow_AndATitleWithoutNamesHasNoneEither()
        {
            FakeKingdomClan clan = _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650).WithMembers(" ", "Aldric");
            ListSource source = Source();
            Assert.Equal(new[] { "dey Meroc, Clan Tier: 6", "Members", "Aldric", SupportRow }, Spoken(source).Skip(3).Take(4));

            clan.Members[1].NameText = string.Empty;
            Assert.Equal(new[] { "dey Meroc, Clan Tier: 6", SupportRow }, Spoken(source).Skip(3).Take(2));
        }

        private const string SupportRow =
            "Support dey Meroc: costs 50 influence. Spend your own influence to increase the influence of the selected clan";

        // ---- Clans ----

        /// <summary>
        /// The Clans tab reads each clan as the screen's row shows it: its kind, its name and the
        /// columns Influence, Members and Fiefs. The chosen clan's panel follows as rows of its
        /// own, in the screen's order: its name with its tier, its members and its fiefs under
        /// the game's words, then Support and Expel, each with its cost and the game's
        /// explanation (ClanTuple and ClansPanel, read from the screen's prefabs, v1.5.7). The
        /// owner's answers to Q42 and Q126. Q43 kept the words for the clan's kind, an icon on the
        /// screen.
        /// </summary>
        [Fact]
        public void TheClansTabReadsEachClansColumns_ThenTheChosenClansPanel()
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
                    "Clans, selector, dey Meroc, ruling clan, influence 1650, members 9, fiefs 4, 1 of 3",
                    "dey Meroc, Clan Tier: 6",
                    "Members",
                    "Derthert",
                    "Aldric",
                    "Fiefs",
                    "Pravend",
                    "Sargot",
                    SupportRow,
                    "Propose: expel dey Meroc, costs 200 influence. "
                        + "Propose to expel this clan from the kingdom (Low support)",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(source));
            Assert.Equal(
                Enumerable.Repeat("No action here.", 7),
                Enumerable.Range(3, 7).Select(source.ActivationRefusalAt!));
            Assert.Equal("dey Tervagne, influence 610, members 7, fiefs 2, 2 of 3", Step(source, 1));
            Assert.Equal("Company of the Golden Boar, mercenary, influence 120, members 5, fiefs 0, 3 of 3", Step(source, 1));
        }

        /// <summary>
        /// A clan without fiefs has no fiefs title in its panel: the screen shows the title over
        /// an empty grid, and the clan's row already says "fiefs 0". One name alone stands under its
        /// title as several do, so the panel has the same shape for every clan. The titles are the
        /// game's, as "Membres" in another language, without a colon at the end.
        /// </summary>
        [Fact]
        public void AClanWithoutFiefsHasNoFiefsTitle_OneNameHasItsTitleToo_AndTheTitlesAreTheGames()
        {
            _kingdom.Clan.MembersText = "Membres :";
            _kingdom.Clan.Add("Company of the Golden Boar", 2, 3, 5, 0, 120).WithMembers("Ira");

            Assert.Equal(
                new[] { "Company of the Golden Boar, Clan Tier: 3", "Membres", "Ira" },
                Spoken(Source()).Skip(3).Take(3));
            Assert.DoesNotContain(Spoken(Source()), line => line.StartsWith("Fiefs", StringComparison.Ordinal));
        }

        /// <summary>A step on the selector chooses the clan in the game, so Support and Expel act on it.</summary>
        [Fact]
        public void AStepChoosesTheClanInTheGame_AndSupportAndExpelActOnIt()
        {
            _kingdom.Clan.Add("dey Meroc", 1, 6, 9, 4, 1650);
            _kingdom.Clan.Add("dey Tervagne", 0, 4, 7, 2, 610);
            ListSource source = Source();

            Step(source, 1);
            new ListNavigator(source).Activate(4);
            new ListNavigator(source).Activate(5);

            string[] spoken = Spoken(source);
            Assert.Equal("Clans, selector, dey Tervagne, influence 610, members 7, fiefs 2, 2 of 2", spoken[2]);
            Assert.Equal("dey Tervagne, Clan Tier: 4", spoken[3]);
            Assert.StartsWith("Support dey Tervagne: ", spoken[4], StringComparison.Ordinal);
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
        /// With no entry in its list a tab has no selector, and says the screen's words in place
        /// of the chosen entry's panel and its buttons, as "No Clan Selected"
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
            Assert.DoesNotContain(spoken, line => line.Contains("selector"));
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
                    "Clans, selector, dey Meroc, ruling clan, influence 1650, members 9, fiefs 4, 1 of 1",
                    "Aucun clan choisi",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(Source()));
        }

        // ---- Fiefs ----

        /// <summary>
        /// The fief action acts on the fief chosen, and reads by the case as the game words
        /// it: a fief of your own is gifted, without a cost (KingdomSettlementVM, read from the
        /// game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void TheFiefActionActsOnTheFiefChosen_AndAGiftHasNoCost()
        {
            _kingdom.SetSelectedCategory(1);
            _kingdom.Settlement.Add("Pravend", "Derthert", 5200, 220);
            _kingdom.Settlement.Add("Sargot", "Aldric", 1850, 120);
            ListSource source = Source();

            Step(source, 1);
            _kingdom.Settlement.AnnexText = "Gift";
            _kingdom.Settlement.HasCost = false;
            _kingdom.Settlement.AnnexActionExplanationText = "Gift this settlement to a clan in your kingdom.";
            new ListNavigator(source).Activate(5);

            Assert.Equal(new[] { "Sargot", "Owner: Aldric" }, Spoken(source).Skip(3).Take(2));
            Assert.Equal("Gift: Sargot. Gift this settlement to a clan in your kingdom.", Spoken(source)[5]);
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
        /// The Policies tab reads both lists in one selector, each named by its heading with its
        /// count as the walk comes into it, in the screen's order: the active policies, then the
        /// others under them (PoliciesPanel, read from the screen's prefab, v1.5.7; the owner's
        /// answer to Q39, and their wish of round 158). The game selects the first active policy
        /// when the tab opens (KingdomPoliciesVM, read from the game's code, v1.5.7). A policy
        /// reads its name and its place, then what the policy is: the screen's row shows the name
        /// alone, and the owner ruled in round 152 that the row explains itself (note 6.1). The
        /// description is the policy's own (KingdomPolicyItemVM.Explanation).
        /// </summary>
        [Fact]
        public void ThePoliciesTabReadsBothListsInOneSelector_EachNamedByItsHeading()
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
                    "Policies, selector, Active Policies (1): Feudal Inheritance, 1 of 3. Fiefs pass to the clan's heirs.",
                    "Feudal Inheritance",
                },
                Spoken(source).Take(4));
            Assert.Equal("Other Policies (2): Land Tax, 2 of 3. Landowners pay a tax on their lands.", Step(source, 1));
            Assert.Equal("Serfdom, 3 of 3. Peasants are bound to the land.", Step(source, 1));
        }

        /// <summary>
        /// A kingdom without an active policy: the game then chooses none by itself
        /// (KingdomPoliciesVM.SetDefaultSelectedPolicy, read from the game's code, v1.5.7). The
        /// empty list's heading stays, the selector says the screen's words, and Right takes the
        /// first of the others.
        /// </summary>
        [Fact]
        public void WithoutAnActivePolicyNoneIsChosen_AndRightTakesTheFirstOfTheOthers()
        {
            _kingdom.SetSelectedCategory(2);
            _kingdom.Policy.Add(false, "Land Tax", "Landowners pay a tax on their lands.");
            _kingdom.Policy.Add(false, "Serfdom", "Peasants are bound to the land.");
            ListSource source = Source();

            Assert.Equal(
                new[] { "Active Policies (0)", "Policies, selector, No Policy Selected", "No Policy Selected", "Leave Kingdom" },
                Spoken(source).Skip(2).Take(4));
            Assert.Equal("Other Policies (2): Land Tax, 1 of 2. Landowners pay a tax on their lands.", Step(source, 1));
            Assert.Equal("Land Tax", Spoken(source)[4]);
        }

        /// <summary>
        /// The chosen policy's panel follows the selector as rows of its own, in the screen's
        /// order: its name, its description, its effects one to a line, the support for it in
        /// the game's words with the percentage the bar carries, then the button with its cost and
        /// the game's explanation (PoliciesPanel, read from the screen's prefab, v1.5.7). The
        /// owner's answer to Q42. Q43 kept the word "likelihood" after the percentage.
        /// </summary>
        [Fact]
        public void TheChosenPolicysPanelFollowsTheSelector()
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
                Spoken(source).Skip(3));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(3));
            Assert.Equal(
                new[] { "No action here.", "No action here.", "No action here." },
                new[] { 4, 5, 6 }.Select(source.ActivationRefusalAt!));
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
                Spoken(source).Skip(4).Take(4));
        }

        /// <summary>
        /// A step chooses a policy of either list in the game, and the one button acts on it: on a
        /// policy that is not active it proposes to enact it.
        /// </summary>
        [Fact]
        public void AStepChoosesAPolicyOfEitherList_AndTheButtonActsOnIt()
        {
            _kingdom.SetSelectedCategory(2);
            _kingdom.Policy.Add(true, "Feudal Inheritance", "Fiefs pass to the clan's heirs.", "Clans gain more influence");
            _kingdom.Policy.Add(false, "Land Tax", "Landowners pay a tax on their lands.", "More tax from villages", "Less loyalty in towns");
            ListSource source = Source();

            Step(source, 1);
            new ListNavigator(source).Activate(8);

            string[] spoken = Spoken(source);
            Assert.Equal(
                "Policies, selector, Other Policies (1): Land Tax, 2 of 2. Landowners pay a tax on their lands.", spoken[2]);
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
                spoken.Skip(3).Take(6));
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

            Assert.True(source.IsDisabledAt(7));
            Assert.Equal("You don't have enough influence.", source.DisabledReasonAt!(7));
        }

        // ---- Armies ----

        /// <summary>
        /// The Armies tab reads its selector, then Create Army, which stands under the list,
        /// then the chosen army's panel as rows of its own, in the screen's order: its name as
        /// a heading; its men and its cohesion in the game's words; what it does, which the game
        /// writes with a link, and the map button beside it; its parties by name under the
        /// game's heading; then the buttons (ArmiesPanel, read from the screen's prefab, v1.5.7).
        /// The owner's answers to Q42 and Q126. Q43 kept "your army", where the screen shows the
        /// player's portrait.
        /// </summary>
        [Fact]
        public void TheArmiesTabReadsEachArmysColumns_ThenTheChosenArmysPanel()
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
                    "Armies, selector, Derthert's Army, leader Derthert, 450 men, 2 parties, Near Pravend, 1 of 2",
                    "Create Army",
                    "Derthert's Army",
                    "Men Count: 450",
                    "Cohesion: 80",
                    "Besieging Sargot",
                    "Show on map",
                    "Parties",
                    "Derthert's Party",
                    "Aldric's Party",
                    "Disband: Derthert's Army, costs 100 influence. Force this army to disband",
                    "Leave Kingdom",
                    "Change kingdom name",
                },
                Spoken(source));
            Assert.Equal(
                Enumerable.Repeat("No action here.", 7),
                new[] { 4, 5, 6, 7, 9, 10, 11 }.Select(source.ActivationRefusalAt!));
            Assert.Equal("Polmarc's Army, leader Polmarc, 120 men, 2 parties, Pravend, your army, 2 of 2", Step(source, 1));
        }

        /// <summary>
        /// The panel's one button goes by whose army it is, as the screen shows one at a time:
        /// Manage for your own army, Disband for another's, each with the game's line over it
        /// (ArmiesPanel, read from the screen's prefab, v1.5.7). H goes to either from the names.
        /// The map button is an icon, and reads the game's name for it alone. The owner's answer
        /// to Q40.
        /// </summary>
        [Fact]
        public void YourOwnArmyHasManage_AnotherHasDisband_EachWithTheGamesLine()
        {
            _kingdom.SetSelectedCategory(3);
            _kingdom.Army.Add("Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend", "Besieging Sargot");
            _kingdom.Army.Add("Polmarc's Army", "Polmarc", 2, 120, 100, "Pravend", "Waiting").IsMainArmy = true;
            _kingdom.Army.ShowOnMapHint.HintText = "Montrer sur la carte";
            ListSource source = Source();

            Step(source, 1);

            Assert.Equal(
                new[]
                {
                    "Montrer sur la carte",
                    "Parties",
                    "party 1",
                    "party 2",
                    "Manage: Polmarc's Army. Manage your army",
                    "Leave Kingdom",
                },
                Spoken(source).Skip(8).Take(6));
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(12));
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

            Assert.Equal(new[] { "Cohesion: 80", "Parties", "party 1", "party 2" }, Spoken(Source()).Skip(6).Take(4));
        }

        /// <summary>
        /// The army buttons act through the game's own methods, on the army chosen. Create
        /// Army calls the same method as Manage, as the screen's button does (ArmiesPanel, read
        /// from the screen's prefab, v1.5.7).
        /// </summary>
        [Fact]
        public void TheArmyButtonsActOnTheArmyChosen()
        {
            _kingdom.SetSelectedCategory(3);
            _kingdom.Army.Add("Derthert's Army", "Derthert", 4, 450, 80, "Near Pravend", "Besieging Sargot");
            _kingdom.Army.Add("Polmarc's Army", "Polmarc", 3, 300, 60, "Sargot", "Waiting").IsMainArmy = true;
            _kingdom.Army.CanManageCurrentArmy = true;
            ListSource source = Source();

            Step(source, 1);
            new ListNavigator(source).Activate(3);
            new ListNavigator(source).Activate(13);
            new ListNavigator(source).Activate(8);
            Step(source, -1);
            new ListNavigator(source).Activate(14);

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
            int[] buttons = { 3, 14 };

            Assert.Equal(new[] { true, true }, buttons.Select(source.IsDisabledAt));
            Assert.Equal(
                new[] { "You don't have enough influence.", "You cannot disband an army while you're in that army." },
                buttons.Select(source.DisabledReasonAt!));
            army.IsMainArmy = true;
            Assert.True(source.IsDisabledAt(14));
            Assert.Equal("You cannot manage an army during a battle.", source.DisabledReasonAt!(14));

            _kingdom.Army.CanCreateArmy = true;
            Assert.Equal(new[] { false, true }, buttons.Select(source.IsDisabledAt));
            _kingdom.Army.CanManageCurrentArmy = true;
            Assert.Equal(new[] { false, false }, buttons.Select(source.IsDisabledAt));
            army.IsMainArmy = false;
            Assert.True(source.IsDisabledAt(14));
            _kingdom.Army.CanDisbandCurrentArmy = true;
            Assert.False(source.IsDisabledAt(14));
        }

        // ---- Diplomacy ----

        /// <summary>
        /// The Diplomacy tab reads its two lists in one selector, each named by its heading with
        /// its count, and each entry as the screen's row shows it: a war its enemy's name; a
        /// kingdom at peace its name, then its icons by the names their hovers give (WarTuple and
        /// TruceTuple, read from the screen's prefabs, v1.5.7). The war and peace icons on every
        /// row say what the list's heading says. Then the chosen kingdom's panel, as rows of its own in the screen's
        /// order: the title; your kingdom and the other on either side of it, each with its
        /// leader and its clans, the war's days between them; under it the war strategy on the
        /// left and the other kingdom's other wars on the right; the bars, each with the number
        /// at either end; the two toggles beside them; then the proposals (DiplomacyPanel,
        /// v1.5.7). The owner's answers to Q42 and Q41: no war score, which the screen does not
        /// show, and the casualties as the numbers at the ends of their bar.
        /// </summary>
        [Fact]
        public void TheDiplomacyTabReadsItsTwoLists_ThenTheChosenWarsPanel()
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
                    "Diplomacy, selector, At War (1): Battania, 1 of 2",
                    "Vlandia, At War, Battania",
                    "Vlandia, leader Derthert",
                    "Clans: dey Meroc, dey Tervagne",
                    "For 32 days",
                    "Battania, leader Caladog",
                    "Clans: fen Derngil",
                    "War Strategy, selector, Balanced, 1 of 3",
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
            Assert.Equal(RowMarks.Heading, source.MarksAt!(3));
            Assert.Equal(
                Enumerable.Repeat("No action here.", 8),
                new[] { 4, 5, 6, 7, 8, 10, 11, 12 }.Select(source.ActivationRefusalAt!));
            Assert.Equal("At Peace (1): Sturgia, Receiving Tribute from Vlandia, 2 of 2", Step(source, 1));
        }

        /// <summary>
        /// A kingdom at peace reads its row's icons by their hovers' names, in the row's order:
        /// the tribute, by who pays it, then the trade agreement and the alliance. Its panel reads
        /// the tribute under the kingdom that pays it, each agreement with the game's "Expires in
        /// 12 days." beside it, and the bars (read from the screen's prefabs and the game's code,
        /// v1.5.7). The owner's answers to Q42 and Q41. With no war, the wars' heading stays a row.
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
                    "At War (0)",
                    "Diplomacy, selector, At Peace (1): Sturgia, Receiving Tribute from Vlandia, Trade Agreement, Alliance, 1 of 1",
                    "Vlandia, At Peace, Sturgia",
                    "Vlandia, leader Derthert, Paying 50 per day, 20 days remaining.",
                    "Sturgia, leader Raganvad",
                    "Trade Agreement: Expires in 12 days.",
                    "Alliance: Expires in 30 days.",
                    "Tribute Received: Vlandia 0, Sturgia 1000",
                    "Leave Kingdom",
                },
                Spoken(Source()).Skip(2).Take(9));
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
                    "Diplomacy, selector, At Peace (1): Sturgia, Paying Tribute to Vlandia, 1 of 1",
                    "Vlandia, At Peace, Sturgia",
                    "Vlandia, leader Derthert",
                    "Sturgia, leader Raganvad, Paying 50 per day, 20 days remaining.",
                },
                Spoken(Source()).Skip(3).Take(4));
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
                Spoken(Source()).Skip(8).Take(3));
        }

        /// <summary>
        /// The second toggle shows the war's recent events in place of the bars, each with when
        /// it happened; the first brings the bars back (DiplomacyPanel and KingdomDiplomacyVM,
        /// read from the screen's prefab and the game's code, v1.5.7). The choice stays while
        /// another kingdom is chosen: a kingdom at peace has no war log, so its panel then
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

            new ListNavigator(source).Activate(9);

            Assert.Equal(
                new[]
                {
                    "Battania captured Sargot, Summer 3, 1085",
                    "Show kingdom comparison bars",
                    "Show recent events in this war, selected",
                },
                Spoken(source).Skip(7).Take(3));

            new ListNavigator(source).Activate(8);
            Assert.Equal("Casualties Inflicted: Vlandia 380, Battania 420", Spoken(source)[7]);

            new ListNavigator(source).Activate(9);
            Step(source, 1);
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

            new ListNavigator(source).Activate(9);

            Assert.Equal(NewOwnerOfSargot + ", " + Summer3, Spoken(source)[7]);
        }

        /// <summary>
        /// The war strategy goes round the game's three both ways, through the game's own
        /// selector, and says each as the mod's other selectors do: that it is one, the choice
        /// with its place, and to Space that the arrows change it (round 158). The screen shows
        /// it only where the game lets you set it, which only the ruler may (DiplomacyPanel and
        /// KingdomWarItemVM, read from the screen's prefab and the game's code, v1.5.7):
        /// elsewhere the row is not there.
        /// </summary>
        [Fact]
        public void TheWarStrategyGoesRoundBothWays_AndShowsOnlyWhereTheRulerMaySetIt()
        {
            _kingdom.SetSelectedCategory(4);
            FakeKingdomWar war = _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days");
            war.IsBehaviorSelectionEnabled = true;
            ListSource source = Source();

            Assert.Equal("Defensive, 2 of 3", source.AdjustAt!(8, 1));
            Assert.Equal("Balanced, 1 of 3", source.AdjustAt!(8, -1));
            Assert.Equal("Offensive, 3 of 3", source.AdjustAt!(8, -1));
            Assert.Equal("War Strategy, selector, Offensive, 3 of 3", Spoken(source)[8]);
            Assert.Equal("Left and Right change it.", source.ActivationRefusalAt!(8));
            war.IsBehaviorSelectionEnabled = false;
            Assert.DoesNotContain(Spoken(source), line => line.StartsWith("War Strategy", StringComparison.Ordinal));
        }

        /// <summary>A kingdom at peace, once chosen, has no war strategy: the row goes, as on the screen.</summary>
        [Fact]
        public void AStepToAKingdomAtPeaceTakesTheWarStrategyAway()
        {
            _kingdom.SetSelectedCategory(4);
            _kingdom.Diplomacy.AddWar("Battania", "Caladog", "For 32 days").IsBehaviorSelectionEnabled = true;
            _kingdom.Diplomacy.AddTruce("Sturgia", "Raganvad");
            ListSource source = Source();
            Assert.Contains(Spoken(source), line => line.StartsWith("War Strategy", StringComparison.Ordinal));

            Step(source, 1);

            Assert.DoesNotContain(Spoken(source), line => line.StartsWith("War Strategy", StringComparison.Ordinal));
            Assert.Equal("Diplomacy, selector, At Peace (1): Sturgia, 2 of 2", Spoken(source)[2]);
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

            new ListNavigator(source).Activate(7);

            Assert.Equal("Consider declaring war (Low support), Propose", Spoken(source)[7]);
            Assert.Equal(1, peace.Runs);
            Assert.True(source.IsDisabledAt(8));
            Assert.Equal("You don't have enough influence.", source.DisabledReasonAt!(8));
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
        /// (GauntletKingdomScreen, read from the game's code, v1.5.7). No row says "selected":
        /// the row you stand on is the chosen one, always, the first one too as the popup opens
        /// (KingdomGiftFiefPopupVM.RefreshClanList, read from the game's code, v1.5.7; round 158).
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

            Assert.Equal("dey Tervagne, influence 610, members 7, fiefs 2", Spoken(source)[1]);
            Assert.Same(_kingdom.GiftFief.Clans[1], _kingdom.GiftFief.CurrentSelectedClan);
            Assert.Equal("selected", source.ActivationRefusalAt!(1)); // round 162: Space on it had no answer
        }

        /// <summary>
        /// Round 164: neither your own clan nor mercenaries can be given a fief. In a kingdom of
        /// nobody else the popup opens empty, and its button is grey (KingdomGiftFiefPopupVM and
        /// FactionHelper.CanClanBeGrantedFief, read from the game's code, v1.5.7). Enter says the
        /// button as it stands.
        /// </summary>
        [Fact]
        public void WithNobodyToGiveTheFiefTo_EnterSaysThatTheButtonIsGrey()
        {
            Assert.Equal(new[] { "Gift, disabled" }, new ScreenInPlay(Popup("GiftFief"), _kingdom.GiftFief, Log).SaidAtEnter());

            _kingdom.GiftFief.Add("dey Meroc", 4, 9, 1650).OnSelect();
            Assert.Empty(new ScreenInPlay(Popup("GiftFief"), _kingdom.GiftFief, Log).SaidAtEnter());
        }

        /// <summary>The screen as a player meets it, with the cursor on the row that begins so.</summary>
        private ScreenInPlay On(string row)
        {
            var play = new ScreenInPlay(Descriptor(), _kingdom, Log);
            for (int step = 0; step < 40; step++)
            {
                if (play.Said(play.Keys.MoveNext).Any(line => line.StartsWith(row, StringComparison.Ordinal)))
                {
                    return play;
                }
            }

            throw new InvalidOperationException($"The cursor never came to '{row}'.");
        }

        /// <summary>One press of Right, or of Left, on the tab's selector, and what it says.</summary>
        private static string? Step(ListSource source, int direction) =>
            source.AdjustAt!(Array.FindIndex(Spoken(source), row => row.Contains(", selector, ")), direction);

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

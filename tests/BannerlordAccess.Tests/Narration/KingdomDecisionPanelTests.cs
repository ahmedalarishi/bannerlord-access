using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The election popup's left panel (round 153), against game version 1.5.7: one of ten,
    /// chosen by the decision's kind (DecisionItemBaseVM.DecisionType, KingdomDecision.xml, read
    /// from the game's code and files, v1.5.7). The panel stands left of the options, so its
    /// rows come before them, in the order of the panel's prefab; its title is a heading, and the
    /// heading key goes from it to the options. A number beside a picture is named by the game's
    /// word for the picture, and Period reads what the mouse shows over it. Every row is pinned
    /// over fakes that stand for the game's own view models.
    /// </summary>
    public class KingdomDecisionPanelTests : ScreenBuilderTests
    {
        private readonly FakeKingdomDecisions _decisions = new FakeKingdomDecisions { IsActive = true };

        /// <summary>A policy's panel reads as the kingdom screen's does: the name as the panel's title, the description, the effects.</summary>
        [Fact]
        public void APolicysPanel_ReadsItsName_Description_AndEffects_BeforeTheOptions()
        {
            Show(new FakePolicyDecision());
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Serfdom",
                    "Tenants are forbidden from leaving the lands of their lords without notice.",
                    "More food from villages",
                    "Less loyalty in towns",
                    "Enact",
                    "Abstain",
                },
                Spoken(source));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(0));
            Assert.Equal(
                new[] { "No action here.", "No action here.", "No action here.", "No action here." },
                Enumerable.Range(0, 4).Select(source.ActivationRefusalAt!));
        }

        /// <summary>The heading key goes from the panel's title to the options, which begin a part of their own.</summary>
        [Fact]
        public void TheHeadingKey_GoesFromThePanelsTitle_ToTheOptions()
        {
            Show(new FakePolicyDecision());
            var navigator = new ListNavigator(Source());

            Assert.Equal("Serfdom, heading, 1 of 6", navigator.MoveToHeading(+1));
            Assert.Equal("Enact, 5 of 6", navigator.MoveToHeading(+1));
            Assert.Null(navigator.MoveToHeading(+1));
        }

        /// <summary>
        /// Round 165, the owner's answer to Q126: each name of a list has a row, and the key passes
        /// over them, from one title of the panel's to the next and then to the options.
        /// </summary>
        [Fact]
        public void TheHeadingKey_PassesOverTheNames_FromTitleToTitle_ThenToTheOptions()
        {
            Show(new FakeSettlementDecision());
            var navigator = new ListNavigator(Source());

            Assert.Equal("Pravend, heading, 1 of 18", navigator.MoveToHeading(+1));
            Assert.Equal("Details, heading, 2 of 18", navigator.MoveToHeading(+1));
            Assert.Equal("Notable Characters, heading, 11 of 18", navigator.MoveToHeading(+1));
            Assert.Equal("Villages, heading, 14 of 18", navigator.MoveToHeading(+1));
            Assert.Equal("Enact, 17 of 18", navigator.MoveToHeading(+1));
        }

        /// <summary>
        /// In a ruler's election what stands behind the names is no title of its own, but the key
        /// goes on to it: a realm can have many towns and castles.
        /// </summary>
        [Fact]
        public void TheHeadingKey_GoesFromTheLastCastle_ToTheRealmsStrength()
        {
            Show(new FakeKingSelectionDecision());
            var navigator = new ListNavigator(Source());

            Assert.Equal("Vlandia Ruler Election, heading, 1 of 10", navigator.MoveToHeading(+1));
            Assert.Equal("Settlements(2), heading, 2 of 10", navigator.MoveToHeading(+1));
            Assert.Equal("Castles(1), heading, 5 of 10", navigator.MoveToHeading(+1));
            Assert.Equal("Total Strength: 12000, 7 of 10", navigator.MoveToHeading(+1));
            Assert.Equal("Enact, 9 of 10", navigator.MoveToHeading(+1));
        }

        /// <summary>
        /// A town or castle to give: its name, the screen's "Details" over its owner and its
        /// numbers, each number named by the game's word for its picture, in the panel's order,
        /// the left column first; then the notables and the villages, by their names.
        /// </summary>
        [Fact]
        public void ASettlementsPanel_ReadsItsOwner_ItsNumbers_ItsNotablesAndItsVillages()
        {
            Show(new FakeSettlementDecision());
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Pravend",
                    "Details",
                    "Owner: Derthert",
                    "Walls: 2",
                    "Loyalty: 60",
                    "Prosperity: 5123",
                    "Militia: 120",
                    "Security: 45.5",
                    "Garrison: 210",
                    "Food: 45.0",
                    "Notable Characters",
                    "Ira",
                    "Bortun",
                    "Villages",
                    "Ulbas",
                    "Tirby",
                    "Enact",
                    "Abstain",
                },
                Spoken(source));
            Assert.Equal(
                Enumerable.Repeat("No action here.", 16),
                Enumerable.Range(0, 16).Select(source.ActivationRefusalAt!));
        }

        /// <summary>
        /// Period on a number reads what the mouse shows over its picture: the walls' level, a
        /// number's breakdown. On an option it reads the option again.
        /// </summary>
        [Fact]
        public void PeriodOnANumber_ReadsWhatTheMouseShowsOverIt()
        {
            Show(new FakeSettlementDecision());
            ListSource source = Source();

            Assert.Equal("Walls\nLevel 2", Period(source, "Walls: 2"));
            Assert.Equal("Loyalty: 60.4. +1.5 Governor", Period(source, "Loyalty: 60"));
            Assert.Equal("Enact", Period(source, "Enact"));
        }

        /// <summary>
        /// Every name on a panel stands under a picture, and Period reads what the mouse shows over
        /// it (round 164): of a person, and of a village or a fief.
        /// </summary>
        [Fact]
        public void PeriodOnAName_ReadsWhatTheMouseShowsOverItsPicture()
        {
            Show(new FakeSettlementDecision());
            ListSource town = Source();
            Assert.Equal("Derthert (False)", Period(town, "Owner: Derthert"));
            Assert.Equal("Ira (False)", Period(town, "Ira"));
            Assert.Equal("Bortun (False)", Period(town, "Bortun"));
            Assert.Equal("The settlement Ulbas ()", Period(town, "Ulbas"));
            Assert.Equal("The settlement Tirby ()", Period(town, "Tirby"));

            Show(new FakeExpelClanDecision());
            ListSource clan = Source();
            Assert.Equal("Meroc (False)", Period(clan, "Leader: Meroc"));
            Assert.Equal("Ealric (False)", Period(clan, "Ealric"));
            Assert.Equal("Ylda (False)", Period(clan, "Ylda"));
            Assert.Equal("The settlement Haringoth Castle ()", Period(clan, "Haringoth Castle"));

            Show(Between(4));
            Assert.Equal("Derthert (False)", Period(Source(), "Derthert"));
            Assert.Equal("Caladog (False)", Period(Source(), "Caladog"));
        }

        /// <summary>A click on a picture opens its page, and so does Ctrl plus Period on the row of its name.</summary>
        [Fact]
        public void CtrlPlusPeriod_OpensThePageOfTheRowsPicture()
        {
            Show(new FakeSettlementDecision());
            ListSource town = Source();
            Assert.Equal("Page of Derthert", Page(town, "Owner: Derthert"));
            Assert.Equal("Page of Bortun", Page(town, "Bortun"));
            Assert.Equal("Page of Ulbas", Page(town, "Ulbas"));
            Assert.Null(Page(town, "Loyalty: 60"));
            Assert.Null(Page(town, "Enact"));

            Show(new FakeExpelClanDecision());
            ListSource clan = Source();
            Assert.Equal("Page of Meroc", Page(clan, "Leader: Meroc"));
            Assert.Equal("Page of Ylda", Page(clan, "Ylda"));
            Assert.Equal("Page of Haringoth Castle", Page(clan, "Haringoth Castle"));

            Show(Between(4));
            Assert.Equal("Page of Derthert", Page(Source(), "Derthert"));
            Assert.Equal("Page of Caladog", Page(Source(), "Caladog"));
        }

        /// <summary>
        /// A leader the game does not show, or shows without a name, has no row. The other one
        /// stands under the title all the same.
        /// </summary>
        [Fact]
        public void ALeaderTheGameDoesNotShow_HasNoRow_AndTheOtherStandsUnderTheTitle()
        {
            FakeKingdomsDecision decision = Between(4);
            decision.SourceFactionLeader = null;
            Show(decision);
            Assert.Equal(new[] { "Leader", "Caladog", "Strength: Vlandia 5200, Battania 4100" }, Spoken(Source()).Skip(2).Take(3));

            decision.SourceFactionLeader = new FakeHeroVM(string.Empty);
            Assert.Equal(new[] { "Leader", "Caladog", "Strength: Vlandia 5200, Battania 4100" }, Spoken(Source()).Skip(2).Take(3));
        }

        /// <summary>One person under a title is one row with it, as "Owner: Derthert". Where nobody stands there, the title is read alone.</summary>
        [Fact]
        public void ATitleOverOnePerson_IsOneRowWithThem_AndStandsAloneWithoutThem()
        {
            var decision = new FakeSettlementDecision();
            Show(decision);
            Assert.Equal("Owner: Derthert", Spoken(Source())[2]);

            decision.Owner = new FakeHeroVM(string.Empty);
            Assert.Equal("Owner", Spoken(Source())[2]);
        }

        /// <summary>The progress of a war has a tooltip over either end of its bar, in a vote on peace; the other bars have none.</summary>
        [Fact]
        public void PeriodOnABar_ReadsWhatTheMouseShowsOverItsTwoEnds()
        {
            FakeKingdomsDecision decision = Between(5);
            decision.ComparedStats.Add(new FakeWarStat("War Progress", 40, 0)
            {
                Faction1Hint = Progress("War Progress of Vlandia Against Battania", "40"),
                Faction2Hint = Progress("War Progress of Battania Against Vlandia", "0"),
            });
            Show(decision);
            ListSource source = Source();

            Assert.Null(Period(source, "Strength: Vlandia 5200, Battania 4100"));
            Assert.Equal(
                "War Progress of Vlandia Against Battania: 40. Raids: 12. War Progress of Battania Against Vlandia: 0. Raids: 12",
                Period(source, "War Progress: Vlandia 40, Battania 0"));

            static FakeBasicTooltip Progress(string title, string value) => new FakeBasicTooltip(
                () => new List<object> { new FakeTooltipRow(title, value, title: true), new FakeTooltipRow("Raids", "12") });
        }

        /// <summary>A number the game leaves out, as "-" or nothing, has no row: the screen shows its picture alone.</summary>
        [Fact]
        public void ANumberTheGameLeavesOut_HasNoRow()
        {
            var decision = new FakeSettlementDecision { LoyaltyText = "-", FoodText = string.Empty };
            Show(decision);

            string[] rows = Spoken(Source());

            Assert.DoesNotContain(rows, row => row.StartsWith("Loyalty", System.StringComparison.Ordinal));
            Assert.DoesNotContain(rows, row => row.StartsWith("Food", System.StringComparison.Ordinal));
            Assert.Contains("Security: 45.5", rows);
        }

        /// <summary>A settlement without notables has no title for them, as the kingdom screen has none over a list that is empty.</summary>
        [Fact]
        public void ASettlementWithoutNotables_HasNoTitleForThem()
        {
            var decision = new FakeSettlementDecision { HasNotables = false };
            decision.NotableCharacters.Clear();
            Show(decision);

            Assert.DoesNotContain(Spoken(Source()), row => row.StartsWith("Notable Characters", System.StringComparison.Ordinal));
        }

        /// <summary>A clan to expel: its name, what the encyclopedia says of it, its leader, its two numbers, its members and its fiefs.</summary>
        [Fact]
        public void AClanToExpel_ReadsItsLeader_ItsNumbers_ItsMembersAndItsFiefs()
        {
            Show(new FakeExpelClanDecision());
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "dey Meroc",
                    "A small clan of the hills. Renown: 320",
                    "Leader: Meroc",
                    "Prosperity: 23000",
                    "Strength: 345.5",
                    "Members",
                    "Ealric",
                    "Ylda",
                    "Fiefs",
                    "Haringoth Castle",
                    "Enact",
                    "Abstain",
                },
                Spoken(source));
            Assert.Equal("Strength. Meroc's Party: 345.5", Period(source, "Strength: 345.5"));
        }

        /// <summary>
        /// A ruler's election: the kingdom's towns and castles, each kind under its title with the
        /// count the game glues to it and a row for each name, then its strength and its active
        /// policies, in the game's words. The policies are one text with nothing behind their names.
        /// </summary>
        [Fact]
        public void ARulersElection_ReadsTheKingdomsSettlements_Castles_StrengthAndPolicies()
        {
            Show(new FakeKingSelectionDecision());
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Vlandia Ruler Election",
                    "Settlements(2)",
                    "Pravend",
                    "Sargot",
                    "Castles(1)",
                    "Haringoth Castle",
                    "Total Strength: 12000",
                    "Active Policies: Feudal Inheritance, Serfdom",
                    "Enact",
                    "Abstain",
                },
                Spoken(source));
            Assert.Equal(
                Enumerable.Repeat("No action here.", 8),
                Enumerable.Range(0, 8).Select(source.ActivationRefusalAt!));
        }

        /// <summary>
        /// The game writes the towns and the castles of a realm as links in a text, with no tooltip
        /// over them: Ctrl plus Period opens the page that a click on the link opens, and Period
        /// has nothing.
        /// </summary>
        [Theory]
        [InlineData("Pravend", "Settlement-town_V1")]
        [InlineData("Sargot", "Settlement-town_V2")]
        [InlineData("Haringoth Castle", "Settlement-castle_V1")]
        public void ATownOfTheRealm_OpensThePageOfItsLink(string name, string page)
        {
            Show(new FakeKingSelectionDecision());

            Assert.Equal(page, Page(Source(), name));
            Assert.Null(Period(Source(), name));
        }

        /// <summary>A realm without a castle keeps the title, whose count says so.</summary>
        [Fact]
        public void ARealmWithoutCastles_KeepsTheTitleWithItsCount()
        {
            Show(new FakeKingSelectionDecision { CastlesText = "Castles(0)", CastlesListText = null });
            var navigator = new ListNavigator(Source());

            Assert.Equal(new[] { "Sargot", "Castles(0)", "Total Strength: 12000" }, Spoken(Source()).Skip(3).Take(3));
            Assert.NotNull(navigator.MoveToHeading("Castles(0)"));
        }

        /// <summary>
        /// Should the game write the names without links, as after an update, they cannot be told
        /// apart: they are read in one row under their title, and the log says so once.
        /// </summary>
        [Fact]
        public void NamesWithoutLinks_AreOneRowUnderTheirTitle_AndLoggedOnce()
        {
            Show(new FakeKingSelectionDecision { SettlementsListText = "Pravend, Sargot" });

            Assert.Equal(new[] { "Settlements(2)", "Pravend, Sargot", "Castles(1)" }, Spoken(Source()).Skip(1).Take(3));
            Assert.Null(Page(Source(), "Pravend, Sargot"));
            Assert.Contains("SettlementsListText", Assert.Single(TakeWarnings()));
        }

        /// <summary>
        /// The six decisions between two kingdoms read alike: the title, the description, the two
        /// leaders under the screen's "Leader", the left one first, then each bar with the number at
        /// either end by the kingdom whose banner stands on that side, as the kingdom screen's bars
        /// are read. Your kingdom is on the left, or the kingdom that calls or is called to a war.
        /// </summary>
        [Theory]
        [InlineData(4, "War Declaration", "Declare War Against Battania", "Vlandia")]
        [InlineData(5, "Peace Proposal", "Make Peace with Battania", "Vlandia")]
        [InlineData(7, "Alliance Proposal", "Form an Alliance with the Battania", "Vlandia")]
        [InlineData(8, "Answer Call to War", "Answer the Call of the Sturgia to Declare War on the Battania", "Sturgia")]
        [InlineData(9, "Issue Call To War", "Call on the Sturgia to Declare War on the Battania", "Sturgia")]
        [InlineData(10, "Trade Agreement", "Trade Agreement with Battania", "Vlandia")]
        public void ADecisionBetweenTwoKingdoms_ReadsItsLeaders_AndItsBarsByTheKingdoms(
            int kind, string title, string description, string leftKingdom)
        {
            Show(Between(kind));
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    title,
                    description,
                    "Leader",
                    "Derthert",
                    "Caladog",
                    $"Strength: {leftKingdom} 5200, Battania 4100",
                    $"Armies: {leftKingdom} 2, Battania 1",
                    "Enact",
                    "Abstain",
                },
                Spoken(source));
            Assert.Equal(new[] { 0, 2, 7 }, Enumerable.Range(0, 9).Where(row => source.MarksAt!(row) != RowMarks.None));
        }

        /// <summary>
        /// The other kingdom's other wars stand beside its banner while it has any, each a small
        /// banner named on hover under a war icon that has no hover here. The row reads as the
        /// kingdom screen's does, with the game's word for the war icon there.
        /// </summary>
        [Fact]
        public void TheOtherKingdomsOtherWars_AreReadWhileItHasAny()
        {
            FakeKingdomsDecision decision = Between(4);
            Show(decision);
            Assert.DoesNotContain(Spoken(Source()), row => row.Contains("At War"));

            decision.TargetFactionOtherWars.Add(new FakeDiplomacyFaction("Sturgia"));
            decision.TargetFactionOtherWars.Add(new FakeDiplomacyFaction("Khuzait"));

            Assert.Equal("Battania, At War: Sturgia, Khuzait", Spoken(Source())[2]);
        }

        /// <summary>
        /// Nothing of the panel is kept: a changed text is read as it is now, and the next
        /// decision brings its own panel.
        /// </summary>
        [Fact]
        public void ThePanelIsReadAnew_AndTheNextDecisionBringsItsOwn()
        {
            var policy = new FakePolicyDecision();
            Show(policy);
            ListSource source = Source();
            Assert.Equal("Serfdom", Spoken(source)[0]);

            policy.NameText = "Land Tax";
            Assert.Equal("Land Tax", Spoken(source)[0]);

            Show(new FakeKingSelectionDecision());
            Assert.Equal("Vlandia Ruler Election", Spoken(source)[0]);
        }

        /// <summary>
        /// A decision of kind 0 has no panel on the screen: its options come first and read as
        /// they always did, with no part for the heading key to stop at.
        /// </summary>
        [Fact]
        public void ADecisionWithoutAPanel_ReadsItsOptionsAlone()
        {
            Show(new FakeDecision());
            ListSource source = Source();

            Assert.Equal(new[] { "Enact", "Abstain" }, Spoken(source));
            Assert.Equal(new[] { RowMarks.None, RowMarks.None }, Marks(source));
        }

        /// <summary>
        /// A kind of decision the mod does not know, as after a game update, leaves its panel
        /// unread; the options still read, and the log says so once.
        /// </summary>
        [Fact]
        public void APanelOfAKindTheModDoesNotKnow_IsLeftOut_AndLoggedOnce()
        {
            Show(new FakeDecision { DecisionType = 11 });
            ListSource source = Source();

            Assert.Equal(new[] { "Enact", "Abstain" }, Spoken(source));
            Assert.Equal(new[] { "Enact", "Abstain" }, Spoken(source));
            string warning = Assert.Single(TakeWarnings());
            Assert.Contains("11", warning);
        }

        /// <summary>
        /// Round 165: the cursor is told by its row, wherever the row stands. So every row of the ten
        /// panels says which one it is, and every option.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        [InlineData(8)]
        [InlineData(9)]
        [InlineData(10)]
        public void EveryRowSaysWhichOneItIs(int kind)
        {
            Show(kind switch
            {
                0 => new FakeDecision(),
                1 => new FakeSettlementDecision(),
                2 => new FakeExpelClanDecision(),
                3 => new FakePolicyDecision(),
                6 => new FakeKingSelectionDecision(),
                _ => AtWarWithOthers(kind),
            });

            AssertEveryRowHasAnIdentityOfItsOwn(Source());

            static FakeDecision AtWarWithOthers(int kind)
            {
                FakeKingdomsDecision decision = Between(kind);
                decision.TargetFactionOtherWars.Add(new FakeDiplomacyFaction("Sturgia"));
                return decision;
            }
        }

        private static FakeKingdomsDecision Between(int kind)
        {
            switch (kind)
            {
                case 4: return new FakeDeclareWarDecision();
                case 5: return new FakeMakePeaceDecision();
                case 7: return new FakeStartAllianceDecision();
                case 8: return new FakeAcceptCallToWarDecision();
                case 9: return new FakeProposeCallToWarDecision();
                default: return new FakeTradeAgreementDecision();
            }
        }

        /// <summary>Puts a decision up, with an option to vote for and the abstain option the game adds last.</summary>
        private void Show(FakeDecision decision)
        {
            decision.DecisionOptionsList.Add(new FakeDecisionOption("Enact"));
            decision.DecisionOptionsList.Add(new FakeDecisionOption("Abstain") { IsOptionForAbstain = true });
            _decisions.CurrentDecision = decision;
        }

        /// <summary>What Period reads on the row that says this; null where there is nothing more.</summary>
        private string? Period(ListSource source, string row) => Popup().ItemInspect!(Behind(source, row), Log);

        /// <summary>The page that Ctrl plus Period opens there; null where there is none.</summary>
        private string? Page(ListSource source, string row) => Popup().ItemEncyclopediaLink!(Behind(source, row), Log);

        private static object Behind(ListSource source, string row)
        {
            int index = System.Array.IndexOf(Spoken(source), row);
            Assert.True(index >= 0, $"No row reads \"{row}\".");
            return source.ItemAt!(index)!;
        }

        private static ScreenDescriptor Popup()
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame, tooltips: new FakeGameTooltips());
            return registry.Find(KingdomTypes.Management + "KingdomManagementVM")!.AutoPopups!
                .Single(popup => popup.PopupProperty == "Decision").Descriptor;
        }

        private ListSource Source() => Popup().CustomListSource!(_decisions, Log)!;
    }
}

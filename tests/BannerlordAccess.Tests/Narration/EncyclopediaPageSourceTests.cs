using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Field round 59: encyclopedia pages were missing what the sighted page shows —
    /// a hero's skills and traits, a troop's fact rows and skills. New page-section
    /// shapes: "skill" and "trait" (the game's name and the number, SkillsAndTraits),
    /// "text" (a plain Text row, masked "???" spoken as "unknown"). Round 68: every
    /// page opens with the bar's bookmark toggle as its first row. Round 158: each part of a
    /// page has the title that the screen writes over it, read from the registered pages here.
    /// </summary>
    public class EncyclopediaPageSourceTests : ScreenBuilderTests
    {
        private const string Pages = "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.";
        private const string Items = "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items.";

        /// <summary>One part of a page, for the tests that ask how a shape reads: without a title of the game's.</summary>
        private static (string, string?, string, string, bool) Part(string label, string path, string shape, bool single = false) =>
            (label, null, path, shape, single);

        /// <summary>A registered page's own list, over the fake of its view model.</summary>
        private ListSource Registered(string page, object viewModel)
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Pages + page)!.CustomListSource!(viewModel, Log)!;
        }

        [StandsFor(Items + "EncyclopediaFamilyMemberVM")]
        private sealed class FakeFamilyMember
        {
            public string NameText => "Minarvina";

            public string Role => "Spouse";
        }

        [StandsFor(Items + "EncyclopediaFactionVM")]
        private sealed class FakeFaction
        {
            public FakeFaction(string name)
            {
                NameText = name;
            }

            public string NameText { get; }

            [OnlyInTheFake]
            public int Opened { get; private set; }

            public void ExecuteLink() => Opened++;
        }

        [StandsFor(Items + "EncyclopediaSettlementVM")]
        private sealed class FakeSettlement
        {
            public FakeSettlement(string name)
            {
                NameText = name;
            }

            public string NameText { get; }

            [OnlyInTheFake]
            public int Opened { get; private set; }

            public void ExecuteLink() => Opened++;
        }

        [StandsFor(Items + "EncyclopediaHistoryEventVM")]
        private sealed class FakeEvent
        {
            public string HistoryEventTimeText => "Spring 5, 1084";

            public string HistoryEventText => "The war began.";
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.EncyclopediaSettlementPageStatItemVM")]
        private sealed class FakeStat
        {
            public FakeStat(string type, string stat)
            {
                TypeString = type;
                StatText = stat;
            }

            public string TypeString { get; }

            public string StatText { get; }
        }

        /// <summary>
        /// A hero's page: its parts, the titles that the game writes over them, in the game's own
        /// English, and the bookmark every page has.
        /// </summary>
        [StandsFor(Pages + "EncyclopediaHeroPageVM")]
        private sealed class FakeHeroPage
        {
            public string? InfoText { get; set; } = "Info";

            public string TraitsText => "Traits";

            public string SkillsText => "Skills";

            public string ClanText => "Clan";

            public string FamilyText => "Family";

            public string CompanionsText => "Companions";

            public string AlliesText => "Friends";

            /// <summary>With a space at its end, as the game's text has it (str_enemies, v1.5.7).</summary>
            public string EnemiesText => "Enemies ";

            public string SettlementsText => "Settlements";

            public List<FakePair> Stats { get; } = new List<FakePair>();

            public List<FakeEncyclopediaTrait> Traits { get; } = new List<FakeEncyclopediaTrait>();

            public List<FakeEncyclopediaSkill> Skills { get; } = new List<FakeEncyclopediaSkill>();

            public FakeFaction? Faction { get; set; }

            public FakeHeroVM? Master { get; set; }

            public List<FakeFamilyMember> Family { get; } = new List<FakeFamilyMember>();

            public List<FakeHeroVM> Companions { get; } = new List<FakeHeroVM>();

            public List<FakeHeroVM> Allies { get; } = new List<FakeHeroVM>();

            public List<FakeHeroVM> AdditionalAllies { get; } = new List<FakeHeroVM>();

            public List<FakeHeroVM> Enemies { get; } = new List<FakeHeroVM>();

            public List<FakeHeroVM> AdditionalEnemies { get; } = new List<FakeHeroVM>();

            public List<FakeSettlement> Settlements { get; } = new List<FakeSettlement>();

            public List<FakeEvent> History { get; } = new List<FakeEvent>();

            public bool IsBookmarked { get; private set; }

            public FakeHint BookmarkHint => new FakeHint(IsBookmarked ? "Remove From Bookmarks" : "Add To Bookmarks");

            public void ExecuteSwitchBookmarkedState() => IsBookmarked = !IsBookmarked;
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items.EncyclopediaUnitVM")]
        private sealed class FakeUnit
        {
            public FakeUnit(string name)
            {
                NameText = name;
            }

            public string NameText { get; }

            [OnlyInTheFake]
            public int Opened { get; private set; }

            public void ExecuteLink() => Opened++;
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items.EncyclopediaTroopTreeNodeVM")]
        private sealed class FakeTreeNode
        {
            public FakeTreeNode(string name, bool active, params FakeTreeNode[] branch)
            {
                Unit = new FakeUnit(name);
                IsActiveUnit = active;
                Branch = new List<FakeTreeNode>(branch);
            }

            public FakeUnit Unit { get; }

            public bool IsActiveUnit { get; }

            public bool IsAlternativeUpgrade { get; set; }

            public object? AlternativeUpgradeTooltip => null;

            public List<FakeTreeNode> Branch { get; }
        }

        [StandsFor(Pages + "EncyclopediaClanPageVM")]
        private sealed class FakeClanPage
        {
            public string InfoText => "Info";

            public string LeaderText => "Leader";

            public string PartOfText => "Part of";

            public string MembersText => "Members";

            public string SettlementsText => "Settlements";

            public string EnemiesText => "Wars";

            public string? BloodFeudsText { get; set; } = "Blood Feuds";

            public List<FakePair> ClanInfo { get; } = new List<FakePair> { new FakePair("Clan Tier:", "4") };

            public FakeHeroVM Leader { get; } = new FakeHeroVM("Polmarc");

            public FakeFaction ParentKingdom { get; } = new FakeFaction("Southern Empire");

            public List<FakeHeroVM> Members { get; } = new List<FakeHeroVM> { new FakeHeroVM("Minarvina") };

            public List<FakeSettlement> Settlements { get; } = new List<FakeSettlement> { new FakeSettlement("Poros") };

            public List<FakeFaction> Enemies { get; } = new List<FakeFaction> { new FakeFaction("Aserai"), new FakeFaction("Khuzait") };

            public List<FakeFaction> BloodFeuds { get; } = new List<FakeFaction>();

            public List<FakeEvent> History { get; } = new List<FakeEvent> { new FakeEvent() };

            public bool IsBookmarked => false;

            public FakeHint BookmarkHint { get; } = new FakeHint("Add To Bookmarks");
        }

        [StandsFor(Pages + "EncyclopediaFactionPageVM")]
        private sealed class FakeKingdomPage
        {
            public string LeaderText => "Leader";

            public string ClansText => "Clans";

            public string EnemiesText => "Wars";

            public string AlliancesText => "Alliances";

            public string TradeAgreementsText => "Trade Agreements";

            public string SettlementsText => "Fiefs";

            public FakeHeroVM Leader { get; } = new FakeHeroVM("Polmarc");

            public List<FakeFaction> Clans { get; } = new List<FakeFaction> { new FakeFaction("Vetranis") };

            public List<FakeFaction> Enemies { get; } = new List<FakeFaction> { new FakeFaction("Aserai") };

            public List<FakeFaction> Alliances { get; } = new List<FakeFaction> { new FakeFaction("Battania") };

            public List<FakeFaction> TradeAgreements { get; } = new List<FakeFaction> { new FakeFaction("Vlandia") };

            public List<FakeSettlement> Settlements { get; } = new List<FakeSettlement> { new FakeSettlement("Poros") };

            public List<FakeEvent> History { get; } = new List<FakeEvent> { new FakeEvent() };

            public bool IsBookmarked => false;

            public FakeHint BookmarkHint { get; } = new FakeHint("Add To Bookmarks");
        }

        /// <summary>A village's page: the one that is bound to a town or a castle. The game says so in a sentence with a link in it.</summary>
        [StandsFor(Pages + "EncyclopediaSettlementPageVM")]
        private sealed class FakeSettlementPage
        {
            public string OwnerText => "Owner";

            public string? BoundSettlementText { get; set; } =
                "Bound settlement: <a style=\"Link.Settlement\" href=\"event:Settlement-town_ES1\"><b>Poros</b></a>";

            public string NotableCharactersText => "Notable Characters";

            public string SettlementsText => "Villages";

            public FakeHeroVM Owner { get; } = new FakeHeroVM("Polmarc");

            public FakeSettlement BoundSettlement { get; } = new FakeSettlement("Poros");

            public List<FakeStat> LeftSideProperties { get; } = new List<FakeStat> { new FakeStat("Militia", "36") };

            public List<FakeStat> RightSideProperties { get; } = new List<FakeStat> { new FakeStat("Hearth", "412") };

            public List<FakeHeroVM> NotableCharacters { get; } = new List<FakeHeroVM> { new FakeHeroVM("Talison the Carpenter") };

            public List<FakeSettlement> Settlements { get; } = new List<FakeSettlement> { new FakeSettlement("Ulbas") };

            public List<FakeEvent> History { get; } = new List<FakeEvent> { new FakeEvent() };

            public bool IsBookmarked => false;

            public FakeHint BookmarkHint { get; } = new FakeHint("Add To Bookmarks");
        }

        /// <summary>A troop's page: its facts and its tree.</summary>
        [StandsFor(Pages + "EncyclopediaUnitPageVM")]
        private sealed class FakeUnitPage
        {
            public List<FakeStringItemWithHint> PropertiesList { get; } = new List<FakeStringItemWithHint>();

            public List<FakeEncyclopediaSkill> Skills { get; } = new List<FakeEncyclopediaSkill>();

            public FakeTreeNode? Tree { get; set; }

            public bool IsBookmarked { get; set; }

            public FakeHint BookmarkHint { get; } = new FakeHint("Add To Bookmarks");
        }

        [Fact]
        public void TheTroopTreeGivesUpgradesToAndFrom_AndTheRowsLinkToThoseTroops()
        {
            // Round 87: the unit page's tree (the sighted troop tree), read as the
            // active troop's direct upgrades and the troop it grows from.
            var chief = new FakeTreeNode("Sea Raider Chief", active: false);
            var warrior = new FakeTreeNode("Sea Raider Warrior", active: true, chief);
            var page = new FakeUnitPage { Tree = new FakeTreeNode("Sea Raider", active: false, warrior) };

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { Part("Upgrades to", "Tree", "upgrade"), Part("Upgrades from", "Tree", "upgradefrom") });

            Assert.Equal(3, source.Count());
            Assert.Equal("Upgrades to: Sea Raider Chief", source.TextAt(1));
            Assert.Equal("Upgrades from: Sea Raider", source.TextAt(2));

            new ListNavigator(source).Activate(1);
            Assert.Equal(1, chief.Unit.Opened);
        }

        /// <summary>
        /// The page writes "Info" over a hero's facts, "Clan" over the clan and "Friends" over the
        /// friends. The mod said "Stats", "Faction" and "Allies". Where the page writes nothing
        /// over a part, the mod's word stays, and those whom the page has no room for are the
        /// friends it goes on with.
        /// </summary>
        [Fact]
        public void AHerosPage_HasTheTitlesOfTheScreen()
        {
            var page = new FakeHeroPage { Faction = new FakeFaction("Banu Sarran"), Master = new FakeHeroVM("Polmarc") };
            page.Stats.Add(new FakePair("Culture:", "Khuzait"));
            page.Stats.Add(new FakePair("Age:", "43"));
            page.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", 1));
            page.Skills.Add(new FakeEncyclopediaSkill("OneHanded", "One Handed", 125));
            page.Family.Add(new FakeFamilyMember());
            page.Companions.Add(new FakeHeroVM("Gudra"));
            page.Allies.Add(new FakeHeroVM("Adram"));
            page.AdditionalAllies.Add(new FakeHeroVM("Arytha"));
            page.Enemies.Add(new FakeHeroVM("Caladog"));
            page.AdditionalEnemies.Add(new FakeHeroVM("Garios"));
            page.Settlements.Add(new FakeSettlement("Poros"));
            page.History.Add(new FakeEvent());

            Assert.Equal(
                new[]
                {
                    "Add To Bookmarks",
                    "Info: Culture: Khuzait",
                    "Age: 43",
                    "Traits: Mercy 1",
                    "Skills: One Handed 125",
                    "Clan: Banu Sarran",
                    "Mentor: Polmarc",
                    "Family: Minarvina, Spouse",
                    "Companions: Gudra",
                    "Friends: Adram",
                    "More friends: Arytha",
                    "Enemies: Caladog",
                    "More enemies: Garios",
                    "Settlements: Poros",
                    "History: Spring 5, 1084: The war began.",
                },
                Rows(Registered("EncyclopediaHeroPageVM", page)));
        }

        /// <summary>"Info", "Part of" over the kingdom's banner, "Settlements" and "Wars". The mod said "Clan facts", "Kingdom", "Fiefs" and "At war with".</summary>
        [Fact]
        public void AClansPage_HasTheTitlesOfTheScreen()
        {
            Assert.Equal(
                new[]
                {
                    "Add To Bookmarks",
                    "Info: Clan Tier: 4",
                    "Leader: Polmarc",
                    "Part of: Southern Empire",
                    "Members: Minarvina",
                    "Settlements: Poros",
                    "Wars: Aserai",
                    "Khuzait",
                    "History: Spring 5, 1084: The war began.",
                },
                Rows(Registered("EncyclopediaClanPageVM", new FakeClanPage())));
        }

        /// <summary>
        /// Round 164. Under the wars the page has a part "Blood Feuds": on the page of the player's
        /// clan the clans that have one with it, on another clan's page the player's. With none the
        /// part is not drawn (EncyclopediaClanPageVM.Refresh, EncyclopediaClanPage.xml and
        /// EncyclopediaDividerButtonWidget, read from the game's code, v1.5.7). A feud opens the
        /// clan's page, and the section keys stop at the first one.
        /// </summary>
        [Fact]
        public void AClansPage_HasItsBloodFeudsUnderTheWars_AndEachOpensTheClan()
        {
            var page = new FakeClanPage();
            page.BloodFeuds.Add(new FakeFaction("dey Molarn"));
            page.BloodFeuds.Add(new FakeFaction("fen Gruffendoc"));
            ListSource source = Registered("EncyclopediaClanPageVM", page);

            Assert.Equal(
                new[] { "Wars: Aserai", "Khuzait", "Blood Feuds: dey Molarn", "fen Gruffendoc", "History: Spring 5, 1084: The war began." },
                Rows(source).Skip(6));
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(8));
            Assert.Equal(RowMarks.None, source.MarksAt!(9));

            new ListNavigator(source).Activate(9);
            Assert.Equal(new[] { 0, 1 }, page.BloodFeuds.Select(feud => feud.Opened));

            page.BloodFeudsText = null;
            Assert.Equal("Blood feuds: dey Molarn", source.TextAt(8));
        }

        /// <summary>A kingdom's settlements are "Fiefs" on the screen, and its enemies "Wars".</summary>
        [Fact]
        public void AKingdomsPage_HasTheTitlesOfTheScreen()
        {
            Assert.Equal(
                new[]
                {
                    "Add To Bookmarks",
                    "Leader: Polmarc",
                    "Clans: Vetranis",
                    "Wars: Aserai",
                    "Alliances: Battania",
                    "Trade Agreements: Vlandia",
                    "Fiefs: Poros",
                    "History: Spring 5, 1084: The war began.",
                },
                Rows(Registered("EncyclopediaFactionPageVM", new FakeKingdomPage())));
        }

        /// <summary>The numbers of a settlement have pictures and no title. The place that a village belongs to is a sentence of the game's.</summary>
        [Fact]
        public void ASettlementsPage_HasTheTitlesOfTheScreen()
        {
            Assert.Equal(
                new[]
                {
                    "Add To Bookmarks",
                    "Owner: Polmarc",
                    "Bound settlement: Poros",
                    "Facts: Militia: 36",
                    "More facts: Hearth: 412",
                    "Notable Characters: Talison the Carpenter",
                    "Villages: Ulbas",
                    "History: Spring 5, 1084: The war began.",
                },
                Spoken(Registered("EncyclopediaSettlementPageVM", new FakeSettlementPage())));
        }

        /// <summary>The game writes its titles anew when its language changes, and a page that has none yet still tells its parts apart.</summary>
        [Fact]
        public void ATitleIsReadAnew_AndTheModsOwnWordStandsInWhereItIsMissing()
        {
            var page = new FakeHeroPage();
            page.Stats.Add(new FakePair("Culture:", "Khuzait"));
            ListSource source = Registered("EncyclopediaHeroPageVM", page);
            Assert.Equal("Info: Culture: Khuzait", source.TextAt(1));

            page.InfoText = "Informationen";
            Assert.Equal("Informationen: Culture: Khuzait", source.TextAt(1));

            foreach (string? missing in new[] { null, string.Empty, " " })
            {
                page.InfoText = missing;
                Assert.Equal("Stats: Culture: Khuzait", source.TextAt(1));
            }
        }

        /// <summary>The row is the game's whole sentence, and opens the place it names. Without the sentence it is the mod's word and the name.</summary>
        [Fact]
        public void ThePlaceAVillageIsBoundTo_OpensFromTheGamesSentence()
        {
            var page = new FakeSettlementPage();
            ListSource source = Registered("EncyclopediaSettlementPageVM", page);

            new ListNavigator(source).Activate(2);
            Assert.Equal(1, page.BoundSettlement.Opened);

            page.BoundSettlementText = string.Empty;
            Assert.Equal("Bound to: Poros", source.TextAt(2));
            new ListNavigator(source).Activate(2);
            Assert.Equal(2, page.BoundSettlement.Opened);
        }

        [Fact]
        public void SkillRowsReadTheGamesNameAndTheValueWithSectionLabelFirst()
        {
            var page = new FakeHeroPage();
            page.Skills.Add(new FakeEncyclopediaSkill("OneHanded", "One Handed", 25));
            page.Skills.Add(new FakeEncyclopediaSkill("Crafting", "Smithing", 40));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { Part("Skills", "Skills", "skill") });

            Assert.Equal(3, source.Count());
            Assert.Equal("Skills: One Handed 25", source.TextAt(1));
            Assert.Equal("Smithing 40", source.TextAt(2));
        }

        /// <summary>A row asked for past the end of the page, or before its start, has a name of the mod's own.</summary>
        [Fact]
        public void ARowPastTheEnd_ReadsAsAnUnnamedItem()
        {
            var page = new FakeHeroPage();
            page.Skills.Add(new FakeEncyclopediaSkill("OneHanded", "One Handed", 25));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { Part("Skills", "Skills", "skill") });

            Assert.Equal("Unnamed item", source.TextAt(source.Count()));
            Assert.Equal("Unnamed item", source.TextAt(-1));
        }

        /// <summary>
        /// Round 95: the first row of a list section names the section and is where the
        /// heading key stops; a single labelled fact is not a section.
        /// </summary>
        [Fact]
        public void AListSectionsFirstRowIsAStopForTheHeadingKey_ASingleFactIsNot()
        {
            var page = new FakeHeroPage();
            page.Skills.Add(new FakeEncyclopediaSkill("OneHanded", "One Handed", 25));
            page.Skills.Add(new FakeEncyclopediaSkill("Bow", "Bow", 40));
            page.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", 1));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page,
                Log,
                new[]
                {
                    Part("Bookmarks", "BookmarkHint", "text", single: true),
                    Part("Skills", "Skills", "skill"),
                    Part("Traits", "Traits", "trait"),
                });

            Assert.Equal(RowMarks.None, source.MarksAt!(0)); // the bookmark row
            Assert.Equal(RowMarks.None, source.MarksAt!(1)); // a single fact
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(2));
            Assert.Equal(RowMarks.None, source.MarksAt!(3));
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(4));
        }

        [Fact]
        public void TraitRowsReadTheGamesNameAndTheValueIncludingNegatives()
        {
            var page = new FakeHeroPage();
            page.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", -1));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { Part("Traits", "Traits", "trait") });

            Assert.Equal("Traits: Mercy -1", source.TextAt(1));
        }

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Generic.StringPairItemVM")]
        private sealed class FakePair
        {
            public FakePair(string definition, string value)
            {
                Definition = definition;
                Value = value;
            }

            public string Definition { get; }

            public string Value { get; }
        }

        /// <summary>
        /// Round 89, from the field log (and the 1.4.8 log before it): "Culture:: Khuzait".
        /// The hero page's own definitions end in a colon already.
        /// </summary>
        [Fact]
        public void PairRowsJoinTheGamesLabelWithOneColon_AndMaskedValuesReadUnknown()
        {
            var page = new FakeHeroPage();
            page.Stats.Add(new FakePair("Culture:", "Khuzait"));
            page.Stats.Add(new FakePair("Age:", "???"));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { Part("Stats", "Stats", "pair") });

            Assert.Equal("Stats: Culture: Khuzait", source.TextAt(1));
            Assert.Equal("Age: unknown", source.TextAt(2));
        }

        /// <summary>
        /// Round 164. The page draws a troop's tier and its kind as two pictures, and the mouse over
        /// one shows its words: the list holds the picture's file as the text and the words as the
        /// hint (CampaignUIHelper.GetCharacterTierData and GetCharacterTypeData, EncyclopediaUnitPage.xml,
        /// read from the game's code, v1.5.7). The mod said the file. A troop without a tier has an
        /// empty picture there, and no row.
        /// </summary>
        [Fact]
        public void ATroopsPage_SaysItsTierAndItsKindInWords()
        {
            var page = new FakeUnitPage();
            page.PropertiesList.Add(new FakeStringItemWithHint(@"General\TroopTierIcons\icon_tier_3_big", "Tier 3"));
            page.PropertiesList.Add(new FakeStringItemWithHint(@"General\TroopTypeIcons\icon_troop_type_infantry_big", "Infantry"));
            page.Skills.Add(new FakeEncyclopediaSkill("Bow", "Bow", 40));
            ListSource source = Registered("EncyclopediaUnitPageVM", page);

            Assert.Equal(new[] { "Facts: Tier 3", "Infantry", "Skills: Bow 40" }, Rows(source).Skip(1));
            Assert.Equal(ListNavigator.NoActionHere, source.ActivationRefusalAt!(1));

            page.PropertiesList[0] = new FakeStringItemWithHint(string.Empty);
            Assert.Equal(new[] { "Facts: Infantry", "Skills: Bow 40" }, Rows(source).Skip(1));
        }

        [Fact]
        public void TheBookmarkRowReadsTheGamesLabelAndTogglesWithASpokenOutcome()
        {
            var page = new FakeHeroPage();
            var source = KnownScreens.CreateEncyclopediaPageSource(page, Log, new (string, string?, string, string, bool)[0]);

            Assert.Equal(1, source.Count());
            Assert.Equal("Add To Bookmarks", source.TextAt(0));

            Assert.Equal("Bookmarked.", source.ActivateForResultAt!(0));
            Assert.True(page.IsBookmarked);
            Assert.Equal("Remove From Bookmarks", source.TextAt(0));

            Assert.Equal("Bookmark removed.", source.ActivateForResultAt(0));
            Assert.False(page.IsBookmarked);
        }

        /// <summary>
        /// A fact is only there to be heard, and says so at Enter and at Space (round 162; silent
        /// before). What leads to a page of its own is pressed, and so is the bookmark.
        /// </summary>
        [Fact]
        public void OnAFact_NothingIsPressed_AndOnALinkItsPageOpens()
        {
            var page = new FakeHeroPage();
            page.Skills.Add(new FakeEncyclopediaSkill("Bow", "Bow", 40));
            page.Traits.Add(new FakeEncyclopediaTrait("Mercy", "Mercy", 1));
            page.Stats.Add(new FakePair("Age:", "31"));
            var town = new FakeSettlement("Poros");
            page.Settlements.Add(town);
            var navigator = new ListNavigator(KnownScreens.CreateEncyclopediaPageSource(
                page,
                Log,
                new[]
                {
                    Part("Skills", "Skills", "skill"),
                    Part("Traits", "Traits", "trait"),
                    Part("Stats", "Stats", "pair"),
                    Part("Settlements", "Settlements", "link"),
                }));

            Assert.True(navigator.Activate(0).Activated); // the bookmark
            foreach (int fact in new[] { 1, 2, 3 })
            {
                ActivationResult pressed = navigator.Activate(fact);
                Assert.False(pressed.Activated);
                Assert.Equal("No action here.", pressed.Announcement);
            }

            Assert.True(navigator.Activate(4).Activated);
            Assert.Equal(1, town.Opened);
        }

        [Fact]
        public void LinkRowsKeepThePlainActivationPath()
        {
            var page = new FakeHeroPage();
            page.Skills.Add(new FakeEncyclopediaSkill("Bow", "Bow", 40));
            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { Part("Skills", "Skills", "skill") });

            Assert.Null(source.ActivateForResultAt!(1));
        }
    }
}

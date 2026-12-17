using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Field round 59: encyclopedia pages were missing what the sighted page shows —
    /// a hero's skills and traits, a troop's fact rows and skills. New page-section
    /// shapes: "skill" (SkillId camel-split + SkillValue), "trait" (TraitId + Value),
    /// "text" (a plain Text row, masked "???" spoken as "unknown"). Round 68: every
    /// page opens with the bar's bookmark toggle as its first row.
    /// </summary>
    public class EncyclopediaPageSourceTests : ScreenBuilderTests
    {
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items.EncyclopediaSkillVM")]
        private sealed class FakeSkill
        {
            public FakeSkill(string id, int value)
            {
                SkillId = id;
                SkillValue = value;
            }

            public string SkillId { get; }

            public int SkillValue { get; }
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Items.EncyclopediaTraitItemVM")]
        private sealed class FakeTrait
        {
            public FakeTrait(string id, int value)
            {
                TraitId = id;
                Value = value;
            }

            public string TraitId { get; }

            public int Value { get; }
        }

        /// <summary>A hero's page: its stats, traits and skills, and the bookmark every page has.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaHeroPageVM")]
        private sealed class FakeHeroPage
        {
            public List<FakePair> Stats { get; } = new List<FakePair>();

            public List<FakeTrait> Traits { get; } = new List<FakeTrait>();

            public List<FakeSkill> Skills { get; } = new List<FakeSkill>();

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

        /// <summary>A troop's page: its facts and its tree.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaUnitPageVM")]
        private sealed class FakeUnitPage
        {
            public List<FakeStringItemWithHint> PropertiesList { get; } = new List<FakeStringItemWithHint>();

            public FakeTreeNode? Tree { get; set; }

            public bool IsBookmarked { get; set; }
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
                page, Log, new[] { ("Upgrades to", "Tree", "upgrade", false), ("Upgrades from", "Tree", "upgradefrom", false) });

            Assert.Equal(3, source.Count());
            Assert.Equal("Upgrades to: Sea Raider Chief", source.TextAt(1));
            Assert.Equal("Upgrades from: Sea Raider", source.TextAt(2));

            new ListNavigator(source).Activate(1);
            Assert.Equal(1, chief.Unit.Opened);
        }

        [Fact]
        public void SkillRowsReadSplitNameAndValueWithSectionLabelFirst()
        {
            var page = new FakeHeroPage();
            page.Skills.Add(new FakeSkill("OneHanded", 25));
            page.Skills.Add(new FakeSkill("Bow", 40));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { ("Skills", "Skills", "skill", false) });

            Assert.Equal(3, source.Count());
            Assert.Equal("Skills: One Handed 25", source.TextAt(1));
            Assert.Equal("Bow 40", source.TextAt(2));
        }

        /// <summary>A row asked for past the end of the page, or before its start, has a name of the mod's own.</summary>
        [Fact]
        public void ARowPastTheEnd_ReadsAsAnUnnamedItem()
        {
            var page = new FakeHeroPage();
            page.Skills.Add(new FakeSkill("OneHanded", 25));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { ("Skills", "Skills", "skill", false) });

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
            page.Skills.Add(new FakeSkill("OneHanded", 25));
            page.Skills.Add(new FakeSkill("Bow", 40));
            page.Traits.Add(new FakeTrait("Mercy", 1));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page,
                Log,
                new[]
                {
                    ("Bookmarks", "BookmarkHint", "text", true),
                    ("Skills", "Skills", "skill", false),
                    ("Traits", "Traits", "trait", false),
                });

            Assert.Equal(RowMarks.None, source.MarksAt!(0)); // the bookmark row
            Assert.Equal(RowMarks.None, source.MarksAt!(1)); // a single fact
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(2));
            Assert.Equal(RowMarks.None, source.MarksAt!(3));
            Assert.Equal(RowMarks.SectionStart, source.MarksAt!(4));
        }

        [Fact]
        public void TraitRowsReadSplitNameAndValueIncludingNegatives()
        {
            var page = new FakeHeroPage();
            page.Traits.Add(new FakeTrait("Mercy", -1));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { ("Traits", "Traits", "trait", false) });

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
                page, Log, new[] { ("Stats", "Stats", "pair", false) });

            Assert.Equal("Stats: Culture: Khuzait", source.TextAt(1));
            Assert.Equal("Age: unknown", source.TextAt(2));
        }

        [Fact]
        public void TextRowsReadPlainTextAndSpeakMaskedValuesAsUnknown()
        {
            var page = new FakeUnitPage();
            page.PropertiesList.Add(new FakeStringItemWithHint("Tier: 3"));
            page.PropertiesList.Add(new FakeStringItemWithHint("???"));

            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { ("Facts", "PropertiesList", "text", false) });

            Assert.Equal("Facts: Tier: 3", source.TextAt(1));
            Assert.Equal("unknown", source.TextAt(2));
        }

        [Fact]
        public void TheBookmarkRowReadsTheGamesLabelAndTogglesWithASpokenOutcome()
        {
            var page = new FakeHeroPage();
            var source = KnownScreens.CreateEncyclopediaPageSource(page, Log, new (string, string, string, bool)[0]);

            Assert.Equal(1, source.Count());
            Assert.Equal("Add To Bookmarks", source.TextAt(0));

            Assert.Equal("Bookmarked.", source.ActivateForResultAt!(0));
            Assert.True(page.IsBookmarked);
            Assert.Equal("Remove From Bookmarks", source.TextAt(0));

            Assert.Equal("Bookmark removed.", source.ActivateForResultAt(0));
            Assert.False(page.IsBookmarked);
        }

        [Fact]
        public void LinkRowsKeepThePlainActivationPath()
        {
            var page = new FakeHeroPage();
            page.Skills.Add(new FakeSkill("Bow", 40));
            var source = KnownScreens.CreateEncyclopediaPageSource(
                page, Log, new[] { ("Skills", "Skills", "skill", false) });

            Assert.Null(source.ActivateForResultAt!(1));
        }
    }
}

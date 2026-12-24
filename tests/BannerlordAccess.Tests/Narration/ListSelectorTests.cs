using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A list of the game's as one selector row (round 158). Its rules are held here; the words
    /// of each list are held where a player meets them, on the kingdom screen: KingdomSourceTests.
    /// </summary>
    public class ListSelectorTests : ScreenBuilderTests
    {
        private readonly List<Entry> _active = new List<Entry>();
        private readonly List<Entry> _others = new List<Entry>();

        /// <summary>An entry that a click chooses, as the game's does: the one chosen before gives way.</summary>
        private sealed class Entry : FakeKingdomItem
        {
            private readonly IEnumerable<Entry> _all;

            public Entry(IEnumerable<Entry> all, string name)
            {
                _all = all;
                Name = name;
            }

            public string Name { get; }

            /// <summary>The game does not choose this one at a click.</summary>
            public bool IsRefused { get; set; }

            public int Clicks { get; private set; }

            public override void OnSelect()
            {
                Clicks++;
                if (!IsRefused)
                {
                    foreach (Entry entry in _all)
                    {
                        entry.IsSelected = entry == this;
                    }
                }
            }
        }

        private void Fill(List<Entry> list, params string[] names) =>
            list.AddRange(names.Select(name => new Entry(_active.Concat(_others), name)));

        private static List<object> Entries(List<Entry> list) => list.Cast<object>().ToList();

        private static string Name(object entry) => ((Entry)entry).Name;

        private ListSource Source(params ListSelector.Part[] parts) => Source(identity: null, parts);

        private ListSource Source(object? identity, ListSelector.Part[] parts) => PanelRow.ToSource(() =>
        {
            var rows = new List<PanelRow>();
            new ListSelector(() => "Clans", () => "No Clan Selected", Log, parts).AddTo(rows, identity);
            return rows;
        });

        /// <summary>One list, with no heading over it.</summary>
        private ListSource OneList() => Source(new ListSelector.Part(() => Entries(_active), Name));

        /// <summary>A list in two parts, each under its heading, each entry with a description.</summary>
        private ListSource TwoParts(object? identity = null) => Source(identity, new[]
        {
            new ListSelector.Part(() => Entries(_active), Name, () => $"Active ({_active.Count})", entry => $"What {Name(entry)} is."),
            new ListSelector.Part(() => Entries(_others), Name, () => $"Other ({_others.Count})", entry => $"What {Name(entry)} is."),
        });

        /// <summary>
        /// The row says the list's name, that it is a selector, and the entry the game has chosen
        /// with its place. H stops at it, a held arrow goes on from it, Space names its keys, and
        /// the keys for a row's thing find the chosen entry.
        /// </summary>
        [Fact]
        public void TheRowSaysItsName_ThatItIsASelector_AndTheChosenEntryWithItsPlace()
        {
            Fill(_active, "dey Meroc", "dey Tervagne", "dey Fortes");
            _active[1].OnSelect();
            ListSource source = OneList();

            Assert.Equal(new[] { "Clans, selector, dey Tervagne, 2 of 3" }, Rows(source));
            Assert.Equal(RowMarks.SectionStart | RowMarks.Scale, source.MarksAt!(0));
            Assert.Equal("Left and Right change it.", source.ActivationRefusalAt!(0));
            Assert.Same(_active[1], source.ItemAt!(0));
        }

        /// <summary>
        /// Left and Right click the next entry in the game and say it. At either end the list
        /// stops: nothing is clicked there, and the same words come again, at which a held arrow
        /// ends.
        /// </summary>
        [Fact]
        public void LeftAndRightChooseTheNextEntryInTheGame_AndStopAtBothEnds()
        {
            Fill(_active, "dey Meroc", "dey Tervagne", "dey Fortes");
            _active[0].OnSelect();
            ListSource source = OneList();

            Assert.Equal("dey Tervagne, 2 of 3", source.AdjustAt!(0, 1));
            Assert.Equal("dey Fortes, 3 of 3", source.AdjustAt!(0, 1));
            Assert.Equal("dey Fortes, 3 of 3", source.AdjustAt!(0, 1));
            Assert.Equal(new[] { false, false, true }, _active.Select(entry => entry.IsSelected));
            Assert.Equal(1, _active[2].Clicks);

            Assert.Equal("dey Tervagne, 2 of 3", source.AdjustAt!(0, -1));
            Assert.Equal("dey Meroc, 1 of 3", source.AdjustAt!(0, -1));
            Assert.Equal("dey Meroc, 1 of 3", source.AdjustAt!(0, -1));
            Assert.Equal(new[] { 2, 2, 1 }, _active.Select(entry => entry.Clicks));
        }

        /// <summary>
        /// A list in parts is one walk, and its places are counted through all of it. The row
        /// names the part its entry stands in, and a step names it where it comes into another
        /// one. What the entry is comes last, a sentence of its own.
        /// </summary>
        [Fact]
        public void APartIsNamedAsTheWalkComesIntoIt()
        {
            Fill(_active, "Serfdom", "Magistrates");
            Fill(_others, "Land Tax", "Census");
            _active[0].OnSelect();
            ListSource source = TwoParts();

            Assert.Equal(new[] { "Clans, selector, Active (2): Serfdom, 1 of 4. What Serfdom is." }, Rows(source));
            Assert.Equal("Magistrates, 2 of 4. What Magistrates is.", source.AdjustAt!(0, 1));
            Assert.Equal("Other (2): Land Tax, 3 of 4. What Land Tax is.", source.AdjustAt!(0, 1));
            Assert.Equal("Census, 4 of 4. What Census is.", source.AdjustAt!(0, 1));
            Assert.Equal("Land Tax, 3 of 4. What Land Tax is.", source.AdjustAt!(0, -1));
            Assert.Equal("Active (2): Magistrates, 2 of 4. What Magistrates is.", source.AdjustAt!(0, -1));
            Assert.Equal(new[] { "Clans, selector, Active (2): Magistrates, 2 of 4. What Magistrates is." }, Rows(source));
        }

        /// <summary>
        /// Where a part has one entry and stands at an end, a press more says the same words
        /// again, the part's name among them: a held arrow ends at words it has heard.
        /// </summary>
        [Fact]
        public void AtAnEndWithOneEntry_APressMoreSaysTheSameWords()
        {
            Fill(_active, "Serfdom");
            Fill(_others, "Land Tax");
            _active[0].OnSelect();
            ListSource source = TwoParts();

            Assert.Equal(
                Enumerable.Repeat("Other (1): Land Tax, 2 of 2. What Land Tax is.", 3),
                Enumerable.Range(0, 3).Select(_ => source.AdjustAt!(0, 1)).ToArray());
            Assert.Equal(
                Enumerable.Repeat("Active (1): Serfdom, 1 of 2. What Serfdom is.", 3),
                Enumerable.Range(0, 3).Select(_ => source.AdjustAt!(0, -1)).ToArray());
        }

        /// <summary>
        /// While the game has chosen nothing, the row says the screen's words for that, and has no
        /// entry for the other keys. Right takes the first entry and Left the last.
        /// </summary>
        [Fact]
        public void WithNothingChosen_ItSaysTheScreensWords_RightTakesTheFirstEntry_AndLeftTheLast()
        {
            Fill(_active, "Serfdom");
            Fill(_others, "Land Tax", "Census");
            ListSource source = TwoParts();

            Assert.Equal(new[] { "Clans, selector, No Clan Selected" }, Rows(source));
            Assert.Null(source.ItemAt!(0));
            Assert.Equal("Active (1): Serfdom, 1 of 3. What Serfdom is.", source.AdjustAt!(0, 1));

            _active[0].IsSelected = false;
            Assert.Equal("Other (2): Census, 3 of 3. What Census is.", source.AdjustAt!(0, -1));
        }

        /// <summary>
        /// Where a part names what stands behind an entry, such as a picture on its row, the keys for
        /// a row's thing find that in the entry's place (round 164). With nothing chosen there is
        /// nothing behind the row.
        /// </summary>
        [Fact]
        public void APartCanNameWhatStandsBehindItsEntries()
        {
            Fill(_active, "Pravend", "Sargot");
            ListSource source = Source(new ListSelector.Part(() => Entries(_active), Name, behind: entry => "The picture of " + Name(entry)));

            Assert.Null(source.ItemAt!(0));
            _active[1].OnSelect();
            Assert.Equal("The picture of Sargot", source.ItemAt!(0));
        }

        /// <summary>
        /// A part with nothing in it is nowhere on the walk, so its heading stays a row, where the
        /// screen has it. A list with nothing in it at all has no selector.
        /// </summary>
        [Fact]
        public void APartWithNothingInItKeepsItsHeadingAsARow_AndAnEmptyListHasNoSelector()
        {
            ListSource source = TwoParts();
            Assert.Equal(new[] { "Active (0)", "Other (0)" }, Rows(source));
            Assert.Equal(new[] { RowMarks.Heading, RowMarks.Heading }, Marks(source));

            Fill(_others, "Land Tax");
            _others[0].OnSelect();
            Assert.Equal(new[] { "Active (0)", "Clans, selector, Other (1): Land Tax, 1 of 1. What Land Tax is." }, Rows(source));

            _others.Clear();
            Fill(_active, "Serfdom");
            _active[0].OnSelect();
            Assert.Equal(new[] { "Clans, selector, Active (1): Serfdom, 1 of 1. What Serfdom is.", "Other (0)" }, Rows(source));

            _active.Clear();
            Assert.Empty(Rows(OneList()));
        }

        /// <summary>
        /// In a list whose rows say which one they are, the selector has a name of its own, and so
        /// has the heading of each empty part (round 165). In a list that names none, they have none.
        /// </summary>
        [Fact]
        public void InAListThatNamesItsRows_TheSelectorAndTheHeadingsHaveNamesOfTheirOwn()
        {
            ListSource source = TwoParts("the list");
            AssertEveryRowHasAnIdentityOfItsOwn(source);

            object heading = source.Identities!()![1]!;
            Fill(_active, "Serfdom");
            AssertEveryRowHasAnIdentityOfItsOwn(source);
            Assert.Equal(new[] { "the list", heading }, source.Identities!()!);

            Assert.Null(TwoParts().Identities!());
        }

        /// <summary>What is chosen is the game's to say: an entry it does not choose at a click is not claimed.</summary>
        [Fact]
        public void AnEntryTheGameDoesNotChoose_IsNotClaimed()
        {
            Fill(_active, "dey Meroc", "dey Tervagne");
            _active[0].OnSelect();
            _active[1].IsRefused = true;

            Assert.Equal("dey Meroc, 1 of 2", OneList().AdjustAt!(0, 1));
            Assert.Equal(1, _active[1].Clicks);
        }

        /// <summary>
        /// Landing on the row clicks the chosen entry once more, as landing on its own row did:
        /// at a click the game takes a new army's mark away. With nothing chosen, landing chooses
        /// nothing.
        /// </summary>
        [Fact]
        public void LandingOnTheRowClicksTheChosenEntry_AndChoosesNothingByItself()
        {
            Fill(_active, "dey Meroc", "dey Tervagne");
            ListSource source = OneList();

            source.FocusAt!(0);
            Assert.Equal(new[] { 0, 0 }, _active.Select(entry => entry.Clicks));

            _active[1].IsSelected = true;
            source.FocusAt!(0);
            Assert.Equal(new[] { 0, 1 }, _active.Select(entry => entry.Clicks));
        }

        /// <summary>
        /// Round 160: a part whose entries the game chooses in another way says how. The arrows and
        /// landing on the row go that way then, and nothing is clicked.
        /// </summary>
        [Fact]
        public void APartThatSaysHowTheGameChooses_IsChosenFromThatWay()
        {
            Fill(_active, "General", "Battles");
            _active[0].IsSelected = true;
            var chosen = new List<string>();
            ListSource source = Source(new ListSelector.Part(() => Entries(_active), Name, choose: entry =>
            {
                chosen.Add(Name(entry));
                _active.ForEach(other => other.IsSelected = other == entry);
            }));

            Assert.Equal("Battles, 2 of 2", source.AdjustAt!(0, 1));
            source.FocusAt!(0);

            Assert.Equal(new[] { "Battles", "Battles" }, chosen);
            Assert.Equal(new[] { 0, 0 }, _active.Select(entry => entry.Clicks));
        }
    }
}

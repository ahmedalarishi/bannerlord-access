using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 95 (the user's design): what kind of row this is, said after its text. A
    /// heading row reads "Finances, heading"; a row that opens another list on Right
    /// reads "Polmarc's Party, submenu"; and the heading key steps between headings.
    /// A row that opens a section while carrying data of its own ("Your troops:
    /// Polmarc, 1") is a stop for the heading key without the word.
    /// </summary>
    public class ListNavigatorRowMarksTests
    {
        private sealed class Row
        {
            public string Text = string.Empty;
            public RowMarks Marks;
            public bool Hidden;
            public bool Disabled;
            public string? Details;
            public string? Refusal;
            public int Pressed;
        }

        private static ListNavigator Navigator(List<Row> rows) => new ListNavigator(new ListSource(
            count: () => rows.Count,
            textAt: i => rows[i].Text,
            isDisabledAt: i => rows[i].Disabled,
            isHiddenAt: i => rows[i].Hidden,
            activateAt: i => rows[i].Pressed++,
            disabledReasonAt: _ => "No slot",
            activationRefusalAt: i => rows[i].Refusal,
            detailsAt: i => rows[i].Details,
            marksAt: i => rows[i].Marks));

        private static List<Row> ClanRows() => new List<Row>
        {
            new Row { Text = "Leader: Polmarc" },
            new Row { Text = "Finances", Marks = RowMarks.Heading },
            new Row { Text = "Current Gold: 4021" },
            new Row { Text = "Parties", Marks = RowMarks.Heading },
            new Row { Text = "Polmarc's Party, 27 / 28", Marks = RowMarks.Submenu },
            new Row { Text = "Fiefs", Marks = RowMarks.Heading },
        };

        /// <summary>
        /// A hand-built list is made anew at every read. Asked row by row, the smithy's Smelt
        /// tab with 300 weapons took 150 milliseconds for one press of H (round 122).
        /// </summary>
        [Theory]
        [InlineData(+1)]
        [InlineData(-1)]
        public void TheHeadingKey_DoesNotBuildALongListOnceForEachRow(int direction)
        {
            int built = 0;
            ListSource source = PanelRow.ToSource(() =>
            {
                built++;
                return Enumerable.Range(1, 200)
                    .Select(row => new PanelRow(() => $"Row {row}", marks: row == 1 || row == 200 ? RowMarks.Heading : RowMarks.None))
                    .ToList();
            });
            var navigator = new ListNavigator(source);
            navigator.TryFocusIndex(100);
            built = 0;

            Assert.True(navigator.HasHeadings);
            Assert.Equal(direction > 0 ? "Row 200, heading, 200 of 200" : "Row 1, heading, 1 of 200", navigator.MoveToHeading(direction));
            Assert.InRange(built, 1, 20);
        }

        [Fact]
        public void AHeadingSaysSoAfterItsText()
        {
            ListNavigator navigator = Navigator(ClanRows());
            navigator.MoveNext();

            Assert.Equal("Finances, heading, 2 of 6", navigator.MoveNext());
            Assert.Equal("Finances, heading, 2 of 6", navigator.ReadCurrent());
        }

        [Fact]
        public void ARowThatOpensAnotherListSaysSubmenu()
        {
            ListNavigator navigator = Navigator(ClanRows());
            navigator.TryFocusIndex(3);

            Assert.Equal("Polmarc's Party, 27 / 28, submenu, 5 of 6", navigator.MoveNext());
        }

        [Fact]
        public void APlainRowReadsAsBefore()
        {
            Assert.Equal("Leader: Polmarc, 1 of 6", Navigator(ClanRows()).MoveNext());
        }

        /// <summary>The kind comes right after the name: before a disabled reason and before the details.</summary>
        [Fact]
        public void TheKindComesRightAfterTheName()
        {
            var rows = new List<Row>
            {
                new Row { Text = "Create New Party", Marks = RowMarks.Submenu, Disabled = true, Details = "costs influence" },
            };

            Assert.Equal(
                "Create New Party, submenu, disabled: No slot, costs influence, 1 of 1",
                Navigator(rows).MoveNext());
        }

        [Fact]
        public void TheHeadingKeyStepsForwardFromTheTop_AndStopsAtTheLast()
        {
            ListNavigator navigator = Navigator(ClanRows());

            Assert.Equal("Finances, heading, 2 of 6", navigator.MoveToHeading(+1));
            Assert.Equal("Parties, heading, 4 of 6", navigator.MoveToHeading(+1));
            Assert.Equal("Fiefs, heading, 6 of 6", navigator.MoveToHeading(+1));
            Assert.Null(navigator.MoveToHeading(+1));
            Assert.Equal(5, navigator.CurrentIndex);
        }

        [Fact]
        public void TheHeadingKeyStepsBackward_AndStopsAtTheFirst()
        {
            ListNavigator navigator = Navigator(ClanRows());
            navigator.MoveToLast();

            Assert.Equal("Parties, heading, 4 of 6", navigator.MoveToHeading(-1));
            Assert.Equal("Finances, heading, 2 of 6", navigator.MoveToHeading(-1));
            Assert.Null(navigator.MoveToHeading(-1));
            Assert.Equal(1, navigator.CurrentIndex);
        }

        /// <summary>From a row between two headings, each direction goes to the nearest one.</summary>
        [Fact]
        public void FromARowBetweenHeadings_EachDirectionFindsTheNearest()
        {
            ListNavigator navigator = Navigator(ClanRows());
            navigator.TryFocusIndex(2);

            Assert.Equal("Parties, heading, 4 of 6", navigator.MoveToHeading(+1));
            navigator.TryFocusIndex(2);
            Assert.Equal("Finances, heading, 2 of 6", navigator.MoveToHeading(-1));
        }

        /// <summary>
        /// The party screen names a section on its first row ("Your troops: Polmarc, 1"):
        /// the heading key stops there, and the row reads as it always did.
        /// </summary>
        [Fact]
        public void ASectionStartIsAStopWithoutTheWord()
        {
            var rows = new List<Row>
            {
                new Row { Text = "Garrison of Poros: Looter, 4", Marks = RowMarks.SectionStart },
                new Row { Text = "Looter Chief, 1" },
                new Row { Text = "Your troops: Polmarc, 1", Marks = RowMarks.SectionStart },
            };
            ListNavigator navigator = Navigator(rows);

            Assert.Equal("Garrison of Poros: Looter, 4, 1 of 3", navigator.MoveToHeading(+1));
            Assert.Equal("Your troops: Polmarc, 1, 3 of 3", navigator.MoveToHeading(+1));
        }

        [Fact]
        public void AHiddenHeadingIsNotAStop()
        {
            List<Row> rows = ClanRows();
            rows[3].Hidden = true;
            ListNavigator navigator = Navigator(rows);
            navigator.MoveToHeading(+1);

            Assert.Equal("Fiefs, heading, 5 of 5", navigator.MoveToHeading(+1));
        }

        [Fact]
        public void AListKnowsWhetherItHasHeadings()
        {
            Assert.True(Navigator(ClanRows()).HasHeadings);
            Assert.False(Navigator(new List<Row> { new Row { Text = "Campaign" }, new Row { Text = "Exit" } }).HasHeadings);
            Assert.False(Navigator(new List<Row> { new Row { Text = "Drill", Marks = RowMarks.Submenu } }).HasHeadings);
        }

        /// <summary>
        /// Nothing is behind a heading, and a row that does nothing on Space says so: in
        /// every list, whether its screen thought of it or not (round 146).
        /// </summary>
        [Fact]
        public void SpaceOnAHeadingSaysThatNothingIsBehindIt_AndPressesNothing()
        {
            List<Row> rows = ClanRows();
            ListNavigator navigator = Navigator(rows);
            Assert.Equal("Finances, heading, 2 of 6", navigator.MoveToHeading(+1));

            ActivationResult result = navigator.Activate();

            Assert.Equal("No action here.", result.Announcement);
            Assert.False(result.Activated);
            Assert.False(result.NothingToActivate); // said at once, as every row's own reason is
            Assert.All(rows, row => Assert.Equal(0, row.Pressed));
        }

        [Fact]
        public void AHeadingWithWordsOfItsScreensOwn_OrADisabledOne_SaysThose()
        {
            var rows = new List<Row>
            {
                new Row { Text = "Blade", Marks = RowMarks.Heading, Refusal = "Left and Right change the piece." },
                new Row { Text = "Guard", Marks = RowMarks.Heading, Disabled = true },
            };

            Assert.Equal("Left and Right change the piece.", Navigator(rows).Activate(0).Announcement);
            Assert.Equal("Guard, disabled: No slot", Navigator(rows).Activate(1).Announcement);
        }

        [Theory]
        [InlineData("None")]
        [InlineData("SectionStart")]
        [InlineData("Submenu")]
        [InlineData("MainAction")]
        [InlineData("AnsweredByTheGame")]
        public void SpaceOnARowOfAnyOtherKindGoesThrough(string marks)
        {
            var row = new Row { Text = "Your troops: Polmarc, 1", Marks = (RowMarks)System.Enum.Parse(typeof(RowMarks), marks) };

            ActivationResult result = Navigator(new List<Row> { row }).Activate(0);

            Assert.True(result.Activated);
            Assert.Equal(1, row.Pressed);
        }

        /// <summary>A source that declares no marks is a plain list.</summary>
        [Fact]
        public void WithoutMarks_NothingChanges()
        {
            var navigator = new ListNavigator(new ListSource(
                count: () => 2,
                textAt: i => i == 0 ? "Campaign" : "Exit",
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: _ => { }));

            Assert.False(navigator.HasHeadings);
            Assert.Null(navigator.MoveToHeading(+1));
            Assert.Equal("Campaign, 1 of 2", navigator.MoveNext());
            Assert.True(navigator.Activate().Activated);
        }
    }
}

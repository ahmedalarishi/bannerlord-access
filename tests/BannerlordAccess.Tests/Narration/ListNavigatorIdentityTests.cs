using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A cursor that follows the row it stands on, and not the place (round 122): in the
    /// smithy the last copy of a weapon goes, another weapon takes its place in the list,
    /// and a second press must not melt that one down.
    /// </summary>
    public class ListNavigatorIdentityTests
    {
        private sealed class Weapon
        {
            public string Name = string.Empty;
            public string? Id;
            public int Smelted;
        }

        private static List<Weapon> Bag() => new List<Weapon>
        {
            new Weapon { Name = "Hatchet", Id = "hatchet" },
            new Weapon { Name = "Falchion", Id = "falchion" },
            new Weapon { Name = "Seax", Id = "seax" },
            new Weapon { Name = "Highland Broad Blade", Id = "highland" },
        };

        private static ListNavigator Over(
            List<Weapon> bag, bool withIdentities = true, Func<Weapon, RowMarks>? marks = null) =>
            new ListNavigator(new ListSource(
                count: () => bag.Count,
                textAt: i => bag[i].Name,
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: i => bag[i].Smelted++,
                marksAt: marks == null ? null : i => marks(bag[i]),
                identities: withIdentities
                    ? () => bag.Select(weapon => (object?)weapon.Id).ToList()
                    : null));

        /// <summary>The game's own rule when the last copy of an item leaves the bag: the last entry fills the hole.</summary>
        private static void TakeOut(List<Weapon> bag, int index)
        {
            bag[index] = bag[bag.Count - 1];
            bag.RemoveAt(bag.Count - 1);
        }

        [Fact]
        public void The_weapon_under_the_cursor_is_gone_and_space_does_not_take_the_one_in_its_place()
        {
            List<Weapon> bag = Bag();
            Weapon highland = bag[3];
            ListNavigator navigator = Over(bag);
            navigator.MoveNext();
            Assert.Equal("Falchion, 2 of 4", navigator.MoveNext());

            TakeOut(bag, 1);
            ActivationResult result = navigator.Activate();

            Assert.False(result.Activated);
            Assert.True(result.NothingToActivate);
            Assert.Equal("Nothing focused", result.Announcement);
            Assert.Equal(0, highland.Smelted);
            Assert.Equal(-1, navigator.CurrentIndex);
            Assert.Equal("Nothing focused", navigator.ReadCurrent());
        }

        /// <summary>Round 158: a list can ask, and take the cursor on by itself.</summary>
        [Fact]
        public void The_row_is_gone_from_when_it_leaves_until_the_cursor_moves()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(bag);
            Assert.False(navigator.RowIsGone); // above the first row there is none to lose

            navigator.MoveNext();
            Assert.False(navigator.RowIsGone);

            TakeOut(bag, 0);
            Assert.True(navigator.RowIsGone);

            navigator.MoveNext();
            Assert.False(navigator.RowIsGone);

            bag.Clear();
            Assert.True(navigator.RowIsGone);
            navigator.MoveToHeader();
            Assert.False(navigator.RowIsGone);
        }

        [Fact]
        public void From_the_gap_down_reads_what_stands_there_now_and_up_the_row_before_it()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(bag);
            navigator.MoveNext();
            navigator.MoveNext();
            TakeOut(bag, 1);
            Assert.Equal("Highland Broad Blade, 2 of 3", navigator.MoveNext());

            bag = Bag();
            navigator = Over(bag);
            navigator.MoveNext();
            navigator.MoveNext();
            TakeOut(bag, 1);
            Assert.Equal("Hatchet, 1 of 3", navigator.MovePrevious());
        }

        [Fact]
        public void The_last_row_goes_and_either_arrow_reads_the_new_last_row()
        {
            foreach (bool down in new[] { true, false })
            {
                List<Weapon> bag = Bag();
                ListNavigator navigator = Over(bag);
                Assert.Equal("Highland Broad Blade, 4 of 4", navigator.MoveToLast());

                bag.RemoveAt(3);

                Assert.Equal(-1, navigator.CurrentIndex);
                Assert.Equal("Seax, 3 of 3", down ? navigator.MoveNext() : navigator.MovePrevious());
            }
        }

        private static Weapon Named(string name) => new Weapon { Name = name, Id = name.ToLowerInvariant() };

        private static List<Weapon> Rows(string names) => names.Split(' ').Select(Named).ToList();

        /// <summary>
        /// Round 147: what Space gives to the other side opens a row there, and that side
        /// stands above. The gap stays between the rows it was between: told by its number
        /// alone it slipped up by one, and Down read the row above it for the one below. Rows
        /// are letters here, the one that goes is X, and N is what has come.
        /// </summary>
        [Theory]
        [InlineData("A X B C", "A N B C", "B", "N")] // the first row of the lower list: the new row ends the upper one
        [InlineData("A W X B C", "A N W B C", "B", "W")]
        [InlineData("X B C", "N B C", "B", "N")] // the upper list was empty
        [InlineData("A W X B", "M A N W B", "B", "W")] // two have come
        [InlineData("A W X", "N A W", "W", "W")] // nothing stands below: the last row, either way
        [InlineData("A W X", "A W N", "N", "W")] // it opens a list below
        [InlineData("A W X B", "A W B N", "B", "W")]
        [InlineData("A W X B C", "C A W B", "B", "W")] // the list was sorted anew as well
        [InlineData("A W X B C", "N A B C", "B", "A")] // its neighbour went with it
        [InlineData("A X B C", "A C B", "C", "A")] // the last row has filled the hole, and was not read yet
        [InlineData("A W X B C", "N A W C B", "C", "W")] // both at once
        [InlineData("X A", "N", "N", "N")] // nobody is left who was there
        [InlineData("A X B", "K L M", "L", "K")] // nor here: the old place, by its number
        public void The_gap_stays_between_its_neighbours(string before, string after, string down, string up)
        {
            foreach (bool goingDown in new[] { true, false })
            {
                List<Weapon> rows = Rows(before);
                ListNavigator navigator = Over(rows);
                Assert.True(navigator.TryFocusIndex(rows.FindIndex(row => row.Name == "X")));

                rows.Clear();
                rows.AddRange(Rows(after));

                Assert.Equal(-1, navigator.CurrentIndex);
                string said = goingDown ? navigator.MoveNext() : navigator.MovePrevious();
                Assert.StartsWith((goingDown ? down : up) + ",", said);
            }
        }

        /// <summary>A row without an identity is told by its place here too, and never taken for one that has come.</summary>
        [Fact]
        public void A_row_without_an_identity_beside_the_gap_is_not_passed_over()
        {
            foreach (bool plainIsBelow in new[] { true, false })
            {
                List<Weapon> rows = Rows("A X B");
                rows[plainIsBelow ? 2 : 0] = new Weapon { Name = "Plain" };
                rows.Add(Named("C"));
                ListNavigator navigator = Over(rows);
                Assert.True(navigator.TryFocusIndex(1));

                rows.RemoveAt(1);

                Assert.Equal(plainIsBelow ? "Plain, 2 of 3" : "B, 2 of 3", navigator.MoveNext());
            }
        }

        /// <summary>The list may change more than once while no key is pressed, and be empty in between.</summary>
        [Fact]
        public void The_gap_is_told_by_the_rows_that_stood_there_last_however_often_the_list_changes()
        {
            List<Weapon> rows = Rows("A W X B C");
            ListNavigator navigator = Over(rows);
            Assert.True(navigator.TryFocusIndex(2));

            rows.Clear();
            Assert.Equal(-1, navigator.CurrentIndex);
            Assert.True(navigator.IsAtTop, "An empty list has no row above the gap.");
            rows.AddRange(Rows("N A W B C"));
            Assert.Equal(-1, navigator.CurrentIndex);
            rows.Insert(0, Named("M"));

            Assert.False(navigator.IsAtTop, "Three rows stand above the gap.");
            Assert.Equal("B, 5 of 6", navigator.MoveNext());
        }

        /// <summary>The rows around the cursor are the ones of the last key, not those of when it was set down.</summary>
        [Fact]
        public void The_neighbours_are_those_the_last_key_found()
        {
            List<Weapon> rows = Rows("A W X B");
            ListNavigator navigator = Over(rows);
            Assert.True(navigator.TryFocusIndex(2));
            rows.Reverse();
            Assert.Equal("X, 2 of 4", navigator.ReadCurrent());

            rows.RemoveAt(1);
            rows.Insert(0, Named("N"));

            Assert.Equal("W, 3 of 4", navigator.MoveNext());
        }

        [Fact]
        public void A_row_that_moved_is_followed()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(bag);
            navigator.MoveNext();
            navigator.MoveNext();

            bag.Reverse();

            Assert.Equal(2, navigator.CurrentIndex);
            Assert.Equal("Falchion, 3 of 4", navigator.ReadCurrent());
            Assert.True(navigator.Activate().Activated);
            Assert.Equal(1, bag[2].Smelted);
            Assert.Equal("Hatchet, 4 of 4", navigator.MoveNext());
        }

        [Fact]
        public void Two_rows_of_one_name_trade_places_and_the_cursor_stays_on_its_own()
        {
            var worn = new Weapon { Name = "Falchion", Id = "falchion rusty" };
            var fine = new Weapon { Name = "Falchion", Id = "falchion masterwork" };
            var bag = new List<Weapon> { worn, fine };
            ListNavigator navigator = Over(bag);
            navigator.MoveNext();

            bag.Reverse();
            navigator.Activate();

            Assert.Equal(1, worn.Smelted);
            Assert.Equal(0, fine.Smelted);
        }

        /// <summary>The game empties its list and fills it again while it rebuilds: no key is pressed in between, and the row is the same one.</summary>
        [Fact]
        public void A_list_that_was_emptied_and_filled_again_finds_the_row_again()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(bag);
            navigator.MoveNext();
            navigator.MoveNext();

            bag.Clear();
            Assert.Equal(-1, navigator.CurrentIndex);
            bag.AddRange(Bag());

            Assert.Equal("Falchion, 2 of 4", navigator.ReadCurrent());
        }

        /// <summary>A row without an identity is told by its place, as everywhere; but never taken for a row that has one.</summary>
        [Fact]
        public void A_weapon_that_comes_to_stand_where_a_plain_row_was_is_not_that_row()
        {
            var sort = new Weapon { Name = "Sort: none" };
            List<Weapon> bag = Bag();
            bag.Insert(0, sort);
            ListNavigator navigator = Over(bag);
            Assert.Equal("Sort: none, 1 of 5", navigator.MoveNext());
            sort.Name = "Sort: Name, ascending";
            Assert.Equal("Sort: Name, ascending, 1 of 5", navigator.ReadCurrent());

            bag.RemoveAt(0);

            Assert.False(navigator.Activate().Activated);
            Assert.Equal(0, bag[0].Smelted);
        }

        [Fact]
        public void The_gap_stands_at_the_top_when_no_row_is_before_it()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(bag);
            Assert.True(navigator.IsAtTop, "The header is above every row.");
            navigator.MoveNext();
            Assert.True(navigator.IsAtTop, "The first row.");
            TakeOut(bag, 0);
            Assert.True(navigator.IsAtTop, "The gap the first row left.");

            bag = Bag();
            navigator = Over(bag);
            navigator.MoveNext();
            navigator.MoveNext();
            Assert.False(navigator.IsAtTop, "The second row.");
            TakeOut(bag, 1);
            Assert.False(navigator.IsAtTop, "The gap the second row left.");
        }

        [Fact]
        public void The_cursor_can_be_set_and_is_then_held_to_the_row_it_was_set_on()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(bag);
            Assert.True(navigator.TryFocusIndex(1));
            bag.Reverse();
            Assert.Equal("Falchion, 3 of 4", navigator.ReadCurrent());

            Assert.True(navigator.TryFocusVisiblePosition(0));
            bag.Reverse();
            Assert.Equal("Highland Broad Blade, 4 of 4", navigator.ReadCurrent());
        }

        /// <summary>After the smithy's window with the finished weapon: one Enter too many must not forge again.</summary>
        [Fact]
        public void The_cursor_leaves_the_main_row_for_another_row_and_stays_on_any_other()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(
                bag, marks: weapon => weapon.Id == "highland" ? RowMarks.MainAction : RowMarks.None);

            navigator.MoveToLast();
            navigator.LeaveMainRow("falchion");
            Assert.Equal("Falchion, 2 of 4", navigator.ReadCurrent());

            navigator.LeaveMainRow("seax");
            Assert.Equal("Falchion, 2 of 4", navigator.ReadCurrent());

            navigator.MoveToLast();
            navigator.LeaveMainRow("a row that is not there");
            Assert.Equal("Highland Broad Blade, 4 of 4", navigator.ReadCurrent());
        }

        [Fact]
        public void The_header_forgets_the_row()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(bag);
            navigator.MoveNext();
            navigator.MoveNext();

            navigator.MoveToHeader();

            Assert.Equal(-1, navigator.CurrentIndex);
            Assert.Equal("Hatchet, 1 of 4", navigator.MoveNext());
        }

        /// <summary>The lists that name no identities keep their rule: the cursor is a place.</summary>
        [Fact]
        public void A_list_without_identities_keeps_the_place()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(bag, withIdentities: false);
            navigator.MoveNext();
            navigator.MoveNext();

            TakeOut(bag, 1);

            Assert.Equal(1, navigator.CurrentIndex);
            Assert.Equal("Highland Broad Blade, 2 of 3", navigator.ReadCurrent());
        }

        [Fact]
        public void The_heading_key_goes_on_from_the_gap()
        {
            List<Weapon> bag = Bag();
            ListNavigator navigator = Over(
                bag, marks: weapon => weapon.Id is "hatchet" or "seax" ? RowMarks.SectionStart : RowMarks.None);
            navigator.MoveNext();
            navigator.MoveNext();
            bag.RemoveAt(1);

            Assert.Equal("Seax, 2 of 3", navigator.MoveToHeading(+1));
        }
    }
}

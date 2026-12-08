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

        private static ListNavigator Over(List<Weapon> bag, bool withIdentities = true) =>
            new ListNavigator(new ListSource(
                count: () => bag.Count,
                textAt: i => bag[i].Name,
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: i => bag[i].Smelted++,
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
            var navigator = new ListNavigator(new ListSource(
                count: () => bag.Count,
                textAt: i => bag[i].Name,
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: _ => { },
                marksAt: i => i == bag.Count - 1 ? RowMarks.MainAction : RowMarks.None,
                identities: () => bag.Select(weapon => (object?)weapon.Id).ToList()));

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
            var marks = new Dictionary<string, RowMarks> { ["seax"] = RowMarks.SectionStart, ["hatchet"] = RowMarks.SectionStart };
            List<Weapon> bag = Bag();
            var navigator = new ListNavigator(new ListSource(
                count: () => bag.Count,
                textAt: i => bag[i].Name,
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: _ => { },
                marksAt: i => marks.TryGetValue(bag[i].Id!, out RowMarks mark) ? mark : RowMarks.None,
                identities: () => bag.Select(weapon => (object?)weapon.Id).ToList()));
            navigator.MoveNext();
            navigator.MoveNext();
            bag.RemoveAt(1);

            Assert.Equal("Seax, 2 of 3", navigator.MoveToHeading(+1));
        }
    }
}

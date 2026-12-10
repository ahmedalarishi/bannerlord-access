using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The unattended tour's course (round 131), over a fake of the game and the narration:
    /// it waits for the map, opens each screen by the game's own call, walks its rows as the
    /// Down arrow does, and closes it the way Escape does. A finding is a warning and the tour
    /// goes on; whatever it does not know stops it, with an error, and it does nothing more.
    /// The rules are in docs/UNATTENDED-TOUR.md.
    /// </summary>
    public sealed class TourCourseTests
    {
        private static readonly TourStop Inventory = new TourStop("the inventory", "Inventory", "ExecuteCancel") { BarElement = "inventory" };

        private static readonly TourStop Kingdom = new TourStop("the kingdom screen", "Kingdom", "CloseKingdomScreen") { BarElement = "kingdom" };

        private static readonly TourStop Encyclopedia = new TourStop("the encyclopedia", "Map", "Close") { OpenCall = "OpenEncyclopedia", OpenFlag = "Open" };

        private static readonly TourStop EscapeMenu = new TourStop("the escape menu", "Map", "CloseEscapeMenu") { BarElement = "escape_menu", OpenFlag = "IsEscapeMenuOpened" };

        private readonly FakeTourWorld _world = new FakeTourWorld();
        private readonly FakeClock _clock = new FakeClock();
        private readonly FakeLogSink _sink = new FakeLogSink();

        private TourCourse Course(params TourStop[] stops) =>
            new TourCourse(stops, _world, _world, _clock, new LogService(_sink));

        /// <summary>One frame of the game: the course is ticked, then a tenth of a second passes.</summary>
        private static void Frames(TourCourse course, FakeClock clock, int count)
        {
            for (int i = 0; i < count; i++)
            {
                course.Tick();
                clock.Advance(TimeSpan.FromMilliseconds(100));
            }
        }

        private void RunToTheEnd(TourCourse course)
        {
            for (int i = 0; i < 2000 && !course.IsOver; i++)
            {
                Frames(course, _clock, 1);
            }

            Assert.True(course.IsOver, "The tour did not end.");
        }

        private IEnumerable<string> Lines(LogLevel level) =>
            _sink.Entries.Where(entry => entry.Level == level).Select(entry => entry.Message);

        private string Errors() => string.Join(" | ", Lines(LogLevel.Error));

        [Fact]
        public void Before_the_map_is_up_nothing_is_opened()
        {
            _world.IsMapUp = false;
            _world.Has(Inventory, "Sword");
            TourCourse course = Course(Inventory);

            Frames(course, _clock, 100);

            Assert.Empty(_world.Calls);
            Assert.False(course.IsOver);
        }

        [Fact]
        public void Once_the_map_is_up_the_tour_waits_for_it_to_settle_before_the_first_screen()
        {
            _world.Has(Inventory, "Sword");
            TourCourse course = Course(Inventory);

            Frames(course, _clock, 20);
            Assert.Empty(_world.Calls);

            Frames(course, _clock, 20);
            Assert.Contains("open the inventory", _world.Calls);
        }

        [Fact]
        public void Every_screen_is_opened_walked_to_its_last_row_and_closed_in_order()
        {
            _world.Has(Inventory, "Sword", "Shield", "Bread");
            _world.Has(EscapeMenu, "Return to the game", "Save");
            TourCourse course = Course(Inventory, EscapeMenu);

            RunToTheEnd(course);

            Assert.Equal(new[] { "open the inventory", "close the inventory", "open the escape menu", "close the escape menu" }, _world.Calls);
            Assert.Equal(5, _world.Moves);
            Assert.Empty(Lines(LogLevel.Warning));
            Assert.Empty(Lines(LogLevel.Error));
            Assert.Contains("Tour: the inventory opened, 'the inventory', 3 rows.", Lines(LogLevel.Info));
            Assert.Contains("Tour: the inventory closed.", Lines(LogLevel.Info));
            Assert.Equal("Tour done: 2 screens walked, 5 rows; none skipped. Findings: 0.", Lines(LogLevel.Info).Last());
        }

        [Fact]
        public void An_ironman_campaign_is_never_toured()
        {
            _world.IsIronman = true;
            _world.Has(Inventory, "Sword");
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Empty(_world.Calls);
            Assert.Contains("ironman", Errors());
            Assert.StartsWith("Tour stopped: ", Lines(LogLevel.Error).Single());
        }

        /// <summary>
        /// The game's normal play mode has "Stop" in its name, and so has its fast forward's
        /// pause: only the mode that is named Stop and nothing else is time standing.
        /// </summary>
        [Theory]
        [InlineData("StoppablePlay")]
        [InlineData("FastForwardStop")]
        [InlineData("UnstoppablePlay")]
        public void A_campaign_whose_time_runs_stops_the_tour_before_anything_is_opened(string mode)
        {
            _world.TimeControl = mode;
            _world.Has(Inventory, "Sword");
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Empty(_world.Calls);
            Assert.Contains("the campaign's time is " + mode, Errors());
        }

        [Fact]
        public void Time_that_starts_running_while_a_screen_is_open_stops_the_tour_at_once()
        {
            _world.Has(Inventory, "Sword", "Shield", "Bread", "Arrows");
            TourCourse course = Course(Inventory);
            Frames(course, _clock, 32);
            Assert.Contains("open the inventory", _world.Calls);
            int movesBefore = _world.Moves;

            _world.TimeControl = "StoppablePlay";
            Frames(course, _clock, 1);
            Frames(course, _clock, 50);

            Assert.True(course.IsOver);
            Assert.Equal(movesBefore, _world.Moves);
            Assert.DoesNotContain("close the inventory", _world.Calls);
            Assert.Contains("the campaign's time is StoppablePlay", Errors());
        }

        [Fact]
        public void A_question_of_the_game_stops_the_tour_and_is_not_answered()
        {
            _world.IsQuestionUp = true;
            _world.Has(Inventory, "Sword");
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Empty(_world.Calls);
            Assert.Contains("the game asks a question", Errors());
        }

        [Fact]
        public void A_question_before_the_map_stops_the_tour()
        {
            _world.IsMapUp = false;
            _world.IsQuestionUp = true;
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Contains("the game asks a question", Errors());
        }

        [Fact]
        public void A_save_the_belt_refused_stops_the_tour_at_once()
        {
            _world.Has(Inventory, "Sword", "Shield", "Bread", "Arrows");
            TourCourse course = Course(Inventory);
            for (int i = 0; i < 200 && _world.Moves == 0; i++)
            {
                Frames(course, _clock, 1);
            }

            int moves = _world.Moves;
            _world.SavesRefused = 1;
            Frames(course, _clock, 1);
            Frames(course, _clock, 50);

            Assert.True(course.IsOver);
            Assert.Equal(moves, _world.Moves);
            Assert.Contains("the game asked to write or to delete a save, and the belt refused it", Errors());
        }

        [Fact]
        public void A_read_of_the_game_that_failed_stops_the_tour()
        {
            _world.Has(Inventory, "Sword", "Shield", "Bread", "Arrows");
            TourCourse course = Course(Inventory);
            for (int i = 0; i < 200 && _world.Moves == 0; i++)
            {
                Frames(course, _clock, 1);
            }

            int moves = _world.Moves;
            _world.Fault = "the map's popups";
            Frames(course, _clock, 50);

            Assert.True(course.IsOver);
            Assert.Equal(moves, _world.Moves);
            Assert.Contains("a read of the game failed: the map's popups", Errors());
        }

        [Fact]
        public void A_save_refused_while_the_game_loads_stops_the_tour_before_the_map()
        {
            _world.IsMapUp = false;
            _world.SavesRefused = 1;
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Contains("the belt refused it", Errors());
        }

        [Fact]
        public void A_popup_of_the_map_stops_the_tour_and_is_named()
        {
            _world.MapPopup = "IsMapIncidentActive";
            _world.Has(Inventory, "Sword");
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Empty(_world.Calls);
            Assert.Contains("IsMapIncidentActive", Errors());
        }

        [Fact]
        public void A_screen_the_game_refuses_is_skipped_with_the_games_reason_and_the_tour_goes_on()
        {
            _world.Has(Kingdom, "Clans");
            _world.Has(Inventory, "Sword");
            _world.Refusals[Kingdom] = "You need to be in a kingdom.";
            TourCourse course = Course(Kingdom, Inventory);

            RunToTheEnd(course);

            Assert.Equal(new[] { "open the inventory", "close the inventory" }, _world.Calls);
            Assert.Contains("Tour: the kingdom screen skipped: the game does not open it now. You need to be in a kingdom.", Lines(LogLevel.Info));
            Assert.Equal("Tour done: 1 screen walked, 1 row; skipped: the kingdom screen. Findings: 0.", Lines(LogLevel.Info).Last());
            Assert.Empty(Lines(LogLevel.Warning));
        }

        [Fact]
        public void An_element_of_the_bar_that_no_stop_names_is_a_finding_and_is_not_opened()
        {
            _world.Has(Inventory, "Sword");
            _world.Bar.Add("fleet");
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Equal(new[] { "open the inventory", "close the inventory" }, _world.Calls);
            Assert.Contains("Tour: the map's bar has 'fleet', which no stop of the tour names; it was not opened.", Lines(LogLevel.Warning));
            Assert.EndsWith("Findings: 1.", Lines(LogLevel.Info).Last());
        }

        [Fact]
        public void A_stop_whose_element_is_not_on_the_bar_is_a_finding_and_is_skipped()
        {
            _world.Has(Inventory, "Sword");
            _world.Bar.Remove("inventory");
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Empty(_world.Calls);
            Assert.Contains("Tour: the inventory: the map's bar has no 'inventory'; skipped.", Lines(LogLevel.Warning));
        }

        [Fact]
        public void A_row_without_text_is_a_finding_and_the_walk_goes_on_to_the_last_row()
        {
            _world.Has(Inventory, "Sword", " ", "Bread");
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Equal(3, _world.Moves);
            Assert.Equal(new[] { "Tour: 'the inventory', row 2 of 3 has no text." }, Lines(LogLevel.Warning));
            Assert.Contains("close the inventory", _world.Calls);
            Assert.Empty(Lines(LogLevel.Error));
        }

        [Fact]
        public void A_screen_without_rows_is_a_finding_and_is_closed()
        {
            _world.Has(Inventory);
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Equal(new[] { "Tour: 'the inventory' has no rows." }, Lines(LogLevel.Warning));
            Assert.Equal(new[] { "open the inventory", "close the inventory" }, _world.Calls);
        }

        [Fact]
        public void A_cursor_that_does_not_move_is_a_finding_and_the_screen_is_closed()
        {
            _world.Has(Inventory, "Sword", "Shield", "Bread");
            _world.CursorStuck = true;
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Contains("Tour: 'the inventory': the cursor did not move from above the first row, of 3.", Lines(LogLevel.Warning));
            Assert.Contains("close the inventory", _world.Calls);
            Assert.Equal(1, _world.Moves);
        }

        [Fact]
        public void A_screen_the_game_opens_and_the_mod_does_not_narrate_is_a_finding_and_is_closed()
        {
            _world.Has(Inventory, "Sword");
            _world.Unnarrated.Add(Inventory);
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Contains("Tour: the inventory opened, and the mod narrates nothing on it.", Lines(LogLevel.Warning));
            Assert.Equal(new[] { "open the inventory", "close the inventory" }, _world.Calls);
            Assert.Empty(Lines(LogLevel.Error));
            Assert.Equal("Tour done: 0 screens walked, 0 rows; none skipped. Findings: 1.", Lines(LogLevel.Info).Last());
        }

        /// <summary>What the mod narrated before the screen opened is not the screen: the look has to show a new one.</summary>
        [Fact]
        public void A_screen_the_mod_leaves_unnarrated_is_not_taken_for_the_one_beneath_it()
        {
            _world.MapRows = new[] { "Party", "Clan" };
            _world.Has(Inventory, "Sword");
            _world.Unnarrated.Add(Inventory);
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Contains("Tour: the inventory opened, and the mod narrates nothing on it.", Lines(LogLevel.Warning));
            Assert.DoesNotContain(Lines(LogLevel.Info), line => line.Contains("'the map'"));
            Assert.Equal(0, _world.Moves);
        }

        [Fact]
        public void A_screen_that_does_not_open_stops_the_tour()
        {
            _world.Has(Inventory, "Sword");
            _world.Has(EscapeMenu, "Save");
            _world.NeverOpen.Add(Inventory);
            TourCourse course = Course(Inventory, EscapeMenu);

            RunToTheEnd(course);

            Assert.Equal(new[] { "open the inventory" }, _world.Calls);
            Assert.Contains("the inventory did not open within 10 seconds", Errors());
        }

        [Fact]
        public void A_screen_is_given_ten_seconds_to_open_and_ten_to_close()
        {
            _world.Has(Inventory, "Sword");
            _world.NeverOpen.Add(Inventory);
            TourCourse opening = Course(Inventory);
            for (int i = 0; i < 200 && !_world.Calls.Contains("open the inventory"); i++)
            {
                Frames(opening, _clock, 1);
            }

            Frames(opening, _clock, 99);
            Assert.False(opening.IsOver, "The tour gave up before ten seconds.");
            Frames(opening, _clock, 2);
            Assert.True(opening.IsOver, "The tour waited longer than ten seconds.");

            var world = new FakeTourWorld();
            world.Has(Inventory, "Sword");
            world.NeverClose.Add(Inventory);
            var clock = new FakeClock();
            var closing = new TourCourse(new[] { Inventory }, world, world, clock, new LogService(new FakeLogSink()));
            for (int i = 0; i < 200 && !world.Calls.Contains("close the inventory"); i++)
            {
                Frames(closing, clock, 1);
            }

            Frames(closing, clock, 99);
            Assert.False(closing.IsOver, "The tour gave up closing before ten seconds.");
            Frames(closing, clock, 2);
            Assert.True(closing.IsOver, "The tour waited for the close longer than ten seconds.");
        }

        [Fact]
        public void A_screen_that_does_not_close_stops_the_tour()
        {
            _world.Has(Inventory, "Sword");
            _world.Has(EscapeMenu, "Save");
            _world.NeverClose.Add(Inventory);
            TourCourse course = Course(Inventory, EscapeMenu);

            RunToTheEnd(course);

            Assert.Equal(new[] { "open the inventory", "close the inventory" }, _world.Calls);
            Assert.Contains("the inventory did not close within 10 seconds", Errors());
        }

        [Fact]
        public void A_close_call_that_cannot_be_made_stops_the_tour()
        {
            _world.Has(Inventory, "Sword");
            _world.Has(EscapeMenu, "Save");
            _world.Unclosable.Add(Inventory);
            TourCourse course = Course(Inventory, EscapeMenu);

            RunToTheEnd(course);

            Assert.Equal(new[] { "open the inventory", "close the inventory" }, _world.Calls);
            Assert.Contains("the inventory: the call its Escape ends in could not be made", Errors());
        }

        [Fact]
        public void A_screen_that_goes_away_while_it_is_walked_stops_the_tour()
        {
            _world.Has(Inventory, "Sword", "Shield", "Bread", "Arrows", "Grain");
            TourCourse course = Course(Inventory);
            for (int i = 0; i < 200 && _world.Moves == 0; i++)
            {
                Frames(course, _clock, 1);
            }

            Assert.True(_world.Moves > 0);

            _world.Close(Inventory);
            RunToTheEnd(course);

            Assert.Contains("the inventory went away by itself while the tour walked it", Errors());
        }

        [Fact]
        public void A_screen_that_another_takes_the_place_of_while_it_is_walked_stops_the_tour()
        {
            _world.MapRows = new[] { "Party", "Clan" };
            _world.Has(Inventory, "Sword", "Shield", "Bread", "Arrows", "Grain");
            TourCourse course = Course(Inventory);
            for (int i = 0; i < 200 && _world.Moves == 0; i++)
            {
                Frames(course, _clock, 1);
            }

            _world.Close(Inventory);
            RunToTheEnd(course);

            Assert.Contains("the inventory went away by itself while the tour walked it", Errors());
        }

        [Fact]
        public void A_screen_of_the_tour_that_the_game_opened_by_itself_is_closed_the_way_escape_does_and_the_tour_goes_on()
        {
            _world.Has(Inventory, "Sword");
            _world.Has(EscapeMenu, "Save");
            _world.OpensByItself(EscapeMenu);
            TourCourse course = Course(Inventory, EscapeMenu);

            RunToTheEnd(course);

            Assert.Equal(
                new[] { "close the escape menu", "open the inventory", "close the inventory", "open the escape menu", "close the escape menu" },
                _world.Calls);
            Assert.Contains(
                "Tour: the escape menu was open, and the tour had not opened it: the game opens its escape menu by itself when its window loses focus. Closed the way Escape closes it.",
                Lines(LogLevel.Info));
            Assert.Empty(Lines(LogLevel.Error));
        }

        [Fact]
        public void A_screen_opened_by_the_map_screens_own_call_is_walked_like_the_others()
        {
            _world.Has(Encyclopedia, "Heroes", "Clans");
            TourCourse course = Course(Encyclopedia);

            RunToTheEnd(course);

            Assert.Equal(new[] { "open the encyclopedia", "close the encyclopedia" }, _world.Calls);
            Assert.Equal("Tour done: 1 screen walked, 2 rows; none skipped. Findings: 0.", Lines(LogLevel.Info).Last());
        }

        [Fact]
        public void A_screen_with_more_rows_than_the_tour_walks_is_a_finding_and_is_closed()
        {
            _world.Has(Inventory, Enumerable.Range(1, TourCourse.RowCap + 5).Select(i => "Item " + i).ToArray());
            TourCourse course = Course(Inventory);

            RunToTheEnd(course);

            Assert.Equal(TourCourse.RowCap, _world.Moves);
            Assert.Contains($"Tour: 'the inventory' has more than {TourCourse.RowCap} rows; the first {TourCourse.RowCap} were walked.", Lines(LogLevel.Warning));
            Assert.Contains("close the inventory", _world.Calls);
        }

        [Fact]
        public void A_map_that_does_not_come_back_after_a_screen_stops_the_tour()
        {
            _world.Has(Inventory, "Sword");
            _world.Has(EscapeMenu, "Save");
            TourCourse course = Course(Inventory, EscapeMenu);
            for (int i = 0; i < 200 && !_world.Calls.Contains("close the inventory"); i++)
            {
                Frames(course, _clock, 1);
            }

            _world.IsMapUp = false;
            RunToTheEnd(course);

            Assert.Contains("the map did not come back within 10 seconds after the inventory closed", Errors());
            Assert.DoesNotContain("open the escape menu", _world.Calls);
        }

        [Fact]
        public void The_map_is_given_ten_seconds_to_come_back_between_two_screens()
        {
            _world.Has(Inventory, "Sword");
            _world.Has(EscapeMenu, "Save");
            TourCourse course = Course(Inventory, EscapeMenu);
            for (int i = 0; i < 200 && !Lines(LogLevel.Info).Contains("Tour: the inventory closed."); i++)
            {
                Frames(course, _clock, 1);
            }

            _world.IsMapUp = false;
            Frames(course, _clock, 99);
            Assert.False(course.IsOver, "The tour gave up on the map before ten seconds.");
            Frames(course, _clock, 2);
            Assert.True(course.IsOver, "The tour waited for the map longer than ten seconds.");

            Assert.Contains("the map went away, and did not come back within 10 seconds", Errors());
            Assert.DoesNotContain("open the escape menu", _world.Calls);
        }

        [Fact]
        public void After_the_end_nothing_more_is_read_or_done()
        {
            _world.Has(Inventory, "Sword");
            TourCourse course = Course(Inventory);
            RunToTheEnd(course);
            int calls = _world.Calls.Count;
            int lines = _sink.Entries.Count;

            _world.TimeControl = "StoppablePlay";
            Frames(course, _clock, 50);

            Assert.Equal(calls, _world.Calls.Count);
            Assert.Equal(lines, _sink.Entries.Count);
        }
    }
}

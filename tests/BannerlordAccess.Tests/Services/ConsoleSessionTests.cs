using System.Linq;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What the mod's console keeps (round 149): the commands that were run, the line that is
    /// being typed, and the answers, line by line. The engine's own window keeps the same, and
    /// its keys are the same too: Up and Down for the commands, Tab to complete one, and Enter
    /// takes a group of commands that was chosen, and shows what is in it.
    /// </summary>
    public class ConsoleSessionTests
    {
        private static readonly string[] Commands =
        {
            "campaign.add_gold", "campaign.add_item", "campaign.show", "close", "config.cheat_mode", "mission.end", "mission_cpp.show",
        };

        private readonly ConsoleSession _session = new ConsoleSession();

        private void Ran(params string[] commands)
        {
            foreach (string command in commands)
            {
                _session.Ran(command, "Ok.");
            }
        }

        /// <summary>An answer of so many lines: "line 1", "line 2" and on.</summary>
        private static string Lines(int count) => string.Join("\n", Enumerable.Range(1, count).Select(number => $"line {number}"));

        private string? Tab(string inTheField, int direction = +1) =>
            InShort(_session.Complete(direction, inTheField, typed => FakeConsoleGame.WhatFits(Commands, typed)));

        private string? Enter(string inTheField) =>
            InShort(_session.GoInto(inTheField, typed => FakeConsoleGame.WhatFits(Commands, typed)));

        private static string? InShort((string Command, int Place, int Count)? taken) =>
            taken == null ? null : $"{taken.Value.Command} {taken.Value.Place}/{taken.Value.Count}";

        [Fact]
        public void Up_brings_back_the_last_command_and_then_the_ones_before_it()
        {
            Ran("one", "two", "three");

            Assert.Equal("three", _session.OtherCommand(-1, string.Empty));
            Assert.Equal("two", _session.OtherCommand(-1, "three"));
            Assert.Equal("one", _session.OtherCommand(-1, "two"));
            Assert.Null(_session.OtherCommand(-1, "one"));
            Assert.Equal("two", _session.OtherCommand(+1, "one"));
        }

        [Fact]
        public void Down_ends_at_the_line_that_was_being_typed()
        {
            Ran("one", "two");

            Assert.Equal("two", _session.OtherCommand(-1, "thr"));
            Assert.Equal("thr", _session.OtherCommand(+1, "two"));
            Assert.Null(_session.OtherCommand(+1, "thr"));
        }

        /// <summary>Nothing that was typed is lost to a look at an earlier command.</summary>
        [Fact]
        public void An_earlier_command_that_was_changed_is_the_line_being_typed()
        {
            Ran("one", "two");
            _session.OtherCommand(-1, string.Empty);
            _session.OtherCommand(-1, "two");

            Assert.Equal("two", _session.OtherCommand(-1, "one more"));
            Assert.Equal("one more", _session.OtherCommand(+1, "two"));
        }

        [Fact]
        public void Before_the_first_command_there_is_none_to_bring_back()
        {
            Assert.Null(_session.OtherCommand(-1, "typed"));
            Assert.Null(_session.OtherCommand(+1, "typed"));
        }

        /// <summary>The engine's own window keeps them so too: nobody goes through the same one twice.</summary>
        [Fact]
        public void A_command_is_kept_once_where_it_was_run_last()
        {
            Ran("one", "two", "three", "three", "one");

            Assert.Equal("one", _session.OtherCommand(-1, string.Empty));
            Assert.Equal("three", _session.OtherCommand(-1, "one"));
            Assert.Equal("two", _session.OtherCommand(-1, "three"));
            Assert.Null(_session.OtherCommand(-1, "two"));
        }

        [Fact]
        public void After_a_command_the_line_being_typed_is_a_new_one()
        {
            Ran("one", "two");
            _session.OtherCommand(-1, "half a line");
            _session.OtherCommand(-1, "two");
            Ran("one");

            Assert.Equal("one", _session.OtherCommand(-1, string.Empty));
            Assert.Equal(string.Empty, _session.OtherCommand(+1, "one"));
        }

        [Fact]
        public void An_answer_of_a_few_lines_is_said_whole()
        {
            Assert.Equal("Success.", _session.Ran("campaign.add_gold", "Success."));
            Assert.Equal("line 1. line 2. line 3. line 4. line 5", _session.Ran("campaign.show", Lines(5)));
        }

        [Fact]
        public void Of_a_long_answer_the_first_lines_are_said_and_how_many_wait()
        {
            Assert.Equal(
                "line 1. line 2. line 3. line 4. line 5. 2 more lines. PageDown reads on.",
                _session.Ran("campaign.show", Lines(7)));
        }

        [Fact]
        public void Empty_lines_are_no_lines_and_a_lines_own_space_goes()
        {
            Assert.Equal("One. Two", _session.Ran("campaign.show", "\r\n  One\r\n\r\n \r\nTwo  \r\n"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" \n ")]
        public void A_command_without_an_answer_says_so_and_so_does_its_line(string? answer)
        {
            Assert.Equal("No answer.", _session.Ran("campaign.show", answer));
            Assert.Equal("No answer.", _session.OtherLine(+1));
        }

        [Fact]
        public void PageDown_reads_the_answer_from_its_first_line()
        {
            _session.Ran("campaign.show", Lines(3));

            Assert.Equal("line 1", _session.OtherLine(+1));
            Assert.Equal("line 2", _session.OtherLine(+1));
            Assert.Equal("line 3", _session.OtherLine(+1));
            Assert.Null(_session.OtherLine(+1));
            Assert.Equal("line 3", _session.Line);
        }

        [Fact]
        public void After_a_long_answer_PageDown_reads_on_where_it_was_cut()
        {
            _session.Ran("campaign.show", Lines(7));

            Assert.Equal("line 6", _session.OtherLine(+1));
            Assert.Equal("line 7", _session.OtherLine(+1));
            Assert.Null(_session.OtherLine(+1));
        }

        [Fact]
        public void PageUp_goes_back_to_the_answers_before_each_under_its_command()
        {
            _session.Ran("campaign.add_gold", "Success.");
            _session.Ran("campaign.show", Lines(2));

            Assert.Equal("Success.", _session.OtherLine(-1));
            Assert.Equal("Command: campaign.add_gold", _session.OtherLine(-1));
            Assert.Null(_session.OtherLine(-1));
            Assert.Equal("Command: campaign.add_gold", _session.Line);
        }

        [Fact]
        public void Before_the_first_answer_there_is_no_line()
        {
            Assert.Null(_session.Line);
            Assert.Null(_session.OtherLine(+1));
            Assert.Null(_session.OtherLine(-1));
        }

        [Fact]
        public void Tab_takes_the_first_command_that_fits_what_was_typed_and_the_next_Tab_the_next()
        {
            Assert.Equal("campaign.add_gold 1/3", Tab("campaign."));
            Assert.Equal("campaign.add_item 2/3", Tab("campaign.add_gold"));
            Assert.Equal("campaign.show 3/3", Tab("campaign.add_item"));
            Assert.Equal("campaign.add_gold 1/3", Tab("campaign.show"));
        }

        [Fact]
        public void Shift_and_Tab_go_the_other_way_round()
        {
            Assert.Equal("campaign.show 3/3", Tab("campaign.", -1));
            Assert.Equal("campaign.add_item 2/3", Tab("campaign.show", -1));
            Assert.Equal("campaign.add_gold 1/3", Tab("campaign.add_item", -1));
            Assert.Equal("campaign.show 3/3", Tab("campaign.add_gold", -1));
        }

        [Fact]
        public void What_was_typed_since_is_completed_anew()
        {
            Tab("campaign.");

            Assert.Equal("config.cheat_mode 1/1", Tab("config.ch"));
            Assert.Equal("config.cheat_mode 1/1", Tab("config.cheat_mode"));
            Assert.Null(Tab("xyz"));
        }

        /// <summary>The engine completes the groups first, and what is in one behind its period.</summary>
        [Fact]
        public void Of_several_groups_Tab_goes_on_to_the_next_and_Enter_goes_into_the_one_that_is_there()
        {
            Assert.Equal("campaign. 1/5", Tab(string.Empty));
            Assert.Equal("close 2/5", Tab("campaign."));
            Assert.Equal("config. 3/5", Tab("close"));
            Assert.Equal("mission. 4/5", Tab("config."));

            Assert.Equal("mission.end 1/1", Enter("mission."));
            Assert.Equal("mission.end 1/1", Tab("mission.end"));
        }

        /// <summary>There is no other one to go on to, and the same again would say nothing.</summary>
        [Fact]
        public void Into_the_only_group_that_fits_Tab_goes_by_itself()
        {
            Assert.Equal("campaign. 1/1", Tab("camp"));
            Assert.Equal("campaign.add_gold 1/3", Tab("campaign."));
            Assert.Equal("campaign.add_item 2/3", Tab("campaign.add_gold"));

            Tab("camp");
            Assert.Equal("campaign.show 3/3", Tab("campaign.", -1));
        }

        [Fact]
        public void Inside_a_group_Tab_and_Enter_know_the_commands_from_there_on()
        {
            Tab(string.Empty);

            Assert.Equal("campaign.add_gold 1/3", Enter("campaign."));
            Assert.Equal("campaign.add_item 2/3", Tab("campaign.add_gold"));
        }

        /// <summary>Enter runs everything that is no group, also what only looks like one.</summary>
        [Theory]
        [InlineData("campaign.add_gold")]
        [InlineData("close")]
        [InlineData("camp")]
        [InlineData("xyz.")]
        [InlineData("campaign.show the lord of Sargot.")]
        [InlineData("")]
        public void What_is_no_group_is_not_gone_into(string inTheField)
        {
            Assert.Null(Enter(inTheField));
        }

        /// <summary>A command in the field that came from somewhere else is completed by itself, and not as a place in an old list.</summary>
        [Fact]
        public void A_command_that_was_run_or_brought_back_ends_the_list_that_Tab_goes_through()
        {
            Tab("campaign.");
            Ran("campaign.add_gold");
            Assert.Equal("campaign.add_gold 1/1", Tab("campaign.add_gold"));

            Tab("campaign.");
            _session.OtherCommand(-1, "campaign.add_gold");
            Assert.Equal("campaign.add_gold 1/1", Tab("campaign.add_gold"));
        }

        [Fact]
        public void The_consoles_own_words()
        {
            Assert.Equal("campaign.show, 3 of 12", ConsoleWords.Completed("campaign.show", 3, 12));
            Assert.Equal("campaign, group, 5 of 37", ConsoleWords.Completed("campaign.", 5, 37));
            Assert.Equal("Nothing fits: xyz", ConsoleWords.NothingFits("xyz"));
            Assert.Equal("1 more line. PageDown reads on.", ConsoleWords.More(1));
        }
    }
}

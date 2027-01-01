using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The mod's console (round 149, the owner's choice): a window that speaks, in the place of
    /// the engine's own, which no screen reader sees into. It is the game's dialog for a text,
    /// under that dialog's real declaration. What it keeps is tested with ConsoleSession, and
    /// its keys with ConsoleHotkeys.
    /// </summary>
    public class ConsoleWindowTests : ScreenBuilderTests
    {
        private const string Opened =
            "Console. Type a command. Enter runs it. Tab completes it. Up and Down bring back earlier commands. "
            + "PageUp and PageDown read the answers line by line. Escape closes.";

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly NarrationCoordinator _narration;
        private readonly FakeConsoleGame _game;
        private readonly ConsoleWindow _console;
        private string? _inTheWay;

        public ConsoleWindowTests()
        {
            _narration = OverTheRealDialog(_reader, Log);
            _game = new FakeConsoleGame(() => _narration);
            _console = new ConsoleWindow(_game, _narration, _reader, Log, () => _inTheWay);
        }

        /// <summary>The game's dialog for a text as the mod has it registered: a declaration, which holds nothing of a dialog that is up.</summary>
        private static readonly Lazy<ScreenDescriptor> TheRealDialog = new Lazy<ScreenDescriptor>(() =>
        {
            var real = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(real);
            return real.Find("TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.TextQueryPopUpVM")!;
        });

        /// <summary>The narration with that dialog in it.</summary>
        internal static NarrationCoordinator OverTheRealDialog(IScreenReaderService screenReader, LogService log)
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeTextDialog).FullName!, TheRealDialog.Value);
            return new NarrationCoordinator(screenReader, registry, log);
        }

        /// <summary>Everything said during this, and at the upkeep of the frame after it.</summary>
        private string Said(Action action)
        {
            int before = _reader.Announced.Count;
            action();
            _narration.Tick();
            return string.Join(" | ", _reader.Announced.Skip(before).Select(line => line.Text));
        }

        private string Run(string command)
        {
            _game.Type(command);
            return Said(_console.Run);
        }

        private void Open()
        {
            _console.Toggle();
            _narration.Tick();
        }

        [Fact]
        public void Its_key_opens_it_and_says_how_it_is_used()
        {
            Assert.False(_console.IsUp);
            Assert.Equal(Opened, Said(_console.Toggle));

            Assert.True(_console.IsUp);
            Assert.Equal("Console", _game.Window!.TitleText);
            Assert.Equal("", _game.Window.InputText);
        }

        [Fact]
        public void Its_key_closes_it_again()
        {
            Open();

            Assert.Equal("Console closed.", Said(_console.Toggle));
            Assert.False(_console.IsUp);
            Assert.Null(_game.Window);
        }

        [Fact]
        public void Escape_is_the_games_and_the_close_is_said_once()
        {
            Open();

            Assert.Equal("Console closed.", Said(_game.PressEscape));
            Assert.False(_console.IsUp);
        }

        [Fact]
        public void Where_something_is_in_the_way_it_says_what_and_stays_closed()
        {
            _inTheWay = "Close the hearing quiz first.";

            Assert.Equal("Close the hearing quiz first.", Said(_console.Toggle));
            Assert.Null(_game.Window);
        }

        /// <summary>A second dialog would wait in line behind the first, and come up after it when nobody expects it.</summary>
        [Fact]
        public void Over_a_dialog_of_the_games_it_does_not_open_and_leaves_that_one_alone()
        {
            _game.OpenTheWindow("Name your clan", "", () => { });
            FakeTextDialog? dialog = _game.Window;

            Assert.Equal("A dialog of the game has the keyboard. Close it first.", Said(_console.Toggle));
            Assert.Same(dialog, _game.Window);
            Assert.False(_console.IsUp);
        }

        /// <summary>Otherwise the key would do nothing, and nobody would know why.</summary>
        [Fact]
        public void Where_the_game_brings_up_no_dialog_it_says_that_it_cannot_open()
        {
            _game.BringsUpNoDialog = true;

            Assert.Equal("The console cannot open right now.", Said(_console.Toggle));
            Assert.False(_console.IsUp);
        }

        [Fact]
        public void A_command_is_run_its_answer_is_read_and_the_field_is_empty_for_the_next()
        {
            Open();
            _game.Answer = command => "Added 100 gold.";

            Assert.Equal("Added 100 gold.", Run(" campaign.add_gold 100 "));

            Assert.Equal(new[] { "campaign.add_gold 100" }, _game.Ran);
            Assert.Equal("", _game.Window!.InputText);
            Assert.Equal("Command: campaign.add_gold 100. Added 100 gold.", _game.Window.PopUpLabel);
            Assert.True(_console.IsUp);
        }

        /// <summary>A command makes the game say things. What was still being read is cut off first, and the answer waits behind them.</summary>
        [Fact]
        public void The_answer_waits_behind_what_the_game_said_because_of_the_command()
        {
            Open();
            _game.Answer = command =>
            {
                Assert.Equal(1, _reader.StopCalls);
                _reader.Announce("You gained 100 gold.", AnnouncementPriority.Normal);
                return "Ok.";
            };

            Assert.Equal("You gained 100 gold. | Ok.", Run("campaign.add_gold 100"));
            Assert.Equal(AnnouncementPriority.Again, _reader.Announced.Last().Priority);
        }

        /// <summary>
        /// For the engine a capital letter is a small one, and for the game's table of its managed
        /// commands it is not (measured in the running game, v1.5.7). Run as it was typed, such a
        /// command would go around the catch that keeps its error from ending the game.
        /// </summary>
        [Theory]
        [InlineData("Campaign.SHOW the Lord of Sargot", "campaign.show the Lord of Sargot")]
        [InlineData("CAMPAIGN.SHOW", "campaign.show")]
        [InlineData("Campaign.Sh 1", "Campaign.Sh 1")]
        public void A_command_is_run_by_the_name_the_engine_has_for_it(string typed, string ran)
        {
            Open();
            Run(typed);

            Assert.Equal(new[] { ran }, _game.Ran);
        }

        [Fact]
        public void Without_a_command_Enter_says_so()
        {
            Open();

            Assert.Equal("Nothing typed.", Run("  "));
            Assert.Empty(_game.Ran);
        }

        /// <summary>The engine has no catch around a command: an error in one would end the game. Here it is logged and said.</summary>
        [Fact]
        public void A_command_that_fails_is_said_and_logged_and_the_console_goes_on()
        {
            var sink = new FakeLogSink();
            var console = new ConsoleWindow(_game, _narration, _reader, new LogService(sink), () => null);
            console.Toggle();
            _narration.Tick();
            _game.Answer = command => throw new InvalidOperationException("no campaign");
            _game.Type("campaign.break 1");

            Assert.Equal("The command failed. The mod's log says why.", Said(console.Run));
            Assert.Single(
                sink.Entries,
                entry => entry.Level == LogLevel.Error && entry.Message.Contains("campaign.break") && entry.Message.Contains("no campaign"));
            Assert.True(console.IsUp);

            _game.Answer = command => "Ok.";
            _game.Type("campaign.show");
            Assert.Equal("Ok.", Said(console.Run));
        }

        /// <summary>In the engine's own window this command closes the window. Run from here it would open that one.</summary>
        [Theory]
        [InlineData("close")]
        [InlineData(" Close ")]
        [InlineData("close it")]
        public void The_engines_command_to_close_its_window_closes_the_console(string typed)
        {
            Open();

            Assert.Equal("Console closed.", Run(typed));
            Assert.Empty(_game.Ran);
            Assert.Null(_game.Window);
        }

        /// <summary>A command can take the console down with it, as one that ends the mission does.</summary>
        [Fact]
        public void A_command_that_closes_the_console_still_has_its_answer_read()
        {
            Open();
            _game.Answer = command =>
            {
                _game.CloseTheWindow();
                return "Ok.";
            };

            Assert.Equal("Ok.", Run("mission.end"));
            Assert.False(_console.IsUp);
        }

        [Fact]
        public void Of_a_long_answer_the_first_lines_are_said_and_PageDown_reads_on()
        {
            Open();
            _game.Answer = command => "1\n2\n3\n4\n5\n6\n7";

            Assert.Equal("1. 2. 3. 4. 5. 2 more lines. PageDown reads on.", Run("help"));
            Assert.Equal("6", Said(() => _console.OtherLine(+1)));
            Assert.Equal("6", _game.Window!.PopUpLabel);
            Assert.Equal("7", Said(() => _console.OtherLine(+1)));
        }

        /// <summary>At an end a press reads the line again, as a list does, and a key that is held falls silent.</summary>
        [Fact]
        public void At_the_ends_of_the_lines_a_press_repeats_and_a_held_key_stops()
        {
            Open();
            Assert.Equal("No answers yet.", Said(() => Assert.False(_console.OtherLine(+1))));
            Assert.Equal("", Said(() => Assert.False(_console.OtherLine(-1, goesOn: true))));
            _game.Answer = command => "1\n2\n3\n4\n5\n6";
            Run("help");

            Assert.Equal("6", Said(() => Assert.True(_console.OtherLine(+1))));
            Assert.Equal("6", Said(() => Assert.False(_console.OtherLine(+1))));
            Assert.Equal("", Said(() => Assert.False(_console.OtherLine(+1, goesOn: true))));
            Assert.Equal("5", Said(() => Assert.True(_console.OtherLine(-1, goesOn: true))));
            for (int line = 4; line >= 1; line--)
            {
                _console.OtherLine(-1);
            }

            Assert.Equal("Command: help", Said(() => Assert.True(_console.OtherLine(-1))));
            Assert.Equal("Command: help", Said(() => Assert.False(_console.OtherLine(-1))));
        }

        [Fact]
        public void Up_and_Down_bring_back_the_commands_and_the_line_that_was_being_typed()
        {
            Open();
            Run("one");
            Run("two");
            _game.Type("thr");

            Assert.Equal("two", Said(() => Assert.True(_console.OtherCommand(-1))));
            Assert.Equal("two", _game.Window!.InputText);
            Assert.Equal("one", Said(() => Assert.True(_console.OtherCommand(-1, goesOn: true))));
            Assert.Equal("one", Said(() => Assert.False(_console.OtherCommand(-1))));
            Assert.Equal("", Said(() => Assert.False(_console.OtherCommand(-1, goesOn: true))));
            Assert.Equal("two", Said(() => _console.OtherCommand(+1)));
            Assert.Equal("thr", Said(() => _console.OtherCommand(+1)));
            Assert.Equal("thr", _game.Window.InputText);
            Assert.Equal("thr", Said(() => Assert.False(_console.OtherCommand(+1))));
        }

        [Fact]
        public void Where_there_is_no_command_and_no_line_yet_it_says_so()
        {
            Open();

            Assert.Equal("No earlier command.", Said(() => Assert.False(_console.OtherCommand(-1))));
            Assert.Equal("Nothing typed.", Said(() => Assert.False(_console.OtherCommand(+1))));
            _game.Type("on");
            Assert.Equal("No earlier command.", Said(() => _console.OtherCommand(-1)));
            Assert.Equal("on", Said(() => _console.OtherCommand(+1)));
            Run("one");
            Assert.Equal("one", Said(() => _console.OtherCommand(-1)));
            Assert.Equal("Nothing typed.", Said(() => Assert.True(_console.OtherCommand(+1))));
        }

        [Fact]
        public void Tab_completes_what_is_typed_and_says_the_place_among_those_that_fit()
        {
            Open();
            _game.Type("campaign.a");

            Assert.Equal("campaign.add_gold, 1 of 2", Said(() => Assert.True(_console.Complete(+1))));
            Assert.Equal("campaign.add_gold", _game.Window!.InputText);
            Assert.Equal("campaign.add_item, 2 of 2", Said(() => _console.Complete(+1)));
            Assert.Equal("campaign.add_gold, 1 of 2", Said(() => _console.Complete(+1)));
            Assert.Equal("campaign.add_item, 2 of 2", Said(() => _console.Complete(-1)));
        }

        /// <summary>The one command that fits is said, and a held key says nothing more: it would only say the same again.</summary>
        [Fact]
        public void Where_one_command_fits_a_held_Tab_does_not_go_round()
        {
            Open();
            _game.Type("config.cheat");

            Assert.Equal("config.cheat_mode, 1 of 1", Said(() => Assert.False(_console.Complete(+1))));
        }

        /// <summary>A group is no command: Enter goes into it, as the engine's own window takes what was chosen and then shows what is in it.</summary>
        [Fact]
        public void Enter_on_a_group_goes_into_it_and_runs_nothing()
        {
            Open();
            _console.Complete(+1);
            Assert.Equal("config, group, 2 of 2", Said(() => _console.Complete(+1)));
            Assert.Equal("config.", _game.Window!.InputText);

            Assert.Equal("config.cheat_mode, 1 of 1", Said(_console.Run));
            Assert.Equal("config.cheat_mode", _game.Window.InputText);
            Assert.Empty(_game.Ran);

            Assert.Equal("Ok.", Said(_console.Run));
            Assert.Equal(new[] { "config.cheat_mode" }, _game.Ran);
        }

        /// <summary>A held Tab stops at the only group that fits, and does not run on through what is in it.</summary>
        [Fact]
        public void Tab_goes_into_the_only_group_that_fits_with_a_press_of_its_own()
        {
            Open();
            _game.Type("camp");

            Assert.Equal("campaign, group, 1 of 1", Said(() => Assert.False(_console.Complete(+1))));
            Assert.Equal("campaign.add_gold, 1 of 3", Said(() => Assert.True(_console.Complete(+1))));
        }

        [Fact]
        public void A_group_that_the_engine_does_not_know_is_run_and_the_engine_says_so()
        {
            Open();
            _game.Answer = command => "Unknown command.";

            Assert.Equal("Unknown command.", Run("campain."));
            Assert.Equal(new[] { "campain." }, _game.Ran);
        }

        [Fact]
        public void Where_no_command_fits_the_text_stays()
        {
            Open();
            _game.Type("campaign.x");

            Assert.Equal("Nothing fits: campaign.x", Said(() => Assert.False(_console.Complete(+1))));
            Assert.Equal("campaign.x", _game.Window!.InputText);
        }

        /// <summary>A screen reader is cut off at each repeat of a held key: what the key came to is said when it is let go.</summary>
        [Fact]
        public void What_a_held_key_came_to_is_said_again()
        {
            Open();
            Run("one");
            Run("two");
            _console.OtherCommand(-1);
            _console.OtherCommand(-1, goesOn: true);

            Assert.Equal("one", Said(_console.SayAgain));
        }

        /// <summary>The window's text takes these signs for markup, and so does what cleans a spoken line.</summary>
        [Fact]
        public void The_signs_of_the_games_markup_are_shown_and_said_as_brackets()
        {
            Open();
            _game.Answer = command => "Format: campaign.kill <hero>";

            Assert.Equal("Format: campaign.kill (hero)", Run("campaign.kill"));
            Assert.Equal("Command: campaign.kill. Format: campaign.kill (hero)", _game.Window!.PopUpLabel);
        }

        /// <summary>The commands and the answers are there as long as the game runs, as in the engine's own window.</summary>
        [Fact]
        public void Closed_and_opened_again_it_still_has_the_commands_and_the_answers()
        {
            Open();
            Run("one");
            _console.Toggle();
            _narration.Tick();

            Assert.Equal(Opened, Said(_console.Toggle));
            Assert.Equal("Ok.", Said(() => _console.OtherLine(+1)));
            Assert.Equal("one", Said(() => _console.OtherCommand(-1)));
        }

        /// <summary>No key of the console reaches a dialog that is not its own.</summary>
        [Fact]
        public void While_it_is_not_up_nothing_of_it_acts()
        {
            _game.OpenTheWindow("Name your clan", "", () => { });
            _narration.Tick();
            _game.Type("Sarran");

            Assert.Equal("", Said(() =>
            {
                _console.Run();
                _console.OtherCommand(-1);
                _console.OtherLine(+1);
                _console.Complete(+1);
                _console.SayAgain();
            }));
            Assert.Equal("Sarran", _game.Window!.InputText);
            Assert.Empty(_game.Ran);
        }
    }
}

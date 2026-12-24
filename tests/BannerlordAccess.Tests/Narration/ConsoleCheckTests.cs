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
    /// The check of the mod's console that runs without a key press in a check start (round
    /// 149): its steps, what it writes into the log, and that it ends where the console does
    /// not come up or goes away. Since round 150 it also reads the console's field as the
    /// cursor's words read it.
    /// </summary>
    public class ConsoleCheckTests : ScreenBuilderTests
    {
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _checkLog = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();
        private readonly FakeGameScreens _screens = new FakeGameScreens { KeyboardOwner = "MenuLayer" };
        private readonly NarrationCoordinator _narration;
        private readonly FakeConsoleGame _game;
        private readonly ConsoleWindow _console;
        private readonly FakeTextCaret _caret;

        /// <summary>The console's field as the mod's Home left it, while it holds the same text.</summary>
        private CaretState? _jumped;
        private readonly ConsoleCheck _check;

        public ConsoleCheckTests()
        {
            _narration = ConsoleWindowTests.OverTheRealDialog(_reader, Log);
            _game = new FakeConsoleGame(() => _narration)
            {
                Commands = new[] { "campaign.show", "config.cheat_mode", "dotnet.show_version" },
                Answer = command => command == "dotnet.show_version" ? ".NET 6" : "Unknown command.",
            };
            _console = new ConsoleWindow(_game, _narration, _reader, Log, () => null);

            // The game's field shows what its dialog holds, and a text written into it puts the
            // cursor after the last letter (EditableTextWidget.Text, v1.5.7), where the mod's
            // Home does not move it (round 151).
            _caret = new FakeTextCaret(
                () => _game.Window == null ? null
                    : _jumped?.Text == _game.Window.InputText ? _jumped
                    : new CaretState(_game.Window.InputText, (_game.Window.InputText ?? string.Empty).Length),
                moved => _jumped = moved);
            _check = new ConsoleCheck(_console, _narration, _screens, _clock, _caret, new LogService(_checkLog));
        }

        /// <summary>Twenty seconds of the game, four frames in each.</summary>
        private void Run()
        {
            for (int frame = 0; frame < 80; frame++)
            {
                _clock.Advance(TimeSpan.FromSeconds(0.25));
                _narration.Tick();
                _check.Tick();
            }
        }

        private string[] Written => _checkLog.Entries.Select(entry => entry.Message).ToArray();

        [Fact]
        public void It_opens_the_console_goes_into_a_group_completes_runs_two_commands_that_change_nothing_and_closes_it()
        {
            _check.Start();
            Run();

            Assert.Equal(new[] { "dotnet.show_version", "bannerlord_access.no_such_command" }, _game.Ran);
            Assert.Equal(
                new[]
                {
                    "Console. " + ConsoleWords.Usage,
                    "campaign, group, 1 of 3",
                    "campaign.show, 1 of 1",
                    "config.cheat_mode, 1 of 1",
                    ".NET 6",
                    "Unknown command.",
                    "Console closed.",
                },
                _reader.Announced.Select(line => line.Text));
            Assert.Equal(
                new[]
                {
                    "Console check: open; the keyboard was with 'MenuLayer' and is with 'MenuLayer'; the engine is not paused.",
                    "Console check: completes ''.",
                    "Console check: Enter on the group.",
                    "Console check: completes 'config.cheat'.",
                    "Console check: the field with the keyboard holds 'config.cheat_mode', its cursor at 17 of 17.",
                    "Console check: Home put the cursor at 0 of 17.",
                    "Console check: closed; the keyboard is with 'MenuLayer', as before; the engine is not paused.",
                },
                Written);
            Assert.False(_console.IsUp);
        }

        /// <summary>The game needs its frames between two steps, to bring up its dialog and to hand over the keyboard.</summary>
        [Fact]
        public void It_takes_one_step_a_second()
        {
            _check.Start();
            for (int frame = 0; frame < 4; frame++)
            {
                _check.Tick();
                _clock.Advance(TimeSpan.FromSeconds(0.25));
            }

            Assert.Single(Written);

            _check.Tick();
            Assert.Equal(2, Written.Length);
        }

        [Fact]
        public void A_keyboard_that_does_not_come_back_is_told()
        {
            _check.Start();
            Run(); // all of it, so that the next one starts anew
            _check.Start();
            _clock.Advance(TimeSpan.FromSeconds(1));
            _check.Tick();
            _screens.KeyboardOwner = "QueryManager";
            _screens.IsPaused = true;
            Run();

            Assert.Equal(
                "Console check: closed; the keyboard is with 'QueryManager', NOT as before: it was with 'MenuLayer'; the engine is paused.",
                Written.Last());
        }

        /// <summary>A field the cursor's words cannot read is told, and a check start fails on it.</summary>
        [Fact]
        public void A_field_that_cannot_be_read_is_told()
        {
            var check = new ConsoleCheck(_console, _narration, _screens, _clock, new FakeTextCaret(), new LogService(_checkLog));

            check.Start();
            for (int frame = 0; frame < 80; frame++)
            {
                _clock.Advance(TimeSpan.FromSeconds(0.25));
                _narration.Tick();
                check.Tick();
            }

            Assert.Contains("Console check: NOT a text field with the keyboard.", Written);
            Assert.Contains("Console check: Home could NOT put the cursor at the start.", Written);
        }

        [Fact]
        public void Where_the_console_does_not_come_up_it_says_so_and_runs_nothing()
        {
            _game.BringsUpNoDialog = true;

            _check.Start();
            Run();

            Assert.Empty(_game.Ran);
            Assert.Equal(2, Written.Length);
            Assert.StartsWith("Console check: NOT open;", Written[0], StringComparison.Ordinal);
            Assert.Equal("Console check: the console is NOT up, and the check ends.", Written[1]);
        }

        /// <summary>Its last step closes the console, and must not open one that went away by itself.</summary>
        [Fact]
        public void Where_the_console_goes_away_by_itself_the_check_ends_and_opens_none()
        {
            _game.Answer = command =>
            {
                _game.CloseTheWindow();
                return "Ok.";
            };

            _check.Start();
            Run();

            Assert.Equal(new[] { "dotnet.show_version" }, _game.Ran);
            Assert.Equal("Console check: the console is NOT up, and the check ends.", Written.Last());
            Assert.False(_console.IsUp);
        }

        /// <summary>
        /// The checks of a start run one after another (round 169), and the next begins when this
        /// one says that it is over: after its last step, and not before it was begun.
        /// </summary>
        [Fact]
        public void It_is_over_once_its_last_step_is_taken_and_not_before()
        {
            Assert.False(_check.IsOver);

            _check.Start();
            _clock.Advance(TimeSpan.FromSeconds(1));
            _check.Tick();
            Assert.True(_console.IsUp);
            Assert.False(_check.IsOver);

            Run();

            Assert.True(_check.IsOver);
            Assert.False(_console.IsUp);
        }

        [Fact]
        public void It_is_over_too_where_it_ended_because_the_console_was_not_up()
        {
            _game.BringsUpNoDialog = true;

            _check.Start();
            Assert.False(_check.IsOver);
            Run();

            Assert.True(_check.IsOver);
        }

        [Fact]
        public void Nobody_asked_for_it_and_it_does_nothing()
        {
            Run();

            Assert.Empty(Written);
            Assert.Empty(_reader.Announced);
            Assert.False(_check.IsOver);
        }
    }
}

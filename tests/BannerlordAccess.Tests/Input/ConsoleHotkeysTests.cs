using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The keys of the mod's console (round 149), through the input seam and together with the
    /// screens' table, as the mod runs both in a frame. What each does to the window is tested
    /// with ConsoleWindow.
    /// </summary>
    public class ConsoleHotkeysTests
    {
        private const float Frame = 1f / 60f;

        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeConsoleGame _game;
        private readonly ConsoleWindow _console;
        private readonly NavigationHotkeys _screens;
        private readonly ConsoleHotkeys _keys;
        private bool _altIsHeld;

        /// <summary>The console is up, three commands were run, the line read last has one above it and one below, and a part of a command is typed.</summary>
        public ConsoleHotkeysTests()
        {
            var log = new LogService(new FakeLogSink());
            NarrationCoordinator narration = ConsoleWindowTests.OverTheRealDialog(_reader, log);
            _game = new FakeConsoleGame(() => narration);
            _console = new ConsoleWindow(_game, narration, _reader, log, () => null);
            _screens = KeyTables.Navigation(narration, _input);
            _keys = KeyTables.Console(_input, _console, () => _altIsHeld);
            _console.Toggle();
            Tick();
            _game.Answer = command => "line 1\nline 2\nline 3";
            foreach (string command in new[] { "one", "two", "three" })
            {
                _game.Type(command);
                _console.Run();
            }

            _console.OtherLine(+1);
            _console.OtherLine(+1);
            _game.Type("campaign.a");
            _game.Ran.Clear();
        }

        private void Tick(params Key[] keys)
        {
            _input.Press(keys);
            _screens.Tick(Frame);
            _keys.Tick(Frame);
        }

        /// <summary>What was run and said as the keys went down in one frame and came up in the next.</summary>
        private string Tapped(Key[] held, params Key[] keys)
        {
            int spoken = _reader.Announced.Count;
            _input.Hold(held);
            Tick(keys);
            Tick();
            return string.Join(
                " | ", _game.Ran.Select(command => "runs " + command).Concat(_reader.Announced.Skip(spoken).Select(line => line.Text)));
        }

        [Fact]
        public void In_the_console_alone_with_Shift_with_Ctrl_and_with_both()
        {
            KeySweep.AssertEveryKey(
                new[]
                {
                    "Tab: campaign.add_gold, 1 of 2; Shift: campaign.add_item, 2 of 2; Ctrl+Shift: campaign.add_item, 2 of 2",
                    "O: nothing; Ctrl: No objectives.; Ctrl+Shift: No objectives.",
                    "Enter: runs campaign.a | line 1. line 2. line 3",
                    "NumpadEnter: runs campaign.a | line 1. line 2. line 3",
                    "Up: three",
                    "PageUp: line 1",
                    "Down: campaign.a",
                    "PageDown: line 3",
                },
                (key, held) => new ConsoleHotkeysTests().Tapped(held, key));
        }

        [Fact]
        public void Of_two_keys_in_one_frame_the_first_acts()
        {
            KeySweep.AssertTheFirstOfTwoActs(
                new[] { Key.Enter, Key.Tab, Key.Up, Key.Down, Key.PageDown, Key.PageUp },
                (keys, held) => new ConsoleHotkeysTests().Tapped(held, keys));
        }

        /// <summary>A command can close the console, and the key would then come up in the game, which reads it.</summary>
        [Fact]
        public void Enter_acts_as_it_comes_up_and_once()
        {
            Tick(Key.Enter);
            Assert.Empty(_game.Ran);

            Tick();
            Tick();
            Assert.Equal(new[] { "campaign.a" }, _game.Ran);
        }

        [Fact]
        public void An_Enter_that_went_down_before_the_console_came_up_runs_nothing()
        {
            _console.Toggle();
            _input.Hold(Key.Enter);
            Tick(Key.Enter);
            _console.Toggle();
            TypeAndLetGoOfEnter();

            Assert.Empty(_game.Ran);
        }

        /// <summary>Between the key's two halves the console was closed and opened again: the Enter is not this one's.</summary>
        [Fact]
        public void An_Enter_from_before_the_console_closed_runs_nothing_in_the_next()
        {
            _input.Hold(Key.Enter);
            Tick(Key.Enter);
            _console.Toggle();
            Tick();
            _console.Toggle();
            TypeAndLetGoOfEnter();

            Assert.Empty(_game.Ran);
        }

        /// <summary>The console has stood for a frame, which takes out what was typed before it, and there is a command that Enter could run.</summary>
        private void TypeAndLetGoOfEnter()
        {
            Tick();
            _game.Type("campaign.a");
            _input.LetGo(Key.Enter);
            Tick();
        }

        /// <summary>Alt plus Tab leaves the game for another window: that Tab is not the console's.</summary>
        [Fact]
        public void What_is_pressed_with_Alt_is_not_the_consoles()
        {
            _altIsHeld = true;
            foreach (Key key in new[] { Key.Tab, Key.Enter, Key.Up, Key.PageDown })
            {
                Assert.Equal("", Tapped(Array.Empty<Key>(), key));
            }

            Assert.Equal("campaign.a", _game.Window!.InputText);
        }

        /// <summary>The press, after half a second the next step, then ten a second; and what it came to when the key is let go.</summary>
        [Fact]
        public void A_key_that_is_held_goes_on_and_says_at_the_end_what_it_came_to()
        {
            for (int number = 0; number < 20; number++)
            {
                _game.Type($"command {number}");
                _console.Run();
            }

            _input.Hold(Key.Up);
            Tick(Key.Up);
            Assert.Equal("command 19", _game.Window!.InputText);
            for (int frame = 0; frame < 57; frame++)
            {
                Tick();
            }

            Assert.Equal("command 14", _game.Window.InputText);
            int before = _reader.Announced.Count;
            _input.ReleaseAll();
            Tick();
            Assert.Equal(new[] { "command 14" }, _reader.Announced.Skip(before).Select(line => line.Text));
        }

        [Fact]
        public void With_the_console_closed_its_keys_do_nothing()
        {
            _console.Toggle();
            int before = _reader.Announced.Count;
            foreach (Key key in new[] { Key.Enter, Key.Tab, Key.Up, Key.Down, Key.PageUp, Key.PageDown })
            {
                Tick(key);
                Tick();
            }

            Assert.Equal(before, _reader.Announced.Count);
            Assert.Empty(_game.Ran);
        }
    }
}

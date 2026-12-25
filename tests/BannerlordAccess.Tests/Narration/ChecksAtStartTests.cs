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
    /// The checks that one check start asks for run one after another (round 169). The next one
    /// begins when the one before is over, the main menu is ready again, nothing is in the way
    /// of a screen of the mod's, and the keyboard is back with whoever had it before the first.
    /// One line says that all are over. With nothing asked, nothing is done and nothing is asked
    /// of the game.
    /// </summary>
    public class ChecksAtStartTests
    {
        private const string OptionsBegins = "The checks of this start: Options begins, asked for by VARIABLE_OF_OPTIONS. The keyboard is with 'MenuLayer'.";
        private const string ConsoleBegins = "The checks of this start: Console begins, asked for by VARIABLE_OF_CONSOLE. The keyboard is with 'MenuLayer'.";

        /// <summary>A check that the test ends by hand.</summary>
        private sealed class ACheck : ICheckAtStart
        {
            public ACheck(string name) => Name = name;

            public string Name { get; }

            public string Variable => "VARIABLE_OF_" + Name.ToUpperInvariant();

            public int Started { get; private set; }

            public int Ticks { get; private set; }

            public bool IsOver { get; set; }

            public Action? AsItStarts { get; set; }

            public void Start()
            {
                Started++;
                AsItStarts?.Invoke();
            }

            public void Tick() => Ticks++;
        }

        /// <summary>The game's screens at the main menu, with who has the keyboard as the test sets it. Every read of them is counted.</summary>
        private sealed class CountedScreens : IGameScreens
        {
            private string _keyboardOwner = "MenuLayer";

            public int Reads { get; private set; }

            public string TopScreenName => Counted("GauntletInitialScreen");

            public string KeyboardOwner
            {
                get => Counted(_keyboardOwner);
                set => _keyboardOwner = value;
            }

            public bool IsLoading => Counted(false);

            public bool IsPaused => Counted(false);

            private T Counted<T>(T read)
            {
                Reads++;
                return read;
            }
        }

        /// <summary>A clock that the test moves. Every read of it is counted.</summary>
        private sealed class CountedClock : IClock
        {
            private readonly FakeClock _clock = new FakeClock();

            public int Reads { get; private set; }

            public DateTime UtcNow
            {
                get
                {
                    Reads++;
                    return _clock.UtcNow;
                }
            }

            public void Advance(TimeSpan by) => _clock.Advance(by);
        }

        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly CountedClock _clock = new CountedClock();
        private readonly CountedScreens _screens = new CountedScreens();
        private readonly ACheck _options = new ACheck("Options");
        private readonly ACheck _console = new ACheck("Console");
        private bool _theMainMenuIsReady = true;
        private string? _whatHasTheKeyboard;

        /// <summary>How often the two functions were asked that the checks are handed.</summary>
        private int _questions;

        /// <summary>Everything the checks can ask in a frame, and how often they did: the two functions, the game's screens, and the clock.</summary>
        private (int Functions, int Screens, int Clock) Asked => (_questions, _screens.Reads, _clock.Reads);

        private ChecksAtStart Checks(params ICheckAtStart[] asked) => new ChecksAtStart(
            asked,
            () =>
            {
                _questions++;
                return _theMainMenuIsReady;
            },
            () =>
            {
                _questions++;
                return _whatHasTheKeyboard;
            },
            _screens,
            _clock,
            new LogService(_sink));

        private string[] Written => _sink.Entries.Select(entry => entry.Message).ToArray();

        /// <summary>Frames of the game, a quarter of a second each.</summary>
        private void Frames(ChecksAtStart checks, int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                _clock.Advance(TimeSpan.FromSeconds(0.25));
                checks.Tick();
            }
        }

        /// <summary>As in every frame of a player's session.</summary>
        [Fact]
        public void With_nothing_asked_nothing_is_done_and_the_game_is_asked_nothing()
        {
            ChecksAtStart checks = Checks();

            Frames(checks, 200);

            Assert.Empty(Written);
            Assert.Equal((0, 0, 0), Asked);
        }

        [Fact]
        public void The_first_check_begins_once_the_main_menu_is_ready_and_nothing_is_in_the_way_of_a_screen_of_the_mods()
        {
            ChecksAtStart checks = Checks(_options, _console);

            _theMainMenuIsReady = false;
            Frames(checks, 4);
            Assert.Equal(0, _options.Started);

            _theMainMenuIsReady = true;
            _whatHasTheKeyboard = "Close the hearing quiz first.";
            Frames(checks, 4);
            Assert.Equal(0, _options.Started);
            Assert.Empty(Written);

            _whatHasTheKeyboard = null;
            Frames(checks, 1);
            Assert.Equal(1, _options.Started);
            Assert.Equal(0, _console.Started);
            Assert.Equal(new[] { OptionsBegins }, Written);
        }

        /// <summary>
        /// The console's check opens the console with its first step. In the frame that it begins in
        /// nothing is in the way of that; in the next a key could have opened another screen of the mod's.
        /// </summary>
        [Fact]
        public void A_check_has_its_frame_from_the_one_it_begins_in_until_it_is_over_and_no_other_has_one_meanwhile()
        {
            ChecksAtStart checks = Checks(_options, _console);

            Frames(checks, 1);
            Assert.Equal(1, _options.Ticks);

            Frames(checks, 3);
            Assert.Equal(4, _options.Ticks);
            Assert.Equal(0, _console.Ticks);

            _options.IsOver = true;
            Frames(checks, 1);
            Frames(checks, 3);
            Assert.Equal(5, _options.Ticks);
            Assert.Equal(1, _options.Started);
        }

        [Fact]
        public void The_next_check_begins_in_the_frame_after_the_one_before_was_over()
        {
            ChecksAtStart checks = Checks(_options, _console);
            Frames(checks, 3);
            Assert.Equal(0, _console.Started);

            _options.IsOver = true;
            Frames(checks, 1);
            Assert.Equal(0, _console.Started);

            Frames(checks, 1);
            Assert.Equal(1, _console.Started);
            Assert.Equal(1, _console.Ticks);
            Assert.Equal(new[] { OptionsBegins, ConsoleBegins }, Written);
        }

        [Fact]
        public void The_next_check_waits_until_the_keyboard_is_back_with_whoever_had_it_before_the_first()
        {
            ChecksAtStart checks = Checks(_options, _console);
            _options.AsItStarts = () => _screens.KeyboardOwner = "BannerlordAccessOptions";
            Frames(checks, 2);
            _options.IsOver = true;
            Frames(checks, 1);

            Frames(checks, 8);
            Assert.Equal(0, _console.Started);

            _screens.KeyboardOwner = "MenuLayer";
            Frames(checks, 1);
            Assert.Equal(1, _console.Started);
        }

        [Fact]
        public void One_line_says_that_all_are_over_and_after_it_nothing_is_done_and_nothing_asked()
        {
            ChecksAtStart checks = Checks(_options, _console);
            Frames(checks, 2);
            _options.IsOver = true;
            Frames(checks, 3);
            _console.IsOver = true;
            Frames(checks, 1);
            Assert.Equal(new[] { OptionsBegins, ConsoleBegins }, Written);

            Frames(checks, 1);
            string[] whole = { OptionsBegins, ConsoleBegins, "The checks of this start are over: Options, Console." };
            Assert.Equal(whole, Written);

            (int, int, int) asked = Asked;
            Frames(checks, 100);
            Assert.Equal(whole, Written);
            Assert.Equal(asked, Asked);
            Assert.Equal(1, _options.Started);
            Assert.Equal(1, _console.Started);
        }

        [Fact]
        public void One_check_alone_ends_with_the_same_line()
        {
            ChecksAtStart checks = Checks(_console);
            Frames(checks, 2);
            _console.IsOver = true;
            Frames(checks, 2);

            Assert.Equal(new[] { ConsoleBegins, "The checks of this start are over: Console." }, Written);
        }

        /// <summary>What keeps the next check from beginning is a finding once it lasts. It is no giving up: the check begins when it can.</summary>
        [Theory]
        [InlineData("menu", "The checks of this start: Console does NOT begin: the main menu is not ready.")]
        [InlineData("screen", "The checks of this start: Console does NOT begin: no screen of the mod's own opens now, and a player would hear \"Close the options first.\".")]
        [InlineData("keyboard", "The checks of this start: Console does NOT begin: the keyboard is with 'QueryManager', and it was with 'MenuLayer' before the first.")]
        public void A_check_that_cannot_begin_for_ten_seconds_is_named_once_with_what_it_waits_for(string what, string line)
        {
            ChecksAtStart checks = Checks(_options, _console);
            Frames(checks, 2);
            _options.IsOver = true;
            Frames(checks, 1);
            Hold(what, true);

            Frames(checks, 39);
            Assert.Equal(new[] { OptionsBegins }, Written);

            Frames(checks, 1);
            Assert.Equal(new[] { OptionsBegins, line }, Written);

            Frames(checks, 100);
            Assert.Equal(new[] { OptionsBegins, line }, Written);
            Assert.Equal(0, _console.Started);

            Hold(what, false);
            Frames(checks, 1);
            Assert.Equal(1, _console.Started);
        }

        /// <summary>
        /// Before the first check the ten seconds count from where the main menu is ready: from the
        /// first frame, from the end of the game's loading, or anew from the end of a second one.
        /// </summary>
        /// <param name="ready">For how many frames the main menu is ready before the game loads once more.</param>
        /// <param name="loading">For how many frames the game loads then.</param>
        [Theory]
        [InlineData(0, 0)]
        [InlineData(0, 400)]
        [InlineData(30, 400)]
        public void A_first_check_that_cannot_begin_for_ten_seconds_at_the_main_menu_is_named_once_with_what_it_waits_for(int ready, int loading)
        {
            const string line = "The checks of this start: Options does NOT begin: no screen of the mod's own opens now, and a player would hear \"Close the options first.\".";
            ChecksAtStart checks = Checks(_options, _console);
            Hold("screen", true);
            Frames(checks, ready);
            _theMainMenuIsReady = false;
            Frames(checks, loading);
            _theMainMenuIsReady = true;

            Frames(checks, 40);
            Assert.Empty(Written);

            Frames(checks, 1);
            Assert.Equal(new[] { line }, Written);

            Frames(checks, 100);
            Assert.Equal(new[] { line }, Written);
            Assert.Equal(0, _options.Started);

            Hold("screen", false);
            Frames(checks, 1);
            Assert.Equal(new[] { line, OptionsBegins }, Written);
        }

        private void Hold(string what, bool held)
        {
            _theMainMenuIsReady = !(held && what == "menu");
            _whatHasTheKeyboard = held && what == "screen" ? "Close the options first." : null;
            _screens.KeyboardOwner = held && what == "keyboard" ? "QueryManager" : "MenuLayer";
        }

        [Fact]
        public void The_closing_line_waits_for_the_keyboard_too_and_after_ten_seconds_the_log_says_that_the_checks_do_not_end()
        {
            ChecksAtStart checks = Checks(_options);
            Frames(checks, 2);
            _screens.KeyboardOwner = "BannerlordAccessOptions";
            _options.IsOver = true;
            Frames(checks, 1);

            Frames(checks, 40);
            Assert.Equal(
                "The checks of this start do NOT end: the keyboard is with 'BannerlordAccessOptions', and it was with 'MenuLayer' before the first.",
                Written.Last());
            Assert.Equal(2, Written.Length);

            _screens.KeyboardOwner = "MenuLayer";
            Frames(checks, 1);
            Assert.Equal("The checks of this start are over: Options.", Written.Last());
        }

        /// <summary>Before the first check the game loads for as long as it does: that wait is no finding.</summary>
        [Fact]
        public void The_wait_for_the_main_menu_before_the_first_check_is_not_written_down()
        {
            ChecksAtStart checks = Checks(_options);
            _theMainMenuIsReady = false;

            Frames(checks, 400);

            Assert.Empty(Written);
            Assert.Equal(0, _options.Started);
        }
    }
}

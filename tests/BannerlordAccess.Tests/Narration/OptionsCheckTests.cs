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
    /// The check of the options screen that runs without a key press in a check start: what it
    /// writes into the log as the screen opens and as it closes two seconds later, and when it
    /// is over (round 169, when it left the root and became one of the checks that run one
    /// after another). How it reads the Controls tab is held through the root, in
    /// <c>ModRootTests</c>.
    /// </summary>
    public class OptionsCheckTests
    {
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _screenLog = new FakeLogSink();
        private readonly FakeLogSink _checkLog = new FakeLogSink();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly FakeClock _clock = new FakeClock();
        private readonly FakeGameScreens _screens = new FakeGameScreens { KeyboardOwner = "MainMenu" };
        private readonly ModOptionsScreen _options;
        private readonly OptionsCheck _check;
        private string _file = string.Empty;
        private string? _refuseToOpen;

        /// <summary>Who has the keyboard once the mod's screen has given it back, as the game says it.</summary>
        private string _keyboardAfter = "MainMenu";

        public OptionsCheckTests()
        {
            var log = new LogService(_screenLog);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(ModOptionsScreen).FullName!, ModOptionsScreen.CreateDescriptor());
            var coordinator = new NarrationCoordinator(_speech, registry, log);
            var store = new SettingsStore(ModOptions.All, () => ModSettings.Parse(_file), settings => _file = settings.Serialize(), log);
            var controls = new ControlsTab(new KeyBindings(KeyActions.All), new KeyModes(), new FakeInputSource(), _speech, log);

            // The game names the mod's own layer while the screen is open, and its own again afterwards.
            _options = new ModOptionsScreen(
                store,
                controls,
                _speech,
                log,
                _host,
                shown =>
                {
                    _screens.KeyboardOwner = "BannerlordAccessModal";
                    coordinator.OnMovieLoaded("ModOptions", shown, () => true, () => shown.IsOpen);
                },
                hidden =>
                {
                    _screens.KeyboardOwner = _keyboardAfter;
                    coordinator.OnMovieReleased(hidden);
                },
                refuseToOpen: () => _refuseToOpen);
            _check = new OptionsCheck(_options, controls, _screens, _clock, new LogService(_checkLog));
        }

        /// <summary>The check's lines about the screen itself. The two about the Controls tab stand between them.</summary>
        private string[] AboutTheScreen => _checkLog.Entries
            .Select(entry => entry.Message)
            .Where(line => !line.StartsWith("Options check: the Controls tab", StringComparison.Ordinal))
            .ToArray();

        private void Pass(double seconds)
        {
            _clock.Advance(TimeSpan.FromSeconds(seconds));
            _check.Tick();
        }

        [Fact]
        public void Before_it_is_begun_it_is_not_over_and_a_frame_of_it_does_nothing()
        {
            Pass(5);

            Assert.False(_check.IsOver);
            Assert.False(_options.IsOpen);
            Assert.Empty(_checkLog.Entries);
        }

        [Fact]
        public void It_opens_the_screen_and_writes_down_who_has_the_keyboard()
        {
            _check.Start();

            Assert.True(_options.IsOpen);
            Assert.False(_check.IsOver);
            Assert.Equal(
                new[] { "Options check: open; the keyboard is with 'BannerlordAccessModal'; the mod's screen has the keys; the engine is not paused." },
                AboutTheScreen);
            Assert.Equal(3, _checkLog.Entries.Count);
        }

        [Fact]
        public void Two_seconds_later_it_closes_the_screen_and_is_over_once_the_keyboard_is_written_down()
        {
            _check.Start();
            Pass(1.9);
            Assert.True(_options.IsOpen);
            Assert.False(_check.IsOver);

            Pass(0.1);

            Assert.False(_options.IsOpen);
            Assert.True(_check.IsOver);
            Assert.Equal(
                new[]
                {
                    "Options check: open; the keyboard is with 'BannerlordAccessModal'; the mod's screen has the keys; the engine is not paused.",
                    "Options check: closed; the keyboard is with 'MainMenu', as before; the engine is not paused.",
                },
                AboutTheScreen);

            Pass(5);
            Assert.Equal(2, AboutTheScreen.Length);
        }

        /// <summary>The check start's script reads "NOT" in a line of the check as its failure.</summary>
        [Fact]
        public void A_keyboard_that_is_with_another_afterwards_is_written_down_as_NOT_the_same()
        {
            _keyboardAfter = "Console";
            _check.Start();

            Pass(2);

            Assert.Equal(
                "Options check: closed; the keyboard is with 'Console', and it was with 'MainMenu' before: NOT the same; the engine is not paused.",
                AboutTheScreen.Last());
            Assert.True(_check.IsOver);
        }

        [Fact]
        public void A_screen_that_does_not_open_is_written_down_and_the_check_is_over_at_once()
        {
            _refuseToOpen = "Close the console first.";

            _check.Start();

            Assert.True(_check.IsOver);
            Assert.Equal(
                new[] { "Options check: NOT open; the keyboard is with 'MainMenu'; the mod's screen does NOT have the keys; the engine is not paused." },
                AboutTheScreen);

            Pass(5);
            Assert.Single(AboutTheScreen);
        }

        [Fact]
        public void A_screen_that_closed_before_its_two_seconds_were_over_is_written_down()
        {
            _check.Start();
            _options.Close();

            Pass(2);

            Assert.Equal(
                "Options check: it had closed by itself, NOT as expected; the keyboard is with 'MainMenu', as before; the engine is not paused.",
                AboutTheScreen.Last());
            Assert.True(_check.IsOver);
        }

        [Fact]
        public void A_paused_engine_is_written_down_in_both_lines()
        {
            _screens.IsPaused = true;
            _check.Start();

            Pass(2);

            Assert.All(AboutTheScreen, line => Assert.EndsWith("; the engine is paused.", line));
            Assert.Equal(2, AboutTheScreen.Length);
        }
    }
}

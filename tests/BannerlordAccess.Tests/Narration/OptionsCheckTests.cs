using System;
using System.Collections.Generic;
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
    /// after another). And what it says of the Controls tab where it finds something empty there;
    /// how it reads a tab that is as it should be is held through the root too, in <c>ModRootTests</c>.
    /// </summary>
    public class OptionsCheckTests
    {
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _screenLog = new FakeLogSink();
        private readonly FakeLogSink _checkLog = new FakeLogSink();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly FakeClock _clock = new FakeClock();
        private readonly FakeGameScreens _screens = new FakeGameScreens { KeyboardOwner = "MainMenu" };
        private readonly FakeGameKeyBindings _theGamesKeys = new FakeGameKeyBindings();
        private readonly FakeGameKeyOptions _theGamesTab;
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
            _theGamesTab = new FakeGameKeyOptions(_theGamesKeys);
            ControlsTab controls = TabOver(KeyActions.All);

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

        /// <summary>The Controls tab over these actions of the mod's, with the keys of the game's that a test lists.</summary>
        private ControlsTab TabOver(IReadOnlyList<KeyAction> actions) => new ControlsTab(
            new KeyBindings(actions, _theGamesKeys), new KeyModes(), new FakeInputSource(), _speech, new LogService(_screenLog),
            theGames: _theGamesTab, gameKeyName: id => _theGamesKeys.Names[id]);

        /// <summary>The check's lines about the screen itself. The two about the Controls tab stand between them.</summary>
        private string[] AboutTheScreen => Written(aboutTheTab: false);

        /// <summary>The two lines of a check that reads the Controls tab over these actions: about the mod's keys, and about the game's.</summary>
        private string[] AboutTheTabOver(IReadOnlyList<KeyAction> actions)
        {
            new OptionsCheck(_options, TabOver(actions), _screens, _clock, new LogService(_checkLog)).Start();
            return Written(aboutTheTab: true);
        }

        private string[] Written(bool aboutTheTab) => _checkLog.Entries
            .Select(entry => entry.Message)
            .Where(line => line.StartsWith("Options check: the Controls tab", StringComparison.Ordinal) == aboutTheTab)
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

        // ---- the Controls tab: what the check finds empty there says NOT ----

        [Fact]
        public void A_tab_without_a_key_of_the_mods_is_written_down_as_NOT_having_one()
        {
            Assert.Equal("Options check: the Controls tab does NOT have a key of the mod's.", AboutTheTabOver(Array.Empty<KeyAction>())[0]);
        }

        /// <summary>The tab puts a colon behind the name. So a key without one reads as ": K", and never as nothing at all.</summary>
        [Fact]
        public void A_first_key_of_the_mods_without_a_name_is_written_down_as_NOT_having_one()
        {
            var nameless = new KeyAction(KeyPlace.Scene, "Nameless", string.Empty, "A sample.", KeyOwner.Mod, KeyReads.WentDown, new KeyChord[] { Key.K });

            Assert.Equal(
                "Options check: the Controls tab has 1 keys; the first does NOT have a name: it reads \": K\".",
                AboutTheTabOver(new[] { nameless })[0]);
        }

        /// <summary>
        /// The words that the tab puts around a text of the game's stand also where the game has
        /// none: ": Z", ", the game's keys", "The default is Left Shift.". So the check looks for an
        /// empty text between them. The player has moved the key, and the game says the one that it
        /// starts with in other words than the mod, which has Shift for either side.
        /// </summary>
        [Theory]
        [InlineData("Zoom", "Action", "Looks closer.", "the first reads")]
        [InlineData("", "Action", "Looks closer.", "the first does NOT have a name: it reads")]
        [InlineData(" ", "Action", "Looks closer.", "the first does NOT have a name: it reads")]
        [InlineData("Zoom", "", "Looks closer.", "the first does NOT have a group's name: it reads")]
        [InlineData("Zoom", "Action", "", "the first does NOT have an explanation: it reads")]
        [InlineData("", "", "", "the first does NOT have a name or a group's name or an explanation: it reads")]
        public void A_first_key_of_the_games_with_an_empty_text_is_written_down_as_NOT_having_it(string name, string group, string explanation, string theFirst)
        {
            GameKeyId zoom = GameKeyId.Zoom;
            _theGamesTab.Add(group, zoom.Category, zoom.Number, zoom.Name, Key.LeftShift, name);
            _theGamesTab.GroupNames[group] = group;
            _theGamesTab.Descriptions[zoom] = explanation;
            _theGamesKeys.Keys[zoom] = Key.Z;
            _theGamesKeys.KeyTexts[Key.LeftShift] = "Left Shift";

            string explained = (explanation + " The default is Left Shift.").TrimStart();
            Assert.Equal(
                $"Options check: the Controls tab has 1 keys of the game's; {theFirst} \"{name}: Z\" under \"{group}, the game's keys\", and Period on it \"{explained}\"",
                AboutTheTabOver(KeyActions.All)[1]);
        }
    }
}

using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The watch over the console's key (round 149). The engine hides its key from the game,
    /// and nothing says whether the engine's window is open: the watch tells it from the keys
    /// that are down for Windows and not for the game.
    /// </summary>
    public class EngineConsoleWatchTests
    {
        private static readonly Key[] ItsKey = { Key.LeftAlt, Key.Tilde };

        private readonly FakeEngineConsole _engine = new FakeEngineConsole();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly EngineConsoleWatch _watch;

        /// <summary>The mod's own console, which the key opens and closes, as the mod does it.</summary>
        private bool _ownIsUp;

        private int _presses;

        public EngineConsoleWatchTests()
        {
            _watch = new EngineConsoleWatch(_engine, _engine, new LogService(_sink)) { IsWanted = true };
            Frames(1);
        }

        private void Frames(int count, params Key[] down)
        {
            for (int frame = 0; frame < count; frame++)
            {
                _engine.Frame(down);
                if (_watch.Tick(_ownIsUp))
                {
                    _presses++;
                    _ownIsUp = !_ownIsUp;
                }
            }
        }

        /// <summary>A press of the console's key for so many frames, and half a second after it.</summary>
        private void PressItsKey(int frames = 12)
        {
            Frames(frames, ItsKey);
            Frames(30);
        }

        [Fact]
        public void The_key_is_noticed_once_and_the_engines_window_is_shut_again()
        {
            PressItsKey();

            Assert.Equal(1, _presses);
            Assert.False(_engine.IsOpen);
            Assert.Equal(1, _engine.Switched);
            Assert.Contains(_sink.Entries, entry => entry.Message == "The console's key was pressed. The engine's own window came up and is shut again.");
        }

        [Fact]
        public void The_second_press_is_noticed_like_the_first()
        {
            PressItsKey();
            PressItsKey();

            Assert.Equal(2, _presses);
            Assert.False(_ownIsUp);
            Assert.False(_engine.IsOpen);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(300)]
        public void However_long_the_key_is_held_it_is_one_press(int frames)
        {
            PressItsKey(frames);

            Assert.Equal(1, _presses);
            Assert.False(_engine.IsOpen);
        }

        /// <summary>The window can take the keys a frame after it came up, and the engine can hear of a key a frame after Windows does.</summary>
        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void A_window_or_an_engine_that_is_a_frame_late_changes_nothing(bool windowIsLate, bool engineIsLate)
        {
            _engine.TakesTheKeysAFrameLater = windowIsLate;
            _engine.HearsOfAKeyAFrameLater = engineIsLate;
            foreach (int frames in new[] { 1, 2, 3, 4, 5, 12 })
            {
                _presses = 0;
                PressItsKey(frames);

                Assert.True(_presses == 1 && !_engine.IsOpen, $"{frames} frames: {_presses} presses, and the engine's window is {(_engine.IsOpen ? "open" : "shut")}.");
            }
        }

        /// <summary>The mod's console was just switched on in the options while the engine's window stood open.</summary>
        [Theory]
        [InlineData(3, false)]
        [InlineData(12, false)]
        [InlineData(3, true)]
        [InlineData(12, true)]
        public void A_window_that_was_open_is_shut_by_the_key_itself_and_not_opened_again(int frames, bool engineHearsLater)
        {
            _engine.HearsOfAKeyAFrameLater = engineHearsLater;
            _engine.IsOpen = true;

            PressItsKey(frames);

            Assert.Equal(1, _presses);
            Assert.False(_engine.IsOpen);
            Assert.Equal(0, _engine.Switched);
            Assert.Contains(_sink.Entries, entry => entry.Message == "The console's key was pressed. It shut the engine's own window.");
        }

        /// <summary>
        /// Round 150, from the owner's log: with the mod's console up, keys were hidden from the game
        /// for a moment, with no press of the console's key, and the watch switched the engine's
        /// window twice and warned. Something over the game takes keys, as a screen reader keeps its
        /// own commands from the game. Without a press of the console's key the window is left as it
        /// is, and the keys are named in the log, once.
        /// </summary>
        [Fact]
        public void Keys_taken_from_the_mods_console_without_a_press_are_only_named_in_the_log()
        {
            PressItsKey();
            Assert.True(_ownIsUp);

            for (int command = 0; command < 3; command++)
            {
                _engine.NeverHearsOfAKey = true;
                Frames(30, Key.A);
                _engine.NeverHearsOfAKey = false;
                Frames(30, Key.A);
            }

            Assert.Equal(1, _engine.Switched);
            Assert.Equal(1, _presses);
            Assert.False(_engine.IsOpen);
            Assert.Single(_sink.Entries, entry => entry.Message.Contains("with no press of the console's key: A."));
            Assert.DoesNotContain(_sink.Entries, entry => entry.Level == LogLevel.Warning);
        }

        /// <summary>A window that came up without a press the watch saw is left as it is, and the next press of its key shuts it.</summary>
        [Fact]
        public void A_window_open_without_a_press_is_shut_by_the_next_press()
        {
            _ownIsUp = true;
            _engine.IsOpen = true;
            Frames(12, Key.A);
            Assert.Equal(0, _engine.Switched);

            PressItsKey();

            Assert.False(_engine.IsOpen);
            Assert.Equal(1, _presses);
            Assert.Contains(_sink.Entries, entry => entry.Message == "The console's key was pressed. It shut the engine's own window.");
        }

        /// <summary>A short press closed the mod's console, and what it did to the window was read wrong: the next keys tell, and the game is not left without a keyboard.</summary>
        [Fact]
        public void After_a_press_the_watch_goes_on_until_a_key_was_seen()
        {
            PressItsKey();
            PressItsKey(frames: 2);
            _engine.IsOpen = true;

            Frames(12, Key.A);

            Assert.False(_engine.IsOpen);
        }

        /// <summary>Where the engine hears of each key a frame late, each letter begins with a frame in which it is hidden. Those do not add up to an open window.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Keys_in_sight_are_left_alone(bool engineHearsLater)
        {
            _engine.HearsOfAKeyAFrameLater = engineHearsLater;
            PressItsKey();
            for (int letter = 0; letter < 50; letter++)
            {
                Frames(3, Key.A);
                Frames(2);
            }

            Assert.Equal(1, _presses);
            Assert.Equal(1, _engine.Switched);
            Assert.False(_engine.IsOpen);
        }

        /// <summary>The keyboard is looked at only where there is a reason to: the rest of the time the watch costs one question.</summary>
        [Fact]
        public void Without_a_press_and_without_the_mods_console_the_keys_are_not_looked_at()
        {
            int looks = _engine.Looks;
            Frames(100, Key.A);

            Assert.Equal(looks, _engine.Looks);
        }

        [Fact]
        public void Once_a_key_was_seen_after_a_press_the_keys_are_not_looked_at_any_more()
        {
            PressItsKey();
            PressItsKey();
            Frames(12, Key.A);
            int looks = _engine.Looks;
            Frames(100, Key.A);

            Assert.Equal(looks, _engine.Looks);
        }

        /// <summary>
        /// The key is Tilde going down while the left Alt is held. Alt alone shows the names in
        /// a scene, Tilde alone looks at one's own character, and Ctrl plus Tilde switches the
        /// combat mode: none of them, in whatever order they follow, is the console's key.
        /// </summary>
        [Fact]
        public void Alt_alone_and_Tilde_alone_are_not_the_key_in_any_order()
        {
            Frames(12, Key.Tilde);
            Frames(12, Key.LeftAlt);
            Frames(3);
            Frames(12, Key.Tilde);
            Frames(12, ItsKey);
            Frames(12, Key.LeftAlt);
            Frames(12);

            Assert.Equal(0, _presses);
            Assert.Equal(0, _engine.Switched);
        }

        /// <summary>Windows says yes once for a Tilde that was tapped while nobody asked. With Alt held by then, that is no press of the key.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_Tilde_from_before_is_not_one_with_the_Alt_of_now(bool switchedOff)
        {
            _watch.IsWanted = !switchedOff;
            _engine.IsTheGameInFront = switchedOff;
            Frames(5, Key.Tilde);
            Frames(5);
            _watch.IsWanted = true;
            _engine.IsTheGameInFront = true;

            Frames(12, Key.LeftAlt);
            Frames(12);

            Assert.Equal(0, _presses);
            Assert.Equal(0, _engine.Switched);
        }

        [Fact]
        public void Where_the_player_wants_the_engines_own_window_the_key_is_its_own()
        {
            _watch.IsWanted = false;
            PressItsKey();

            Assert.Equal(0, _presses);
            Assert.True(_engine.IsOpen);
            Assert.Equal(0, _engine.Switched);
        }

        /// <summary>
        /// A program over the game, such as Steam's overlay, can take the keys before the engine
        /// hears of them. To the watch that looks like an open window, and to switch it changes
        /// nothing. It tries twice, which leaves the window as it was, and then waits for a key
        /// that the game sees.
        /// </summary>
        [Fact]
        public void Keys_that_stay_hidden_either_way_are_left_alone_in_the_end()
        {
            _engine.NeverHearsOfAKey = true;
            Frames(12, ItsKey);
            Frames(200, Key.A);

            Assert.Equal(2, _engine.Switched);
            Assert.False(_engine.IsOpen);
            Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Warning);
            Assert.Contains(_sink.Entries, entry => entry.Message.StartsWith("The keys were hidden from the game: ", System.StringComparison.Ordinal));

            _engine.NeverHearsOfAKey = false;
            Frames(12, Key.A);
            PressItsKey();
            Assert.Equal(3, _engine.Switched);
            Assert.Equal(2, _presses);
            Assert.False(_engine.IsOpen);
        }

        /// <summary>
        /// With Windows' sticky keys a Shift that was tapped stays down for Windows until the
        /// next key, and the engine knows nothing of it. It is no sign of an open window: that
        /// would be opened, and the next letter typed into it.
        /// </summary>
        [Theory]
        [InlineData(Key.LeftShift)]
        [InlineData(Key.LeftControl)]
        [InlineData(Key.LeftAlt)]
        public void A_modifier_that_Windows_holds_by_itself_is_no_sign_of_a_window(Key modifier)
        {
            _ownIsUp = true;
            _engine.HeldByWindows = modifier;
            Frames(100);

            Assert.Equal(0, _engine.Switched);
            Assert.Equal(0, _presses);
        }

        /// <summary>Alt plus Tab leaves the game for another window: the keys of the mod's console rest as long.</summary>
        [Fact]
        public void It_tells_whether_Alt_is_held_while_it_is_wanted()
        {
            Frames(1, Key.LeftAlt);
            Assert.True(_watch.IsAltHeld);
            Frames(1);
            Assert.False(_watch.IsAltHeld);

            _watch.IsWanted = false;
            Frames(1, Key.LeftAlt);
            Assert.False(_watch.IsAltHeld);
        }

        [Fact]
        public void In_another_window_the_keys_are_not_the_games_and_one_still_held_on_the_way_back_is_none_either()
        {
            _engine.IsTheGameInFront = false;
            _engine.NeverHearsOfAKey = true;
            Frames(20, ItsKey);
            _engine.IsTheGameInFront = true;
            Frames(20, ItsKey);

            Assert.Equal(0, _presses);
            Assert.Equal(0, _engine.Switched);

            Frames(1);
            _engine.NeverHearsOfAKey = false;
            PressItsKey();
            Assert.Equal(1, _presses);
            Assert.False(_engine.IsOpen);
        }

        /// <summary>The player went to another window in the middle of the press. No console comes up on the way back, and the next key shows what the press has left open.</summary>
        [Fact]
        public void A_press_that_another_window_broke_off_opens_nothing_on_the_way_back()
        {
            Frames(2, ItsKey);
            _engine.IsTheGameInFront = false;
            Frames(5);
            _engine.IsTheGameInFront = true;
            Frames(5);
            Assert.Equal(0, _presses);

            Frames(12, Key.A);
            Assert.Equal(0, _presses);
            Assert.False(_engine.IsOpen);
        }

        [Fact]
        public void The_same_holds_for_a_key_that_is_held_on_the_way_back_to_the_mods_console()
        {
            PressItsKey();
            _engine.IsTheGameInFront = false;
            Frames(5, Key.A);
            _engine.IsTheGameInFront = true;

            // The key went down in the other window: the engine never heard of it.
            _engine.NeverHearsOfAKey = true;
            Frames(20, Key.A);

            Assert.Equal(1, _engine.Switched);
            Assert.Equal(1, _presses);
        }
    }
}

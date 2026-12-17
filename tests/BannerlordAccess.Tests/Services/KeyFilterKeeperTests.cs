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
    /// The filter in front of the game's keys, kept in its place (round 148): put in while the
    /// player wants the modes, taken out when they do not, and judged by whether the game still
    /// asks it. While it is not in place the modes are not in use, and every key acts as it
    /// does without it.
    /// </summary>
    public class KeyFilterKeeperTests
    {
        private static readonly KeyChord Letter = KeyChord.OnlyIn(KeyMode.Combat, Key.J);

        private readonly FakeInputSource _keyboard = new FakeInputSource();
        private readonly FakeKeyboardFilter _filter = new FakeKeyboardFilter();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly KeyModes _modes = new KeyModes();
        private readonly KeyClaims _claims;
        private readonly KeyFilterKeeper _keeper;

        public KeyFilterKeeperTests()
        {
            var log = new LogService(_sink);
            _claims = new KeyClaims(_keyboard, new[] { Letter }, log);
            _keeper = new KeyFilterKeeper(_filter, _claims, _modes, log) { IsWanted = true };
        }

        private string Use => _modes.Use.ToString();

        private List<string> Logged(LogLevel level) => _sink.Entries.Where(entry => entry.Level == level).Select(entry => entry.Message).ToList();

        /// <summary>Frames of the game's: it reads its keyboard, asks its questions, and the mod's turn comes.</summary>
        private void Frames(int count = 1, int questions = 0, bool inScene = false)
        {
            for (int frame = 0; frame < count; frame++)
            {
                _filter.Frame(questions);
                _keeper.Tick(inScene);
            }
        }

        /// <summary>The mod's turns go on, and none of the game's frames reach the filter.</summary>
        private void SilentFrames(int count)
        {
            for (int tick = 0; tick < count; tick++)
            {
                _keeper.Tick(inScene: false);
            }
        }

        // ---- in and out ----

        [Fact]
        public void The_filter_is_put_in_at_the_first_frame_and_in_use_once_the_game_asks_it()
        {
            Frames();
            Assert.Same(_claims, _filter.Judge);
            Assert.Equal("SwitchedOff", Use);
            Assert.Empty(_sink.Entries);

            Frames();
            Assert.Equal("InUse", Use);

            Frames(100);
            Assert.Equal(1, _filter.TimesPutIn);
            Assert.Equal(
                new[] { "The filter in front of the game's keys is in place. One question takes 0.051 microseconds without it and 0.068 with it." },
                Logged(LogLevel.Info));
        }

        [Fact]
        public void While_the_player_does_not_want_the_modes_nothing_stands_in_front_of_the_keyboard()
        {
            _keeper.IsWanted = false;
            Frames(5);

            Assert.Equal(0, _filter.TimesPutIn);
            Assert.Equal("SwitchedOff", Use);
            Assert.Empty(_sink.Entries);
        }

        [Fact]
        public void Switched_off_it_is_taken_out_and_switched_on_put_in_again()
        {
            Frames(3);

            _keeper.IsWanted = false;
            Frames();
            Assert.Null(_filter.Judge);
            Assert.Equal("SwitchedOff", Use);

            _keeper.IsWanted = true;
            Frames();
            Assert.Same(_claims, _filter.Judge);
            Assert.Equal("SwitchedOff", Use);
            Frames();
            Assert.Equal("InUse", Use);
        }

        [Fact]
        public void At_the_mods_end_it_is_taken_out()
        {
            Frames(3);

            _keeper.Close();

            Assert.Null(_filter.Judge);
            Assert.Equal("SwitchedOff", Use);

            // Nothing is put in again after that.
            Frames(3);
            Assert.Null(_filter.Judge);
        }

        // ---- not in place ----

        [Fact]
        public void A_filter_that_cannot_be_put_in_leaves_the_modes_not_available_and_is_not_tried_in_every_frame()
        {
            _filter.CannotBePutIn = true;
            Frames(100);

            Assert.Equal("NotAvailable", Use);
            Assert.Equal(1, _filter.TimesPutIn);
            Assert.StartsWith(
                "The filter in front of the game's keys could not be kept in its place. Every key acts as it does without it.",
                Assert.Single(Logged(LogLevel.Error)));

            // The player switches the row off and on again: that is a new try.
            _keeper.IsWanted = false;
            Frames();
            Assert.Equal("SwitchedOff", Use);
            _keeper.IsWanted = true;
            _filter.CannotBePutIn = false;
            Frames(2);
            Assert.Equal("InUse", Use);
        }

        [Fact]
        public void A_filter_that_fails_after_it_was_put_in_is_taken_out_again()
        {
            _filter.CannotBeMeasured = true;
            Frames(100);

            Assert.Null(_filter.Judge);
            Assert.Equal("NotAvailable", Use);
            Assert.Single(Logged(LogLevel.Error));
        }

        [Fact]
        public void A_filter_that_cannot_be_taken_out_is_not_tried_in_every_frame_either()
        {
            Frames(3);
            _filter.CannotBeTakenOut = true;

            _keeper.Close();
            Frames(100);

            Assert.Equal("SwitchedOff", Use);
            Assert.Single(Logged(LogLevel.Error));
        }

        [Fact]
        public void A_filter_that_the_game_no_longer_asks_is_not_in_place_and_the_log_says_what_stands_there()
        {
            Frames(3);
            _filter.StandingThere = "SomeOtherMod.Keyboard";

            SilentFrames(KeyFilterKeeper.SilentFramesUntilGone - 1);
            Assert.Equal("InUse", Use);
            Assert.Empty(Logged(LogLevel.Warning));

            SilentFrames(5);
            Assert.Equal("NotAvailable", Use);
            Assert.Equal(
                new[] { "The game does not ask the filter in front of its keys: every key acts as it does without it. What stands there now: SomeOtherMod.Keyboard." },
                Logged(LogLevel.Warning));

            // Asked again, it is in use again.
            Frames(2);
            Assert.Equal("InUse", Use);
        }

        [Fact]
        public void A_filter_that_the_game_never_asks_is_not_in_place_either()
        {
            SilentFrames(1 + KeyFilterKeeper.SilentFramesUntilGone - 1);
            Assert.Equal("SwitchedOff", Use);

            SilentFrames(1);
            Assert.Equal("NotAvailable", Use);
            Assert.Single(Logged(LogLevel.Warning));
        }

        /// <summary>A keyboard that fails when it is asked: the claims then let everything through.</summary>
        private sealed class BrokenKeyboard : IInputSource
        {
            public bool IsKeyPressed(Key key) => throw new InvalidOperationException("planted");

            public bool IsKeyReleased(Key key) => throw new InvalidOperationException("planted");

            public bool IsKeyDown(Key key) => throw new InvalidOperationException("planted");
        }

        [Fact]
        public void After_a_fault_in_the_claims_the_filter_is_taken_out_and_the_modes_are_not_available()
        {
            var log = new LogService(_sink);
            var claims = new KeyClaims(new BrokenKeyboard(), new[] { Letter }, log);
            var keeper = new KeyFilterKeeper(_filter, claims, _modes, log) { IsWanted = true };
            for (int frame = 0; frame < 3; frame++)
            {
                _filter.Frame();
                keeper.Tick(inScene: false);
            }

            Assert.Equal("InUse", Use);

            // The keyboard is asked only for a key whose press has an owner: one has to be there.
            claims.Claim(Letter);
            claims.Tell(Key.J, keyboardSays: true);
            for (int frame = 0; frame < 3; frame++)
            {
                _filter.Frame();
                keeper.Tick(inScene: false);
            }

            Assert.True(claims.IsBroken);
            Assert.Equal("NotAvailable", Use);
            Assert.Null(_filter.Judge);
            Assert.Equal(1, _filter.TimesPutIn);

            // The claims' own line stands in the log, and no second one.
            Assert.Single(Logged(LogLevel.Error));
        }

        // ---- what the log gets ----

        private const string Asked = "What the game asked of its keys, ";

        /// <summary>The frame in which the filter was found in place is not counted: the measurement asked its questions in it.</summary>
        [Fact]
        public void The_log_says_what_the_game_asked_outside_a_scene_in_one_and_after_it()
        {
            Frames(2);
            Frames(99, questions: 800);
            Frames(1, questions: 2100);
            Frames(1, inScene: true);

            // Twice J in the fight.
            for (int press = 0; press < 2; press++)
            {
                _claims.Claim(Letter);
                _keyboard.Press(Key.J);
                _claims.Tell(Key.J, keyboardSays: true);
                _keyboard.ReleaseAll();
                Frames(5, questions: 10, inScene: true);
            }

            Frames(4, inScene: false);
            _keeper.Close();

            // 99 times 800 and once 2100 over 100 frames; in the scene 100 questions and the two about J over 11.
            Assert.Equal(
                new[]
                {
                    Asked + "outside a scene: 813 questions a frame, 2100 at most, over 100 frames. Kept from it: none.",
                    Asked + "in a scene: 9 questions a frame, 11 at most, over 11 frames. Kept from it: J 2.",
                    Asked + "outside a scene: 0 questions a frame, 0 at most, over 3 frames. Kept from it: none.",
                },
                Logged(LogLevel.Info).Skip(1));
        }

        [Fact]
        public void A_stretch_without_a_whole_frame_has_no_line()
        {
            Frames(3);
            _keeper.Close();
            _keeper.Close();

            Assert.Single(Logged(LogLevel.Info));
        }

        [Fact]
        public void What_was_counted_is_written_when_the_filter_is_no_longer_asked_and_the_count_begins_anew_after_that()
        {
            Frames(2);
            Frames(6, questions: 3);
            SilentFrames(KeyFilterKeeper.SilentFramesUntilGone);
            Frames(1);
            Frames(6, questions: 4);
            _keeper.Close();

            Assert.Equal(
                new[]
                {
                    Asked + "outside a scene: 3 questions a frame, 3 at most, over 5 frames. Kept from it: none.",
                    Asked + "outside a scene: 4 questions a frame, 4 at most, over 5 frames. Kept from it: none.",
                },
                Logged(LogLevel.Info).Where(line => line.StartsWith(Asked, StringComparison.Ordinal)));
        }
    }
}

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
    /// Whose a key press is, the mod's or the game's (round 148): what the game is told of a
    /// key that the mod claims, and the safeguards that the input plan calls conditions. The
    /// filter in front of the game's keyboard only asks this class. So here the game is a few
    /// questions, asked in the ways the game's own code asks them.
    /// </summary>
    public class KeyClaimsTests
    {
        private readonly FakeInputSource _keyboard = new FakeInputSource();
        private readonly FakeLogSink _sink = new FakeLogSink();

        private KeyClaims ClaimsOn(params KeyChord[] chords) => new KeyClaims(_keyboard, chords, new LogService(_sink));

        /// <summary>The game asks whether a key went down, is down or came up, and is told what the filter hands back.</summary>
        private bool GameSeesPress(KeyClaims claims, Key key) => claims.Tell(key, _keyboard.IsKeyPressed(key));

        private bool GameSeesDown(KeyClaims claims, Key key) => claims.Tell(key, _keyboard.IsKeyDown(key));

        private bool GameSeesRelease(KeyClaims claims, Key key) => claims.Tell(key, _keyboard.IsKeyReleased(key));

        /// <summary>A frame: the keys named go down in it, those of the frame before come up.</summary>
        private void Frame(KeyClaims claims, params Key[] pressed)
        {
            _keyboard.Press(pressed);
            claims.NextFrame();
        }

        // ---- what the game is told ----

        [Fact]
        public void A_key_that_is_not_down_is_not_down_for_the_game_either()
        {
            KeyClaims claims = ClaimsOn(Key.J);
            claims.Claim(Key.J);

            Assert.False(claims.Tell(Key.J, keyboardSays: false));
            Assert.False(claims.Tell(Key.W, keyboardSays: false));
        }

        [Fact]
        public void A_claimed_press_is_kept_from_the_game_from_the_first_question_to_the_last()
        {
            KeyClaims claims = ClaimsOn(Key.J);
            claims.Claim(Key.J);

            Frame(claims, Key.J);
            Assert.False(GameSeesPress(claims, Key.J));
            Assert.False(GameSeesDown(claims, Key.J));

            claims.Claim(Key.J);
            Frame(claims);
            Assert.False(GameSeesRelease(claims, Key.J));
        }

        [Fact]
        public void A_press_that_nobody_claims_is_the_games()
        {
            KeyClaims claims = ClaimsOn(Key.J);

            Frame(claims, Key.J);
            Assert.True(GameSeesPress(claims, Key.J));
            Assert.True(GameSeesDown(claims, Key.J));

            Frame(claims);
            Assert.True(GameSeesRelease(claims, Key.J));
        }

        [Fact]
        public void A_claim_on_one_key_takes_no_other()
        {
            KeyClaims claims = ClaimsOn(Key.J, Key.K);
            claims.Claim(Key.J);

            Frame(claims, Key.J, Key.K, Key.W);

            Assert.False(GameSeesPress(claims, Key.J));
            Assert.True(GameSeesPress(claims, Key.K));
            Assert.True(GameSeesPress(claims, Key.W));
        }

        /// <summary>The game's list of keys has codes the mod has no name for, the mouse and the controller among them, and one below zero.</summary>
        [Theory]
        [InlineData(-1)]
        [InlineData(56)]
        [InlineData(224)]
        [InlineData(255)]
        [InlineData(256)]
        [InlineData(100000)]
        public void A_key_the_mod_has_no_name_for_is_the_games(int code)
        {
            KeyClaims claims = ClaimsOn(Key.J);

            Assert.True(claims.Tell((Key)code, keyboardSays: true));
            Assert.False(claims.Tell((Key)code, keyboardSays: false));
            Assert.Empty(_sink.Entries);
        }

        [Fact]
        public void A_claim_on_a_key_that_was_not_named_at_the_start_is_nothing()
        {
            KeyClaims claims = ClaimsOn(Key.J);
            claims.Claim(Key.K);

            Frame(claims, Key.K);

            Assert.True(GameSeesPress(claims, Key.K));
            Assert.Empty(_sink.Entries);
        }

        // ---- a press has one owner until the key is up ----

        [Fact]
        public void A_press_that_the_game_saw_stays_the_games_when_the_key_is_claimed_while_it_is_held()
        {
            KeyClaims claims = ClaimsOn(Key.J);
            Frame(claims, Key.J);
            Assert.True(GameSeesPress(claims, Key.J));

            _keyboard.Hold(Key.J);
            for (int frame = 0; frame < 5; frame++)
            {
                claims.Claim(Key.J);
                Frame(claims);
                Assert.True(GameSeesDown(claims, Key.J));
            }

            // The next press is the mod's.
            _keyboard.ReleaseAll();
            claims.Claim(Key.J);
            Frame(claims);
            claims.Claim(Key.J);
            Frame(claims, Key.J);
            Assert.False(GameSeesPress(claims, Key.J));
        }

        [Fact]
        public void A_press_of_the_mods_stays_the_mods_when_the_claim_ends_while_the_key_is_held()
        {
            KeyClaims claims = ClaimsOn(Key.J);
            claims.Claim(Key.J);
            Frame(claims, Key.J);
            Assert.False(GameSeesPress(claims, Key.J));

            // Nobody renews the claim any more, and the key stays down.
            _keyboard.Hold(Key.J);
            for (int frame = 0; frame < 3 * KeyClaims.FramesAClaimHolds; frame++)
            {
                Frame(claims);
                Assert.False(GameSeesDown(claims, Key.J));
            }

            // Once it is up, the next press is the game's.
            _keyboard.ReleaseAll();
            Frame(claims);
            Frame(claims, Key.J);
            Assert.True(GameSeesPress(claims, Key.J));
        }

        [Fact]
        public void The_frame_in_which_the_key_comes_up_belongs_to_the_press()
        {
            KeyClaims claims = ClaimsOn(Key.J);
            claims.Claim(Key.J);
            Frame(claims, Key.J);
            Assert.False(GameSeesDown(claims, Key.J));

            for (int frame = 0; frame < 2 * KeyClaims.FramesAClaimHolds; frame++)
            {
                _keyboard.Hold(Key.J);
                Frame(claims);
            }

            // It comes up long after the claim has lapsed: the game, which saw no press, sees no release.
            _keyboard.ReleaseAll();
            _keyboard.Press(Key.J);
            _keyboard.Press();
            claims.NextFrame();
            Assert.False(GameSeesRelease(claims, Key.J));
        }

        /// <summary>
        /// A hand that taps twice can leave a frame between the release and the next press, or
        /// none (round 158). Shift plus Tab is the mod's here and Tab alone the game's, so a
        /// second press that went by the first would be nobody's, or act twice.
        /// </summary>
        [Theory]
        [InlineData(true, 0)]
        [InlineData(true, 1)]
        [InlineData(false, 0)]
        [InlineData(false, 1)]
        public void A_key_that_goes_down_again_right_after_it_came_up_is_a_press_of_its_own(bool isTheModsFirst, int framesBetween)
        {
            KeyClaims claims = ClaimsOn(KeyChord.Shift(Key.Tab));
            void Next(params Key[] pressed)
            {
                claims.Claim(KeyChord.Shift(Key.Tab));
                Frame(claims, pressed);
            }

            void TapAndHoldTo(bool isTheMods)
            {
                if (isTheMods)
                {
                    _keyboard.Hold(Key.LeftShift);
                }

                Next(Key.Tab);
                Assert.Equal(!isTheMods, GameSeesPress(claims, Key.Tab));
                Assert.Equal(isTheMods, claims.Keep(Key.Tab));

                // The frame in which it comes up is still the same press.
                if (isTheMods)
                {
                    _keyboard.LetGo(Key.LeftShift);
                }

                Next();
                Assert.Equal(!isTheMods, GameSeesRelease(claims, Key.Tab));
            }

            TapAndHoldTo(isTheModsFirst);
            for (int frame = 0; frame < framesBetween; frame++)
            {
                Next();
            }

            TapAndHoldTo(!isTheModsFirst);
        }

        /// <summary>
        /// Up and down again within one frame, as a hand can be faster than a frame that took
        /// long. That frame belongs to the press that ends in it. So the one that begins in it
        /// has its owner from there, or the game would see it go down and never come up. By then
        /// the claims would give the key to the other of the two, and they do not decide.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_key_that_goes_down_again_in_the_frame_it_came_up_in_keeps_its_owner(bool isTheMods)
        {
            var keyboard = new OneKey();
            var claims = new KeyClaims(keyboard, new KeyChord[] { Key.J }, new LogService(_sink));
            if (isTheMods)
            {
                claims.Claim(Key.J);
            }

            AFrame(wentDown: true);
            HeldUntilTheClaimsSayOtherwise();
            AFrame(wentDown: true, cameUp: true);
            HeldUntilTheClaimsSayOtherwise();

            void AFrame(bool wentDown = false, bool cameUp = false)
            {
                keyboard.Is(down: true, wentDown, cameUp);
                claims.NextFrame();
                Assert.Equal(!isTheMods, claims.Tell(Key.J, keyboardSays: true));
            }

            void HeldUntilTheClaimsSayOtherwise()
            {
                for (int frame = 0; frame < 3 * KeyClaims.FramesAClaimHolds; frame++)
                {
                    if (!isTheMods)
                    {
                        claims.Claim(Key.J);
                    }

                    AFrame();
                }
            }
        }

        // ---- a claim lapses by itself ----

        [Fact]
        public void A_claim_that_is_renewed_in_every_frame_holds()
        {
            KeyClaims claims = ClaimsOn(Key.J);
            for (int frame = 0; frame < 50; frame++)
            {
                claims.Claim(Key.J);
                Frame(claims);
            }

            Frame(claims, Key.J);
            Assert.False(GameSeesPress(claims, Key.J));
        }

        [Fact]
        public void A_claim_that_nobody_renews_is_over_after_a_few_frames()
        {
            for (int silent = 0; silent < 8; silent++)
            {
                KeyClaims claims = ClaimsOn(Key.J);
                claims.Claim(Key.J);
                for (int frame = 0; frame < silent; frame++)
                {
                    Frame(claims);
                }

                _keyboard.Press(Key.J);
                Assert.Equal(silent > KeyClaims.FramesAClaimHolds, GameSeesPress(claims, Key.J));
            }

            Assert.InRange(KeyClaims.FramesAClaimHolds, 2, 5);
        }

        // ---- what is held with it ----

        [Fact]
        public void A_claim_with_Ctrl_takes_the_press_only_while_Ctrl_is_held()
        {
            KeyClaims claims = ClaimsOn(KeyChord.Ctrl(Key.Minus));
            claims.Claim(KeyChord.Ctrl(Key.Minus));
            Frame(claims, Key.Minus);
            Assert.True(GameSeesPress(claims, Key.Minus));

            foreach (Key control in new[] { Key.LeftControl, Key.RightControl })
            {
                _keyboard.ReleaseAll();
                Frame(claims);
                claims.Claim(KeyChord.Ctrl(Key.Minus));
                _keyboard.Hold(control);
                Frame(claims, Key.Minus);
                Assert.False(GameSeesPress(claims, Key.Minus));
            }
        }

        [Fact]
        public void A_Ctrl_that_is_let_go_before_its_key_leaves_no_half_key_with_the_game()
        {
            KeyClaims claims = ClaimsOn(KeyChord.Ctrl(Key.Minus));
            claims.Claim(KeyChord.Ctrl(Key.Minus));
            _keyboard.Hold(Key.LeftControl);
            Frame(claims, Key.Minus);
            Assert.False(GameSeesDown(claims, Key.Minus));

            _keyboard.ReleaseAll();
            _keyboard.Hold(Key.Minus);
            claims.Claim(KeyChord.Ctrl(Key.Minus));
            Frame(claims);
            Assert.False(GameSeesDown(claims, Key.Minus));
        }

        [Fact]
        public void A_key_by_itself_is_claimed_whatever_is_held_with_it()
        {
            // The game's own keys take no notice of Shift and Ctrl: Shift plus J opens its journal as J does.
            foreach (Key held in new[] { Key.LeftShift, Key.RightShift, Key.LeftControl, Key.RightControl })
            {
                _keyboard.ReleaseAll();
                KeyClaims claims = ClaimsOn(Key.J);
                claims.Claim(Key.J);
                _keyboard.Hold(held);
                Frame(claims, Key.J);

                Assert.False(GameSeesPress(claims, Key.J));
                Assert.True(GameSeesDown(claims, held));
            }
        }

        [Fact]
        public void Two_claims_on_one_key_each_have_their_own_time()
        {
            KeyClaims claims = ClaimsOn(KeyChord.Ctrl(Key.M), KeyChord.Shift(Key.M));
            claims.Claim(KeyChord.Shift(Key.M));

            _keyboard.Hold(Key.LeftControl);
            Frame(claims, Key.M);
            Assert.True(GameSeesPress(claims, Key.M));

            _keyboard.ReleaseAll();
            Frame(claims);
            claims.Claim(KeyChord.Shift(Key.M));
            _keyboard.Hold(Key.LeftShift);
            Frame(claims, Key.M);
            Assert.False(GameSeesPress(claims, Key.M));
        }

        // ---- a press the mod acts on alone (round 158) ----

        /// <summary>
        /// In a menu that waits Shift plus Tab turns to the map, and Tab alone is the game's: it
        /// leaves the menu. A Shift that comes after the Tab changes nothing.
        /// </summary>
        [Fact]
        public void A_key_claimed_with_Shift_that_goes_down_alone_is_the_games_and_not_the_mods_to_act_on()
        {
            KeyClaims claims = ClaimsOn(KeyChord.Shift(Key.Tab));
            claims.Claim(KeyChord.Shift(Key.Tab));
            Frame(claims, Key.Tab);
            Assert.True(GameSeesPress(claims, Key.Tab));
            Assert.False(claims.Keep(Key.Tab));

            _keyboard.Hold(Key.Tab, Key.LeftShift);
            for (int frame = 0; frame < 5; frame++)
            {
                claims.Claim(KeyChord.Shift(Key.Tab));
                Frame(claims);
                Assert.True(GameSeesDown(claims, Key.Tab));
                Assert.False(claims.Keep(Key.Tab));
            }

            Assert.Empty(claims.TakeTally().Kept);
        }

        [Theory]
        [InlineData(Key.LeftShift)]
        [InlineData(Key.RightShift)]
        public void With_Shift_held_it_is_the_mods_until_the_key_is_up_whichever_of_the_two_comes_up_first(Key shift)
        {
            KeyClaims claims = ClaimsOn(KeyChord.Shift(Key.Tab));
            claims.Claim(KeyChord.Shift(Key.Tab));
            _keyboard.Hold(shift);
            Frame(claims, Key.Tab);
            Assert.False(GameSeesPress(claims, Key.Tab));
            Assert.True(claims.Keep(Key.Tab));
            Assert.True(GameSeesDown(claims, shift));

            // Shift is let go first, and nobody claims the key any more.
            _keyboard.ReleaseAll();
            _keyboard.Hold(Key.Tab);
            for (int frame = 0; frame < 3 * KeyClaims.FramesAClaimHolds; frame++)
            {
                Frame(claims);
                Assert.False(GameSeesDown(claims, Key.Tab));
            }

            _keyboard.LetGo(Key.Tab);
            Frame(claims);
            Assert.False(GameSeesRelease(claims, Key.Tab));

            // Up, and the next Tab is the game's.
            Frame(claims);
            Frame(claims, Key.Tab);
            Assert.True(GameSeesPress(claims, Key.Tab));
        }

        /// <summary>The game reads some keys before the mod's turn in a frame. What it saw before the first claim it has acted on.</summary>
        [Fact]
        public void A_press_that_the_game_saw_before_the_claim_is_not_the_mods_to_act_on()
        {
            KeyClaims claims = ClaimsOn(KeyChord.Shift(Key.Tab));
            _keyboard.Hold(Key.LeftShift);
            Frame(claims, Key.Tab);
            Assert.True(GameSeesPress(claims, Key.Tab));

            claims.Claim(KeyChord.Shift(Key.Tab));
            Assert.False(claims.Keep(Key.Tab));
            Assert.True(GameSeesDown(claims, Key.Tab));
        }

        /// <summary>And some keys it reads after the mod's turn, or a frame later, when Shift is up again.</summary>
        [Fact]
        public void A_press_the_mod_acts_on_before_the_game_asks_is_the_mods_whatever_is_held_by_then()
        {
            KeyClaims claims = ClaimsOn(KeyChord.Shift(Key.Tab));
            claims.Claim(KeyChord.Shift(Key.Tab));
            _keyboard.Hold(Key.LeftShift);
            Frame(claims, Key.Tab);
            Assert.True(claims.Keep(Key.Tab));

            _keyboard.ReleaseAll();
            _keyboard.Hold(Key.Tab);
            Frame(claims);

            Assert.False(GameSeesDown(claims, Key.Tab));
            Assert.Equal((Key.Tab, 1), Assert.Single(claims.TakeTally().Kept));
        }

        [Fact]
        public void Where_nothing_can_be_kept_from_the_game_no_press_is_the_mods_to_act_on()
        {
            // A key that no claim was named for.
            KeyClaims claims = ClaimsOn(Key.J);
            Frame(claims, Key.Tab);
            Assert.False(claims.Keep(Key.Tab));

            // A fault in the filter: whether Shift is held cannot be read.
            var broken = new KeyClaims(new FakeBrokenKeyboard(), new[] { KeyChord.Shift(Key.Tab) }, new LogService(_sink));
            broken.Claim(KeyChord.Shift(Key.Tab));
            Assert.True(broken.Tell(Key.Tab, keyboardSays: true));
            Assert.True(broken.IsBroken);
            broken.Claim(KeyChord.Shift(Key.Tab));
            Assert.False(broken.Keep(Key.Tab));
            Assert.Single(_sink.Entries);
        }

        // ---- the keys that are never taken ----

        [Theory]
        [InlineData(Key.Escape)]
        [InlineData(Key.LeftShift)]
        [InlineData(Key.RightShift)]
        [InlineData(Key.LeftControl)]
        [InlineData(Key.RightControl)]
        [InlineData(Key.LeftAlt)]
        [InlineData(Key.RightAlt)]
        [InlineData(Key.F11)]
        public void The_way_out_the_modifiers_and_the_way_to_the_options_are_never_taken(Key key)
        {
            // A chord on such a key is left out, and the log says so. It never stops the mod:
            // a key a player chose comes this way too (round 153).
            KeyClaims claims = ClaimsOn(Key.J, key, KeyChord.CtrlShift(key));
            claims.Claim(key);
            claims.Claim(KeyChord.CtrlShift(key));
            claims.Claim(Key.J);
            Frame(claims, key, Key.J, Key.LeftControl, Key.LeftShift);

            Assert.True(GameSeesPress(claims, key));
            Assert.False(GameSeesPress(claims, Key.J));
            (LogLevel level, string message) = Assert.Single(_sink.Entries);
            Assert.Equal(LogLevel.Warning, level);
            Assert.Contains(key.ToString(), message);
        }

        [Fact]
        public void Claims_made_anew_keep_the_owner_of_a_press_that_goes_on()
        {
            // The keys a player chose come in at once (round 153). A press that is held then
            // keeps its owner until it is up, as with a mode that changes.
            KeyClaims claims = ClaimsOn(Key.J);
            claims.Claim(Key.J);
            Frame(claims, Key.J);
            Assert.False(GameSeesPress(claims, Key.J));

            claims.Reset(new KeyChord[] { Key.K });
            _keyboard.Hold(Key.J);
            Frame(claims);
            Assert.False(GameSeesDown(claims, Key.J));

            claims.Claim(Key.K);
            _keyboard.LetGo(Key.J);
            Frame(claims, Key.K);
            Assert.False(GameSeesPress(claims, Key.K));
            Assert.False(GameSeesRelease(claims, Key.J));

            // J is up, and nobody claims it any more: its next press is the game's.
            Frame(claims);
            Frame(claims, Key.J);
            Assert.True(GameSeesPress(claims, Key.J));
        }

        [Fact]
        public void Claims_made_anew_let_go_of_a_key_they_no_longer_name()
        {
            // A key that the new claims leave out is the game's at once, also while a claim
            // made on it before would still hold. Kept, such a key would also be counted by
            // nobody, and a press the mod took would stay the mod's for good.
            KeyClaims claims = ClaimsOn(Key.J);
            claims.Claim(Key.J);

            claims.Reset(new KeyChord[] { Key.K });
            Frame(claims, Key.J);

            Assert.True(GameSeesPress(claims, Key.J));
            Assert.True(GameSeesDown(claims, Key.J));
        }

        [Fact]
        public void Claims_made_anew_leave_out_a_key_that_is_never_taken_and_log_it_once()
        {
            KeyClaims claims = ClaimsOn(Key.J);
            claims.Reset(new KeyChord[] { Key.Escape, Key.K });
            claims.Reset(new KeyChord[] { Key.Escape, Key.K });
            claims.Claim(Key.Escape);
            claims.Claim(Key.K);
            Frame(claims, Key.Escape, Key.K);

            Assert.True(GameSeesPress(claims, Key.Escape));
            Assert.False(GameSeesPress(claims, Key.K));
            Assert.Single(_sink.Entries);
        }

        // ---- what it reads itself ----

        [Fact]
        public void It_reads_no_key_itself_but_the_claimed_ones_that_are_down()
        {
            // The keyboard is asked by the game; what is asked beyond that is what the filter costs.
            KeyClaims claims = ClaimsOn(Key.J, KeyChord.Ctrl(Key.Minus));
            claims.Claim(Key.J);
            claims.Claim(KeyChord.Ctrl(Key.Minus));
            claims.NextFrame();
            Assert.True(claims.Tell(Key.W, keyboardSays: true));
            Assert.False(claims.Tell(Key.J, keyboardSays: false));
            claims.NextFrame();
            Assert.Empty(_keyboard.AskedFor);

            // A press of J: no Ctrl is looked at for it, and afterwards whether it is up again.
            _keyboard.Press(Key.J);
            Assert.False(claims.Tell(Key.J, keyboardSays: true));
            Assert.Empty(_keyboard.AskedFor);
            claims.NextFrame();
            Assert.Equal(new[] { Key.J }, _keyboard.AskedFor);

            // Up again, and nothing is asked any more.
            _keyboard.ReleaseAll();
            claims.NextFrame();
            _keyboard.AskedFor.Clear();
            claims.NextFrame();
            Assert.Empty(_keyboard.AskedFor);
        }

        // ---- a fault ----

        [Fact]
        public void A_fault_lets_everything_through_from_then_on_and_is_logged_once()
        {
            var claims = new KeyClaims(new FakeBrokenKeyboard(), new KeyChord[] { Key.J, KeyChord.Ctrl(Key.Minus) }, new LogService(_sink));
            claims.Claim(Key.J);
            Assert.False(claims.Tell(Key.J, keyboardSays: true));
            Assert.False(claims.IsBroken);

            // The frame's own look at J fails.
            claims.NextFrame();

            Assert.True(claims.IsBroken);
            claims.Claim(Key.J);
            Assert.True(claims.Tell(Key.J, keyboardSays: true));
            Assert.False(claims.Tell(Key.J, keyboardSays: false));
            claims.NextFrame();
            Assert.StartsWith(
                "The filter in front of the game's keys failed. From now on it keeps nothing from the game, and every key acts as it does without it.",
                Assert.Single(_sink.Entries).Message);
            Assert.Contains(FakeBrokenKeyboard.Fault, _sink.Entries[0].Message);
            Assert.Equal(LogLevel.Error, _sink.Entries[0].Level);
        }

        [Fact]
        public void A_fault_in_a_question_of_the_games_answers_that_question_as_the_keyboard_does()
        {
            var claims = new KeyClaims(new FakeBrokenKeyboard(), new[] { KeyChord.Ctrl(Key.Minus) }, new LogService(_sink));
            claims.Claim(KeyChord.Ctrl(Key.Minus));

            // Whether Ctrl is held cannot be read.
            Assert.True(claims.Tell(Key.Minus, keyboardSays: true));
            Assert.True(claims.IsBroken);
        }

        // ---- what is counted ----

        [Fact]
        public void It_counts_the_frames_the_games_questions_and_the_presses_it_kept()
        {
            KeyClaims claims = ClaimsOn(Key.J, Key.K);

            // Three frames with two, five and one question.
            foreach (int questions in new[] { 2, 5, 1 })
            {
                for (int question = 0; question < questions; question++)
                {
                    claims.Tell(Key.W, keyboardSays: question == 0);
                }

                claims.NextFrame();
            }

            // Two presses of J and one of K, each asked about more than once.
            foreach (Key key in new[] { Key.J, Key.K, Key.J })
            {
                claims.Claim(key);
                _keyboard.Press(key);
                Assert.False(GameSeesPress(claims, key));
                Assert.False(GameSeesDown(claims, key));
                claims.NextFrame();
                _keyboard.ReleaseAll();
                claims.NextFrame();
            }

            KeyTally tally = claims.TakeTally();
            Assert.Equal(9, tally.Frames);
            Assert.Equal(14, tally.Questions);
            Assert.Equal(5, tally.MostInAFrame);
            Assert.Equal(new[] { (Key.J, 2), (Key.K, 1) }, tally.Kept);

            // Taken, it begins anew.
            KeyTally next = claims.TakeTally();
            Assert.Equal(0, next.Frames);
            Assert.Equal(0, next.Questions);
            Assert.Equal(0, next.MostInAFrame);
            Assert.Empty(next.Kept);
        }

        [Fact]
        public void Every_frame_is_counted_for_whoever_watches_whether_the_game_still_asks()
        {
            KeyClaims claims = ClaimsOn(Key.J);
            long before = claims.Frames;

            claims.NextFrame();
            claims.NextFrame();

            Assert.Equal(before + 2, claims.Frames);
            claims.TakeTally();
            Assert.Equal(before + 2, claims.Frames);
        }

        /// <summary>A keyboard of one key that says what a test wrote down for this frame: it can come up and go down again within one.</summary>
        private sealed class OneKey : IInputSource
        {
            private bool _isDown;
            private bool _wentDown;
            private bool _cameUp;

            public IReadOnlyList<Key> Keyboard => new[] { Key.J };

            internal void Is(bool down, bool wentDown = false, bool cameUp = false)
            {
                _isDown = down;
                _wentDown = wentDown;
                _cameUp = cameUp;
            }

            public bool IsKeyPressed(Key key) => _wentDown;

            public bool IsKeyDown(Key key) => _isDown;

            public bool IsKeyReleased(Key key) => _cameUp;
        }
    }
}

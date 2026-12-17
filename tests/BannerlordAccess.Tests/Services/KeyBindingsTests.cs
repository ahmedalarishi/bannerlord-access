using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The keys each action has now (round 146): so far those it starts with, and for each the
    /// chords that go before it, worked out once.
    /// </summary>
    public class KeyBindingsTests
    {
        private static KeyAction An(KeyPlace place, string id, params KeyChord[] keys) =>
            new KeyAction(place, id, "a sample", "A sample.", KeyOwner.Mod, KeyReads.WentDown, keys);

        /// <summary>The chords of an action with those that go before each: "M, after Shift+M".</summary>
        private static IEnumerable<string> Of(KeyBindings bindings, KeyAction action) =>
            bindings.Of(action).Select(bound => bound.Chord + string.Concat(bound.Rivals.Select(rival => ", after " + rival)));

        [Fact]
        public void Every_action_has_the_chords_it_starts_with_in_their_order()
        {
            var bindings = new KeyBindings(KeyActions.All);

            Assert.All(KeyActions.All, action => Assert.Equal(
                action.Defaults.Select(chord => chord.ToString()), bindings.Of(action).Select(bound => bound.Chord.ToString())));
        }

        [Fact]
        public void A_chord_stands_after_those_of_other_actions_on_its_key_with_more_held()
        {
            KeyAction alone = An(KeyPlace.Scene, "Alone", Key.M, Key.N);
            KeyAction shift = An(KeyPlace.Scene, "Shift", KeyChord.Shift(Key.M));
            KeyAction ctrl = An(KeyPlace.Scene, "Ctrl", KeyChord.Ctrl(Key.M));
            KeyAction both = An(KeyPlace.Scene, "Both", KeyChord.CtrlShift(Key.M), Key.B);
            var bindings = new KeyBindings(new[] { alone, shift, ctrl, both });

            Assert.Equal(new[] { "M, after Shift+M, after Ctrl+M, after Ctrl+Shift+M", "N" }, Of(bindings, alone));
            Assert.Equal(new[] { "Shift+M, after Ctrl+M, after Ctrl+Shift+M" }, Of(bindings, shift));
            Assert.Equal(new[] { "Ctrl+M, after Ctrl+Shift+M" }, Of(bindings, ctrl));
            Assert.Equal(new[] { "Ctrl+Shift+M", "B" }, Of(bindings, both));
        }

        [Fact]
        public void Only_where_both_can_be_live_does_one_go_before_the_other()
        {
            KeyAction screen = An(KeyPlace.Screen, "One", Key.Enter);
            KeyAction smithy = An(KeyPlace.Smithy, "Two", KeyChord.Shift(Key.Enter));
            KeyAction anywhere = An(KeyPlace.Anywhere, "Three", KeyChord.Ctrl(Key.Enter));
            KeyAction scene = An(KeyPlace.Scene, "Four", KeyChord.CtrlShift(Key.Enter), Key.Enter);
            var bindings = new KeyBindings(new[] { screen, smithy, anywhere, scene });

            // Also in the smithy's own place, which lies within the screens'.
            Assert.Equal(new[] { "Enter, after Shift+Enter, after Ctrl+Enter" }, Of(bindings, screen));
            Assert.Equal(new[] { "Shift+Enter, after Ctrl+Enter" }, Of(bindings, smithy));

            // A scene and a screen never are.
            Assert.Equal(new[] { "Ctrl+Shift+Enter", "Enter, after Ctrl+Enter" }, Of(bindings, scene));
        }

        /// <summary>One action may have a key alone and with Shift: both do the same, and neither keeps the other from it.</summary>
        [Fact]
        public void The_chords_of_one_action_do_not_go_before_each_other()
        {
            KeyAction both = An(KeyPlace.Scene, "Both", Key.M, KeyChord.Shift(Key.M));

            Assert.Equal(new[] { "M", "Shift+M" }, Of(new KeyBindings(new[] { both }), both));
        }

        /// <summary>For the claims (KeyClaims), which watch these keys and no other.</summary>
        [Fact]
        public void The_chords_that_name_a_mode_are_known_whichever_action_has_them()
        {
            KeyAction swing = An(KeyPlace.Scene, "Swing", KeyChord.OnlyIn(KeyMode.Combat, Key.J), Key.Numpad7);
            KeyAction walk = An(KeyPlace.Scene, "Walk", Key.W);
            KeyAction mode = An(KeyPlace.Scene, "Mode", KeyChord.TakenIn(KeyMode.Always, KeyChord.Ctrl(Key.N)));

            Assert.Equal(new[] { "J", "Ctrl+N" }, new KeyBindings(new[] { swing, walk, mode }).OfAMode.Select(chord => chord.ToString()));
        }

        [Fact]
        public void An_action_that_the_bindings_were_not_made_for_is_refused()
        {
            var bindings = new KeyBindings(new[] { An(KeyPlace.Scene, "One", Key.M) });

            Assert.Throws<KeyNotFoundException>(() => bindings.Of(An(KeyPlace.Scene, "Two", Key.N)));
        }
    }
}

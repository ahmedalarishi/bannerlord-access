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
    /// The keys each action has now: those it starts with (round 146), or those a player chose in
    /// their place (round 153), and for each the chords that go before it, worked out once.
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

        // ---- the keys a player chose (round 153) ----

        private static KeySlot Slot(KeyAction action, int index = 0) => action.Slots[index];

        [Fact]
        public void A_chosen_key_takes_its_slots_place_and_is_the_mods_alone_where_the_action_works()
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(Slot(SceneActions.NextTarget), Key.K));

            KeyChord chord = Assert.Single(bindings.Of(SceneActions.NextTarget)).Chord;
            Assert.Equal("K", chord.ToString());
            Assert.Equal(KeyMode.Always, chord.Mode);
            Assert.False(chord.RestsOutsideItsMode);
            Assert.True(chord.IsChosen);
            Assert.Contains(bindings.OfAMode, each => each.Key == Key.K && each.IsChosen);
            Assert.Equal(new[] { "K" }, bindings.Of(Slot(SceneActions.NextTarget)).Select(each => each.ToString()));
        }

        [Fact]
        public void A_slot_chosen_to_have_no_key_has_none_and_its_default_comes_back_without_a_choice()
        {
            var bindings = new KeyBindings(KeyActions.All);
            KeyChoices none = KeyChoices.None.WithNoKey(Slot(SceneActions.TurnToPath));
            bindings.Choose(none);
            Assert.Empty(bindings.Of(SceneActions.TurnToPath));
            Assert.Empty(bindings.Of(Slot(SceneActions.TurnToPath)));

            bindings.Choose(none.Without(Slot(SceneActions.TurnToPath)));
            Assert.Equal(new[] { "M" }, bindings.Of(SceneActions.TurnToPath).Select(bound => bound.Chord.ToString()));
        }

        [Fact]
        public void A_key_chosen_for_a_letter_of_the_fight_acts_in_the_combat_mode_only_and_the_numpad_stays()
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(Slot(SceneActions.SwingLeft), Key.U));

            KeyChord[] chords = bindings.Of(SceneActions.SwingLeft).Select(bound => bound.Chord).ToArray();
            Assert.Equal(new[] { "U", "Numpad7" }, chords.Select(each => each.ToString()));
            Assert.Equal(KeyMode.Combat, chords[0].Mode);
            Assert.True(chords[0].RestsOutsideItsMode);
            Assert.Null(chords[1].Mode);
        }

        [Fact]
        public void The_smithys_one_row_gives_up_both_its_keys_for_the_one_chosen_and_an_exact_key_stays_exact()
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None
                .With(Slot(SmithyActions.MainRow), KeyChord.Ctrl(Key.F))
                .With(Slot(AnywhereActions.SoundCheck), Key.F10));

            Assert.Equal(new[] { "Ctrl+F" }, bindings.Of(SmithyActions.MainRow).Select(bound => bound.Chord.ToString()));
            Assert.True(Assert.Single(bindings.Of(AnywhereActions.SoundCheck)).Chord.IsExact);
            Assert.False(Assert.Single(bindings.Of(SmithyActions.MainRow)).Chord.IsExact);
        }

        [Fact]
        public void The_chords_that_go_before_are_those_of_now()
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(Slot(SceneActions.TurnToTarget), KeyChord.Shift(Key.M)));

            Assert.Equal(new[] { "M, after Ctrl+M, after Shift+M" }, Of(bindings, SceneActions.TurnToPath));
        }

        /// <summary>
        /// The game's key gives way to a key a player chose (round 153): the mod has that press
        /// for itself, so the game does not act on it, and the mod does not say what the game did.
        /// A key chosen for the combat mode takes it there only.
        /// </summary>
        [Fact]
        public void A_key_of_the_games_gives_way_to_a_chosen_key_wherever_that_key_acts()
        {
            var input = new FakeInputSource();
            var bindings = new KeyBindings(KeyActions.All);
            var modes = new KeyModes { Use = KeyModeUse.InUse };
            var reader = new KeyReader(input, bindings, modes);
            bindings.Choose(KeyChoices.None
                .With(Slot(SceneActions.NextTarget), Key.G)
                .With(Slot(SceneActions.SwingLeft), Key.X)
                .With(Slot(MapActions.Travel), Key.F));

            input.Press(Key.G);
            Assert.True(reader.WentDown(SceneActions.NextTarget));
            Assert.False(reader.WentDown(SceneActions.Drop));

            // The map is not a scene: the game's F stays where it was.
            input.Press(Key.F);
            Assert.True(reader.WentDown(SceneActions.Interact));

            input.Press(Key.X);
            Assert.True(reader.WentDown(SceneActions.WeaponMode));
            modes.Set(KeyMode.Combat, true);
            input.Press(Key.X);
            Assert.True(reader.WentDown(SceneActions.SwingLeft));
            Assert.False(reader.WentDown(SceneActions.WeaponMode));

            // With Ctrl, the chosen key leaves the plain one to the game.
            bindings.Choose(KeyChoices.None.With(Slot(SceneActions.NextTarget), KeyChord.Ctrl(Key.G)));
            input.Press(Key.G);
            Assert.True(reader.WentDown(SceneActions.Drop));
            input.Hold(Key.LeftControl);
            input.Press(Key.G);
            Assert.False(reader.WentDown(SceneActions.Drop));
            Assert.True(reader.WentDown(SceneActions.NextTarget));
        }

        [Fact]
        public void A_reader_made_before_a_choice_asks_the_keys_of_now_and_who_listens_hears_of_it()
        {
            var input = new FakeInputSource();
            var bindings = new KeyBindings(KeyActions.All);
            var reader = new KeyReader(input, bindings);
            int heard = 0;
            bindings.Changed += () => heard++;

            bindings.Choose(KeyChoices.None.With(Slot(SceneActions.NextTarget), Key.K));
            input.Press(Key.K);
            Assert.True(reader.WentDown(SceneActions.NextTarget));
            input.Press(Key.CloseBraces);
            Assert.False(reader.WentDown(SceneActions.NextTarget));
            Assert.Equal(1, heard);
            Assert.Equal(KeyChoices.None.With(Slot(SceneActions.NextTarget), Key.K).Count, bindings.Choices.Count);
        }

        /// <summary>
        /// A key of the game's is on the key the game binds to it now (round 153): a player can
        /// move one in the game's options, and the mod says what came of the key they have. It
        /// is asked at every question, never kept.
        /// </summary>
        [Fact]
        public void A_key_of_the_games_is_the_one_the_game_binds_now_asked_at_every_question()
        {
            var game = new FakeGameKeyBindings();
            game.Keys[GameKeyId.DropWeapon] = Key.H;
            var bindings = new KeyBindings(KeyActions.All, game);
            var input = new FakeInputSource();
            var reader = new KeyReader(input, bindings);

            input.Press(Key.H);
            Assert.True(reader.WentDown(SceneActions.Drop));
            input.Press(Key.G);
            Assert.False(reader.WentDown(SceneActions.Drop));

            game.Keys[GameKeyId.DropWeapon] = Key.G;
            Assert.True(reader.WentDown(SceneActions.Drop));
            Assert.Equal(new[] { "G" }, bindings.Of(SceneActions.Drop).Select(bound => bound.Chord.ToString()));
        }

        [Fact]
        public void A_key_of_the_games_that_the_game_binds_to_nothing_is_no_key_and_one_it_cannot_read_stays_as_it_starts()
        {
            var game = new FakeGameKeyBindings();
            game.Keys[GameKeyId.Crouch] = null;
            var bindings = new KeyBindings(KeyActions.All, game);

            Assert.Equal(new[] { "CapsLock" }, bindings.Of(SceneActions.Stance).Select(bound => bound.Chord.ToString()));
            Assert.Equal(new[] { "X", "U" }, bindings.Of(SceneActions.WeaponMode).Select(bound => bound.Chord.ToString()));
        }

        /// <summary>
        /// The game moves its Drop onto K: the mod hears K as the game's Drop. Once a player
        /// chooses K for the next target, the press is the mod's, and the mod does not say what
        /// the game did, as with G taken (round 153).
        /// </summary>
        [Fact]
        public void A_key_the_game_moves_onto_a_chosen_key_gives_way_to_it()
        {
            var game = new FakeGameKeyBindings();
            var bindings = new KeyBindings(KeyActions.All, game);
            var input = new FakeInputSource();
            var reader = new KeyReader(input, bindings, new KeyModes { Use = KeyModeUse.InUse });

            game.Keys[GameKeyId.DropWeapon] = Key.K;
            input.Press(Key.K);
            Assert.True(reader.WentDown(SceneActions.Drop));

            bindings.Choose(KeyChoices.None.With(SceneActions.NextTarget.Slots[0], Key.K));
            Assert.True(reader.WentDown(SceneActions.NextTarget));
            Assert.False(reader.WentDown(SceneActions.Drop));
        }

        [Fact]
        public void An_action_that_the_bindings_were_not_made_for_is_refused()
        {
            var bindings = new KeyBindings(new[] { An(KeyPlace.Scene, "One", Key.M) });

            Assert.Throws<KeyNotFoundException>(() => bindings.Of(An(KeyPlace.Scene, "Two", Key.N)));
        }
    }
}

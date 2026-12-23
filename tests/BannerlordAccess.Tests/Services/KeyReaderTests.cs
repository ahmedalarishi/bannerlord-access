using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The one way a key table asks for a key (round 146): whether an action's keys went down,
    /// came up or are held, with the rule for modifiers. What each action of the mod's does
    /// with it is held by the key tables' own tests.
    /// </summary>
    public class KeyReaderTests
    {
        private const KeyReads AnyWay = KeyReads.WentDown | KeyReads.CameUp | KeyReads.Held;

        private readonly FakeInputSource _input = new FakeInputSource();

        private static KeyAction An(string id, KeyReads reads, params KeyChord[] keys) => An(KeyPlace.Scene, id, reads, keys);

        private static KeyAction An(KeyPlace place, string id, KeyReads reads, params KeyChord[] keys) =>
            new KeyAction(place, id, "a sample", "A sample.", KeyOwner.Mod, reads, keys);

        private KeyReader Reader(params KeyAction[] actions) => new KeyReader(_input, new KeyBindings(actions));

        [Fact]
        public void An_action_went_down_in_the_frame_in_which_one_of_its_keys_did()
        {
            KeyAction swing = An("Swing", AnyWay, Key.J, Key.Numpad7);
            KeyReader keys = Reader(swing);

            Assert.False(keys.WentDown(swing));
            Assert.Equal(-1, keys.WhichWentDown(swing));

            _input.Press(Key.J);
            Assert.True(keys.WentDown(swing));
            Assert.Equal(0, keys.WhichWentDown(swing));

            _input.Press(Key.Numpad7);
            Assert.True(keys.WentDown(swing));
            Assert.Equal(1, keys.WhichWentDown(swing));

            // Held on, it does not go down again.
            _input.Press();
            _input.Hold(Key.J);
            Assert.False(keys.WentDown(swing));
        }

        /// <summary>What is held, and which of the four actions on M goes down with it.</summary>
        [Theory]
        [InlineData("", "Alone")]
        [InlineData("LeftShift", "Shift")]
        [InlineData("RightShift", "Shift")]
        [InlineData("LeftControl", "Ctrl")]
        [InlineData("RightControl", "Ctrl")]
        [InlineData("LeftControl RightShift", "Both")]
        [InlineData("RightControl LeftShift", "Both")]
        public void Of_the_actions_on_one_key_the_one_with_the_most_held_goes_down(string held, string goesDown)
        {
            KeyAction[] actions =
            {
                An("Alone", AnyWay, Key.M),
                An("Shift", AnyWay, KeyChord.Shift(Key.M)),
                An("Ctrl", AnyWay, KeyChord.Ctrl(Key.M)),
                An("Both", AnyWay, KeyChord.CtrlShift(Key.M)),
            };
            KeyReader keys = Reader(actions);

            _input.Hold(held.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(name => (Key)Enum.Parse(typeof(Key), name)).ToArray());
            _input.Press(Key.M);

            Assert.Equal("Scene." + goesDown, Assert.Single(actions, keys.WentDown).Id);
        }

        [Fact]
        public void With_Ctrl_and_Shift_held_and_no_action_for_both_the_one_with_Ctrl_goes_down()
        {
            KeyAction shift = An("Shift", AnyWay, KeyChord.Shift(Key.M));
            KeyAction ctrl = An("Ctrl", AnyWay, KeyChord.Ctrl(Key.M));
            KeyReader keys = Reader(shift, ctrl);

            _input.Hold(Key.LeftControl, Key.LeftShift);
            _input.Press(Key.M);

            Assert.True(keys.WentDown(ctrl));
            Assert.False(keys.WentDown(shift));
        }

        [Fact]
        public void What_is_held_beside_a_key_changes_nothing_where_no_action_has_it()
        {
            KeyAction repeat = An("Repeat", AnyWay, Key.Period);
            KeyReader keys = Reader(repeat, An("Other", AnyWay, KeyChord.Shift(Key.M)));

            _input.Hold(Key.LeftControl, Key.LeftShift);
            _input.Press(Key.Period);

            Assert.True(keys.WentDown(repeat));
        }

        [Fact]
        public void An_exact_chord_goes_down_only_with_nothing_else_held()
        {
            KeyAction check = An("Check", AnyWay, KeyChord.Only(Key.F11));
            KeyReader keys = Reader(check);

            _input.Press(Key.F11);
            Assert.True(keys.WentDown(check));

            foreach (Key modifier in new[] { Key.LeftShift, Key.RightShift, Key.LeftControl, Key.RightControl })
            {
                _input.ReleaseAll();
                _input.Hold(modifier);
                _input.Press(Key.F11);
                Assert.False(keys.WentDown(check));
            }
        }

        /// <summary>A hand lets go of Shift and its letter in either order, so a key that comes up is told whatever is held.</summary>
        [Fact]
        public void An_action_came_up_when_one_of_its_keys_did_whatever_is_held()
        {
            KeyAction options = An("Options", AnyWay, KeyChord.Ctrl(Key.F11), Key.N);
            KeyReader keys = Reader(options, An("Quiz", AnyWay, KeyChord.CtrlShift(Key.F11)));

            foreach (Key key in new[] { Key.F11, Key.N })
            {
                _input.Press(key);
                Assert.False(keys.CameUp(options));
                _input.Press();
                Assert.True(keys.CameUp(options));
                _input.Press();
                Assert.False(keys.CameUp(options));
            }

            _input.Press(Key.F11);
            _input.Press();
            _input.Hold(Key.LeftShift, Key.LeftControl);
            Assert.True(keys.CameUp(options));
        }

        [Fact]
        public void An_action_is_held_as_long_as_one_of_its_keys_is_with_what_belongs_to_it()
        {
            KeyAction level = An("Level", AnyWay, KeyChord.Ctrl(Key.Left), KeyChord.Ctrl(Key.Up));
            KeyAction turn = An("Turn", AnyWay, Key.Left);
            KeyReader keys = Reader(level, turn);

            Assert.False(keys.IsHeld(turn));

            _input.Hold(Key.Left);
            Assert.True(keys.IsHeld(turn));
            Assert.False(keys.IsHeld(level));

            // Two that are held do not keep each other out: an arrow turns, and with Ctrl it
            // is for the table to say what that means.
            _input.Hold(Key.RightControl);
            Assert.True(keys.IsHeld(turn));
            Assert.True(keys.IsHeld(level));

            _input.ReleaseAll();
            _input.Hold(Key.LeftControl, Key.Up);
            Assert.True(keys.IsHeld(level));
            Assert.False(keys.IsHeld(turn));
        }

        /// <summary>
        /// A key of the game's that a player gave to the mod is the mod's alone where the mod can keep
        /// it from the game. The game does nothing with it then, held or not: so it is no walk and no
        /// pan of the game's (round 162).
        /// </summary>
        [Fact]
        public void A_key_of_the_games_that_a_player_gave_to_the_mod_is_not_held_for_the_game()
        {
            var bindings = new KeyBindings(KeyActions.All);
            (KeyReader keys, _, _) = WithModes(bindings);
            _input.Hold(Key.W);
            Assert.True(keys.IsHeld(MapActions.MoveTheCamera));

            bindings.Choose(KeyChoices.None.With(MapActions.NextDestination.Slots[0], Key.W));
            Assert.False(keys.IsHeld(MapActions.MoveTheCamera));
            _input.ReleaseAll();
            _input.Hold(Key.A);
            Assert.True(keys.IsHeld(MapActions.MoveTheCamera));

            // With Ctrl, the chosen key leaves the plain one to the game.
            bindings.Choose(KeyChoices.None.With(MapActions.NextDestination.Slots[0], KeyChord.Ctrl(Key.W)));
            _input.ReleaseAll();
            _input.Hold(Key.W);
            Assert.True(keys.IsHeld(MapActions.MoveTheCamera));
            _input.Hold(Key.LeftControl);
            Assert.False(keys.IsHeld(MapActions.MoveTheCamera));
        }

        [Fact]
        public void The_reader_says_what_is_held_and_when_Ctrl_goes_down()
        {
            KeyReader keys = Reader();
            Assert.Equal(KeyModifiers.None, keys.Modifiers);
            Assert.False(keys.CtrlWentDown);

            _input.Press(Key.RightControl);
            Assert.Equal(KeyModifiers.Ctrl, keys.Modifiers);
            Assert.True(keys.CtrlWentDown);

            _input.Press();
            _input.Hold(Key.LeftControl, Key.RightShift);
            Assert.Equal(KeyModifiers.Ctrl | KeyModifiers.Shift, keys.Modifiers);
            Assert.False(keys.CtrlWentDown);

            _input.Press(Key.LeftControl);
            Assert.True(keys.CtrlWentDown);

            _input.ReleaseAll();
            _input.Hold(Key.LeftShift);
            Assert.Equal(KeyModifiers.Shift, keys.Modifiers);
        }

        // ---- the modes ----

        /// <summary>A reader with modes in use, over the actions of a scene with a fight, and the claims that the game is held to.</summary>
        private (KeyReader Keys, KeyModes Modes, KeyClaims Claims) WithModes(params KeyAction[] actions) => WithModes(new KeyBindings(actions));

        private (KeyReader Keys, KeyModes Modes, KeyClaims Claims) WithModes(KeyBindings bindings)
        {
            var modes = new KeyModes { Use = KeyModeUse.InUse };
            var claims = new KeyClaims(_input, bindings.OfAMode, new LogService(new FakeLogSink()));
            return (new KeyReader(_input, bindings, modes, claims), modes, claims);
        }

        /// <summary>Whether the game would see the key go down now.</summary>
        private bool GameSees(KeyClaims claims, Key key) => claims.Tell(key, _input.IsKeyPressed(key));

        [Fact]
        public void A_key_that_rests_outside_its_mode_is_passed_over_there_by_every_question()
        {
            KeyAction swing = An("Swing", AnyWay, Key.Numpad7, KeyChord.OnlyIn(KeyMode.Combat, Key.J));
            (KeyReader keys, KeyModes modes, _) = WithModes(swing);

            _input.Press(Key.J);
            Assert.Equal((false, false), (keys.WentDown(swing), keys.IsHeld(swing)));
            modes.Set(KeyMode.Combat, on: true);
            Assert.Equal((true, true), (keys.WentDown(swing), keys.IsHeld(swing)));
            Assert.Equal(1, keys.WhichWentDown(swing));

            _input.Press();
            Assert.True(keys.CameUp(swing));
            modes.Set(KeyMode.Combat, on: false);
            Assert.False(keys.CameUp(swing));

            // The action's other key names no mode, and acts in both.
            _input.Press(Key.Numpad7);
            Assert.Equal(0, keys.WhichWentDown(swing));
            modes.Set(KeyMode.Combat, on: true);
            Assert.Equal(0, keys.WhichWentDown(swing));
        }

        /// <summary>To ask for an action is to say that it acts here: so a key that the mod has for itself is claimed by the question, and by nothing else.</summary>
        [Fact]
        public void Asking_for_an_action_keeps_the_keys_of_its_mode_from_the_game()
        {
            KeyAction swing = An("Swing", AnyWay, KeyChord.OnlyIn(KeyMode.Combat, Key.J), Key.Numpad7);
            KeyAction pickUp = An("PickUp", AnyWay, KeyChord.TakenIn(KeyMode.Combat, Key.P));

            foreach (Func<KeyReader, KeyAction, bool> ask in new Func<KeyReader, KeyAction, bool>[]
            {
                (reader, action) => reader.WentDown(action),
                (reader, action) => reader.CameUp(action),
                (reader, action) => reader.IsHeld(action),
            })
            {
                (KeyReader keys, KeyModes modes, KeyClaims claims) = WithModes(swing, pickUp);
                modes.Set(KeyMode.Combat, on: true);
                ask(keys, swing);

                _input.Press(Key.J, Key.Numpad7, Key.P);
                Assert.Equal((false, true, true), (GameSees(claims, Key.J), GameSees(claims, Key.Numpad7), GameSees(claims, Key.P)));
                _input.ReleaseAll();
            }
        }

        /// <summary>A key the game does not see is answered by the mod or by nobody: so a table can ask whether it has to.</summary>
        [Fact]
        public void An_action_says_whether_one_of_its_keys_is_the_mods_alone_now()
        {
            KeyAction swing = An("Swing", AnyWay, Key.Numpad7, KeyChord.OnlyIn(KeyMode.Combat, Key.J));
            KeyAction turn = An("Turn", AnyWay, Key.M);
            (KeyReader keys, KeyModes modes, _) = WithModes(swing, turn);
            Assert.Equal((false, false), (keys.IsTheModsAlone(swing), keys.IsTheModsAlone(turn)));

            modes.Set(KeyMode.Combat, on: true);
            Assert.Equal((true, false), (keys.IsTheModsAlone(swing), keys.IsTheModsAlone(turn)));

            modes.Use = KeyModeUse.NotAvailable;
            Assert.False(keys.IsTheModsAlone(swing));
        }

        // ---- a press that must not act twice (rounds 158 and 162) ----

        /// <summary>
        /// Shift plus Tab stands here for a key that the game reads as well: its Tab leaves a menu
        /// and a scene, with Shift as without. So the mod acts on a press that is its own alone,
        /// or not at all.
        /// </summary>
        [Fact]
        public void A_press_that_must_not_act_twice_is_taken_only_where_the_game_does_not_see_it()
        {
            KeyAction turn = An("Turn", AnyWay, KeyChord.TakenIn(KeyMode.Always, KeyChord.Shift(Key.Tab)));
            (KeyReader keys, _, KeyClaims claims) = WithModes(turn);

            // The question is the claim, a frame before the press.
            Assert.False(keys.WentDownAlone(turn));
            claims.NextFrame();
            _input.Hold(Key.LeftShift);
            _input.Press(Key.Tab);
            Assert.False(GameSees(claims, Key.Tab));
            Assert.True(keys.WentDownAlone(turn));
            Assert.False(GameSees(claims, Key.Tab));

            // Held on, it does not go down again.
            _input.Hold(Key.Tab);
            _input.Press();
            claims.NextFrame();
            Assert.False(keys.WentDownAlone(turn));
        }

        [Fact]
        public void A_press_that_the_game_saw_first_is_not_taken()
        {
            KeyAction turn = An("Turn", AnyWay, KeyChord.TakenIn(KeyMode.Always, KeyChord.Shift(Key.Tab)));
            (KeyReader keys, _, KeyClaims claims) = WithModes(turn);

            _input.Hold(Key.LeftShift);
            _input.Press(Key.Tab);
            Assert.True(GameSees(claims, Key.Tab));

            Assert.False(keys.WentDownAlone(turn));
            Assert.True(keys.WentDown(turn));
        }

        /// <summary>Of an action's keys the one that went down counts: one can be the mod's alone where another is the game's too.</summary>
        [Fact]
        public void Of_several_keys_the_one_that_went_down_has_to_be_the_mods_alone()
        {
            KeyAction turn = An("Turn", AnyWay, KeyChord.Shift(Key.G), KeyChord.TakenIn(KeyMode.Always, KeyChord.Shift(Key.Tab)));
            (KeyReader keys, _, _) = WithModes(turn);
            _input.Hold(Key.LeftShift);

            _input.Press(Key.Tab);
            Assert.True(keys.WentDownAlone(turn));

            _input.Press(Key.G); // the game drops a weapon with it
            Assert.False(keys.WentDownAlone(turn));
        }

        /// <summary>The most important one: where no key can be kept from the game, such a press is the game's alone.</summary>
        [Fact]
        public void Where_no_key_can_be_kept_from_the_game_a_press_that_must_not_act_twice_is_never_taken()
        {
            KeyAction turn = An("Turn", AnyWay, KeyChord.TakenIn(KeyMode.Always, KeyChord.Shift(Key.Tab)));
            _input.Hold(Key.LeftShift);
            _input.Press(Key.Tab);

            foreach (KeyModeUse use in new[] { KeyModeUse.SwitchedOff, KeyModeUse.NotAvailable })
            {
                (KeyReader keys, KeyModes modes, KeyClaims claims) = WithModes(turn);
                modes.Use = use;
                Assert.False(keys.WentDownAlone(turn));
                Assert.True(GameSees(claims, Key.Tab));
            }

            // Nor without a filter, nor on a chord that the mod and the game both see.
            Assert.False(new KeyReader(_input, new KeyBindings(new[] { turn }), new KeyModes { Use = KeyModeUse.InUse }).WentDownAlone(turn));
            KeyAction both = An("Both", AnyWay, KeyChord.Shift(Key.Tab));
            (KeyReader shared, _, _) = WithModes(both);
            Assert.False(shared.WentDownAlone(both));
        }

        /// <summary>
        /// Round 162: such a press is taken where the game does not see it, and where the game does
        /// nothing with it. So an action on a key that the game does not read works without a
        /// filter in front of the game's keys too, and one on a key that the game reads does not.
        /// What is said of the action before the press is what comes of the press.
        /// </summary>
        [Theory]
        [InlineData("Map", Key.M, Key.LeftControl, false)] // the game reads M nowhere there
        [InlineData("Map", Key.F5, Key.LeftControl, true)] // its quick save takes no notice of Ctrl
        [InlineData("Map", Key.Tab, Key.RightShift, true)]
        [InlineData("Map", Key.I, null, true)]
        [InlineData("Map", Key.I, Key.RightControl, false)] // its panel keys rest there while Ctrl is down
        [InlineData("Map", Key.G, null, false)] // in a scene it drops a weapon
        [InlineData("Scene", Key.G, null, true)]
        public void A_press_that_must_not_act_twice_is_taken_where_the_game_does_nothing_with_it(string place, Key key, Key? held, bool theGameActs)
        {
            var chord = new KeyChord(key, held == null ? KeyModifiers.None : KeyReader.ModifierOf(held.Value));
            KeyAction turn = An(KeyPlace.All.Single(each => each.Id == place), "Turn", AnyWay, KeyChord.TakenIn(KeyMode.Always, chord));
            foreach (KeyModeUse use in new[] { KeyModeUse.InUse, KeyModeUse.SwitchedOff, KeyModeUse.NotAvailable })
            {
                bool isKept = use == KeyModeUse.InUse;
                (KeyReader keys, KeyModes modes, KeyClaims claims) = WithModes(turn);
                modes.Use = use;
                _input.ReleaseAll();
                Assert.Equal((isKept || !theGameActs, false), (keys.ActsAlone(turn), keys.WentDownAlone(turn)));

                claims.NextFrame();
                _input.Hold(held == null ? Array.Empty<Key>() : new[] { held.Value });
                _input.Press(key);
                Assert.Equal((!isKept, isKept || !theGameActs), (GameSees(claims, key), keys.WentDownAlone(turn)));
            }
        }

        /// <summary>A key that the mod shares with the game by its entry in the catalog is judged the same way: what the game does with it decides.</summary>
        [Fact]
        public void A_key_the_mod_does_not_take_acts_alone_where_the_game_reads_nothing_on_it()
        {
            KeyAction beacon = An("Beacon", AnyWay, KeyChord.Ctrl(Key.M));
            KeyAction drop = An("Drop", AnyWay, KeyChord.Ctrl(Key.G));
            (KeyReader keys, _, _) = WithModes(beacon, drop);
            Assert.Equal((true, false), (keys.ActsAlone(beacon), keys.ActsAlone(drop)));

            _input.Hold(Key.LeftControl);
            _input.Press(Key.M, Key.G);
            Assert.Equal((true, false), (keys.WentDownAlone(beacon), keys.WentDownAlone(drop)));
        }

        /// <summary>
        /// A player can move a key of the game's onto the mod's in the game's own options, at any
        /// time: so the game is asked at every question. With the filter in place the press is the
        /// mod's alone even then.
        /// </summary>
        [Fact]
        public void Where_the_player_moved_a_key_of_the_games_onto_it_only_the_filter_keeps_it_from_acting_twice()
        {
            var game = new FakeGameKeyBindings();
            KeyAction turn = An(KeyPlace.Map, "Turn", AnyWay, KeyChord.TakenIn(KeyMode.Always, KeyChord.Ctrl(Key.M)));
            (KeyReader keys, KeyModes modes, _) = WithModes(new KeyBindings(new[] { turn }, game));
            _input.Hold(Key.LeftControl);
            _input.Press(Key.M);
            (bool, bool) Acts(KeyModeUse use)
            {
                modes.Use = use;
                return (keys.ActsAlone(turn), keys.WentDownAlone(turn));
            }

            Assert.Equal((true, true), Acts(KeyModeUse.NotAvailable));
            game.Keys[GameKeyId.QuickSave] = Key.M;
            Assert.Equal((false, false), Acts(KeyModeUse.NotAvailable));
            Assert.Equal((true, true), Acts(KeyModeUse.InUse));
            game.Keys[GameKeyId.QuickSave] = null;
            Assert.Equal((true, true), Acts(KeyModeUse.NotAvailable));
        }

        /// <summary>The game can have a press before the claim on it stands. Where it reads nothing on the key, that costs the player nothing.</summary>
        [Fact]
        public void A_press_that_the_game_saw_first_is_taken_where_the_game_reads_nothing_on_its_key()
        {
            KeyAction turn = An(KeyPlace.Map, "Turn", AnyWay, KeyChord.TakenIn(KeyMode.Always, KeyChord.Ctrl(Key.M)));
            (KeyReader keys, _, KeyClaims claims) = WithModes(turn);
            _input.Hold(Key.LeftControl);
            _input.Press(Key.M);
            Assert.True(GameSees(claims, Key.M));

            Assert.True(keys.WentDownAlone(turn));
        }

        /// <summary>An action without a key, or one whose keys all rest now, acts on nothing. The game reads M nowhere in a scene either: only the mode keeps the second one from acting.</summary>
        [Fact]
        public void An_action_that_has_no_key_now_does_not_act_alone()
        {
            KeyAction turn = An(KeyPlace.Map, "Turn", AnyWay, KeyChord.TakenIn(KeyMode.Always, KeyChord.Ctrl(Key.M)));
            KeyAction swing = An("Swing", AnyWay, KeyChord.OnlyIn(KeyMode.Combat, Key.M));
            var bindings = new KeyBindings(new[] { turn, swing });
            (KeyReader keys, KeyModes modes, _) = WithModes(bindings);
            Assert.Equal((true, false), (keys.ActsAlone(turn), keys.ActsAlone(swing)));

            modes.Set(KeyMode.Combat, on: true);
            Assert.True(keys.ActsAlone(swing));

            bindings.Choose(KeyChoices.None.WithNoKey(turn.Slots[0]));
            Assert.False(keys.ActsAlone(turn));
        }

        [Fact]
        public void Outside_its_mode_no_key_is_kept_from_the_game()
        {
            KeyAction swing = An("Swing", AnyWay, KeyChord.OnlyIn(KeyMode.Combat, Key.J));
            KeyAction pickUp = An("PickUp", AnyWay, KeyChord.TakenIn(KeyMode.Combat, Key.P));
            KeyAction mode = An("Mode", AnyWay, KeyChord.TakenIn(KeyMode.Always, KeyChord.Ctrl(Key.N)));
            (KeyReader keys, KeyModes modes, KeyClaims claims) = WithModes(swing, pickUp, mode);

            void AskAll()
            {
                foreach (KeyAction action in new[] { swing, pickUp, mode })
                {
                    keys.WentDown(action);
                }
            }

            AskAll();
            _input.Hold(Key.LeftControl);
            _input.Press(Key.J, Key.P, Key.N);

            // Only the one that is the mod's without a mode.
            Assert.Equal((true, true, false), (GameSees(claims, Key.J), GameSees(claims, Key.P), GameSees(claims, Key.N)));

            // With the modes not in use, not that one either.
            _input.ReleaseAll();
            claims.NextFrame();
            modes.Use = KeyModeUse.NotAvailable;
            modes.Set(KeyMode.Combat, on: true);
            for (int frame = 0; frame <= KeyClaims.FramesAClaimHolds; frame++)
            {
                claims.NextFrame();
                AskAll();
            }

            _input.Hold(Key.LeftControl);
            _input.Press(Key.J, Key.P, Key.N);
            Assert.Equal((true, true, true), (GameSees(claims, Key.J), GameSees(claims, Key.P), GameSees(claims, Key.N)));
        }

        [Fact]
        public void A_chord_that_rests_keeps_no_press_from_another_action()
        {
            KeyAction alone = An("Alone", AnyWay, Key.M);
            KeyAction inTheFight = An("InTheFight", AnyWay, KeyChord.OnlyIn(KeyMode.Combat, KeyChord.Shift(Key.M)));
            (KeyReader keys, KeyModes modes, _) = WithModes(alone, inTheFight);

            _input.Hold(Key.LeftShift);
            _input.Press(Key.M);
            Assert.Equal((true, false), (keys.WentDown(alone), keys.WentDown(inTheFight)));

            modes.Set(KeyMode.Combat, on: true);
            Assert.Equal((false, true), (keys.WentDown(alone), keys.WentDown(inTheFight)));
        }

        /// <summary>The catalog says how each key is read, and a later stage relies on it: a question it does not name is a mistake of the table's.</summary>
        [Fact]
        public void A_question_that_the_action_does_not_name_is_refused()
        {
            KeyAction down = An("Down", KeyReads.WentDown, Key.J);
            KeyAction up = An("Up", KeyReads.CameUp, Key.K);
            KeyAction held = An("Held", KeyReads.Held, Key.L);
            KeyReader keys = Reader(down, up, held);

            Assert.False(keys.WentDown(down));
            Assert.Equal(-1, keys.WhichWentDown(down));
            Assert.False(keys.CameUp(up));
            Assert.False(keys.IsHeld(held));

            Assert.Contains("Scene.Up", Assert.Throws<InvalidOperationException>(() => keys.WentDown(up)).Message);
            Assert.Throws<InvalidOperationException>(() => keys.WhichWentDown(held));
            Assert.Throws<InvalidOperationException>(() => keys.CameUp(down));
            Assert.Throws<InvalidOperationException>(() => keys.CameUp(held));
            Assert.Throws<InvalidOperationException>(() => keys.IsHeld(down));
            Assert.Throws<InvalidOperationException>(() => keys.IsHeld(up));
        }

        /// <summary>A Shift or a Ctrl is held with a key, and has one of the other side, which the mod's keys take as the same (round 157).</summary>
        [Theory]
        [InlineData("LeftShift", "Shift", "RightShift")]
        [InlineData("RightShift", "Shift", "LeftShift")]
        [InlineData("LeftControl", "Ctrl", "RightControl")]
        [InlineData("RightControl", "Ctrl", "LeftControl")]
        public void A_Shift_or_a_Ctrl_is_what_it_holds_and_has_one_of_the_other_side(string key, string holds, string otherSide)
        {
            var each = (Key)Enum.Parse(typeof(Key), key);

            Assert.True(KeyReader.IsHeldWithAKey(each));
            Assert.Equal(holds, KeyReader.ModifierOf(each).ToString());
            Assert.Equal(otherSide, KeyReader.OtherSide(each).ToString());
        }

        [Theory]
        [InlineData("LeftAlt")]
        [InlineData("G")]
        public void Any_other_key_holds_nothing_and_has_no_other_side(string key)
        {
            var each = (Key)Enum.Parse(typeof(Key), key);

            Assert.False(KeyReader.IsHeldWithAKey(each));
            Assert.Equal(KeyModifiers.None, KeyReader.ModifierOf(each));
            Assert.Throws<ArgumentException>(() => KeyReader.OtherSide(each));
        }
    }
}

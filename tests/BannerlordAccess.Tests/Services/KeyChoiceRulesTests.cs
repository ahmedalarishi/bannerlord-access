using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The rules a key a player chooses is held to (round 153): one check for the Controls tab
    /// and for the file of the keys alike. A key the mod never takes, or a key that stays as it
    /// is where the action works, is refused. Another action's key is given, and that action
    /// then has no key, the owner's word.
    /// </summary>
    public class KeyChoiceRulesTests
    {
        private static KeySlot Slot(KeyAction action, int index = 0) => action.Slots[index];

        private static KeyChoiceVerdict Judge(KeySlot slot, KeyChord chord, KeyChoices? choices = null)
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(choices ?? KeyChoices.None);
            return KeyChoiceRules.Judge(bindings, slot, chord);
        }

        [Theory]
        [InlineData(Key.Escape)]
        [InlineData(Key.LeftShift)]
        [InlineData(Key.RightControl)]
        [InlineData(Key.LeftAlt)]
        [InlineData(Key.F11)]
        public void A_key_the_mod_never_takes_from_the_game_is_refused(Key key)
        {
            KeyChoiceVerdict verdict = Judge(Slot(SceneActions.NextTarget), key);

            Assert.Equal(KeyChoiceRefusal.NeverTaken, verdict.Refusal);
            Assert.False(verdict.IsAllowed);
        }

        [Theory]
        [InlineData("Scene.NextTarget", "Up", "Scene.TiltUp")]
        [InlineData("Scene.Sweep", "Ctrl+Shift+Left", "Scene.TurnLeft")]
        [InlineData("Anywhere.Objectives", "Enter", "Screen.Confirm")]
        [InlineData("Anywhere.Objectives", "Ctrl+Enter", "Screen.Confirm")]
        [InlineData("Smithy.MainRow", "Space", "Screen.Activate")]
        [InlineData("Map.Resources", "Space", "Screen.Activate")]
        [InlineData("Map.Travel", "Home", "Screen.ScreenText")]
        [InlineData("Map.TurnToTheMap", "Shift+Tab", "Screen.PreviousTab")] // the key it had until round 162
        public void A_key_that_stays_as_it_is_where_the_action_works_is_refused_with_whose_it_is(string slot, string chord, string whose)
        {
            KeyChoiceVerdict verdict = Judge(SlotNamed(slot), Chord(chord));

            Assert.Equal(KeyChoiceRefusal.Fixed, verdict.Refusal);
            Assert.Equal(whose, verdict.FixedFor?.Id);
        }

        /// <summary>A scene is no screen: the screens' Enter does not stand in its way there. What the game does with it is another matter.</summary>
        [Fact]
        public void A_key_that_stays_as_it_is_elsewhere_is_free()
        {
            KeyChoiceVerdict verdict = Judge(Slot(SceneActions.NextTarget), Key.Enter);

            Assert.True(verdict.IsAllowed);
            Assert.Empty(verdict.Losing);
        }

        [Fact]
        public void Another_actions_key_is_given_and_that_action_then_has_no_key()
        {
            KeyChoiceVerdict verdict = Judge(Slot(SceneActions.NextTarget), Key.M);

            Assert.True(verdict.IsAllowed);
            Assert.Equal(new[] { "Scene.TurnToPath" }, verdict.Losing.Select(slot => slot.Id));

            KeyChoices after = verdict.Apply(KeyChoices.None);
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(after);
            Assert.Equal(new[] { "M" }, bindings.Of(Slot(SceneActions.NextTarget)).Select(chord => chord.ToString()));
            Assert.Empty(bindings.Of(Slot(SceneActions.TurnToPath)));
        }

        [Theory]
        [InlineData("Scene.NextTarget", "Shift+M")]
        [InlineData("Scene.NextTarget", "G")]
        [InlineData("Map.Travel", "Ctrl+G")]
        public void A_key_that_another_action_gives_way_to_or_never_meets_takes_nothing(string slot, string chord)
        {
            KeyChoiceVerdict verdict = Judge(SlotNamed(slot), Chord(chord));

            Assert.True(verdict.IsAllowed);
            Assert.Empty(verdict.Losing);
        }

        /// <summary>
        /// A key read while it is held acts with whatever else is held: the zoom would go on
        /// under Shift plus PageUp, and a zoom on G would go on under Shift plus G. A key of the
        /// fight's acts in the combat mode beside one that acts always.
        /// </summary>
        [Theory]
        [InlineData("Map.Spot", "Shift+PageUp", "Map.ZoomIn")]
        [InlineData("Map.ZoomIn", "M", "Map.RepeatDestination, Map.TurnToTheMap")]
        [InlineData("Map.ZoomIn", "G", "Map.Travel, Map.ClickUnderTheCamera")]
        [InlineData("Scene.SwingLeft.Combat", "Q", "Scene.ReadEquipment")]
        public void A_key_that_two_actions_would_both_answer_is_given_and_the_other_loses_it(string slot, string chord, string losers)
        {
            KeyChoiceVerdict verdict = Judge(SlotNamed(slot), Chord(chord));

            Assert.True(verdict.IsAllowed);
            Assert.Equal(losers, string.Join(", ", verdict.Losing.Select(each => each.Id)));
        }

        /// <summary>A key held for the zoom with Shift takes M only with Shift, and there M gives way to it.</summary>
        [Fact]
        public void A_held_key_with_more_held_than_the_others_takes_nothing()
        {
            Assert.Empty(Judge(SlotNamed("Map.ZoomIn"), Chord("Shift+M")).Losing);
        }

        /// <summary>A slot's own key is its default back, even F11 or a key a screen has too: the action has always had it.</summary>
        [Theory]
        [InlineData("Map.DateAndTime", "F1")]
        [InlineData("Anywhere.SoundCheck", "F11")]
        [InlineData("Smithy.MainRow", "Shift+NumpadEnter")]
        [InlineData("Scene.SwingLeft.Combat", "J")]
        public void A_slots_own_key_puts_its_keys_back(string slot, string chord)
        {
            KeySlot chosen = SlotNamed(slot);
            KeyChoices before = KeyChoices.None.With(chosen, Key.F10);

            KeyChoiceVerdict verdict = Judge(chosen, Chord(chord), before);

            Assert.True(verdict.IsAllowed);
            Assert.True(verdict.PutsTheKeysBack);
            Assert.Equal(0, verdict.Apply(before).Count);
        }

        /// <summary>
        /// Its own keys take from the game what the catalog gives them, as the owner ruled when
        /// they came: Pick up has P for itself in the combat mode only. Putting them back is no
        /// choice that takes a key of the game's.
        /// </summary>
        [Theory]
        [InlineData("Scene.PickUp", "P")]
        [InlineData("Scene.NextWeapon", "B")]
        [InlineData("Scene.SwingLeft.Combat", "J")]
        public void A_slots_own_key_names_nothing_the_game_loses(string slot, string chord)
        {
            KeySlot chosen = SlotNamed(slot);

            KeyChoiceVerdict verdict = Judge(chosen, Chord(chord), KeyChoices.None.With(chosen, Key.F10));

            Assert.True(verdict.PutsTheKeysBack);
            Assert.Empty(verdict.GameLoses);
        }

        [Fact]
        public void A_slots_own_key_that_another_has_now_is_taken_back_from_it()
        {
            KeyChoices moved = KeyChoices.None.WithNoKey(Slot(MapActions.DateAndTime)).With(Slot(MapActions.Resources), Key.F1);

            KeyChoiceVerdict verdict = Judge(Slot(MapActions.DateAndTime), Key.F1, moved);

            Assert.Equal(new[] { "Map.Resources" }, verdict.Losing.Select(slot => slot.Id));
            KeyChoices after = verdict.Apply(moved);
            Assert.False(after.TryGet(Slot(MapActions.DateAndTime), out _));
            Assert.True(after.TryGet(Slot(MapActions.Resources), out KeyChord? left));
            Assert.Null(left);
        }

        /// <summary>
        /// A slot's own key gives it all of its keys again, so each is taken back from whoever
        /// has it now, not only the one pressed. The forge's row is the catalog's one slot with
        /// two keys, and nothing else can take either of them where it works, so two made-up
        /// actions stand for it.
        /// </summary>
        [Fact]
        public void A_slots_own_key_takes_back_each_of_its_keys_that_another_has_now()
        {
            var scene = new KeyActionList(KeyPlace.Scene);
            KeyAction both = scene.Mod("Both", "Both keys", "An action with two keys.", Key.F5, Key.F6);
            KeyAction other = scene.Mod("Other", "Other", "An action with a key of its own.", Key.F7);
            var bindings = new KeyBindings(scene.All);
            bindings.Choose(KeyChoices.None.WithNoKey(both.Slots[0]).With(other.Slots[0], Key.F6));

            KeyChoiceVerdict verdict = KeyChoiceRules.Judge(bindings, both.Slots[0], Key.F5);

            Assert.True(verdict.PutsTheKeysBack);
            Assert.Equal(new[] { "Scene.Other" }, verdict.Losing.Select(slot => slot.Id));
            Assert.Equal(1, verdict.Apply(bindings.Choices).Count);
        }

        [Theory]
        [InlineData("Scene.NextTarget", "G", "Scene DropWeapon")]
        [InlineData("Scene.NextTarget", "Ctrl+G", "")]
        [InlineData("Map.DateAndTime", "I", "Map InventoryWindow")]
        [InlineData("Map.DateAndTime", "Shift+I", "")]
        [InlineData("Smithy.MainRow", "Q", "Smithy SwitchToPreviousTab")]
        [InlineData("Anywhere.Objectives", "T", "Map InitiateAllChat, Scene InitiateAllChat")]
        public void A_key_the_game_reads_where_the_action_works_is_given_and_the_verdict_names_what_the_game_loses(string slot, string chord, string loses)
        {
            KeyChoiceVerdict verdict = Judge(SlotNamed(slot), Chord(chord));

            Assert.True(verdict.IsAllowed);
            Assert.Equal(loses, string.Join(", ", verdict.GameLoses.Select(read => read.Place.Id + " " + read.Name)));
        }

        [Fact]
        public void The_game_loses_a_key_of_its_own_where_it_binds_it_now()
        {
            var game = new Fakes.FakeGameKeyBindings();
            game.Keys[GameKeyId.DropWeapon] = Key.H;
            var bindings = new KeyBindings(KeyActions.All, game);

            Assert.Empty(KeyChoiceRules.Judge(bindings, Slot(SceneActions.NextTarget), Key.G).GameLoses);
            Assert.Equal(new[] { "DropWeapon" }, KeyChoiceRules.Judge(bindings, Slot(SceneActions.NextTarget), Key.H).GameLoses.Select(read => read.Name));
        }

        private static KeySlot SlotNamed(string id) =>
            KeyActions.All.SelectMany(action => action.Slots).Single(slot => slot.Id == id);

        /// <summary>A chord as it is written down: "Ctrl+Shift+Left".</summary>
        private static KeyChord Chord(string written)
        {
            string[] parts = written.Split('+');
            KeyModifiers held = (parts.Contains("Ctrl") ? KeyModifiers.Ctrl : KeyModifiers.None)
                | (parts.Contains("Shift") ? KeyModifiers.Shift : KeyModifiers.None);
            return new KeyChord((Key)System.Enum.Parse(typeof(Key), parts.Last()), held);
        }
    }
}

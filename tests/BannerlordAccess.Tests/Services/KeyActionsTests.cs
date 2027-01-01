using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The catalog of what a player can do with a key (round 146): one entry for each action,
    /// in a class for each place. The key tables ask for an action and name no key; the keys
    /// each action starts with are held, gesture by gesture, by the tables' own tests.
    /// </summary>
    public class KeyActionsTests
    {
        [Fact]
        public void Every_action_is_whole()
        {
            Assert.NotEmpty(KeyActions.All);
            Assert.All(KeyActions.All, action =>
            {
                Assert.StartsWith(action.Place.Id + ".", action.Id);
                Assert.True(action.Id.Length > action.Place.Id.Length + 1, action.Id);
                Assert.False(string.IsNullOrWhiteSpace(action.Name), action.Id);
                Assert.EndsWith(".", action.Explanation);
                Assert.NotEqual(KeyReads.None, action.Reads);
                Assert.NotEmpty(action.Defaults);
            });
        }

        /// <summary>An id is what a changed key is kept under, and a name is what its row is called.</summary>
        [Fact]
        public void No_id_is_there_twice_and_no_name_twice_in_a_place()
        {
            Problems.AssertNone(
                KeyActions.All.GroupBy(action => action.Id).Where(id => id.Count() > 1)
                    .Select(id => $"{id.Key} is the id of {id.Count()} actions.")
                    .Concat(KeyActions.All.GroupBy(action => action.Place.Id + ": " + action.Name).Where(name => name.Count() > 1)
                        .Select(name => $"{name.Key} is the name of {name.Count()} actions.")));
        }

        [Fact]
        public void The_actions_stand_together_by_place_in_the_order_of_the_places()
        {
            Assert.Equal(KeyPlace.All, KeyActions.All.Select(action => action.Place).Distinct());

            int[] placeOfEach = KeyActions.All.Select(action => KeyPlace.All.ToList().IndexOf(action.Place)).ToArray();
            Assert.Equal(placeOfEach.OrderBy(index => index), placeOfEach);
        }

        [Fact]
        public void Every_action_that_a_class_names_is_in_the_catalog_once_and_no_other()
        {
            IReadOnlyList<(string Where, KeyAction Action)> named = ModTypes.InStaticFields<KeyAction>();

            Assert.NotEmpty(named);
            Problems.AssertNone(
                named.Where(each => KeyActions.All.Count(action => action == each.Action) != 1)
                    .Select(each => $"{each.Where} stands {KeyActions.All.Count(action => action == each.Action)} times in KeyActions.All.")
                    .Concat(KeyActions.All.Where(action => named.Count(each => each.Action == action) != 1)
                        .Select(action => $"{action.Id} is in KeyActions.All, and {named.Count(each => each.Action == action)} fields name it.")));
        }

        /// <summary>The pairs of actions that a key press could not tell apart: the same chord, where both can be live.</summary>
        internal static IEnumerable<string> SharedChords(IReadOnlyList<KeyAction> actions)
        {
            for (int first = 0; first < actions.Count; first++)
            {
                for (int second = first; second < actions.Count; second++)
                {
                    foreach (string chord in actions[first].Defaults.Select((chord, index) => (Word: chord.ToString(), Index: index))
                        .Where(chord => actions[second].Defaults.Select((other, index) => (Word: other.ToString(), Index: index))
                            .Any(other => other.Word == chord.Word && (first != second || other.Index > chord.Index)))
                        .Select(chord => chord.Word))
                    {
                        if (actions[first].Place.Overlaps(actions[second].Place))
                        {
                            yield return first == second
                                ? $"{actions[first].Id} has {chord} twice."
                                : $"{actions[first].Id} and {actions[second].Id} both have {chord}.";
                        }
                    }
                }
            }
        }

        /// <summary>
        /// What a player can change (round 153, the owner's word): fixed are every key of a menu
        /// or a screen, the arrows, Ctrl plus F11, and the keys of the console, the text box and
        /// the quiz. A key of the game's is changed as the game's own tab does it (ControlsTabGameKeysTests).
        /// </summary>
        [Fact]
        public void A_player_can_change_the_keys_the_owner_named_and_no_other()
        {
            Assert.Equal(
                new[]
                {
                    "Anywhere.Objectives", "Anywhere.SoundCheck", "Anywhere.HearingQuiz",
                    "Smithy.MainRow",
                    "Map.DateAndTime", "Map.Resources", "Map.WhereYouAre", "Map.Character", "Map.NextDestination", "Map.PreviousDestination",
                    "Map.NextCategory", "Map.PreviousCategory", "Map.RepeatDestination", "Map.Travel", "Map.ClickUnderTheCamera",
                    "Map.BackToParty", "Map.Spot", "Map.EncyclopediaPage", "Map.ZoomIn", "Map.ZoomOut", "Map.Notices", "Map.TurnToTheMap",
                    "Scene.NextTarget", "Scene.PreviousTarget", "Scene.NextCategory", "Scene.PreviousCategory", "Scene.TurnToPath",
                    "Scene.ToggleBeacon", "Scene.TurnToTarget", "Scene.RepeatTarget", "Scene.Track", "Scene.ChooseTracked", "Scene.Sweep",
                    "Scene.SweepEnemies", "Scene.NextInteractable", "Scene.PreviousInteractable", "Scene.PickUp", "Scene.NextWeapon",
                    "Scene.ReadEquipment", "Scene.SwingLeft", "Scene.SwingRight", "Scene.Overhead", "Scene.Thrust", "Scene.Block",
                    "Scene.ToggleCombatMode",
                },
                KeyActions.All.Where(action => action.CanChange).Select(action => action.Id));
            Assert.All(KeyActions.All.Where(action => !action.CanChange), action => Assert.Empty(action.Slots));
        }

        /// <summary>
        /// A row of the Controls tab is a slot: one key of an action. A key that belongs to a mode
        /// that comes and goes is a slot of its own, and keys that do the same in the same way are
        /// one, as the smithy's Enter and the numpad's (round 153, the owner's word).
        /// </summary>
        [Fact]
        public void A_key_of_a_mode_is_a_slot_of_its_own_and_two_keys_that_do_the_same_are_one()
        {
            static IEnumerable<string> SlotsOf(KeyAction action) =>
                action.Slots.Select(slot => slot.Id + ": " + string.Join(", ", slot.Defaults));

            Assert.Equal(new[] { "Scene.SwingLeft.Combat: J", "Scene.SwingLeft: Numpad7" }, SlotsOf(SceneActions.SwingLeft));
            Assert.Equal(new[] { "Smithy.MainRow: Shift+Enter, Shift+NumpadEnter" }, SlotsOf(SmithyActions.MainRow));
            Assert.Equal(new[] { "Scene.ToggleCombatMode: Ctrl+Tilde" }, SlotsOf(SceneActions.ToggleCombatMode));
            Assert.Equal(new[] { "Scene.PickUp: P" }, SlotsOf(SceneActions.PickUp));
            Assert.Equal(new[] { "Anywhere.SoundCheck: F11" }, SlotsOf(AnywhereActions.SoundCheck));

            KeySlot[] all = KeyActions.All.SelectMany(action => action.Slots).ToArray();
            Assert.Equal(50, all.Length);
            Assert.Equal(all.Length, all.Select(slot => slot.Id).Distinct().Count());
        }

        [Fact]
        public void No_two_actions_that_can_be_live_at_once_share_a_chord()
        {
            Problems.AssertNone(SharedChords(KeyActions.All));
        }

        [Fact]
        public void A_chord_shared_where_both_can_be_live_is_found_and_one_shared_elsewhere_is_not()
        {
            static KeyAction An(KeyPlace place, string id, params KeyChord[] keys) =>
                new KeyAction(place, id, "a sample", "A sample.", KeyOwner.Mod, KeyReads.WentDown, keys);

            Assert.Equal(
                new[]
                {
                    "Screen.One and Screen.Two both have M.",
                    "Screen.One and Smithy.Three both have Shift+M.",
                    "Screen.Twice has N twice.",
                },
                SharedChords(new[]
                {
                    An(KeyPlace.Screen, "One", Key.M, KeyChord.Shift(Key.M)),
                    An(KeyPlace.Screen, "Two", Key.B, Key.M),
                    An(KeyPlace.Smithy, "Three", KeyChord.Shift(Key.M)),
                    An(KeyPlace.Screen, "Twice", Key.N, Key.V, Key.N),
                    An(KeyPlace.Scene, "Elsewhere", Key.M, KeyChord.Shift(Key.M)),
                }));
        }

        /// <summary>
        /// Round 162: one key with two uses. In a menu over the map it turns to the map, and in a
        /// scene it switches the path beacon. The rule above lets it pass only because nothing of
        /// the map is live in a scene: were both in one place, it would name the two, though the
        /// turn has the key for the mod alone and the beacon shares it with the game.
        /// </summary>
        [Fact]
        public void Ctrl_plus_M_belongs_to_the_turn_and_the_beacon_and_their_places_never_meet()
        {
            Assert.Equal(
                new[] { MapActions.TurnToTheMap, SceneActions.ToggleBeacon },
                KeyActions.All.Where(action => action.Defaults.Any(chord => chord.ToString() == "Ctrl+M")));
            Assert.False(MapActions.TurnToTheMap.Place.CanMeet(SceneActions.ToggleBeacon.Place));

            var theBeaconOnTheMap = new KeyAction(
                KeyPlace.Map, "ToggleBeacon", "a sample", "A sample.", KeyOwner.Mod, KeyReads.WentDown, SceneActions.ToggleBeacon.Defaults.ToArray());
            Assert.Equal(
                new[] { "Map.TurnToTheMap and Map.ToggleBeacon both have Ctrl+M." },
                SharedChords(new[] { MapActions.TurnToTheMap, theBeaconOnTheMap }));
        }

        /// <summary>
        /// Every key of the game's, where a player can change keys, names the game's own key it
        /// stands for (round 153), so that it follows the game's options; and only a key of the
        /// game's names one.
        /// </summary>
        [Fact]
        public void Every_key_of_the_games_where_keys_can_change_names_the_games_own_key_and_no_other_key_names_one()
        {
            var problems = new List<string>();
            foreach (KeyAction action in KeyActions.All)
            {
                foreach (KeyChord chord in action.Defaults)
                {
                    bool names = chord.GameKey != null;
                    bool should = action.Owner == KeyOwner.Game && action.Place.KeysCanChange;
                    if (names != should)
                    {
                        problems.Add($"{action.Id}: {chord} " + (should ? "names no key of the game's." : "names a key of the game's."));
                    }
                }
            }

            Problems.AssertNone(problems);
        }
    }
}

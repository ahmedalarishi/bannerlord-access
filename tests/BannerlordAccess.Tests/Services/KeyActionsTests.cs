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

        /// <summary>An id is what a changed key will be kept under, and a name is what its row will be called.</summary>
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
    }
}

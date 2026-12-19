using System.Linq;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The places an action works in (round 146): which lies within which, and which two of
    /// them can have a key at once. That their names are the manual's is held with its key
    /// reference.
    /// </summary>
    public class KeyPlaceTests
    {
        [Fact]
        public void The_smithy_and_the_quiz_lie_within_the_screens_the_console_and_a_text_box_do_not_and_every_place_within_Anywhere()
        {
            Assert.Equal(
                new[]
                {
                    "Anywhere: Anywhere",
                    "Screen: Anywhere, Screen",
                    "Smithy: Anywhere, Screen, Smithy",
                    "Map: Anywhere, Map",
                    "Scene: Anywhere, Scene",
                    "Quiz: Anywhere, Screen, Quiz",
                    "Console: Anywhere, Console",
                    "TextBox: Anywhere, TextBox",
                },
                KeyPlace.All.Select(place => place.Id + ": " + string.Join(", ", KeyPlace.All.Where(place.LiesWithin).Select(outer => outer.Id))));
        }

        [Fact]
        public void Two_places_overlap_where_one_lies_within_the_other_whichever_is_asked()
        {
            Assert.Equal(
                new[]
                {
                    "Anywhere: Anywhere, Screen, Smithy, Map, Scene, Quiz, Console, TextBox",
                    "Screen: Anywhere, Screen, Smithy, Quiz",
                    "Smithy: Anywhere, Screen, Smithy",
                    "Map: Anywhere, Map",
                    "Scene: Anywhere, Scene",
                    "Quiz: Anywhere, Screen, Quiz",
                    "Console: Anywhere, Console",
                    "TextBox: Anywhere, TextBox",
                },
                KeyPlace.All.Select(place => place.Id + ": " + string.Join(", ", KeyPlace.All.Where(place.Overlaps).Select(other => other.Id))));
        }

        /// <summary>
        /// A key a player chooses for the map meets the screens' keys too (round 153): F1 to F4
        /// work on the map's menus, and its other keys on a wait such as captivity's.
        /// </summary>
        [Fact]
        public void A_key_chosen_for_the_map_meets_the_keys_of_the_screens_over_it_and_a_scene_meets_none()
        {
            Assert.Equal(
                new[]
                {
                    "Anywhere: Anywhere, Screen, Smithy, Map, Scene, Quiz, Console, TextBox",
                    "Screen: Anywhere, Screen, Smithy, Map, Quiz",
                    "Smithy: Anywhere, Screen, Smithy, Map",
                    "Map: Anywhere, Screen, Smithy, Map, Quiz",
                    "Scene: Anywhere, Scene",
                    "Quiz: Anywhere, Screen, Map, Quiz",
                    "Console: Anywhere, Console",
                    "TextBox: Anywhere, TextBox",
                },
                KeyPlace.All.Select(place => place.Id + ": " + string.Join(", ", KeyPlace.All.Where(place.CanMeet).Select(other => other.Id))));
        }

        [Fact]
        public void The_keys_of_the_screens_the_quiz_the_console_and_a_text_box_stay_as_they_are()
        {
            Assert.Equal(
                new[] { "Anywhere", "Smithy", "Map", "Scene" },
                KeyPlace.All.Where(place => place.KeysCanChange).Select(place => place.Id));
        }
    }
}

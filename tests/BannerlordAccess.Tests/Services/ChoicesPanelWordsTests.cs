using System.Collections.Generic;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The line of character creation's panel that adds up the choices (round 150): the
    /// attributes in the game's words, then the skills that have focus points.
    /// </summary>
    public class ChoicesPanelWordsTests
    {
        private static string? Compose(string[] attributes, params (string Skill, int Points)[] focus) =>
            ChoicesPanelWords.Compose(attributes, focus);

        [Fact]
        public void The_attributes_come_first_then_each_skill_with_its_focus_points()
        {
            Assert.Equal(
                "Vigor: 2, Social: 6. Focus points: Charm 2, Leadership 1.",
                Compose(new[] { "Vigor: 2", "Social: 6" }, ("Charm", 2), ("Leadership", 1)));
        }

        [Fact]
        public void A_skill_without_focus_points_is_left_out_as_its_marks_are_empty()
        {
            Assert.Equal("Vigor: 2, Social: 6.", Compose(new[] { "Vigor: 2", "Social: 6" }, ("Charm", 0), ("Bow", 0)));
        }

        [Fact]
        public void A_part_the_game_leaves_empty_is_left_out()
        {
            Assert.Equal("Vigor: 2. Focus points: Bow 1.", Compose(new[] { "Vigor: 2", " " }, (" ", 2), ("Bow", 1)));
        }

        [Fact]
        public void A_panel_with_nothing_in_it_says_nothing()
        {
            Assert.Null(Compose(new string[0]));
            Assert.Null(ChoicesPanelWords.Compose(new List<string>(), new List<(string, int)> { ("Charm", 0) }));
        }
    }
}

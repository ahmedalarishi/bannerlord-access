using System.Linq;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The line of the panel that adds up the choices, in character creation (round 150) and in a
    /// child's education (round 160): the attributes in the game's words, then the skills that
    /// have points of their own, then those that have focus points, and last the traits (round 164).
    /// </summary>
    public class ChoicesPanelWordsTests
    {
        private static readonly (string, int, bool)[] None = new (string, int, bool)[0];

        private static readonly string[] NoTraits = new string[0];

        /// <summary>The panel as character creation has it: no numbers of the skills, and no mark said.</summary>
        private static string? Compose(string[] attributes, params (string Skill, int Points)[] focus) => ChoicesPanelWords.Compose(
            attributes.Select(attribute => (attribute, false)).ToArray(),
            None,
            focus.Select(skill => (skill.Skill, skill.Points, false)).ToArray(),
            NoTraits);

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
            Assert.Null(Compose(new string[0], ("Charm", 0)));
        }

        /// <summary>The numbers under the icons of the skills, which only a child's education shows. A 0 stands under every icon that has none yet.</summary>
        [Fact]
        public void The_skills_own_points_stand_before_the_focus_points()
        {
            Assert.Equal(
                "Social: 3. Skill points: Charm 15, Leadership 30. Focus points: Leadership 2.",
                ChoicesPanelWords.Compose(
                    new[] { ("Social: 3", false) },
                    new[] { ("Charm", 15, false), ("Leadership", 30, false), ("Trade", 0, false) },
                    new[] { ("Charm", 0, false), ("Leadership", 2, false), ("Trade", 0, false) },
                    NoTraits));
        }

        /// <summary>The screen marks with an arrow what a choice has raised: an attribute, a skill's number and its focus points, each by itself.</summary>
        [Fact]
        public void What_the_screen_marks_as_increased_says_so()
        {
            Assert.Equal(
                "Vigor: 2, Social: 3 increased. Skill points: Charm 15, Leadership 30 increased. Focus points: Charm 5 increased, Leadership 5.",
                ChoicesPanelWords.Compose(
                    new[] { ("Vigor: 2", false), ("Social: 3 ", true) },
                    new[] { ("Charm", 15, false), ("Leadership", 30, true) },
                    new[] { ("Charm", 5, true), ("Leadership", 5, false) },
                    NoTraits));
        }

        /// <summary>The pictures beside the panel, each with its level. One that has no name is left out.</summary>
        [Fact]
        public void The_traits_come_last()
        {
            Assert.Equal(
                "Social: 3. Focus points: Charm 2. Traits: Valor 1, Mercy 1.",
                ChoicesPanelWords.Compose(new[] { ("Social: 3", false) }, None, new[] { ("Charm", 2, false) }, new[] { "Valor 1", " ", "Mercy 1 " }));
            Assert.Equal("Traits: Valor 1.", ChoicesPanelWords.Compose(new (string, bool)[0], None, None, new[] { "Valor 1" }));
        }

        /// <summary>A part without a text says nothing, marked or not.</summary>
        [Fact]
        public void A_mark_alone_is_nothing_to_say()
        {
            Assert.Null(ChoicesPanelWords.Compose(new[] { (" ", true) }, new[] { ("Charm", 0, true) }, new[] { (" ", 1, true) }, new[] { " " }));
        }
    }
}

using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The log's line for the game's mark of a scene (round 146):
    /// <see cref="SceneModeLine"/> says what it is for. One line at a scene's start and
    /// one at every change, in the game's own names, and none in between.
    /// </summary>
    public class SceneModeLineTests
    {
        private readonly SceneModeLine _line = new SceneModeLine();

        [Fact]
        public void A_scenes_first_mode_is_a_line_with_the_scenes_name()
        {
            Assert.Equal("Scene mode: StartUp. The scene is arena_empire_a.", _line.For("StartUp", "arena_empire_a"));
        }

        [Fact]
        public void The_same_mode_again_is_no_line()
        {
            _line.For("StartUp", "arena_empire_a");

            Assert.Null(_line.For("StartUp", "arena_empire_a"));
            Assert.Null(_line.For("StartUp", "arena_empire_a", atStart: true));
        }

        [Fact]
        public void A_change_is_a_line_that_names_the_mode_before_and_not_the_scene_again()
        {
            _line.For("StartUp", "arena_empire_a");

            Assert.Equal("Scene mode: Battle, after StartUp.", _line.For("Battle", "arena_empire_a"));
            Assert.Equal("Scene mode: StartUp, after Battle.", _line.For("StartUp", "arena_empire_a"));
            Assert.Null(_line.For("StartUp", "arena_empire_a"));
        }

        [Fact]
        public void A_change_the_game_makes_as_at_a_start_says_so()
        {
            _line.For("StartUp", "town_center");

            Assert.Equal("Scene mode: Battle, after StartUp, set as at the scene's start.", _line.For("Battle", "town_center", atStart: true));
        }

        [Fact]
        public void A_first_mode_the_game_sets_as_at_a_start_needs_no_word_for_it()
        {
            // The first line is the scene's start: the word would say nothing more.
            Assert.Equal("Scene mode: Battle. The scene is battle_terrain_a.", _line.For("Battle", "battle_terrain_a", atStart: true));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void A_scene_without_a_name_has_a_first_line_without_one(string? scene)
        {
            Assert.Equal("Scene mode: Conversation.", _line.For("Conversation", scene));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void No_mode_is_no_line_and_what_was_said_last_stays(string? mode)
        {
            Assert.Null(_line.For(mode, "town_center"));

            Assert.Equal("Scene mode: StartUp. The scene is town_center.", _line.For("StartUp", "town_center"));
            Assert.Null(_line.For(mode, "town_center"));
            Assert.Null(_line.For("StartUp", "town_center"));
            Assert.Equal("Scene mode: Stealth, after StartUp.", _line.For("Stealth", "town_center"));
        }

        [Fact]
        public void Every_scene_has_a_line_of_its_own()
        {
            // One of these lives as long as its scene: the next scene's first mode is said, also when it is the same.
            _line.For("StartUp", "town_center");

            Assert.Equal("Scene mode: StartUp. The scene is tavern_a.", new SceneModeLine().For("StartUp", "tavern_a"));
        }
    }
}

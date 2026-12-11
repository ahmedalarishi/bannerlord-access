using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The name a person is read by in the bracket lists (round 134). All five trainers of
    /// the tutorial carry the game's one name, Training Master, and a player could not find
    /// the trainer of the training they wanted. The owner chose a word of the mod's own for
    /// each, by the game's character id (StoryMode's TrainingFieldMissionController, v1.5.7),
    /// and for the two trainers of advanced melee the game's own words in its objectives:
    /// "You've successfully defeated rookie trainer. Go to veteran trainer." The rookie is
    /// the easy one, fought first; the veteran the normal one, fought second.
    /// </summary>
    public class PersonNamesTests
    {
        [Theory]
        [InlineData("tutorial_npc_basic_melee", "Melee trainer")]
        [InlineData("tutorial_npc_ranged", "Ranged trainer")]
        [InlineData("tutorial_npc_mounted_ai", "Mounted trainer")]
        [InlineData("tutorial_npc_advanced_melee_easy", "Rookie trainer")]
        [InlineData("tutorial_npc_advanced_melee_normal", "Veteran trainer")]
        public void EachTrainerOfTheTutorialIsReadByItsTraining(string characterId, string expected)
        {
            Assert.Equal(expected, PersonNames.Of(characterId, "Training Master"));
        }

        [Fact]
        public void AnyoneElseKeepsTheGamesName()
        {
            Assert.Equal("Townsman", PersonNames.Of("townsman_empire", "Townsman"));
            Assert.Equal("Townsman", PersonNames.Of(null, "Townsman"));
        }

        [Fact]
        public void AnIdIsMatchedWhole_NeverByAPart()
        {
            Assert.Equal("Training Master", PersonNames.Of("tutorial_npc_basic_melee_2", "Training Master"));
            Assert.Equal("Training Master", PersonNames.Of("TUTORIAL_NPC_BASIC_MELEE", "Training Master"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void SomeoneTheGameGivesNoName_IsACharacter(string? gamesName)
        {
            Assert.Equal("Character", PersonNames.Of("someone", gamesName));
        }

        [Fact]
        public void ATrainerKeepsTheirWord_EvenWithoutTheGamesName()
        {
            Assert.Equal("Melee trainer", PersonNames.Of("tutorial_npc_basic_melee", null));
        }
    }
}

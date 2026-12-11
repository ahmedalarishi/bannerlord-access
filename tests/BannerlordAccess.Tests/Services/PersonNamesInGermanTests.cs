using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The tutorial's trainers in German (round 137, the translation's fourth family). The game
    /// names all five "Ausbilder", its German for Training Master; the mod's word for each is
    /// German too, from the mod's own file, built from the game's own words for the trainings
    /// and for the trainers of its objectives. Anyone else keeps the game's name.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class PersonNamesInGermanTests
    {
        [Theory]
        [InlineData("tutorial_npc_basic_melee", "Nahkampfausbilder")]
        [InlineData("tutorial_npc_ranged", "Fernkampfausbilder")]
        [InlineData("tutorial_npc_mounted_ai", "Berittener Ausbilder")]
        [InlineData("tutorial_npc_advanced_melee_easy", "Unerfahrener Ausbilder")]
        [InlineData("tutorial_npc_advanced_melee_normal", "Erfahrener Ausbilder")]
        public void EachTrainerOfTheTutorial_IsNamedInGerman(string characterId, string expected)
        {
            using (SpokenLanguage.German())
            {
                Assert.Equal(expected, PersonNames.Of(characterId, "Ausbilder"));
            }
        }

        /// <summary>The translation's fifth family (round 139): someone the game gives no name is a character, in German.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void SomeoneTheGameGivesNoName_IsACharacterInGerman(string? gamesName)
        {
            using (SpokenLanguage.German())
            {
                Assert.Equal("Charakter", PersonNames.Of("someone", gamesName));
            }
        }

        /// <summary>The language is asked at every name: back in English, every trainer is as before.</summary>
        [Fact]
        public void AnyoneElseKeepsTheGamesName_AndBackInEnglish_TheTrainersAreAsTheyWere()
        {
            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                Assert.Equal("Stadtbewohner", PersonNames.Of("townsman_empire", "Stadtbewohner"));
                Assert.Equal("Nahkampfausbilder", PersonNames.Of("tutorial_npc_basic_melee", "Ausbilder"));

                spoken.Language.ActiveLanguage = "English";

                Assert.Equal("Melee trainer", PersonNames.Of("tutorial_npc_basic_melee", "Training Master"));
                Assert.Equal("Veteran trainer", PersonNames.Of("tutorial_npc_advanced_melee_normal", "Training Master"));
                Assert.DoesNotContain(spoken.Sink.Entries, entry => entry.Level >= LogLevel.Warning);
            }
        }
    }
}

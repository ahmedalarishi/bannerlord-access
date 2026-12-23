using System;
using System.Linq;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>The words for the list of a siege's engines and walls (round 163).</summary>
    public sealed class SiegeEngineWordsTests
    {
        /// <summary>A place is named before what stands on it, so it stays the same thing to the ear. A number tells it only from others of its kind.</summary>
        [Theory]
        [InlineData("AttackerRamSiegeMachine", 1, 1, "Ram's place")]
        [InlineData("AttackerTowerSiegeMachine", 1, 2, "Tower's place 1")]
        [InlineData("AttackerTowerSiegeMachine", 2, 2, "Tower's place 2")]
        [InlineData("AttackerRangedSiegeMachine", 4, 4, "Ranged place 4")]
        [InlineData("DefenderSiegeMachine", 3, 4, "Place 3")]
        public void APlace_IsNamedByWhatItIsFor(string type, int number, int ofItsKind, string name)
        {
            Assert.Equal(name, SiegeEngineWords.PlaceName(type, number, ofItsKind));
        }

        [Fact]
        public void AnEmptyPlace_SaysSo_InTheGamesWord()
        {
            Assert.Equal("Ram's place: Empty", SiegeEngineWords.Place("Ram's place", engine: null, new string[0]));
        }

        [Fact]
        public void AnEngine_StandsBehindItsPlace_ThenHowItStands()
        {
            Assert.Equal(
                "Tower's place 1: Siege Tower, In Progress: 0%, In Queue: 1",
                SiegeEngineWords.Place("Tower's place 1", "Siege Tower", new[] { "In Progress: 0%", "In Queue: 1" }));
            Assert.Equal("Place 2: Ballista", SiegeEngineWords.Place("Place 2", "Ballista", new string[0]));
        }

        [Fact]
        public void AWall_HasTheGamesWord_AndItsNumber()
        {
            Assert.Equal("Wall 1, Hit Points: 85% (425 / 500)", SiegeEngineWords.WallSection(1, new[] { "Hit Points: 85% (425 / 500)" }));
            Assert.Equal("Wall 2, Breached", SiegeEngineWords.WallSection(2, new[] { "Breached" }));
        }

        /// <summary>The button shows how many of a kind lie in the reserve, and no number where there is none.</summary>
        [Theory]
        [InlineData("Onager", 0, "Onager")]
        [InlineData("Onager", 1, "Onager, 1 in reserve")]
        [InlineData("Ballista", 3, "Ballista, 3 in reserve")]
        public void AKindToChoose_SaysHowManyAreInReserve(string kind, int inReserve, string words)
        {
            Assert.Equal(words, SiegeEngineWords.ToChoose(kind, inReserve));
        }

        /// <summary>The number is the one that the game says of the engine, rounded as the game rounds it.</summary>
        [Theory]
        [InlineData(0f, "0%")]
        [InlineData(0.4f, "40%")]
        [InlineData(0.996f, "100%")]
        public void ThrowingAnEngineAway_IsAskedFirst(float progress, string built)
        {
            Assert.Equal(
                $"This throws away the Battering Ram, {built} built. Enter does it, Escape keeps it.",
                SiegeEngineWords.AskFirst("Battering Ram", progress));
        }

        /// <summary>Who does not command hears of no key that would do nothing for them.</summary>
        [Fact]
        public void TheHint_NamesSpace_OnlyForTheOneWhoCommands()
        {
            Assert.Equal(
                "Up and Down browse. Space on a place of yours chooses what is built there. Period reads more. Left goes back, Escape closes.",
                SiegeEngineWords.Hint(playerCommands: true));
            Assert.Equal("Up and Down browse. Period reads more. Left or Escape closes.", SiegeEngineWords.Hint(playerCommands: false));
        }

        /// <summary>
        /// The mod tells the places apart by the names of the game's own kinds, read here from the
        /// game's files: every kind but the walls has a name, and none that the game does not have.
        /// </summary>
        [Fact]
        public void EveryKindOfPlaceThatTheGameHas_HasAName()
        {
            using var game = new GameMetadata();
            string[] kinds = game.Find("SandBox.ViewModelCollection.MapSiege.MapSiegePOIVM+POIType")
                .GetFields().Where(field => field.IsLiteral).Select(field => field.Name).ToArray();

            Assert.Equal(
                kinds.OrderBy(kind => kind, StringComparer.Ordinal),
                SiegeEngineWords.KindsOfPlaces.Append(SiegeEngineWords.WallKind).OrderBy(kind => kind, StringComparer.Ordinal));
        }
    }
}

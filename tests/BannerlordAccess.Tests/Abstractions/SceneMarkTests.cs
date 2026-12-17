using System;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions
{
    /// <summary>
    /// The game's marks of a scene, under the mod's own name (round 148): the combat mode goes
    /// by them, so a mark that a new version of the game adds has to be seen here and placed.
    /// </summary>
    public sealed class SceneMarkTests
    {
        [Fact]
        public void Every_mark_of_the_games_has_its_name_and_its_number_here_and_no_other()
        {
            using (var game = new GameMetadata())
            {
                string[] ofTheGame = game.Find("TaleWorlds.Core.MissionMode")
                    .GetFields(BindingFlags.Public | BindingFlags.Static)
                    .Select(mark => $"{mark.Name} = {Convert.ToInt32(mark.GetRawConstantValue())}")
                    .ToArray();

                Assert.Contains("Battle = 2", ofTheGame);
                Assert.Equal(ofTheGame, Enum.GetValues(typeof(SceneMark)).Cast<SceneMark>().Select(mark => $"{mark} = {(int)mark}"));
            }
        }
    }
}

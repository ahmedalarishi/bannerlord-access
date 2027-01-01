using System;
using BannerlordAccess.Tests.Narration;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions.Adapters
{
    /// <summary>
    /// The things to use that belong to no machine (round 179). Their reader asks the scene and
    /// cannot run offline. What it passes over is held to the game here, and that both lists of
    /// a scene ask this one reader is read from the source.
    /// </summary>
    public sealed class LoneUsePointsTests : IDisposable
    {
        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        /// <summary>
        /// The reader passes over standing points, which belong to machines, and items, which lie
        /// about: both have readers of their own. Were the call for the troops one of them, this
        /// reader would leave it out.
        /// </summary>
        [Fact]
        public void The_call_for_the_troops_is_neither_a_standing_point_nor_an_item()
        {
            Assert.Equal(
                "TaleWorlds.MountAndBlade.UsableMissionObject",
                _game.Find("SandBox.Objects.Usables.StealthAreaUsePoint").BaseType!.FullName);
        }

        /// <summary>F acts on what was chosen with the brackets once the nearby list has it by the same id, and the reader makes that id.</summary>
        [Theory]
        [InlineData("UsePointNavTargetSource")]
        [InlineData("NearbyInteractableSource")]
        public void The_brackets_and_the_nearby_list_ask_the_one_reader(string list)
        {
            Assert.Contains("LoneUsePoints.Gather(", RepositoryTree.Text($"src/BannerlordAccess/Abstractions/Adapters/{list}.cs"));
        }
    }
}

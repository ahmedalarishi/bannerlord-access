using System;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions.Adapters
{
    /// <summary>
    /// The game's map camera has what the mod asks it for by name when the game itself has sent it
    /// to a place (round 162): the mode of such a camera, its point and its goal. A name that a game
    /// update takes away would leave a notice's place unsaid, and nothing in the build would say so.
    /// </summary>
    public sealed class MapLookupAdapterTests : IDisposable
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string Point = "TaleWorlds.Library.Vec3";

        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        [Fact]
        public void The_cameras_mode_its_point_and_its_goal_are_the_games()
        {
            Type camera = _game.Find("SandBox.View.Map.MapCameraView");

            Type? modes = camera.GetProperty("CurrentCameraFollowMode", Members)?.PropertyType;
            Assert.NotNull(modes);
            Assert.Contains(MapLookupAdapter.SentToAPoint, modes!.GetFields(BindingFlags.Public | BindingFlags.Static).Select(mode => mode.Name));

            Assert.Equal(Point, camera.GetField("_cameraTarget", Members)?.FieldType.FullName);
            Assert.Equal(Point, camera.GetProperty("IdealCameraTarget", Members)?.PropertyType.FullName);
        }
    }
}

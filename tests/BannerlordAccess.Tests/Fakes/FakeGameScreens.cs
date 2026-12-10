using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The game's screens as the tests set them: the screen on top, the keyboard's layer, a load and a pause.</summary>
    public sealed class FakeGameScreens : IGameScreens
    {
        public string TopScreenName { get; set; } = "MapScreen";

        public string KeyboardOwner { get; set; } = "MapLayer";

        public bool IsLoading { get; set; }

        public bool IsPaused { get; set; }
    }
}

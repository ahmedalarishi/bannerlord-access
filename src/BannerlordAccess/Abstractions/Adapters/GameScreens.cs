using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game's screens behind the <see cref="IGameScreens"/> seam (round 132; the start read
    /// them itself before): the screen manager, the loading window and the engine's pause,
    /// asked anew at every call.
    /// </summary>
    internal sealed class GameScreens : IGameScreens
    {
        public string TopScreenName => ScreenManager.TopScreen?.GetType().Name ?? "no screen";

        public string KeyboardOwner => ScreenManager.FocusedLayer?.Name ?? "nothing";

        public bool IsLoading => TaleWorlds.Engine.LoadingWindow.IsLoadingWindowActive;

        public bool IsPaused => MBCommon.IsPaused;
    }
}

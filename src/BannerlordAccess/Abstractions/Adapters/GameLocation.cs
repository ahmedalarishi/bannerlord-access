using TaleWorlds.Core;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game's screen and state managers behind IGameLocation. Type-NAME checks keep
    /// the mod free of a SandBox assembly reference (MapScreen lives there).
    /// </summary>
    public sealed class GameLocation : IGameLocation
    {
        public const string MapScreenTypeFullName = "SandBox.View.Map.MapScreen";

        public const string CharacterCreationStateName = "CharacterCreationState";

        public bool IsOnCampaignMap =>
            ScreenManager.TopScreen?.GetType().FullName == MapScreenTypeFullName;

        public bool IsInCharacterCreation =>
            GameStateManager.Current?.ActiveState?.GetType().Name == CharacterCreationStateName;
    }
}

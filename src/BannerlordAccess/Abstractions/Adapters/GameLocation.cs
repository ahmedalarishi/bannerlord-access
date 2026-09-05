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

        public bool IsOnCampaignMap => TopMapScreen() != null;

        public bool IsInCharacterCreation =>
            GameStateManager.Current?.ActiveState?.GetType().Name == CharacterCreationStateName;

        /// <summary>The campaign map screen when it is the top screen, as an object (its type stays unreferenced); null otherwise.</summary>
        internal static object? TopMapScreen()
        {
            ScreenBase? top = ScreenManager.TopScreen;
            return top != null && top.GetType().FullName == MapScreenTypeFullName ? top : null;
        }
    }
}

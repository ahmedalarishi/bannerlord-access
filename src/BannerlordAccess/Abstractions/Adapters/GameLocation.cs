using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game's screen and state managers behind IGameLocation. Type-NAME checks keep
    /// the mod free of a SandBox assembly reference (MapScreen lives there).
    /// </summary>
    public sealed class GameLocation : IGameLocation
    {
        public const string CharacterCreationStateName = "CharacterCreationState";

        /// <summary>The game state behind the main menu (TaleWorlds.MountAndBlade.InitialState).</summary>
        public const string MainMenuStateName = "InitialState";

        public bool IsOnCampaignMap => TopMapScreen() != null;

        public bool IsInCharacterCreation =>
            GameStateManager.Current?.ActiveState?.GetType().Name == CharacterCreationStateName;

        public bool IsAtMainMenu =>
            GameStateManager.Current?.ActiveState?.GetType().Name == MainMenuStateName;

        public bool IsInScene => Mission.Current != null;

        /// <summary>The campaign map screen when it is the top screen, as an object (its type stays unreferenced); null otherwise.</summary>
        internal static object? TopMapScreen()
        {
            ScreenBase? top = ScreenManager.TopScreen;
            return top != null && top.GetType().FullName == GameScreenTypes.Map ? top : null;
        }
    }
}

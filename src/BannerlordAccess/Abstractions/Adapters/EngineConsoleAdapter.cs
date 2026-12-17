using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The engine's own console window as the engine's and the game's calls give it (round 149).
    /// Their immediate question about a key goes to Windows, and so past the engine's hiding:
    /// the engine turns the key's place on the keyboard into Windows' code for it first.
    /// </summary>
    internal sealed class EngineConsoleAdapter : IEngineConsole
    {
        /// <summary>The engine's command that opens and shuts the window. It answers "Ok." whichever it did.</summary>
        private const string SwitchCommand = "close";

        public bool IsTheGameInFront => ScreenManager.IsWindowFocused;

        public bool IsDownForWindows(Key key) => TaleWorlds.InputSystem.Input.IsKeyDownImmediate((InputKey)(int)key);

        public void SwitchTheWindow() => Utilities.ExecuteCommandLineCommand(SwitchCommand);
    }
}

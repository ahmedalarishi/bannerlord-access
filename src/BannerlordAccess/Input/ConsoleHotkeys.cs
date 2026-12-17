using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The keys of the mod's console (round 149), live while it is the screen in front. The one
    /// that opens and closes it is not here: the engine hides it from the game, and
    /// EngineConsoleWatch notices it. Escape is the dialog's own.
    ///
    /// While Alt is held nothing acts. Alt plus Tab leaves the game for another window, and its
    /// Tab would complete what is typed.
    /// </summary>
    internal sealed class ConsoleHotkeys
    {
        private readonly KeyReader _keys;
        private readonly ConsoleWindow _console;
        private readonly Func<bool> _isAltHeld;
        private readonly FirstPressed _whileUp;
        private bool _enterWentDownHere;

        internal ConsoleHotkeys(KeyReader keys, ConsoleWindow console, Func<bool> isAltHeld)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _console = console ?? throw new ArgumentNullException(nameof(console));
            _isAltHeld = isAltHeld ?? throw new ArgumentNullException(nameof(isAltHeld));
            _whileUp = new FirstPressed(keys, WhenAHeldKeyIsOver)
            {
                { ConsoleActions.Run, () => _enterWentDownHere = true },
                { ConsoleActions.Complete, () => console.Complete(+1), () => console.Complete(+1) },
                { ConsoleActions.CompleteBack, () => console.Complete(-1), () => console.Complete(-1) },
                { ConsoleActions.EarlierCommand, () => console.OtherCommand(-1), () => console.OtherCommand(-1, goesOn: true) },
                { ConsoleActions.LaterCommand, () => console.OtherCommand(+1), () => console.OtherCommand(+1, goesOn: true) },
                { ConsoleActions.NextLine, () => console.OtherLine(+1), () => console.OtherLine(+1, goesOn: true) },
                { ConsoleActions.PreviousLine, () => console.OtherLine(-1), () => console.OtherLine(-1, goesOn: true) },
            };
        }

        /// <param name="dt">How long the frame took, in seconds.</param>
        internal void Tick(float dt)
        {
            if (!_console.IsUp || _isAltHeld())
            {
                _enterWentDownHere = false;
                _whileUp.GiveWay();
                return;
            }

            if (_enterWentDownHere && _keys.CameUp(ConsoleActions.Run))
            {
                _enterWentDownHere = false;
                _console.Run();
                return;
            }

            _whileUp.Act(dt);
        }

        private void WhenAHeldKeyIsOver(bool itWentOn)
        {
            if (itWentOn)
            {
                _console.SayAgain();
            }
        }
    }
}

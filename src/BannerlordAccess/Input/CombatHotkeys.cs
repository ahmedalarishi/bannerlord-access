using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The fight's keys (round 135; read in the combat patch until then): which moves are
    /// asked for. A key acts as long as it is held: an attack goes on, and with a ranged
    /// weapon holding draws and letting go shoots. The combat patch hands the moves to the
    /// game. Which key is which move, and why, stands in the catalog, Services/SceneActions.
    /// </summary>
    internal static class CombatHotkeys
    {
        private static readonly (KeyAction Action, CombatKeys Move)[] Moves =
        {
            (SceneActions.SwingLeft, CombatKeys.SwingLeft),
            (SceneActions.SwingRight, CombatKeys.SwingRight),
            (SceneActions.Overhead, CombatKeys.Overhead),
            (SceneActions.Thrust, CombatKeys.Thrust),
            (SceneActions.Block, CombatKeys.Block),
        };

        /// <summary>The moves whose keys are held in this frame.</summary>
        internal static CombatKeys Held(KeyReader keys)
        {
            CombatKeys held = CombatKeys.None;
            foreach ((KeyAction action, CombatKeys move) in Moves)
            {
                if (keys.IsHeld(action))
                {
                    held |= move;
                }
            }

            return held;
        }
    }

    /// <summary>The moves of the fight's keys: a swing to either side, from above, a thrust, a block.</summary>
    [Flags]
    internal enum CombatKeys
    {
        None = 0,
        SwingLeft = 1,
        SwingRight = 2,
        Overhead = 4,
        Thrust = 8,
        Block = 16,
    }
}

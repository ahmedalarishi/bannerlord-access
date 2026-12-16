using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The fight's keys (round 135; read in the combat patch until then), the user's layout,
    /// two clusters that do the same: the letters J = left swing, L = right swing, I =
    /// overhead, K = thrust, H = block; and the numpad mirror Numpad7/9/8/5 with Numpad0 =
    /// block (spatially: the left key left of the overhead key, the right key right of it,
    /// the thrust below the centre, the block under the thumb). Numpad1 to 4 stay the game's
    /// own weapon-slot keys and NumpadPlus/Minus its camera zoom (decompile-verified:
    /// CombatHotKeyCategory), which is why the attack row sits on 7/8/9: Numpad4 as "swing
    /// left" would also switch weapons. The numpad needs NumLock on; with it off, NVDA's own
    /// hook takes those keys. A key acts as long as it is held: an attack goes on, and with a
    /// ranged weapon holding draws and letting go shoots. The combat patch hands the moves to
    /// the game; this table says which key asks for which.
    /// </summary>
    internal static class CombatHotkeys
    {
        /// <summary>The moves whose keys are held in this frame.</summary>
        internal static CombatKeys Held(IInputSource input)
        {
            CombatKeys held = CombatKeys.None;
            if (input.IsKeyDown(Key.J) || input.IsKeyDown(Key.Numpad7))
            {
                held |= CombatKeys.SwingLeft;
            }

            if (input.IsKeyDown(Key.L) || input.IsKeyDown(Key.Numpad9))
            {
                held |= CombatKeys.SwingRight;
            }

            if (input.IsKeyDown(Key.I) || input.IsKeyDown(Key.Numpad8))
            {
                held |= CombatKeys.Overhead;
            }

            if (input.IsKeyDown(Key.K) || input.IsKeyDown(Key.Numpad5))
            {
                held |= CombatKeys.Thrust;
            }

            if (input.IsKeyDown(Key.H) || input.IsKeyDown(Key.Numpad0))
            {
                held |= CombatKeys.Block;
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

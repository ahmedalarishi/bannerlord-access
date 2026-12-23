using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The row on which the player left a screen for something that began there, a talk on the party
    /// screen (round 164). The game makes that screen anew when they come back, so nothing of the
    /// first one can be asked. What the screen is made over outlives it, and the row is kept with
    /// that: another screen of the same kind never begins at it. It is held weakly, since behind it
    /// stands the whole campaign, and the mod outlives a campaign.
    /// </summary>
    internal sealed class RowToComeBackTo
    {
        private readonly WeakReference _madeOver = new WeakReference(null);
        private object? _row;

        /// <param name="madeOver">What the game makes the screen over, now and when the player comes back.</param>
        /// <param name="row">The row's identity in the list (PanelRow.Identity).</param>
        internal void Keep(object? madeOver, object row)
        {
            _madeOver.Target = madeOver;
            _row = row;
        }

        /// <summary>The row for a screen that opens over this, once; null where nobody left such a one.</summary>
        internal object? Take(object? madeOver)
        {
            if (madeOver == null || !ReferenceEquals(_madeOver.Target, madeOver))
            {
                return null;
            }

            _madeOver.Target = null;
            return _row;
        }
    }
}

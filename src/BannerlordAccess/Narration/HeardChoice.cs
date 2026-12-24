namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What was said last on a row where U waits for it. Where U does one of several things,
    /// Left and Right say which: a troop's upgrade path, or a button on a hero's card. On an
    /// animal in the inventory U itself says how many it would slaughter (round 165). It counts
    /// on that row alone, and while the cursor stays there (round 159 for heroes, round 160 for
    /// troops, the owner's word). A player who comes back to the row later may not remember what
    /// they heard, and neither an upgrade nor an execution can be taken back once the screen is
    /// confirmed, and a slaughter not even before that.
    /// </summary>
    internal sealed class HeardChoice
    {
        private object? _row;
        private object? _choice;

        /// <summary>What was heard on this row; null where nothing was, or something on another row since.</summary>
        internal object? On(object row) => ReferenceEquals(_row, row) ? _choice : null;

        internal void Keep(object row, object choice)
        {
            _row = row;
            _choice = choice;
        }

        /// <summary>The cursor landed on a row, on the same one or on another.</summary>
        internal void Forget()
        {
            _row = null;
            _choice = null;
        }

        /// <summary>
        /// The place that a press of Left or Right comes to: round again at both ends, and from
        /// no place, which is below nought, to the first one or the last.
        /// </summary>
        internal static int Beside(int place, int direction, int count) => place < 0
            ? (direction > 0 ? 0 : count - 1)
            : ((place + direction) % count + count) % count;
    }
}

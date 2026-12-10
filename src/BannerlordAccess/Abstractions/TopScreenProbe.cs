namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// One look at the screen the mod narrates on top (round 131, for the unattended tour):
    /// its name, which screen it is, how many rows it shows, where the cursor stands, and the
    /// own text of the row under the cursor. Taken anew at every step, never kept.
    /// </summary>
    public sealed class TopScreenProbe
    {
        public TopScreenProbe(string screenName, object identity, int rowCount, int position, string? rowText)
        {
            ScreenName = screenName;
            Identity = identity;
            RowCount = rowCount;
            Position = position;
            RowText = rowText;
        }

        /// <summary>The name the mod gives the screen, as its log says it.</summary>
        public string ScreenName { get; }

        /// <summary>The game's view model behind the screen: the same object for as long as the screen stands.</summary>
        public object Identity { get; }

        /// <summary>How many rows the screen shows now.</summary>
        public int RowCount { get; }

        /// <summary>The cursor's place among the rows, from 0; -1 above the first row, and where its row is gone.</summary>
        public int Position { get; }

        /// <summary>The row's own text, without its place or its marks; null where the cursor stands on no row.</summary>
        public string? RowText { get; }
    }
}

namespace BannerlordAccess.Services
{
    /// <summary>One line of a panel that stays on the screen, as the game has it now (ScreenDescriptor.OverlayLines).</summary>
    public readonly struct PanelLine
    {
        /// <param name="text">The line; null or empty where the panel shows none there.</param>
        /// <param name="onlyWithTheWhole">A change of this line alone is not said. The whole panel reads it.</param>
        /// <param name="asAChange">What is said when the line has changed, where that is shorter than the line: a countdown's bare number.</param>
        public PanelLine(string? text, bool onlyWithTheWhole = false, string? asAChange = null)
        {
            Text = text;
            OnlyWithTheWhole = onlyWithTheWhole;
            AsAChange = asAChange;
        }

        public string? Text { get; }

        public bool OnlyWithTheWhole { get; }

        /// <summary>Null where the line itself is said at its change.</summary>
        public string? AsAChange { get; }
    }
}

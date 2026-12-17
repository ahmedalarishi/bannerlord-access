namespace BannerlordAccess.Services
{
    /// <summary>One line of a panel that stays on the screen, as the game has it now (ScreenDescriptor.OverlayLines).</summary>
    public readonly struct PanelLine
    {
        /// <param name="text">The line; null or empty where the panel shows none there.</param>
        /// <param name="onlyWithTheWhole">A change of this line alone is not said. The whole panel reads it.</param>
        public PanelLine(string? text, bool onlyWithTheWhole = false)
        {
            Text = text;
            OnlyWithTheWhole = onlyWithTheWhole;
        }

        public string? Text { get; }

        public bool OnlyWithTheWhole { get; }
    }
}

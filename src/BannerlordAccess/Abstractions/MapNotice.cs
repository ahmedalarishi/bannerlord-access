namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// One notice of the campaign map (round 158): a picture at the screen's edge, with a text
    /// that a sighted player reads with the mouse over it. Read from the game each time it is
    /// needed, never kept.
    /// </summary>
    internal sealed class MapNotice
    {
        /// <param name="kind">The name of the game's own type for it, such as "PeaceOfferMapNotification".</param>
        /// <param name="title">The game's title of it, which the map draws nowhere, such as "Peace Offer".</param>
        /// <param name="text">The text a sighted player reads with the mouse over the picture. It may hold the game's markup.</param>
        public MapNotice(string kind, string? title, string? text)
        {
            Kind = kind;
            Title = title ?? string.Empty;
            Text = text ?? string.Empty;
        }

        public string Kind { get; }

        public string Title { get; }

        public string Text { get; }
    }
}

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

        /// <summary>The game's own picture of it, by which the list knows it again; null for one that has only just come.</summary>
        public object? Item { get; set; }

        /// <summary>The game does not let it be put away: it has to be opened.</summary>
        public bool HasToBeOpened { get; set; }

        /// <summary>The game gave this one no click of its own: there is nothing more to show.</summary>
        public bool HasNoClick { get; set; }

        /// <summary>A menu of the map's is up: the game's camera does not follow a click then.</summary>
        public bool IsUnderAMenu { get; set; }

        /// <summary>The player belongs to no kingdom: the game opens no kingdom screen for them.</summary>
        public bool IsWithoutAKingdom { get; set; }

        /// <summary>
        /// The settlement that the game's click turns the map's camera to, by the id the map's
        /// brackets have for it (<see cref="MapDestination.Id"/>). Null for every other notice.
        /// </summary>
        public string? PlaceId { get; set; }
    }
}

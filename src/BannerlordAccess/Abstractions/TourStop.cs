namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// One screen of the unattended tour (round 131), as a declaration: how the game opens it,
    /// how the tour tells that it is open, and the call that the screen's Escape ends in. The
    /// names are the game's; TourStops holds the list, and a contract test holds each name to
    /// the game's own types.
    /// </summary>
    public sealed class TourStop
    {
        public TourStop(string name, string screenType, string closeCall)
        {
            Name = name;
            ScreenType = screenType;
            CloseCall = closeCall;
        }

        /// <summary>What the log calls it, such as "the inventory".</summary>
        public string Name { get; }

        /// <summary>The full name of the type of the map bar's element that opens it, as a click on the bar does; null where the map screen's own call does.</summary>
        public string? BarElement { get; set; }

        /// <summary>The map screen's call that opens it, where no element of the bar does.</summary>
        public string? OpenCall { get; set; }

        /// <summary>The full name of the top screen's type while it is open.</summary>
        public string ScreenType { get; }

        /// <summary>For a view that opens on the map screen: the member path, on that screen, of the flag that says it is open.</summary>
        public string? OpenFlag { get; set; }

        /// <summary>The member path, on the top screen, of the call its Escape ends in when nothing else is open on it.</summary>
        public string CloseCall { get; }
    }
}

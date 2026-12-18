using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A place where keys work (round 146): those of the manual's "Every key, by where you
    /// are", under the manual's own headings. A place lies within another where the other's
    /// keys work too: the smithy is a screen. One chord can belong to two actions only where
    /// their places never meet, as M does on the map and in a scene.
    /// </summary>
    internal sealed class KeyPlace
    {
        internal static readonly KeyPlace Anywhere = new KeyPlace("Anywhere", "Anywhere", within: null);
        internal static readonly KeyPlace Screen = new KeyPlace("Screen", "On any menu or screen", Anywhere);
        internal static readonly KeyPlace Smithy = new KeyPlace("Smithy", "In the smithy", Screen);
        internal static readonly KeyPlace Map = new KeyPlace("Map", "On the campaign map", Anywhere);
        internal static readonly KeyPlace Scene = new KeyPlace("Scene", "In a scene", Anywhere);
        internal static readonly KeyPlace Quiz = new KeyPlace("Quiz", "In the hearing quiz", Screen);

        /// <summary>Not within the screens: their keys are typed there, or are the console's own (round 149).</summary>
        internal static readonly KeyPlace Console = new KeyPlace("Console", "In the console", Anywhere);

        /// <summary>Not within the screens either: in the game's text field the arrows, Home and End move its cursor (round 150).</summary>
        internal static readonly KeyPlace TextBox = new KeyPlace("TextBox", "In a text box", Anywhere);

        /// <summary>The places in the manual's order.</summary>
        internal static readonly IReadOnlyList<KeyPlace> All = new[] { Anywhere, Screen, Smithy, Map, Scene, Quiz, Console, TextBox };

        private readonly KeyPlace? _within;

        private KeyPlace(string id, string name, KeyPlace? within)
        {
            Id = id;
            Name = name;
            _within = within;
        }

        /// <summary>The first part of the ids of its actions.</summary>
        internal string Id { get; }

        /// <summary>Its heading in the manual.</summary>
        internal string Name { get; }

        /// <summary>Whether the keys of another place work here too. A place lies within itself.</summary>
        internal bool LiesWithin(KeyPlace place) => this == place || (_within != null && _within.LiesWithin(place));

        /// <summary>Whether an action of each can be live at once.</summary>
        internal bool Overlaps(KeyPlace other) => LiesWithin(other) || other.LiesWithin(this);
    }
}

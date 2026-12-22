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
        // Whether a player can change the keys of a place's actions is the owner's word of
        // round 153: the keys of every menu and screen stay as they are, and so do those of the
        // quiz, the console and a text box.
        internal static readonly KeyPlace Anywhere = new KeyPlace("Anywhere", "Anywhere", within: null, keysCanChange: true);
        internal static readonly KeyPlace Screen = new KeyPlace("Screen", "On any menu or screen", Anywhere, keysCanChange: false);
        internal static readonly KeyPlace Smithy = new KeyPlace("Smithy", "In the smithy", Screen, keysCanChange: true);
        /// <summary>
        /// Its keys also work under the screens over it: F1 to F4 on its menus, and every key of
        /// its own on a wait with nothing to choose, such as captivity's, and on any menu that the
        /// player turned to the map from (MapStatusHotkeys, MapKeysReach).
        /// </summary>
        internal static readonly KeyPlace Map = new KeyPlace("Map", "On the campaign map", Anywhere, keysCanChange: true, alsoUnder: Screen);
        internal static readonly KeyPlace Scene = new KeyPlace("Scene", "In a scene", Anywhere, keysCanChange: true);
        internal static readonly KeyPlace Quiz = new KeyPlace("Quiz", "In the hearing quiz", Screen, keysCanChange: false);

        /// <summary>Not within the screens: their keys are typed there, or are the console's own (round 149).</summary>
        internal static readonly KeyPlace Console = new KeyPlace("Console", "In the console", Anywhere, keysCanChange: false);

        /// <summary>Not within the screens either: in the game's text field the arrows, Home and End move its cursor (round 150).</summary>
        internal static readonly KeyPlace TextBox = new KeyPlace("TextBox", "In a text box", Anywhere, keysCanChange: false);

        /// <summary>The places in the manual's order.</summary>
        internal static readonly IReadOnlyList<KeyPlace> All = new[] { Anywhere, Screen, Smithy, Map, Scene, Quiz, Console, TextBox };

        private readonly KeyPlace? _within;
        private readonly KeyPlace? _alsoUnder;

        private KeyPlace(string id, string name, KeyPlace? within, bool keysCanChange, KeyPlace? alsoUnder = null)
        {
            Id = id;
            Name = name;
            _within = within;
            KeysCanChange = keysCanChange;
            _alsoUnder = alsoUnder;
        }

        /// <summary>The first part of the ids of its actions.</summary>
        internal string Id { get; }

        /// <summary>Its heading in the manual.</summary>
        internal string Name { get; }

        /// <summary>Whether a player can change the keys of its actions (round 153), but for those its catalog declares fixed.</summary>
        internal bool KeysCanChange { get; }

        /// <summary>Whether the keys of another place work here too. A place lies within itself.</summary>
        internal bool LiesWithin(KeyPlace place) => this == place || (_within != null && _within.LiesWithin(place));

        /// <summary>Whether an action of each can be live at once.</summary>
        internal bool Overlaps(KeyPlace other) => LiesWithin(other) || other.LiesWithin(this);

        /// <summary>
        /// Whether a key a player chooses for an action of one can meet the keys of the other
        /// (round 153): where they overlap, and where the keys of one also work under the
        /// screens of the other, as the map's do. The catalog's own keys are held to
        /// <see cref="Overlaps"/>: F1, Home and Period are the map's and the screens' both.
        /// </summary>
        internal bool CanMeet(KeyPlace other) =>
            Overlaps(other) || (_alsoUnder != null && other.LiesWithin(_alsoUnder)) || (other._alsoUnder != null && LiesWithin(other._alsoUnder));
    }
}

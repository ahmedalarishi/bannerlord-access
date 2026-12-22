using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What Escape does on a screen of the game's, in place of what the game does with the key
    /// there (round 160, the owner's word on two of them): an offer of marriage asks before it is
    /// declined, and a child's education goes back a page, where the game opens its menu.
    ///
    /// It runs from the game's own methods that hear the key (<see cref="HeardIn"/>), in place of
    /// what they do, and from nowhere else. So where one of them cannot be held, the key there is
    /// the game's as before, and never does both (Hooks/HarmonyPatches/OwnKeysPatch.cs).
    /// </summary>
    internal sealed class ScreenEscape
    {
        /// <summary>The field in which a view of the game's holds its screen's view model: how the patch tells whose key it is.</summary>
        internal const string ScreenOfAView = "_dataSource";

        /// <param name="method">The method of the view model that it runs, one without parameters.</param>
        internal ScreenEscape(string method)
        {
            Method = method ?? throw new ArgumentNullException(nameof(method));
        }

        internal string Method { get; }

        /// <summary>
        /// The methods of the game's, each with its type, that hear Escape on this screen: the
        /// view's look at its keys in every frame, and for a view of the map what the map asks it.
        /// The mod's Enter is kept from them too, where the screen has one.
        /// </summary>
        internal IReadOnlyList<(string Type, string Method)> HeardIn { get; set; } = Array.Empty<(string, string)>();

        /// <summary>
        /// Asked before the method runs, naming both keys: Enter runs it, and Escape keeps things
        /// as they are. Null where the method runs as the key comes up.
        /// </summary>
        internal string? Question { get; set; }

        /// <summary>Said once the screen has gone with it, and never while the screen stays.</summary>
        internal string? WhenGone { get; set; }
    }
}

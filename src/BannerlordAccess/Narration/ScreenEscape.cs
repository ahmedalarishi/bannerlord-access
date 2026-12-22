using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What Escape does on a screen of the game's, in place of what the game does with the key
    /// there (round 160, the owner's word on two of them): a child's education goes back a page,
    /// where the game opens its menu, and an offer of marriage opens that menu, where the game
    /// declines the offer at once.
    ///
    /// It is done from the game's own methods that hear the key (<see cref="HeardIn"/>), in place
    /// of what they do, and from nowhere else. So where one of them cannot be held, the key there
    /// is the game's as before, and never does both (Hooks/HarmonyPatches/OwnKeysPatch.cs).
    /// </summary>
    internal sealed class ScreenEscape
    {
        /// <summary>The field in which a view of the game's holds its screen's view model: how the patch tells whose key it is.</summary>
        internal const string ScreenOfAView = "_dataSource";

        /// <summary>
        /// The map screen's own call that opens the game's menu. The map makes it itself at Escape,
        /// but does not hear the key while a view over it has the keyboard (MapScreen, read from the
        /// game's code, v1.5.7).
        /// </summary>
        internal const string MapsMenu = "OpenEscapeMenu";

        /// <param name="method">The method of the view model that it runs, one without parameters.</param>
        internal ScreenEscape(string method)
        {
            Method = method ?? throw new ArgumentNullException(nameof(method));
        }

        private ScreenEscape()
        {
        }

        /// <summary>Escape opens the game's menu over the screen, as it does on the map.</summary>
        internal static ScreenEscape OpensTheGamesMenu(params (string Type, string Method)[] heardIn) => new ScreenEscape { HeardIn = heardIn };

        /// <summary>The method of the view model that it runs; null where it opens the game's menu.</summary>
        internal string? Method { get; }

        /// <summary>
        /// The methods of the game's, each with its type, that hear Escape on this screen: the
        /// view's look at its keys in every frame, and for a view of the map what the map asks it.
        /// The mod's Enter is kept from them too, where the screen has one.
        /// </summary>
        internal IReadOnlyList<(string Type, string Method)> HeardIn { get; set; } = Array.Empty<(string, string)>();

        /// <summary>Said once the screen has gone with the method, and never while the screen stays.</summary>
        internal string? WhenGone { get; set; }
    }
}

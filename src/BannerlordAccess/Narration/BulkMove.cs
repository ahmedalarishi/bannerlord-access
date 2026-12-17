using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// One of the game's methods on a screen that move many things at once (round 147, the
    /// owner's choice). The game runs it for a key of its own and for a button alike, "Transfer
    /// All Troops" for one, and shows what came of it only in its changed lists. The screen's
    /// declaration names the method, and a patch over it has the outcome said
    /// (Hooks/HarmonyPatches/BulkMovePatch.cs).
    /// </summary>
    public sealed class BulkMove
    {
        /// <param name="method">The view model's method, which has no parameters.</param>
        /// <param name="watch">Looks at the screen before the move, and gives back what says, after it, what was moved.</param>
        public BulkMove(string method, Func<object, LogService, Func<string>> watch)
        {
            Method = method;
            Watch = watch;
        }

        public string Method { get; }

        public Func<object, LogService, Func<string>> Watch { get; }
    }
}

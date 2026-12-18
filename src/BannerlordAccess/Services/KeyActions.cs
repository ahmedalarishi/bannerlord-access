using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The catalog of the mod's keys (round 146, the first stage of docs/INPUT-SYSTEM.md):
    /// everything a player can do with a key, one entry each, in a class for each place. The
    /// key tables ask for these and name no key themselves; the manual's "Every key, by where
    /// you are" is held to them. A new key is an entry here, and a line in its table.
    /// </summary>
    internal static class KeyActions
    {
        /// <summary>Every action, place by place in the manual's order.</summary>
        internal static readonly IReadOnlyList<KeyAction> All = new[]
        {
            AnywhereActions.All, ScreenActions.All, SmithyActions.All, MapActions.All, SceneActions.All, QuizActions.All,
            ConsoleActions.All, TextBoxActions.All,
        }.SelectMany(place => place).ToArray();
    }
}

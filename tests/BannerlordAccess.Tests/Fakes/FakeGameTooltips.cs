using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's tooltips as the tests hear them: each names the thing the mouse is over and what
    /// the screen handed the game beside it, as in "Derthert's men (True, False)". A thing in
    /// <see cref="ShowsNothing"/> has none.
    /// </summary>
    internal sealed class FakeGameTooltips : IGameTooltips
    {
        public HashSet<object> ShowsNothing { get; } = new HashSet<object>();

        public string? Over(object thing, params object[] switches) =>
            ShowsNothing.Contains(thing) ? null : $"{thing} ({string.Join(", ", switches)})";
    }
}

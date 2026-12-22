using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Declares that the player can turn from a screen to the map's own keys, and back (round 158,
    /// the owner's word): a menu over the map, also one in which time stands (round 159). One key
    /// does both (<see cref="MapActions.TurnToTheMap"/>). The screen stays as it is, with its
    /// cursor, and only whose keys act changes (<see cref="MapKeysReach.TurnedTo"/>). The
    /// coordinator does the rest for any screen that declares this (NarrationCoordinator.MapTurn).
    /// </summary>
    internal sealed class MapTurn
    {
        private readonly Func<bool, string> _onTheMap;
        private readonly Func<string> _atRest;
        private readonly Func<object, LogService, string?> _noTurn;

        /// <param name="whyNot">Why the player cannot turn from the screen as it is now, for the log; null where they can.</param>
        /// <param name="shows">What the screen shows now, by the game's name for it. A turn is over once that is another.</param>
        /// <param name="onTheMap">What is said as the player turns, by whether the game runs time there: where they are now, and the keys.</param>
        /// <param name="atRest">What a key of the screen's own says while the player is on the map.</param>
        /// <param name="noTurn">What the key for the turn says on the screen while the player cannot turn from it; null where there is nothing more to say than that it does nothing.</param>
        internal MapTurn(
            Func<object, LogService, string?> whyNot, Func<object, LogService, string?> shows, Func<bool, string> onTheMap, Func<string> atRest,
            Func<object, LogService, string?> noTurn)
        {
            WhyNot = whyNot ?? throw new ArgumentNullException(nameof(whyNot));
            Shows = shows ?? throw new ArgumentNullException(nameof(shows));
            _onTheMap = onTheMap ?? throw new ArgumentNullException(nameof(onTheMap));
            _atRest = atRest ?? throw new ArgumentNullException(nameof(atRest));
            _noTurn = noTurn ?? throw new ArgumentNullException(nameof(noTurn));
        }

        internal Func<object, LogService, string?> WhyNot { get; }

        internal Func<object, LogService, string?> Shows { get; }

        internal string AtRest => _atRest();

        internal string OnTheMap(bool timeRuns) => _onTheMap(timeRuns);

        internal string? NoTurn(object viewModel, LogService log) => _noTurn(viewModel, log);
    }
}

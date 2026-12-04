using System;
using System.Collections.Generic;
using System.Globalization;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A key press that keeps the game waiting (round 115): the mod's work in the frame a key
    /// went down, when it took more than 8 milliseconds, is one line in the log. The plan
    /// keeps a cache of the game's members out until such a line shows that real play needs
    /// one. A key that is slow in one place is written the first time and again only when it
    /// is slower than ever there, so a slow key cannot fill the log.
    /// </summary>
    internal sealed class KeyPressCost
    {
        /// <summary>A frame at 60 a second lasts about 16 milliseconds; the mod may take half of it.</summary>
        public const double LimitMilliseconds = 8;

        private readonly Dictionary<string, double> _slowest = new Dictionary<string, double>(StringComparer.Ordinal);

        /// <summary>The line to log for the work of one frame, or null when there is nothing to say.</summary>
        public string? Note(IReadOnlyList<string> keysPressed, string place, double milliseconds)
        {
            if (milliseconds <= LimitMilliseconds || keysPressed.Count == 0)
            {
                return null;
            }

            string keys = string.Join(" plus ", keysPressed);
            string where = keys + " " + place;
            if (_slowest.TryGetValue(where, out double slowest) && milliseconds <= slowest)
            {
                return null;
            }

            _slowest[where] = milliseconds;
            return string.Format(CultureInfo.InvariantCulture, "Slow key press: {0} took {1:F1} ms.", where, milliseconds);
        }
    }
}

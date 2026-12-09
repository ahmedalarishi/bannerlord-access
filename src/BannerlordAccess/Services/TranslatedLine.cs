using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A line in the language of the game's texts (round 129): its text, whether the game's
    /// engine gave it, and what went wrong on the way, each in the words the log would write.
    /// The translator writes the problems when it says a line; the check against the game's
    /// engine reads them from here.
    /// </summary>
    public readonly struct TranslatedLine
    {
        public TranslatedLine(string text, bool fromTheEngine, IReadOnlyList<string> problems)
        {
            Text = text;
            FromTheEngine = fromTheEngine;
            Problems = problems;
        }

        /// <summary>The line to speak.</summary>
        public string Text { get; }

        /// <summary>Whether the game's engine gave the line; false where the mod's English stands.</summary>
        public bool FromTheEngine { get; }

        /// <summary>What went wrong, one sentence each; empty where nothing did.</summary>
        public IReadOnlyList<string> Problems { get; }
    }
}

using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the mod's console says by itself (round 149). What a command answers is the
    /// game's own text and is said as it stands.
    /// </summary>
    internal static class ConsoleWords
    {
        /// <summary>How to use it: said as it opens, and shown in its window until the first answer.</summary>
        internal const string Usage =
            "Type a command. Enter runs it. Tab completes it. Up and Down bring back earlier commands. "
            + "PageUp and PageDown read the answers line by line. Escape closes.";

        internal const string Closed = "Console closed.";
        internal const string NothingTyped = "Nothing typed.";
        internal const string NoEarlierCommand = "No earlier command.";
        internal const string NoLines = "No answers yet.";
        internal const string NoAnswer = "No answer.";
        internal const string Failed = "The command failed. The mod's log says why.";

        /// <summary>A command among the lines to read, above its answer.</summary>
        internal static string Command(string command) => LabelValue.Join("Command", command);

        /// <summary>Whether a text is a group of commands, as the engine hands one out: its name, and the period that every command of it goes on behind.</summary>
        internal static bool IsGroup(string text) => text.EndsWith(".", StringComparison.Ordinal);

        /// <summary>What Tab brought into the field, and its place among all that fit. A group is named as one: a period at the end is not heard by everybody.</summary>
        internal static string Completed(string completion, int place, int count) =>
            $"{(IsGroup(completion) ? completion.TrimEnd('.') + ", group" : completion)}, {RowWords.Position(place, count)}";

        internal static string NothingFits(string typed) => LabelValue.Join("Nothing fits", typed);

        /// <summary>What ends a long answer of which only the first lines are said.</summary>
        internal static string More(int lines) => (lines == 1 ? "1 more line" : $"{lines} more lines") + ". PageDown reads on.";
    }
}

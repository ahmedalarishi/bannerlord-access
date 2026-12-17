using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the mod's console keeps (round 149): the commands that were run, the line that is
    /// being typed, and what came back, line by line. It lasts as long as the game runs, as
    /// the lines of the engine's own window do.
    /// </summary>
    internal sealed class ConsoleSession
    {
        /// <summary>How many lines of an answer are said at once; the rest waits for PageDown.</summary>
        internal const int LinesSaidAtOnce = 5;

        private readonly List<string> _commands = new List<string>();
        private readonly List<string> _lines = new List<string>();

        /// <summary>The place among the commands that the field shows; behind the last one stands the line being typed.</summary>
        private int _command;

        /// <summary>The line being typed, kept while an earlier command is in the field.</summary>
        private string _typed = string.Empty;

        /// <summary>The place of the line that was read last. A command's own line stands above its answer.</summary>
        private int _line = -1;

        /// <summary>What Tab goes through, and where it is; empty once something else has come into the field.</summary>
        private IReadOnlyList<string> _completions = Array.Empty<string>();
        private int _completion;

        /// <summary>Whether a command was run yet.</summary>
        internal bool HasCommands => _commands.Count > 0;

        /// <summary>The line that was read last; null before the first.</summary>
        internal string? Line => _line < 0 ? null : _lines[_line];

        /// <summary>The command before or after the one in the field, for the field; null where there is none further.</summary>
        internal string? OtherCommand(int direction, string inTheField)
        {
            _completions = Array.Empty<string>();
            if (_command == _commands.Count || inTheField != _commands[_command])
            {
                // What the player typed, also into an earlier command, is the line being typed.
                _typed = inTheField;
                _command = _commands.Count;
            }

            int next = _command + direction;
            if (next < 0 || next > _commands.Count)
            {
                return null;
            }

            _command = next;
            return next == _commands.Count ? _typed : _commands[next];
        }

        /// <summary>The line before or after the one that was read last; null where there is none further.</summary>
        internal string? OtherLine(int direction)
        {
            int next = _line + direction;
            if (next < 0 || next >= _lines.Count)
            {
                return null;
            }

            _line = next;
            return Line;
        }

        /// <summary>
        /// The next of what fits the typed text, or the one before it, with its place among them; null
        /// where nothing fits. A group that is the only one is gone into: there is no other to go on to.
        /// </summary>
        internal (string Command, int Place, int Count)? Complete(
            int direction, string inTheField, Func<string, IReadOnlyList<string>> whatFits)
        {
            bool isFromTab = _completions.Count > 0 && inTheField == _completions[_completion];
            if (!isFromTab || (_completions.Count == 1 && ConsoleWords.IsGroup(inTheField)))
            {
                return CompleteAnew(direction, inTheField, whatFits);
            }

            _completion = (_completion + direction + _completions.Count) % _completions.Count;
            return Completion;
        }

        /// <summary>Goes into the group that is in the field, to its first command; null where no group is there.</summary>
        internal (string Command, int Place, int Count)? GoInto(string inTheField, Func<string, IReadOnlyList<string>> whatFits) =>
            ConsoleWords.IsGroup(inTheField) ? CompleteAnew(+1, inTheField, whatFits) : null;

        private (string Command, int Place, int Count)? CompleteAnew(
            int direction, string inTheField, Func<string, IReadOnlyList<string>> whatFits)
        {
            _completions = whatFits(inTheField);
            _completion = direction > 0 ? 0 : _completions.Count - 1;
            return _completions.Count == 0 ? null : Completion;
        }

        private (string Command, int Place, int Count) Completion => (_completions[_completion], _completion + 1, _completions.Count);

        /// <summary>A command was run: it joins the earlier ones, and its answer the lines to read.</summary>
        /// <returns>What is said of the answer.</returns>
        internal string Ran(string command, string? answer)
        {
            _commands.Remove(command); // Each is there once, where it was run last.
            _commands.Add(command);
            _command = _commands.Count;
            _completions = Array.Empty<string>();

            string[] lines = (answer ?? string.Empty).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();
            if (lines.Length == 0)
            {
                lines = new[] { ConsoleWords.NoAnswer };
            }

            _line = _lines.Count;
            _lines.Add(ConsoleWords.Command(command));
            _lines.AddRange(lines);
            if (lines.Length <= LinesSaidAtOnce)
            {
                return Sentences.Join(lines);
            }

            _line += LinesSaidAtOnce;
            return Sentences.Join(lines.Take(LinesSaidAtOnce).Append(ConsoleWords.More(lines.Length - LinesSaidAtOnce)).ToArray());
        }
    }
}

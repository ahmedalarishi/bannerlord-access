using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// keys.txt (round 153, stage two of docs/INPUT-SYSTEM.md): the keys a player chose on the
    /// Controls tab, kept beside settings.txt in the mod's folder, where neither the deploy nor
    /// the setup program writes. It holds only what differs from the catalog, a line for each
    /// slot: its name, "=", and the key as the mod writes it, such as "Scene.NextTarget=Ctrl+K",
    /// or "none" for no key.
    ///
    /// A line the mod cannot use is passed over, and its slot keeps its default, by the plan the
    /// owner approved: a name the mod does not know, a key it cannot name, a key the rules refuse,
    /// and a key that another slot has too. The lines are judged together, so their order does
    /// not matter. A line passed over gives its slot's default back, which another line may have:
    /// the lines are judged again until none is passed over.
    /// </summary>
    internal static class KeyFile
    {
        internal const string FileName = "keys.txt";

        /// <summary>A slot without a key.</summary>
        internal const string NoKey = "none";

        /// <summary>Said after the readiness when the file is there and cannot be read.</summary>
        internal const string Unreadable = "keys.txt could not be read; every key has its default.";

        /// <summary>Said after the readiness when lines of the file were passed over.</summary>
        internal static string LinesPassedOver(int count) => count == 1
            ? "keys.txt has a line the mod cannot use; the log names it."
            : $"keys.txt has {count} lines the mod cannot use; the log names them.";

        /// <summary>The file for the choices: a chosen key's line in the order of the Controls tab's rows.</summary>
        internal static string Write(KeyChoices choices, IReadOnlyList<KeyAction> actions)
        {
            var text = new StringBuilder();
            text.Append("# Bannerlord Access: the keys chosen on the Controls tab of the mod's options, Ctrl plus F11 in the game.\r\n");
            text.Append("# Only a key that differs from its default stands here: its name, =, and the key, such as Ctrl+K or Shift+F10, or none for no key.\r\n");
            text.Append("# Without its line a key has its default again.\r\n");
            foreach (KeySlot slot in KeySlot.InRowOrder(actions))
            {
                if (choices.TryGet(slot, out KeyChord? chosen))
                {
                    text.Append(slot.Id).Append('=').Append(chosen?.ToString() ?? NoKey).Append("\r\n");
                }
            }

            return text.ToString();
        }

        /// <summary>
        /// Gives the bindings the file's choices that hold, judged together, and tells each line
        /// that was passed over, for the log.
        /// </summary>
        internal static IReadOnlyList<string> Load(string text, KeyBindings bindings)
        {
            if (bindings == null)
            {
                throw new ArgumentNullException(nameof(bindings));
            }

            var problems = new List<string>();
            List<Line> lines = Read(text ?? string.Empty, bindings, problems);
            bool passedOver;
            do
            {
                bindings.Choose(Choices(lines));
                passedOver = false;
                foreach (Line line in lines.ToArray())
                {
                    if (!(line.Chord is KeyChord chord))
                    {
                        continue; // no key is never refused
                    }

                    KeyChoiceVerdict verdict = KeyChoiceRules.Judge(bindings, line.Slot, chord);
                    string? why = !verdict.IsAllowed ? Refused(verdict)
                        : verdict.PutsTheKeysBack ? null
                        : verdict.Losing.Count > 0 ? string.Join(" and ", verdict.Losing.Select(loser => loser.Id)) + (verdict.Losing.Count == 1 ? " has" : " have") + " that key too"
                        : string.Empty;
                    if (why == string.Empty)
                    {
                        continue;
                    }

                    // A line with the slot's own key is no choice, and goes without a word.
                    lines.Remove(line);
                    passedOver = true;
                    if (why != null)
                    {
                        problems.Add(Problem(line.Number, line.Text, why));
                    }
                }
            }
            while (passedOver);

            return problems;
        }

        /// <summary>The file as it is: null where there is none. A file that is there and cannot be read throws, and its caller says so.</summary>
        internal static string? ReadFile(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

        /// <summary>Writes the file. It may throw.</summary>
        internal static void WriteFile(string path, string text) => File.WriteAllText(path, text, new UTF8Encoding(false));

        /// <summary>The lines that name a slot and a key the mod knows, a slot's last line alone.</summary>
        private static List<Line> Read(string text, KeyBindings bindings, List<string> problems)
        {
            Dictionary<string, KeySlot> slots = bindings.Actions
                .SelectMany(action => action.Slots)
                .ToDictionary(slot => slot.Id, StringComparer.OrdinalIgnoreCase);
            var lines = new List<Line>();
            string[] all = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            for (int index = 0; index < all.Length; index++)
            {
                int number = index + 1;
                string written = all[index].Trim();
                if (written.Length == 0 || written.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                int equals = written.IndexOf('=');
                if (equals < 0)
                {
                    problems.Add(Problem(number, written, "it has no ="));
                    continue;
                }

                if (!slots.TryGetValue(written.Substring(0, equals).Trim(), out KeySlot slot))
                {
                    problems.Add(Problem(number, written, "the mod has no key of that name"));
                    continue;
                }

                string value = written.Substring(equals + 1).Trim();
                KeyChord? chord = null;
                if (!string.Equals(value, NoKey, StringComparison.OrdinalIgnoreCase))
                {
                    chord = ChordOf(value);
                    if (chord == null)
                    {
                        problems.Add(Problem(number, written, "the mod cannot name that key"));
                        continue;
                    }
                }

                int earlier = lines.FindIndex(line => line.Slot == slot);
                if (earlier >= 0)
                {
                    problems.Add(Problem(lines[earlier].Number, lines[earlier].Text, $"line {number} names the same key again, and holds"));
                    lines.RemoveAt(earlier);
                }

                lines.Add(new Line(number, written, slot, chord));
            }

            return lines;
        }

        /// <summary>A key as the mod writes it, "Ctrl+Shift+K"; null for a name the mod has no key of, a number, or a modifier it does not know.</summary>
        private static KeyChord? ChordOf(string written)
        {
            string[] parts = written.Split('+').Select(part => part.Trim()).ToArray();
            string name = parts[parts.Length - 1];
            if (name.Length == 0 || char.IsDigit(name[0]) || !Enum.TryParse(name, ignoreCase: true, out Key key) || !Enum.IsDefined(typeof(Key), key))
            {
                return null;
            }

            KeyModifiers held = KeyModifiers.None;
            foreach (string modifier in parts.Take(parts.Length - 1))
            {
                if (string.Equals(modifier, nameof(KeyModifiers.Ctrl), StringComparison.OrdinalIgnoreCase))
                {
                    held |= KeyModifiers.Ctrl;
                }
                else if (string.Equals(modifier, nameof(KeyModifiers.Shift), StringComparison.OrdinalIgnoreCase))
                {
                    held |= KeyModifiers.Shift;
                }
                else
                {
                    return null;
                }
            }

            return new KeyChord(key, held);
        }

        private static KeyChoices Choices(IEnumerable<Line> lines)
        {
            KeyChoices choices = KeyChoices.None;
            foreach (Line line in lines)
            {
                choices = line.Chord is KeyChord chord ? choices.With(line.Slot, chord) : choices.WithNoKey(line.Slot);
            }

            return choices;
        }

        private static string Refused(KeyChoiceVerdict verdict) =>
            verdict.Refusal == KeyChoiceRefusal.Fixed && verdict.FixedFor is KeyAction owner
                ? $"{verdict.Chord} stays the key of {owner.Id}"
                : $"the mod never keeps {verdict.Chord} from the game";

        private static string Problem(int number, string line, string why) => $"{FileName}, line {number}, {line}: {why}; the line is passed over.";

        /// <summary>A line of the file that names a slot and a key the mod knows, or no key.</summary>
        private sealed class Line
        {
            internal Line(int number, string text, KeySlot slot, KeyChord? chord)
            {
                Number = number;
                Text = text;
                Slot = slot;
                Chord = chord;
            }

            internal int Number { get; }

            internal string Text { get; }

            internal KeySlot Slot { get; }

            internal KeyChord? Chord { get; }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Reads the manual's key reference and the files that read keys as words that can be held
    /// to each other, and says where the two part (round 140). The rules of the reading are
    /// written above KeyReferenceTests, which holds the real manual and the real files to them.
    /// </summary>
    internal static class KeyReference
    {
        /// <summary>The heading of the manual's key reference. Each heading under it is a place.</summary>
        public const string Heading = "Every key, by where you are";

        private const string Manual = "PLAYING.md";

        // The words of the reference for the keys whose member in Key is named otherwise.
        private static readonly IReadOnlyDictionary<string, string> OtherWords = new Dictionary<string, string>
        {
            ["NumpadEnter"] = "Enter",
            ["BackSpace"] = "Backspace",
            ["SemiColon"] = "Semicolon",
            ["EqualsSign"] = "Equals",
            ["OpenBraces"] = "left bracket",
            ["CloseBraces"] = "right bracket",
            ["LeftControl"] = "Ctrl",
            ["RightControl"] = "Ctrl",
            ["LeftShift"] = "Shift",
            ["RightShift"] = "Shift",
        };

        private static readonly string[] ArrowWords = { "Up", "Down", "Left", "Right" };

        private static readonly Regex MemberNamed = new Regex(@"\bKey\.([A-Z]\w*)");
        private static readonly Regex MemberTyped = new Regex(@"\(\s*Key\.([A-Z]\w*)\s*,\s*'");
        private static readonly Regex GameKeyNamed = new Regex(@"\bInputKey\.([A-Z]\w*)");
        private static readonly Regex DigitMember = new Regex(@"^D(\d)$");
        private static readonly Regex NumpadMember = new Regex(@"^Numpad(\d)$");

        private static readonly Regex Quoted = new Regex(@"""[^""]*""");
        private static readonly Regex GivenToTheGame = new Regex(@"\b[Tt]he game's\b");
        private static readonly Regex NumpadNamed = new Regex(@"\b[Nn]umpad\b");
        private static readonly Regex BothBrackets = new Regex(@"\b(?:[Rr]ight and left|[Ll]eft and right) brackets?\b");
        private static readonly Regex OneBracket = new Regex(@"\b([Rr]ight|[Ll]eft) brackets?\b");
        private static readonly Regex Arrows = new Regex(@"\b[Aa]rrows?(?: keys?)?\b");
        private static readonly Regex FunctionRange = new Regex(@"\bF(\d{1,2}) to F(\d{1,2})\b");
        private static readonly Regex FunctionKey = new Regex(@"\bF\d{1,2}\b");
        private static readonly Regex DigitRange = new Regex(@"(?<![\d.])(\d) to (\d)(?!\d|\.\d)");
        private static readonly Regex AllDigits = new Regex(@"\b[Tt]he digits\b");
        private static readonly Regex Digit = new Regex(@"(?<![\d.])\d(?!\d|\.\d)");
        private static readonly Regex Letter = new Regex(@"\b[A-Z]\b");
        private static readonly Regex SummaryGiven = new Regex(@"\bScreenSummary\s*=(?!=)");

        // A key's own name, such as Escape or PageUp: the word of every member of Key that is a word of two letters or more.
        private static readonly Regex Named = new Regex(
            @"\b(?:" + string.Join("|", Enum.GetNames(typeof(Key)).Select(WordOf).Where(word => Regex.IsMatch(word, "^[A-Z][A-Za-z]+$")).Distinct()) + @")\b");

        /// <summary>
        /// The word the reference names a key by, from the key's member in Key: a letter, a digit,
        /// "Numpad 5", "F11", "left bracket", "Ctrl", "Shift", or the key's own name.
        /// </summary>
        public static string WordOf(string member)
        {
            if (OtherWords.TryGetValue(member, out string? word))
            {
                return word;
            }

            Match digit = DigitMember.Match(member);
            if (digit.Success)
            {
                return digit.Groups[1].Value;
            }

            Match numpad = NumpadMember.Match(member);
            return numpad.Success ? "Numpad " + numpad.Groups[1].Value : member;
        }

        /// <summary>
        /// The keys a file's code reads: the members of Key it names, outside comments and
        /// strings, in the order of their names. A member it names only beside a character, as
        /// in (Key.A, 'a'), it types into a text field; that is a letter and no key of its own.
        /// </summary>
        public static IReadOnlyList<string> KeysReadIn(string text)
        {
            string code = FoldersInOrderTests.CodeOf(text);
            var members = new HashSet<string>(Enum.GetNames(typeof(Key)), StringComparer.Ordinal);
            List<string> named = MemberNamed.Matches(code).Cast<Match>().Select(match => match.Groups[1].Value).Where(members.Contains).ToList();
            List<string> typed = MemberTyped.Matches(code).Cast<Match>().Select(match => match.Groups[1].Value).ToList();

            return named.Distinct()
                .Where(member => named.Count(name => name == member) > typed.Count(name => name == member))
                .OrderBy(member => member, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// The files that give a screen a summary, the numbers F1 reads: those whose code sets
        /// ScreenSummary, outside comments and strings, in the order of their paths.
        /// </summary>
        /// <param name="sources">The text of each source file, by its path from the root.</param>
        public static IReadOnlyList<string> FilesWithASummary(IReadOnlyDictionary<string, string> sources)
        {
            return sources.Where(source => SummaryGiven.IsMatch(FoldersInOrderTests.CodeOf(source.Value)))
                .Select(source => source.Key)
                .OrderBy(file => file, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// The places of the key reference: each heading right under it, with what stands there,
        /// the heading's own line first. A smaller heading inside a place belongs to the place.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<string, string>> PlacesIn(string manual)
        {
            var places = new List<KeyValuePair<string, string>>();
            bool inside = false;
            foreach (KeyValuePair<string, string> stretch in DocumentRules.Stretches(manual))
            {
                int level = stretch.Value.TakeWhile(character => character == '#').Count();
                if (level == 0)
                {
                    continue;
                }

                if (level <= 2)
                {
                    inside = level == 2 && stretch.Key == Heading;
                }
                else if (inside && level == 3)
                {
                    places.Add(stretch);
                }
                else if (inside && places.Count > 0)
                {
                    KeyValuePair<string, string> last = places[places.Count - 1];
                    places[places.Count - 1] = new KeyValuePair<string, string>(last.Key, last.Value + stretch.Value);
                }
            }

            return places;
        }

        /// <summary>
        /// The sentences of what stands under a place. An item is a line that starts with a dash,
        /// with the indented lines after it that do not start with a dash of their own; a line of
        /// its own is an item too. Headings are left out. An item ends a sentence, and so does a
        /// full stop with a space after it, outside quotation marks.
        /// </summary>
        public static IReadOnlyList<string> SentencesIn(string text)
        {
            var items = new List<StringBuilder>();
            StringBuilder? item = null;
            foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    item = null;
                }
                else if (item != null && char.IsWhiteSpace(line[0]) && !trimmed.StartsWith("- ", StringComparison.Ordinal))
                {
                    item.Append(' ').Append(trimmed);
                }
                else
                {
                    item = new StringBuilder(trimmed.StartsWith("- ", StringComparison.Ordinal) ? trimmed.Substring(2).Trim() : trimmed);
                    items.Add(item);
                }
            }

            var sentences = new List<string>();
            foreach (string each in items.Select(built => built.ToString()))
            {
                int start = 0;
                bool quoted = false;
                for (int index = 0; index < each.Length; index++)
                {
                    char character = each[index];
                    quoted ^= character == '"';
                    bool afterFullStop = index > 0 && (each[index - 1] == '.' || (each[index - 1] == '"' && index > 1 && each[index - 2] == '.'));
                    if (!quoted && char.IsWhiteSpace(character) && afterFullStop)
                    {
                        sentences.Add(each.Substring(start, index - start));
                        start = index + 1;
                    }
                }

                sentences.Add(each.Substring(start));
            }

            return sentences.Select(sentence => sentence.Trim()).Where(sentence => sentence.Length > 0).ToList();
        }

        /// <summary>
        /// The keys a sentence of the reference names, in its own words, in the order they stand:
        /// those it says are the mod's, and those it gives to the game. A key named twice counts once.
        /// </summary>
        public static (IReadOnlyList<string> Mods, IReadOnlyList<string> Games) KeysNamedIn(string sentence)
        {
            // What stands in quotation marks is what is said, and names no key.
            string unquoted = Quoted.Replace(sentence, match => new string(' ', match.Length));
            var text = new StringBuilder(unquoted);
            string digitPrefix = NumpadNamed.IsMatch(unquoted) ? "Numpad " : "";
            var found = new List<KeyValuePair<int, string>>();

            Take(text, found, BothBrackets, _ => new[] { "right bracket", "left bracket" });
            Take(text, found, OneBracket, match => new[] { match.Groups[1].Value.ToLowerInvariant() + " bracket" });
            Take(text, found, Arrows, _ => ArrowWords);
            Take(text, found, FunctionRange, match => Range("F", match.Groups[1].Value, match.Groups[2].Value));
            Take(text, found, FunctionKey, match => new[] { match.Value });
            Take(text, found, DigitRange, match => Range(digitPrefix, match.Groups[1].Value, match.Groups[2].Value));
            Take(text, found, AllDigits, _ => Range(digitPrefix, "0", "9"));
            Take(text, found, Digit, match => new[] { digitPrefix + match.Value });
            Take(text, found, Named, match => new[] { match.Value });
            Take(text, found, Letter, match => new[] { match.Value });

            // "the game's" gives the game the keys before it; where it stands before the
            // sentence's colon, the keys between it and the colon.
            int colon = unquoted.IndexOf(':');
            var games = new HashSet<int>();
            foreach (Match given in GivenToTheGame.Matches(unquoted))
            {
                foreach (KeyValuePair<int, string> key in found)
                {
                    bool claimed = colon >= 0 && given.Index < colon
                        ? key.Key > given.Index && key.Key < colon
                        : key.Key < given.Index;
                    if (claimed)
                    {
                        games.Add(key.Key);
                    }
                }
            }

            List<KeyValuePair<int, string>> ordered = found.OrderBy(key => key.Key).ToList();
            return (
                ordered.Where(key => !games.Contains(key.Key)).Select(key => key.Value).Distinct().ToList(),
                ordered.Where(key => games.Contains(key.Key)).Select(key => key.Value).Distinct().ToList());
        }

        /// <summary>
        /// What is wrong between the manual's key reference and the files that read keys, by the
        /// layout that says where each file's keys are named: a key of a file that its place
        /// does not name, a key the reference names as the mod's that no file there reads, a
        /// file or a place the layout does not know, and an entry of the layout that nothing
        /// needs any more.
        /// </summary>
        /// <param name="manual">The text of the manual.</param>
        /// <param name="sources">The text of each source file, by its path from the root.</param>
        /// <param name="layout">Where the reference names each file's keys.</param>
        public static IReadOnlyList<string> ProblemsOf(string manual, IReadOnlyDictionary<string, string> sources, KeyLayout layout)
        {
            IReadOnlyList<KeyValuePair<string, string>> places = PlacesIn(manual);
            if (places.Count == 0)
            {
                return new[] { $"{Manual} has no heading \"{Heading}\" with places under it." };
            }

            var problems = new List<string>();
            var all = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var mods = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> place in places)
            {
                if (all.ContainsKey(place.Key))
                {
                    problems.Add($"{Manual} has the place \"{place.Key}\" twice in its key reference.");
                    continue;
                }

                all[place.Key] = new HashSet<string>(StringComparer.Ordinal);
                mods[place.Key] = new HashSet<string>(StringComparer.Ordinal);
                foreach (string sentence in SentencesIn(place.Value))
                {
                    (IReadOnlyList<string> modKeys, IReadOnlyList<string> gameKeys) = KeysNamedIn(sentence);
                    mods[place.Key].UnionWith(modKeys);
                    all[place.Key].UnionWith(modKeys);
                    all[place.Key].UnionWith(gameKeys);
                }
            }

            problems.AddRange(all.Keys.Where(place => !layout.Places.Contains(place))
                .Select(place => $"{Manual} has a place \"{place}\" in its key reference that KeyReferenceTests does not know. Say there whose keys are named under it."));
            problems.AddRange(layout.Places.Where(place => !all.ContainsKey(place))
                .Select(place => $"{Manual} has no place \"{place}\" in its key reference, and KeyReferenceTests names keys under it."));
            problems.AddRange(PlacesOfTheLayout(layout).Where(place => !layout.Places.Contains(place)).Distinct()
                .Select(place => $"KeyReferenceTests names keys under \"{place}\", which is not among its places."));

            var keysOf = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> source in sources)
            {
                IReadOnlyList<string> keys = KeysReadIn(source.Value);
                if (keys.Count > 0)
                {
                    keysOf[source.Key] = keys;
                }
            }

            problems.AddRange(keysOf.Keys.Where(file => !layout.Readers.ContainsKey(file)).OrderBy(file => file, StringComparer.Ordinal)
                .Select(file => $"{file} reads keys ({string.Join(", ", keysOf[file])}), and KeyReferenceTests does not say under which place of the key reference they are named."));
            problems.AddRange(layout.Readers.Keys.Where(file => !keysOf.ContainsKey(file))
                .Select(file => $"{file} is listed in KeyReferenceTests as reading keys, and reads none. Take it off the list."));

            foreach (KeyValuePair<string, IReadOnlyList<string>> file in keysOf.Where(file => layout.Readers.ContainsKey(file.Key)))
            {
                foreach (string key in file.Value)
                {
                    // A place the reference does not have is said once, above.
                    string place = PlaceOf(layout, file.Key, key);
                    if (!all.TryGetValue(place, out HashSet<string>? there))
                    {
                        continue;
                    }

                    string word = WordOf(key);
                    bool namedThere = there.Contains(word);
                    if (layout.LeftOut.ContainsKey((file.Key, key)))
                    {
                        if (namedThere)
                        {
                            problems.Add($"KeyReferenceTests says the key reference leaves out Key.{key} of {file.Key}, and it names {word} under \"{place}\" now. Take it off the list.");
                        }
                    }
                    else if (!namedThere)
                    {
                        problems.Add($"{file.Key} reads {word} (Key.{key}), and {Manual}'s key reference does not name {word} under \"{place}\". "
                            + "Name it there, or say in KeyReferenceTests why the reference leaves it out.");
                    }
                }
            }

            foreach (KeyValuePair<string, HashSet<string>> place in mods.Where(place => layout.Places.Contains(place.Key)))
            {
                HashSet<string> live = LiveWords(layout, keysOf, place.Key);
                foreach (string word in place.Value.OrderBy(word => word, StringComparer.Ordinal))
                {
                    if (layout.NoTable.ContainsKey((place.Key, word)))
                    {
                        if (live.Contains(word))
                        {
                            problems.Add($"KeyReferenceTests says no file reads {word} under \"{place.Key}\", and one does now. Take it off the list.");
                        }
                    }
                    else if (!live.Contains(word))
                    {
                        problems.Add($"{Manual}'s key reference names {word} under \"{place.Key}\" as a key of the mod's, and no file whose keys are named there reads it. "
                            + "Take it out, give it to the game with the words \"the game's\", or say in KeyReferenceTests which file reads it.");
                    }
                }
            }

            problems.AddRange(layout.Moved.Keys.Where(entry => !Reads(keysOf, entry.File, entry.Key))
                .Select(entry => $"KeyReferenceTests says the key reference names Key.{entry.Key} of {entry.File} under \"{layout.Moved[entry].Place}\", and the file does not read it. Take it off the list."));
            problems.AddRange(layout.LeftOut.Keys.Where(entry => !Reads(keysOf, entry.File, entry.Key))
                .Select(entry => $"KeyReferenceTests says the key reference leaves out Key.{entry.Key} of {entry.File}, and the file does not read it. Take it off the list."));
            problems.AddRange(layout.NoTable.Keys.Where(entry => !(mods.TryGetValue(entry.Place, out HashSet<string>? named) && named.Contains(entry.Word)))
                .Select(entry => $"KeyReferenceTests says no file reads {entry.Word} under \"{entry.Place}\", and the key reference does not name it there as the mod's. Take it off the list."));
            foreach (KeyValuePair<(string Place, string Word), (string File, string Reason)> entry in layout.NoTable)
            {
                if (!(sources.TryGetValue(entry.Value.File, out string? text) && GameKeysNamedIn(text).Contains(entry.Key.Word)))
                {
                    problems.Add($"KeyReferenceTests says {entry.Value.File} reads {entry.Key.Word} by the game's own code for it, and the file does not name that code. Take it off the list.");
                }
            }

            return problems;
        }

        /// <summary>The words of the keys that a file's code names by the game's own codes, InputKey and a member, outside comments and strings.</summary>
        private static IReadOnlyList<string> GameKeysNamedIn(string text)
        {
            return GameKeyNamed.Matches(FoldersInOrderTests.CodeOf(text)).Cast<Match>().Select(match => WordOf(match.Groups[1].Value)).Distinct().ToList();
        }

        /// <summary>The place where the reference names a key of a file: the key's own, where the layout moves it, or the file's.</summary>
        private static string PlaceOf(KeyLayout layout, string file, string key)
        {
            return layout.Moved.TryGetValue((file, key), out (string Place, string Reason) moved) ? moved.Place : layout.Readers[file];
        }

        /// <summary>
        /// The words of the keys that the files read at a place: the files whose keys are named
        /// there or at a place it lies within, and the keys moved there.
        /// </summary>
        private static HashSet<string> LiveWords(KeyLayout layout, IReadOnlyDictionary<string, IReadOnlyList<string>> keysOf, string place)
        {
            var chain = new List<string> { place };
            while (chain.Count <= layout.Places.Count && layout.Within.TryGetValue(chain[chain.Count - 1], out string? outer))
            {
                chain.Add(outer);
            }

            var live = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, IReadOnlyList<string>> file in keysOf.Where(file => layout.Readers.ContainsKey(file.Key)))
            {
                foreach (string key in file.Value)
                {
                    if (chain.Contains(layout.Readers[file.Key]) || chain.Contains(PlaceOf(layout, file.Key, key)))
                    {
                        live.Add(WordOf(key));
                    }
                }
            }

            return live;
        }

        private static IEnumerable<string> PlacesOfTheLayout(KeyLayout layout)
        {
            return layout.Readers.Values
                .Concat(layout.Within.Keys)
                .Concat(layout.Within.Values)
                .Concat(layout.Moved.Values.Select(moved => moved.Place))
                .Concat(layout.NoTable.Keys.Select(entry => entry.Place));
        }

        private static bool Reads(IReadOnlyDictionary<string, IReadOnlyList<string>> keysOf, string file, string key)
        {
            return keysOf.TryGetValue(file, out IReadOnlyList<string>? keys) && keys.Contains(key);
        }

        /// <summary>Records the words of each match where the match stands, and blanks it out, so that a later pattern does not read it again.</summary>
        private static void Take(StringBuilder text, List<KeyValuePair<int, string>> found, Regex pattern, Func<Match, IEnumerable<string>> words)
        {
            foreach (Match match in pattern.Matches(text.ToString()))
            {
                foreach (string word in words(match))
                {
                    found.Add(new KeyValuePair<int, string>(match.Index, word));
                }

                for (int index = match.Index; index < match.Index + match.Length; index++)
                {
                    text[index] = ' ';
                }
            }
        }

        private static IEnumerable<string> Range(string prefix, string first, string last)
        {
            int from = int.Parse(first, System.Globalization.CultureInfo.InvariantCulture);
            int to = int.Parse(last, System.Globalization.CultureInfo.InvariantCulture);
            return Enumerable.Range(from, Math.Max(0, to - from + 1)).Select(number => prefix + number.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    /// Where the manual's key reference names the keys of each file that reads them: the places
    /// it has, the places that lie within another, the place of each file's keys, and the few
    /// keys it treats apart, each with its reason. KeyReferenceTests holds the real one, and
    /// small ones for its samples.
    /// </summary>
    internal sealed class KeyLayout
    {
        /// <summary>The headings right under the key reference.</summary>
        public List<string> Places { get; } = new List<string>();

        /// <summary>Each place that lies within another, with that place: it may name that place's keys too.</summary>
        public Dictionary<string, string> Within { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Each file that reads keys, by its path from the root, with the place its keys are named under.</summary>
        public Dictionary<string, string> Readers { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>A key of a file that the reference names under another place than the file's: the file and the key's member in Key, with the place and the reason.</summary>
        public Dictionary<(string File, string Key), (string Place, string Reason)> Moved { get; } = new Dictionary<(string File, string Key), (string Place, string Reason)>();

        /// <summary>A key of a file that the reference leaves out: the file and the key's member in Key, with the reason.</summary>
        public Dictionary<(string File, string Key), string> LeftOut { get; } = new Dictionary<(string File, string Key), string>();

        /// <summary>
        /// A key the reference names as the mod's under a place where no file reads it through
        /// Key: the place and the reference's word, with the file that reads the key by the
        /// game's own code for it, and the reason.
        /// </summary>
        public Dictionary<(string Place, string Word), (string File, string Reason)> NoTable { get; } = new Dictionary<(string Place, string Word), (string File, string Reason)>();
    }
}

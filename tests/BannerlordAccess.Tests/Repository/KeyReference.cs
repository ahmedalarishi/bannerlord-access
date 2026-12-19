using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Reads the manual's key reference as keys with what is held for each, and says where it
    /// and the catalog of the mod's keys part (round 140, and round 146 for the catalog and
    /// for what is held). The rules of the reading are written above KeyReferenceTests, which
    /// holds the real manual to the real catalog.
    /// </summary>
    internal static class KeyReference
    {
        /// <summary>The heading of the manual's key reference. Each heading under it is a place.</summary>
        public const string Heading = "Every key, by where you are";

        private const string Manual = "PLAYING.md";
        private const string Ctrl = "Ctrl";
        private const string Shift = "Shift";

        private static readonly string[] ArrowWords = { "Up", "Down", "Left", "Right" };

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

        // A key's own name, such as Escape or PageUp: the word of every key that is one word of two letters or more.
        private static readonly Regex Named = new Regex(
            @"\b(?:" + string.Join("|", Enum.GetValues(typeof(Key)).Cast<Key>().Select(KeyNames.Of)
                .Where(word => word != Ctrl && word != Shift && Regex.IsMatch(word, "^[A-Z][A-Za-z]+$")).Distinct()) + @")\b");

        // A sign of the numpad's, such as "Numpad plus" (round 153): the word of every key that is "Numpad" and a word in small letters.
        private static readonly Regex NumpadSign = new Regex(
            @"\b(?:" + string.Join("|", Enum.GetValues(typeof(Key)).Cast<Key>().Select(KeyNames.Of)
                .Where(word => Regex.IsMatch(word, "^Numpad [a-z]+$")).Distinct()) + @")\b");

        private static readonly Regex HeldAlone = new Regex(@"\b(?:Ctrl|Shift)\b");
        private static readonly Regex HeldBeforeAKey = new Regex(@"\b(?:(?:Ctrl|Shift) plus )+(?:an? |the )?$");
        private static readonly Regex HeldWithTheKeysBefore = new Regex(@"^With (?:Ctrl|Shift)(?: and (?:Ctrl|Shift))?\b");

        private static readonly Regex SummaryGiven = new Regex(@"\bScreenSummary\s*=(?!=)");
        private static readonly Regex MainRowMarked = new Regex(@"\bmarks:[^,;)]*\bRowMarks\.MainAction\b");

        /// <summary>The words the reference names a chord by: those it is said with, the numpad's Enter as Enter.</summary>
        public static string WordOf(KeyChord chord) => new KeyChord(chord.Key == Key.NumpadEnter ? Key.Enter : chord.Key, chord.Modifiers).Spoken;

        /// <summary>The files that give a screen a summary, the numbers F1 reads, in the order of their paths.</summary>
        /// <param name="sources">The text of each source file, by its path from the root.</param>
        public static IReadOnlyList<string> FilesWithASummary(IReadOnlyDictionary<string, string> sources) => FilesWhoseCodeHas(SummaryGiven, sources);

        /// <summary>The files that mark a row as a screen's main one, which Shift plus Enter presses, in the order of their paths.</summary>
        /// <param name="sources">The text of each source file, by its path from the root.</param>
        public static IReadOnlyList<string> FilesWithAMainRow(IReadOnlyDictionary<string, string> sources) => FilesWhoseCodeHas(MainRowMarked, sources);

        private static IReadOnlyList<string> FilesWhoseCodeHas(Regex pattern, IReadOnlyDictionary<string, string> sources)
        {
            return sources.Where(source => pattern.IsMatch(FoldersInOrderTests.CodeOf(source.Value)))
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
        /// The items of what stands under a place, each cut into its sentences. An item is a line
        /// that starts with a dash, with the indented lines after it that do not start with a dash
        /// of their own; a line of its own is an item too. Headings are left out. An item ends a
        /// sentence, and so does a full stop with a space after it, outside quotation marks.
        /// </summary>
        public static IReadOnlyList<IReadOnlyList<string>> ItemsIn(string text)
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

            return items.Select(built => SentencesOf(built.ToString())).ToList();
        }

        private static IReadOnlyList<string> SentencesOf(string item)
        {
            var sentences = new List<string>();
            int start = 0;
            bool quoted = false;
            for (int index = 0; index < item.Length; index++)
            {
                char character = item[index];
                quoted ^= character == '"';
                bool afterFullStop = index > 0 && (item[index - 1] == '.' || (item[index - 1] == '"' && index > 1 && item[index - 2] == '.'));
                if (!quoted && char.IsWhiteSpace(character) && afterFullStop)
                {
                    sentences.Add(item.Substring(start, index - start));
                    start = index + 1;
                }
            }

            sentences.Add(item.Substring(start));
            return sentences.Select(sentence => sentence.Trim()).Where(sentence => sentence.Length > 0).ToList();
        }

        /// <summary>What each sentence of an item names. A sentence that begins with "With Shift" means the keys of the one before it.</summary>
        public static IReadOnlyList<NamedChords> ChordsNamedIn(IReadOnlyList<string> item)
        {
            var read = new List<NamedChords>();
            IReadOnlyList<NamedKey> before = Array.Empty<NamedKey>();
            foreach (string sentence in item)
            {
                // What stands in quotation marks is what is said, and names no key.
                string unquoted = Quoted.Replace(sentence, match => new string(' ', match.Length));
                var text = new StringBuilder(unquoted);
                var found = new List<NamedKey>();

                Match with = HeldWithTheKeysBefore.Match(unquoted);
                if (with.Success && before.Count > 0)
                {
                    KeyModifiers held = ModifiersIn(with.Value);
                    found.AddRange(before.Select(key => new NamedKey(with.Index, key.Word, key.Held | held)));
                    BlankOut(text, with.Index, with.Length);
                }

                TakeTheKeys(text, NumpadNamed.IsMatch(unquoted) ? "Numpad " : string.Empty, found);
                if (!with.Success)
                {
                    before = found;
                }

                HashSet<int> games = GivenAway(unquoted, found);
                List<NamedKey> ordered = found.OrderBy(key => key.At).ToList();
                read.Add(new NamedChords(
                    ordered.Where(key => !games.Contains(key.At)).Select(key => key.Spoken).Distinct().ToList(),
                    ordered.Where(key => games.Contains(key.At)).Select(key => key.Spoken).Distinct().ToList(),
                    HeldAlone.Matches(text.ToString()).Cast<Match>().Select(match => match.Value).ToList()));
            }

            return read;
        }

        /// <summary>Finds the keys of a sentence, one kind of expression after the other, and blanks out what each has used.</summary>
        private static void TakeTheKeys(StringBuilder text, string digitPrefix, List<NamedKey> found)
        {
            Take(text, found, NumpadSign, match => new[] { match.Value });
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
        }

        /// <summary>Records the keys of each match where the match stands, with what is held for them, and blanks it out, so that a later pattern does not read it again.</summary>
        private static void Take(StringBuilder text, List<NamedKey> found, Regex pattern, Func<Match, IEnumerable<string>> words)
        {
            foreach (Match match in pattern.Matches(text.ToString()))
            {
                Match held = HeldBeforeAKey.Match(text.ToString(0, match.Index));
                found.AddRange(words(match).Select(word => new NamedKey(match.Index, word, ModifiersIn(held.Value))));
                BlankOut(text, match.Index, match.Length);
                if (held.Success)
                {
                    BlankOut(text, held.Index, held.Length);
                }
            }
        }

        /// <summary>
        /// Where the keys stand that the sentence gives to the game: "the game's" gives it the
        /// keys before it; where it stands before the sentence's colon, the keys between it and
        /// the colon.
        /// </summary>
        private static HashSet<int> GivenAway(string sentence, IReadOnlyList<NamedKey> found)
        {
            int colon = sentence.IndexOf(':');
            return new HashSet<int>(GivenToTheGame.Matches(sentence).Cast<Match>()
                .SelectMany(given => found.Where(key => colon >= 0 && given.Index < colon
                    ? key.At > given.Index && key.At < colon
                    : key.At < given.Index))
                .Select(key => key.At));
        }

        private static KeyModifiers ModifiersIn(string words)
        {
            return (words.Contains(Ctrl) ? KeyModifiers.Ctrl : KeyModifiers.None) | (words.Contains(Shift) ? KeyModifiers.Shift : KeyModifiers.None);
        }

        private static void BlankOut(StringBuilder text, int start, int length)
        {
            for (int index = start; index < start + length; index++)
            {
                text[index] = ' ';
            }
        }

        private static IEnumerable<string> Range(string prefix, string first, string last)
        {
            int from = int.Parse(first, System.Globalization.CultureInfo.InvariantCulture);
            int to = int.Parse(last, System.Globalization.CultureInfo.InvariantCulture);
            return Enumerable.Range(from, Math.Max(0, to - from + 1)).Select(number => prefix + number.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// What is wrong between the manual's key reference and the catalog: a key of an action
        /// that its place does not name, a key of the game's that its place does not give to the
        /// game, a key named as the mod's that no action of that place has, a Ctrl or a Shift with
        /// no key, and a place that only one of the two has.
        /// </summary>
        /// <param name="manual">The text of the manual.</param>
        public static IReadOnlyList<string> ProblemsOf(string manual, IReadOnlyList<KeyPlace> places, IReadOnlyList<KeyAction> actions)
        {
            IReadOnlyList<KeyValuePair<string, string>> headings = PlacesIn(manual);
            if (headings.Count == 0)
            {
                return new[] { $"{Manual} has no heading \"{Heading}\" with places under it." };
            }

            var problems = new List<string>();
            var mods = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            var games = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> heading in headings)
            {
                if (mods.ContainsKey(heading.Key))
                {
                    problems.Add($"{Manual} has the place \"{heading.Key}\" twice in its key reference.");
                    continue;
                }

                mods[heading.Key] = new HashSet<string>(StringComparer.Ordinal);
                games[heading.Key] = new HashSet<string>(StringComparer.Ordinal);
                foreach (IReadOnlyList<string> item in ItemsIn(heading.Value))
                {
                    IReadOnlyList<NamedChords> named = ChordsNamedIn(item);
                    for (int index = 0; index < item.Count; index++)
                    {
                        mods[heading.Key].UnionWith(named[index].Mods);
                        games[heading.Key].UnionWith(named[index].Games);
                        problems.AddRange(named[index].Alone.Select(held => $"{Manual}'s key reference names {held} with no key under \"{heading.Key}\", in \"{item[index]}\" "
                            + $"Say the key it is held with, as in \"{held} plus G\"."));
                    }
                }
            }

            problems.AddRange(mods.Keys.Where(heading => places.All(place => place.Name != heading))
                .Select(heading => $"{Manual} has a place \"{heading}\" in its key reference, and no KeyPlace has that name."));
            problems.AddRange(places.Where(place => !mods.ContainsKey(place.Name))
                .Select(place => $"{Manual} has no place \"{place.Name}\" in its key reference, and a KeyPlace has that name."));

            // A place the reference does not have is said once, above.
            foreach (KeyAction action in actions.Where(action => mods.ContainsKey(action.Place.Name)))
            {
                string place = action.Place.Name;
                IEnumerable<string> words = action.Defaults.Select(WordOf).Distinct();
                problems.AddRange(action.Owner == KeyOwner.Game
                    ? words.Where(word => !games[place].Contains(word))
                        .Select(word => $"{action.Id} is read of the game's, with {word}, and {Manual}'s key reference does not give {word} to the game under \"{place}\". "
                            + "Name it there with the words \"the game's\".")
                    : words.Where(word => !mods[place].Contains(word))
                        .Select(word => $"{action.Id} has {word}, and {Manual}'s key reference does not name {word} under \"{place}\" as a key of the mod's. Name it there."));
            }

            foreach (KeyPlace place in places.Where(place => mods.ContainsKey(place.Name)))
            {
                var live = new HashSet<string>(
                    actions.Where(action => place.LiesWithin(action.Place)).SelectMany(action => action.Defaults).Select(WordOf), StringComparer.Ordinal);
                problems.AddRange(mods[place.Name].Where(word => !games[place.Name].Contains(word) && !live.Contains(word))
                    .OrderBy(word => word, StringComparer.Ordinal)
                    .Select(word => $"{Manual}'s key reference names {word} under \"{place.Name}\" as a key of the mod's, and no action of that place has it. "
                        + "Take it out, or give it to the game with the words \"the game's\"."));
            }

            return problems;
        }

        /// <summary>A key a sentence names: where it stands, its word, and what is held for it.</summary>
        private readonly struct NamedKey
        {
            public NamedKey(int at, string word, KeyModifiers held)
            {
                At = at;
                Word = word;
                Held = held;
            }

            public int At { get; }

            public string Word { get; }

            public KeyModifiers Held { get; }

            /// <summary>The chord in the manual's words, put together here: what the mod says for a chord is held to it.</summary>
            public string Spoken => ((Held & KeyModifiers.Ctrl) != 0 ? Ctrl + " plus " : string.Empty) + ((Held & KeyModifiers.Shift) != 0 ? Shift + " plus " : string.Empty) + Word;
        }
    }

    /// <summary>What one sentence of the key reference names, in its own words and in their order; a chord named twice counts once.</summary>
    internal sealed class NamedChords
    {
        public NamedChords(IReadOnlyList<string> mods, IReadOnlyList<string> games, IReadOnlyList<string> alone)
        {
            Mods = mods;
            Games = games;
            Alone = alone;
        }

        /// <summary>The chords the sentence says are the mod's.</summary>
        public IReadOnlyList<string> Mods { get; }

        /// <summary>The chords it gives to the game.</summary>
        public IReadOnlyList<string> Games { get; }

        /// <summary>A Ctrl or a Shift that it names with no key.</summary>
        public IReadOnlyList<string> Alone { get; }
    }
}

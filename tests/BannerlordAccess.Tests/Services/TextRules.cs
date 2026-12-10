using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The rules a text of the mod's own and its translations are held to (round 129,
    /// docs/TRANSLATION.md, points 3, 5 and 9), in the form of the game's text engine as
    /// read from its code, v1.5.7: a part in braces is a value by its name in capitals, a
    /// choice by a value that begins with a question mark, a grammar mark or function that
    /// begins with a dot, a comment that begins with a percent sign, or an id that begins
    /// with an equals sign. Braces do not nest.
    /// </summary>
    internal static class TextRules
    {
        private static readonly Regex IdForm = new Regex(@"^[A-Za-z0-9_.]+$");
        private static readonly Regex ValueName = new Regex(@"^[A-Z][A-Z0-9_]*$");
        private static readonly Regex NameAtStart = new Regex(@"^[A-Z][A-Z0-9_]*");

        /// <summary>A part in braces, which the engine reads: a value, a choice, a grammar mark.</summary>
        private static readonly Regex EnginePart = new Regex(@"\{[^{}]*\}");

        /// <summary>
        /// The signs NVDA's Japanese says aloud at its default level of punctuation, "some", or
        /// with punctuation off: the punctuation among them, and every such sign of ASCII. Read
        /// from its symbols.dic merged with the English one, as NVDA merges them (NVDA 2026.3,
        /// round 132). The period and the colon are among them, in both widths, and the
        /// Japanese full stop; "、" is not.
        /// </summary>
        private const string SpokenInJapanese =
            "!\"#$%&'*+-./:;<=>?@\\_`|~"
            + "\u00A1\u00BF\u2010\u2015\u2016\u2023\u2025\u2026\u2034\u203B\u203C\u2043\u2049\u207D\u207E\u208D\u208E"
            + "\u3002\u301C"
            + "\uFF01\uFF03\uFF05\uFF06\uFF0A\uFF0C\uFF0E\uFF0F\uFF1A\uFF1B\uFF1F\uFF20\uFF3C\uFF61";

        /// <summary>"、", which NVDA's Japanese keeps for the voice, and says aloud only where it ends a phrase.</summary>
        private const char IdeographicComma = '\u3001';

        /// <summary>What NVDA's Japanese rule for "、" at a phrase's end looks for after it, besides a space and the end: a quote or a closing bracket (NVDA 2026.3).</summary>
        private const string EndsAPhraseInJapanese = "\"'\u201D\u2019)";

        /// <summary>What stands for a part in braces while the signs are judged: no sign, and no space.</summary>
        private const char ValueStandIn = '\uFFFC';

        /// <summary>What is wrong with an id: it begins with the mod's name and holds what the game takes in an id.</summary>
        public static IEnumerable<string> ProblemsOfId(string id)
        {
            if (!id.StartsWith(ModText.IdPrefix, System.StringComparison.Ordinal) || id.Length == ModText.IdPrefix.Length)
            {
                yield return $"the id \"{id}\" does not begin with \"{ModText.IdPrefix}\" and a name after it";
            }

            if (!IdForm.IsMatch(id))
            {
                yield return $"the id \"{id}\" holds more than letters, digits, underscores and dots";
            }
        }

        /// <summary>What is wrong with an English text: its braces close, and each holds the name of a value and nothing else.</summary>
        public static IEnumerable<string> ProblemsOfEnglish(string english)
        {
            if (!Parts(english, out List<string> parts))
            {
                yield return $"a brace does not close in \"{english}\"";
                yield break;
            }

            foreach (string part in parts.Where(part => !ValueName.IsMatch(part)))
            {
                yield return $"\"{{{part}}}\" is no value's name in capitals; the English names its values and holds nothing else";
            }
        }

        /// <summary>What is wrong with a translation: its braces close, and every value it names is named in its English.</summary>
        public static IEnumerable<string> ProblemsOfTranslation(string translation, string english)
        {
            if (!Parts(translation, out List<string> parts))
            {
                yield return $"a brace does not close in \"{translation}\"";
                yield break;
            }

            Parts(english, out List<string> englishParts);
            var named = new HashSet<string>(englishParts.Where(part => ValueName.IsMatch(part)));
            foreach (string name in parts.Select(NameIn).OfType<string>().Where(name => !named.Contains(name)).Distinct())
            {
                yield return $"\"{name}\" is named in the translation and not in the English \"{english}\"";
            }
        }

        /// <summary>
        /// The signs of a Japanese translation that NVDA's Japanese would say aloud at its
        /// default level of punctuation (round 132): a sign it says anywhere, and "、" where
        /// it ends a phrase, before a space, a quote, a closing bracket or the line's end. A
        /// part in braces is the engine's, whatever it holds, and stands for a value: a sign
        /// before it stands before a word.
        /// </summary>
        public static IEnumerable<string> SignsSpokenInJapanese(string translation)
        {
            string text = EnginePart.Replace(translation, ValueStandIn.ToString());
            foreach (char sign in text.Where(c => SpokenInJapanese.IndexOf(c) >= 0).Distinct())
            {
                yield return $"\"{sign}\" (U+{(int)sign:X4}) is said aloud by NVDA's Japanese at its default level of punctuation";
            }

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == IdeographicComma
                    && (i + 1 == text.Length || char.IsWhiteSpace(text[i + 1]) || EndsAPhraseInJapanese.IndexOf(text[i + 1]) >= 0))
                {
                    yield return "\"、\" ends a phrase, before a space, a quote, a closing bracket or the end, where NVDA's Japanese says it aloud";
                }
            }
        }

        /// <summary>The names of the values a text names in its braces.</summary>
        public static IEnumerable<string> ValueNames(string text)
        {
            return Parts(text, out List<string> parts)
                ? parts.Select(NameIn).OfType<string>().Distinct()
                : Enumerable.Empty<string>();
        }

        /// <summary>
        /// The value a part in braces names, or null: "TOTAL" in "{TOTAL}", in the choice
        /// "{?TOTAL>1}" and in "{TOTAL.LINK}". The end of a choice, a grammar mark, a
        /// comment and an id name none.
        /// </summary>
        private static string? NameIn(string part)
        {
            string rest = part.StartsWith("?", System.StringComparison.Ordinal) ? part.Substring(1) : part;
            Match name = NameAtStart.Match(rest);
            return name.Success ? name.Value : null;
        }

        /// <summary>The parts in braces, in order; false where a brace does not close, or closes what never opened.</summary>
        private static bool Parts(string text, out List<string> parts)
        {
            parts = new List<string>();
            int open = -1;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '{')
                {
                    if (open >= 0)
                    {
                        return false;
                    }

                    open = i;
                }
                else if (text[i] == '}')
                {
                    if (open < 0)
                    {
                        return false;
                    }

                    parts.Add(text.Substring(open + 1, i - open - 1));
                    open = -1;
                }
            }

            return open < 0;
        }
    }
}

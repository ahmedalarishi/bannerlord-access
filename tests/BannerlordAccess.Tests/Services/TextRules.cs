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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The game's text language and its engine, as the translation's research found them
    /// (round 129, docs/TRANSLATION.md): in English the line comes from the template itself,
    /// in another language from its translation by id, and from the template where that
    /// language has none. A value is put in by its name, and a value that was never set is
    /// nothing. A text value is read as a text of its own, so a brace in it damages the line,
    /// as in the game: "A{B" comes out as "A".
    /// </summary>
    public sealed class FakeTextLanguage : ITextLanguage
    {
        private static readonly Regex TemplateForm = new Regex(@"^\{=(?<id>[^}]*)\}(?<english>.*)$", RegexOptions.Singleline);
        private static readonly Regex NamedValue = new Regex(@"\{(?<name>[A-Z][A-Z0-9_]*)\}");

        private string _active = "English";

        public string ActiveLanguage
        {
            get => LanguageFailure != null ? throw LanguageFailure : _active;
            set => _active = value;
        }

        /// <summary>Translations by language, then by id.</summary>
        public Dictionary<string, Dictionary<string, string>> Translations { get; } = new Dictionary<string, Dictionary<string, string>>();

        /// <summary>When set, the engine answers this and nothing else: an empty line, or its own error text.</summary>
        public string? Answer { get; set; }

        /// <summary>When set, the engine throws it.</summary>
        public Exception? Failure { get; set; }

        /// <summary>When set, asking for the language throws it.</summary>
        public Exception? LanguageFailure { get; set; }

        /// <summary>Every question the engine was asked, in order.</summary>
        public List<(string Template, IReadOnlyList<KeyValuePair<string, object>> Values)> Questions { get; } =
            new List<(string Template, IReadOnlyList<KeyValuePair<string, object>> Values)>();

        public string Resolve(string template, IReadOnlyList<KeyValuePair<string, object>> values)
        {
            Questions.Add((template, values.ToList()));
            if (Failure != null)
            {
                throw Failure;
            }

            if (Answer != null)
            {
                return Answer;
            }

            Match form = TemplateForm.Match(template);
            string text = form.Groups["english"].Value;
            if (_active != "English"
                && Translations.TryGetValue(_active, out Dictionary<string, string>? byId)
                && byId.TryGetValue(form.Groups["id"].Value, out string? translated))
            {
                text = translated;
            }

            return NamedValue.Replace(text, match => Written(values, match.Groups["name"].Value));
        }

        /// <summary>The translations of one of the mod's language files, for the language its tag names.</summary>
        public void Load(string stringsFile)
        {
            XDocument file = XDocument.Load(stringsFile);
            string language = (string)file.Root!.Element("tags")!.Element("tag")!.Attribute("language")!;
            var byId = new Dictionary<string, string>();
            foreach (XElement entry in file.Root.Element("strings")!.Elements("string"))
            {
                byId[(string)entry.Attribute("id")!] = (string)entry.Attribute("text")!;
            }

            Translations[language] = byId;
        }

        private static string Written(IReadOnlyList<KeyValuePair<string, object>> values, string name)
        {
            foreach (KeyValuePair<string, object> value in values)
            {
                if (value.Key != name)
                {
                    continue;
                }

                if (value.Value is int number)
                {
                    return number.ToString(CultureInfo.InvariantCulture);
                }

                string text = value.Value as string ?? string.Empty;
                int brace = text.IndexOfAny(new[] { '{', '}' });
                return brace < 0 ? text : text.Substring(0, brace);
            }

            return string.Empty;
        }
    }
}

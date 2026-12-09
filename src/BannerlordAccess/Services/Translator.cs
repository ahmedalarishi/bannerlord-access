using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Puts a text of the mod's own into the language of the game's texts (round 129,
    /// docs/TRANSLATION.md, points 6 and 7). English is the mod's own: its values are put in
    /// here, and the line is as it always was. Every other language is the game engine's,
    /// asked anew for every sentence. A text value never reaches the engine, which reads a
    /// value as a text of its own and loses what follows a brace in it: a stand-in word goes
    /// there, and the value takes its place in the engine's line. A line the engine cannot
    /// give, an empty one, its own error text, or one with a fault it went past, gives the
    /// English, and the log says so once.
    /// </summary>
    public sealed class Translator
    {
        /// <summary>The game's id of English, from its Native module's language_data.xml (v1.5.7).</summary>
        public const string English = "English";

        /// <summary>How the engine's own error text begins (TextObject.ToString, read from the game's code, v1.5.7).</summary>
        private const string EngineError = "Error at id:";

        /// <summary>The engine's text for a value it could not find, which it puts inside the line (TextProcessingContext.GetVariableValueAsTextObject, read from the game's code, v1.5.7).</summary>
        private const string UnsetValueError = " variable has not been set before.";

        /// <summary>A stand-in for a text value: letters and digits, which the engine and its grammar leave as they are.</summary>
        private const string StandIn = "BannerlordAccessValue";

        private static readonly Regex NamedValue = new Regex(@"\{([A-Z][A-Z0-9_]*)\}");

        private static readonly char[] Braces = { '{', '}' };

        private readonly ITextLanguage? _language;
        private readonly LogService? _log;

        public Translator(ITextLanguage? language, LogService? log)
        {
            _language = language;
            _log = log;
        }

        /// <summary>The mod's English, for the tests and wherever no language is known.</summary>
        public static Translator InEnglish { get; } = new Translator(null, null);

        /// <summary>The text in the language of the game's texts, with its values put in. What went wrong is written to the log, once for each wording.</summary>
        public string Say(ModText text, params TextValue[] values)
        {
            TranslatedLine line = Translate(text, values);
            foreach (string problem in line.Problems)
            {
                _log?.WarnOnce(problem);
            }

            return line.Text;
        }

        /// <summary>
        /// The text in the language of the game's texts, with whether the engine gave it and
        /// what went wrong on the way. Nothing is written: the check against the game's engine
        /// (tools/check-translations.ps1) reads the problems from here.
        /// </summary>
        public TranslatedLine Translate(ModText text, IReadOnlyList<TextValue> values)
        {
            var problems = new List<string>();
            string english = Fill(text, values, problems);
            if (_language == null)
            {
                return new TranslatedLine(english, false, problems);
            }

            string language;
            try
            {
                language = _language.ActiveLanguage;
            }
            catch (Exception exception)
            {
                problems.Add($"The language of the game's texts could not be read ({exception.GetType().Name}: {exception.Message}). The mod speaks its English.");
                return new TranslatedLine(english, false, problems);
            }

            if (language == English)
            {
                return new TranslatedLine(english, false, problems);
            }

            string? translated = Ask(_language, text, values, language, problems);
            return translated == null
                ? new TranslatedLine(english, false, problems)
                : new TranslatedLine(translated, true, problems);
        }

        /// <summary>The English with its values put in. A value the text names and nobody gave is nothing, as in the game's engine.</summary>
        private static string Fill(ModText text, IReadOnlyList<TextValue> values, List<string> problems)
        {
            return NamedValue.Replace(text.English, match =>
            {
                string name = match.Groups[1].Value;
                foreach (TextValue value in values)
                {
                    if (value.Name == name)
                    {
                        return value.Written;
                    }
                }

                problems.Add($"The text {text.Id} names {{{name}}}, and no value was given for it. It is said as nothing.");
                return string.Empty;
            });
        }

        /// <summary>The engine's line, with the text values in the stand-ins' places; null where it gave none.</summary>
        private static string? Ask(ITextLanguage engine, ModText text, IReadOnlyList<TextValue> values, string language, List<string> problems)
        {
            var given = new List<KeyValuePair<string, object>>(values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                TextValue value = values[i];
                object kept = value.Number.HasValue ? value.Number.Value : (object)StandInFor(i);
                given.Add(new KeyValuePair<string, object>(value.Name, kept));
            }

            string line;
            try
            {
                line = engine.Resolve(text.Template, given);
            }
            catch (Exception exception)
            {
                problems.Add($"The game's text engine failed on {text.Id} in {language} ({exception.GetType().Name}: {exception.Message}). The English is spoken.");
                return null;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                problems.Add($"The game's text engine gave an empty line for {text.Id} in {language}. The English is spoken.");
                return null;
            }

            if (line.StartsWith(EngineError, StringComparison.Ordinal))
            {
                problems.Add($"The game's text engine gave its error for {text.Id} in {language}: \"{line}\". The English is spoken.");
                return null;
            }

            // The engine goes on past a fault in a translation: a value it cannot find becomes
            // its own error inside the line, and a brace it cannot read stays there. Looked for
            // before the values go in, which may hold either.
            if (line.IndexOf(UnsetValueError, StringComparison.Ordinal) >= 0 || line.IndexOfAny(Braces) >= 0)
            {
                problems.Add($"The game's text engine went past a fault in {text.Id} in {language}: \"{line}\". The English is spoken.");
                return null;
            }

            for (int i = 0; i < values.Count; i++)
            {
                if (!values[i].Number.HasValue)
                {
                    line = line.Replace(StandInFor(i), values[i].Text);
                }
            }

            return line;
        }

        /// <summary>The stand-in of the value at an index. The X at its end keeps the stand-in of the first from being part of the eleventh's.</summary>
        private static string StandInFor(int index) => StandIn + index.ToString(CultureInfo.InvariantCulture) + "X";
    }
}

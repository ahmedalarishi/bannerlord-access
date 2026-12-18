using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The seam between the mod's own words and the game's translation (round 129,
    /// docs/TRANSLATION.md, points 6 and 7): English is the mod's own and is spoken as it
    /// always was; another language is the game engine's, asked anew for every sentence; a
    /// text value reaches the line whole; and every failure gives the English, with a line
    /// in the log.
    /// </summary>
    public class TranslatorTests
    {
        private static readonly ModText Place = new ModText("BannerlordAccess.Test.Place", "{POSITION} of {TOTAL}");
        private static readonly ModText Because = new ModText("BannerlordAccess.Test.Because", "disabled: {REASON}");
        private static readonly ModText Pair = new ModText("BannerlordAccess.Test.Pair", "{FIRST} before {SECOND}");

        /// <summary>The game's word for its money, as its code writes it (str_gold, read from the game's code, v1.5.7).</summary>
        private static readonly GameText Coin = new GameText("hYgmzZJX", "Denars");

        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly FakeTextLanguage _language = new FakeTextLanguage();

        private Translator ATranslator() => new Translator(_language, new LogService(_sink));

        private static string ThreeOfSeven(Translator translator) =>
            translator.Say(Place, TextValue.Of("POSITION", 3), TextValue.Of("TOTAL", 7));

        private void InGerman()
        {
            _language.ActiveLanguage = "Deutsch";
            _language.Translations["Deutsch"] = new Dictionary<string, string>
            {
                [Place.Id] = "{POSITION} von {TOTAL}",
                [Because.Id] = "deaktiviert: {REASON}",
                [Pair.Id] = "{SECOND} nach {FIRST}",
            };
        }

        private List<string> Warnings() =>
            _sink.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Message).ToList();

        [Fact]
        public void TheTemplate_IsTheIdInBraces_ThenTheEnglish()
        {
            Assert.Equal("{=BannerlordAccess.Test.Place}{POSITION} of {TOTAL}", Place.Template);
        }

        [Fact]
        public void WithoutALanguage_TheEnglishIsSaid_WithItsValuesPutIn()
        {
            Assert.Equal("3 of 7", ThreeOfSeven(Translator.InEnglish));
            Assert.Equal(
                "disabled: Not enough gold",
                Translator.InEnglish.Say(Because, TextValue.Of("REASON", "Not enough gold")));
        }

        [Fact]
        public void InEnglish_TheLineIsTheModsOwn_AndTheEngineIsNotAsked()
        {
            Assert.Equal("3 of 7", ThreeOfSeven(ATranslator()));

            Assert.Empty(_language.Questions);
        }

        [Fact]
        public void InAnotherLanguage_TheEngineIsAsked_WithTheIdAndTheEnglish()
        {
            InGerman();

            Assert.Equal("3 von 7", ThreeOfSeven(ATranslator()));

            Assert.Equal("{=BannerlordAccess.Test.Place}{POSITION} of {TOTAL}", _language.Questions.Single().Template);
        }

        [Fact]
        public void ANumber_ReachesTheEngineAsANumber_SoATranslationCanDecideByIt()
        {
            InGerman();

            ThreeOfSeven(ATranslator());

            IReadOnlyList<KeyValuePair<string, object>> values = _language.Questions.Single().Values;
            Assert.Equal(3, values.Single(value => value.Key == "POSITION").Value);
            Assert.Equal(7, values.Single(value => value.Key == "TOTAL").Value);
        }

        /// <summary>The engine reads a text value as a text of its own: a brace in it would cut the line.</summary>
        [Fact]
        public void AText_IsKeptFromTheEngine_AndReachesTheLineWhole()
        {
            InGerman();

            string line = ATranslator().Say(Because, TextValue.Of("REASON", "Clan {Tier} too low"));

            Assert.Equal("deaktiviert: Clan {Tier} too low", line);
            string given = Assert.IsType<string>(_language.Questions.Single().Values.Single().Value);
            Assert.DoesNotContain("Clan", given);
            Assert.DoesNotContain("{", given);
        }

        [Fact]
        public void TwoTexts_EachReachTheirOwnPlace_WhereTheTranslationPutsThem()
        {
            InGerman();

            Assert.Equal("B nach A", ATranslator().Say(Pair, TextValue.Of("FIRST", "A"), TextValue.Of("SECOND", "B")));
        }

        /// <summary>
        /// Twelve texts in one line: the stand-in of the second is no part of the eleventh's or
        /// the twelfth's. The texts are words that hold no number, so that a stand-in cut short
        /// cannot come out right by chance.
        /// </summary>
        [Fact]
        public void ManyTexts_EachReachTheirOwnPlace()
        {
            string[] words = { "Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Golf", "Hotel", "India", "Juliett", "Kilo", "Lima" };
            var many = new ModText("BannerlordAccess.Test.Many", string.Join(" ", Enumerable.Range(0, 12).Select(index => $"{{V{index}}}")));
            _language.ActiveLanguage = "Deutsch";
            TextValue[] values = Enumerable.Range(0, 12).Select(index => TextValue.Of($"V{index}", words[index])).ToArray();

            string line = ATranslator().Say(many, values);

            Assert.Equal(string.Join(" ", words), line);
        }

        [Fact]
        public void TheLanguageIsAskedAnew_ForEverySentence()
        {
            Translator translator = ATranslator();
            Assert.Equal("3 of 7", ThreeOfSeven(translator));

            InGerman();
            Assert.Equal("3 von 7", ThreeOfSeven(translator));

            _language.ActiveLanguage = "English";
            Assert.Equal("3 of 7", ThreeOfSeven(translator));
        }

        [Fact]
        public void ALanguageWithoutTheText_GetsTheEnglish_FromTheEngine_WithNoLogLine()
        {
            _language.ActiveLanguage = "Français";

            Assert.Equal("disabled: Not enough gold", ATranslator().Say(Because, TextValue.Of("REASON", "Not enough gold")));

            Assert.Single(_language.Questions);
            Assert.Empty(Warnings());
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("Error at id: BannerlordAccess.Test.Place. Lang: Deutsch")]
        public void AnAnswerThatIsNoLine_GivesTheEnglish_AndALogLine(string answer) =>
            InGerman_TheAnswerGivesTheEnglish_AndOneLogLineNamesWhere(answer);

        /// <summary>
        /// The engine goes on past a fault in a translation: its parser only marks a failed
        /// assertion (MBTextManager.ThrowLocalizationError, read from the game's code, v1.5.7).
        /// A value it cannot find becomes its own English error inside the line, and a brace it
        /// cannot read stays in the line, where a screen reader would say it. Both were seen
        /// from the game's engine through tools/check-translations.ps1.
        /// </summary>
        [Theory]
        [InlineData("deaktiviert: ERROR: X variable has not been set before.")]
        [InlineData("}3 von 7")]
        [InlineData("3 von { 7")]
        public void AnAnswerWithAFaultTheEngineWentPast_GivesTheEnglish_AndALogLine(string answer) =>
            InGerman_TheAnswerGivesTheEnglish_AndOneLogLineNamesWhere(answer);

        /// <summary>The engine answers in German; the line is the English, and one log line names the text and the language.</summary>
        private void InGerman_TheAnswerGivesTheEnglish_AndOneLogLineNamesWhere(string answer)
        {
            InGerman();
            _language.Answer = answer;

            Assert.Equal("3 of 7", ThreeOfSeven(ATranslator()));

            string warning = Assert.Single(Warnings());
            Assert.Contains("BannerlordAccess.Test.Place", warning);
            Assert.Contains("Deutsch", warning);
        }

        [Fact]
        public void AnEngineThatFails_GivesTheEnglish_AndALogLine()
        {
            InGerman();
            _language.Failure = new InvalidOperationException("The engine broke.");

            Assert.Equal("3 of 7", ThreeOfSeven(ATranslator()));

            string warning = Assert.Single(Warnings());
            Assert.Contains("BannerlordAccess.Test.Place", warning);
            Assert.Contains("The engine broke.", warning);
        }

        [Fact]
        public void ALanguageThatCannotBeRead_GivesTheEnglish_AndALogLine()
        {
            _language.LanguageFailure = new MissingMemberException("ActiveTextLanguage is gone.");

            Assert.Equal("3 of 7", ThreeOfSeven(ATranslator()));

            Assert.Empty(_language.Questions);
            Assert.Contains("ActiveTextLanguage is gone.", Assert.Single(Warnings()));
        }

        [Fact]
        public void AFailure_IsWrittenOnce_ThoughTheLineIsSaidAgain()
        {
            InGerman();
            _language.Answer = string.Empty;
            Translator translator = ATranslator();

            ThreeOfSeven(translator);
            ThreeOfSeven(translator);

            Assert.Single(Warnings());
        }

        /// <summary>As in the game's engine, a value that was never given is nothing; the log says which.</summary>
        [Fact]
        public void AValueTheTextNames_AndNobodyGave_IsSaidAsNothing_AndWritten()
        {
            Assert.Equal("3 of ", ATranslator().Say(Place, TextValue.Of("POSITION", 3)));

            string warning = Assert.Single(Warnings());
            Assert.Contains("BannerlordAccess.Test.Place", warning);
            Assert.Contains("TOTAL", warning);
        }

        /// <summary>The check against the game's engine reads what went wrong from the line itself, and nothing is written.</summary>
        [Fact]
        public void ATranslatedLine_SaysWhetherTheEngineGaveIt_AndWhatWentWrong_WithoutALogLine()
        {
            InGerman();
            Translator translator = ATranslator();

            TranslatedLine given = translator.Translate(Place, new[] { TextValue.Of("POSITION", 3), TextValue.Of("TOTAL", 7) });
            _language.Answer = string.Empty;
            TranslatedLine refused = translator.Translate(Place, new[] { TextValue.Of("POSITION", 3), TextValue.Of("TOTAL", 7) });

            Assert.Equal("3 von 7", given.Text);
            Assert.True(given.FromTheEngine);
            Assert.Empty(given.Problems);
            Assert.Equal("3 of 7", refused.Text);
            Assert.False(refused.FromTheEngine);
            Assert.Contains("BannerlordAccess.Test.Place", Assert.Single(refused.Problems));
            Assert.Empty(_sink.Entries);
        }

        [Fact]
        public void InEnglish_TheLineIsTheModsOwn_AndNotTheEngines()
        {
            TranslatedLine line = ATranslator().Translate(Place, new[] { TextValue.Of("POSITION", 3), TextValue.Of("TOTAL", 7) });

            Assert.Equal("3 of 7", line.Text);
            Assert.False(line.FromTheEngine);
            Assert.Empty(line.Problems);
        }

        [Fact]
        public void TheLogLines_NameNoValue()
        {
            InGerman();
            _language.Answer = string.Empty;

            ATranslator().Say(Because, TextValue.Of("REASON", "Someone's own words"));

            Assert.DoesNotContain("Someone", Assert.Single(Warnings()));
        }

        // ---- a text of the game's own (round 152) ----

        [Fact]
        public void AGameText_IsTheIdInBraces_ThenTheEnglish()
        {
            Assert.Equal("{=hYgmzZJX}Denars", Coin.Template);
        }

        [Fact]
        public void AGameText_InEnglish_IsItsEnglish_AndTheEngineIsNotAsked()
        {
            Assert.Equal("Denars", Translator.InEnglish.Say(Coin));
            Assert.Equal("Denars", ATranslator().Say(Coin));

            Assert.Empty(_language.Questions);
        }

        [Fact]
        public void AGameText_InAnotherLanguage_IsTheEnginesLine_ByTheGamesOwnId()
        {
            InGerman();
            _language.Translations["Deutsch"][Coin.Id] = "Denar";

            Assert.Equal("Denar", ATranslator().Say(Coin));

            Assert.Equal("{=hYgmzZJX}Denars", _language.Questions.Single().Template);
            Assert.Empty(Warnings());
        }

        [Fact]
        public void AGameText_TheEngineCannotGive_IsItsEnglish_AndALogLine_Once()
        {
            InGerman();
            _language.Failure = new InvalidOperationException("The engine broke.");
            Translator translator = ATranslator();

            Assert.Equal("Denars", translator.Say(Coin));
            Assert.Equal("Denars", translator.Say(Coin));

            string warning = Assert.Single(Warnings());
            Assert.Contains("hYgmzZJX", warning);
            Assert.Contains("The engine broke.", warning);
        }

        [Fact]
        public void AGameText_InALanguageThatCannotBeRead_IsItsEnglish_AndALogLine()
        {
            _language.LanguageFailure = new MissingMemberException("ActiveTextLanguage is gone.");

            Assert.Equal("Denars", ATranslator().Say(Coin));

            Assert.Empty(_language.Questions);
            Assert.Contains("ActiveTextLanguage is gone.", Assert.Single(Warnings()));
        }
    }
}

using System;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Sets the language the mod speaks in for one test, and gives the mod's English back
    /// at its end (round 129). A language is read from the mod's own file, as the game
    /// reads it: German, Japanese since round 132, Russian since round 158. A test class that uses it joins
    /// SpokenLanguageCollection; a guard holds that.
    /// </summary>
    internal sealed class SpokenLanguage : IDisposable
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private SpokenLanguage(FakeTextLanguage language)
        {
            Language = language;
            Words.Use(new Translator(language, new LogService(Sink)));
        }

        /// <summary>The game's language and engine, which the test may change while it runs.</summary>
        public FakeTextLanguage Language { get; }

        /// <summary>What the mod wrote to its log while the language was set.</summary>
        public FakeLogSink Sink { get; } = new FakeLogSink();

        /// <summary>The game's texts in German, and the mod's German from its file.</summary>
        public static SpokenLanguage German() => FromFolder("DE");

        /// <summary>The game's texts in Japanese, and the mod's Japanese from its file.</summary>
        public static SpokenLanguage Japanese() => FromFolder("JP");

        /// <summary>The game's texts in Russian, whose words change their endings, and the mod's Russian from its file.</summary>
        public static SpokenLanguage Russian() => FromFolder("RU");

        /// <summary>The language of the module's folder of that name, by the language its file is tagged with.</summary>
        private static SpokenLanguage FromFolder(string folder)
        {
            var language = new FakeTextLanguage();
            language.Load(Path.Combine(Root, "_Module", "ModuleData", "Languages", folder, "strings.xml"));
            language.ActiveLanguage = language.Translations.Keys.Single();
            return new SpokenLanguage(language);
        }

        public void Dispose() => Words.Use(Translator.InEnglish);
    }
}

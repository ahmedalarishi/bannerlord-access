using System;
using System.IO;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Sets the language the mod speaks in for one test, and gives the mod's English back
    /// at its end (round 129). German is read from the mod's own file, as the game reads
    /// it. A test class that uses it joins SpokenLanguageCollection; a guard holds that.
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
        public static SpokenLanguage German()
        {
            var language = new FakeTextLanguage { ActiveLanguage = "Deutsch" };
            language.Load(Path.Combine(Root, "_Module", "ModuleData", "Languages", "DE", "strings.xml"));
            return new SpokenLanguage(language);
        }

        public void Dispose() => Words.Use(Translator.InEnglish);
    }
}

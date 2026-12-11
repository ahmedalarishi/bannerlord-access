using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Services;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The mod's language files (round 129, docs/TRANSLATION.md, points 2 and 9). Each
    /// language lies in a folder of its own under the module's ModuleData\Languages, where
    /// the game finds every file named language_data.xml by itself. A declaration names its
    /// language by the id alone, and every translation is held to the English in the code.
    /// </summary>
    public class LanguageFilesTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string Languages = Path.Combine(Root, "_Module", "ModuleData", "Languages");

        private static List<(string Name, XDocument Declaration)> Declarations() =>
            Directory.GetFiles(Languages, "language_data.xml", SearchOption.AllDirectories)
                .Select(path => (Name(path), XDocument.Load(path)))
                .ToList();

        /// <summary>Each strings file a declaration names, with the language the declaration gives.</summary>
        private static List<(string Name, string Language, XDocument Strings)> StringsFiles() =>
            Declarations()
                .SelectMany(declaration => declaration.Declaration.Root!.Elements("LanguageFile")
                    .Select(file => Path.Combine(Languages, (string)file.Attribute("xml_path")!))
                    .Where(File.Exists)
                    .Select(path => (Name(path), (string)declaration.Declaration.Root.Attribute("id")!, XDocument.Load(path))))
                .ToList();

        private static IEnumerable<(string Id, string Text)> Entries(XDocument strings) =>
            strings.Root!.Element("strings")!.Elements("string").Select(entry => ((string)entry.Attribute("id")!, (string)entry.Attribute("text")!));

        private static string Name(string path) => path.Substring(Languages.Length + 1).Replace('\\', '/');

        /// <summary>The checks below would pass on a folder with nothing in it.</summary>
        [Fact]
        public void TheModDeclaresGerman_TheLanguageOfTheTrial()
        {
            Assert.Contains(Declarations(), declaration => (string?)declaration.Declaration.Root!.Attribute("id") == "Deutsch");
            Assert.Contains(StringsFiles(), file => file.Language == "Deutsch" && Entries(file.Strings).Any());
        }

        /// <summary>
        /// A declaration that gives a language's name again without its grammar processor takes
        /// the processor away from the whole game, and the mod is loaded after the game's own
        /// modules (docs/TRANSLATION.md, "A trap"). So the id alone names the language.
        /// </summary>
        [Fact]
        public void EveryDeclaration_NamesItsLanguageByTheIdAlone()
        {
            var problems = new List<string>();
            foreach ((string name, XDocument declaration) in Declarations())
            {
                XElement root = declaration.Root!;
                if (root.Name != "LanguageData" || root.Attributes().Select(attribute => attribute.Name.LocalName).SingleOrDefault() != "id")
                {
                    problems.Add($"{name}: the LanguageData holds more than its id, or is no LanguageData");
                }

                if (root.Elements().Any(file => file.Name != "LanguageFile" || file.Attributes().Select(attribute => attribute.Name.LocalName).SingleOrDefault() != "xml_path"))
                {
                    problems.Add($"{name}: it holds more than LanguageFile entries, each with its path alone");
                }
            }

            Assert.Empty(problems);
        }

        [Fact]
        public void EveryFileADeclarationNames_IsThere_AndIsTaggedWithItsLanguage()
        {
            var problems = new List<string>();
            foreach ((string name, XDocument declaration) in Declarations())
            {
                string language = (string)declaration.Root!.Attribute("id")!;
                foreach (string path in declaration.Root.Elements("LanguageFile").Select(file => (string)file.Attribute("xml_path")!))
                {
                    string full = Path.Combine(Languages, path);
                    if (!File.Exists(full))
                    {
                        problems.Add($"{name} names {path}, and it is not there");
                        continue;
                    }

                    string? tag = (string?)XDocument.Load(full).Root?.Element("tags")?.Element("tag")?.Attribute("language");
                    if (tag != language)
                    {
                        problems.Add($"{path} is tagged \"{tag}\", and {name} declares \"{language}\"");
                    }
                }
            }

            Assert.Empty(problems);
        }

        /// <summary>
        /// The game reads a strings file's root as the file's second node, after the XML
        /// declaration (LocalizedTextManager.LoadLanguage, read from the game's code, v1.5.7):
        /// a file without the declaration, or with a comment before its root, is not read.
        /// </summary>
        [Fact]
        public void EveryStringsFile_BeginsWithTheXmlDeclaration_AndItsRootRightAfter()
        {
            IEnumerable<string> unread = StringsFiles()
                .Where(file => file.Strings.Declaration == null || file.Strings.Nodes().First() != file.Strings.Root || file.Strings.Root!.Name != "base")
                .Select(file => file.Name);

            Assert.Empty(unread);
        }

        /// <summary>An id never changes once a translation has carried it: a translated id the code no longer has is one that changed.</summary>
        [Fact]
        public void EveryTranslatedId_IsATextOfTheCode()
        {
            IReadOnlyDictionary<string, string> english = ModTextCatalog.EnglishById();

            IEnumerable<string> strangers = StringsFiles()
                .SelectMany(file => Entries(file.Strings).Where(entry => !english.ContainsKey(entry.Id)).Select(entry => $"{file.Name}: {entry.Id}"));

            Assert.Empty(strangers);
        }

        /// <summary>
        /// A family that a language takes on is that language's whole: the words a row is built
        /// from (round 129), the words of an option (round 131), the words of a tab (round 132),
        /// the fourth family's two homes, the short words and the trainers (round 137), the
        /// fifth family's two homes, the names in place of the game's and the words of a state
        /// (round 139), and the sixth family's home, the words that say what a value is (round
        /// 142). A word left out of a file would stay English in that language's row, and the
        /// log would not say so: the engine gives the English, which is a whole line. Every
        /// language of the mod's has taken on all of them (round 142); a family is listed here
        /// once every language has it.
        /// </summary>
        [Theory]
        [InlineData("RowWords")]
        [InlineData("OptionWords")]
        [InlineData("TabWords")]
        [InlineData("ShortWords")]
        [InlineData("PersonNames")]
        [InlineData("FallbackNames")]
        [InlineData("StateWords")]
        [InlineData("LabelWords")]
        public void EveryLanguage_HasEveryWordOfAFamily(string home)
        {
            List<string> family = ModTextCatalog.All()
                .Where(entry => entry.Where.StartsWith(home + ".", StringComparison.Ordinal))
                .Select(entry => entry.Text.Id)
                .ToList();
            List<string> missing = StringsFiles()
                .GroupBy(file => file.Language)
                .SelectMany(language =>
                {
                    var ids = new HashSet<string>(language.SelectMany(file => Entries(file.Strings)).Select(entry => entry.Id));
                    return family.Where(id => !ids.Contains(id)).Select(id => $"{language.Key}: {id}");
                })
                .ToList();

            Assert.NotEmpty(family);
            Assert.Empty(missing);
        }

        [Fact]
        public void NoLanguage_TranslatesATextTwice()
        {
            IEnumerable<string> twice = StringsFiles()
                .GroupBy(file => file.Language)
                .SelectMany(language => language.SelectMany(file => Entries(file.Strings))
                    .GroupBy(entry => entry.Id)
                    .Where(group => group.Count() > 1)
                    .Select(group => $"{language.Key}: {group.Key}"));

            Assert.Empty(twice);
        }

        /// <summary>The translator may move the values, and decide by them; a value the English does not give would be spoken as nothing.</summary>
        [Fact]
        public void EveryTranslation_ClosesItsBraces_AndNamesOnlyValuesItsEnglishNames()
        {
            IReadOnlyDictionary<string, string> english = ModTextCatalog.EnglishById();

            IEnumerable<string> problems = StringsFiles()
                .SelectMany(file => Entries(file.Strings)
                    .Where(entry => english.ContainsKey(entry.Id))
                    .SelectMany(entry => TextRules.ProblemsOfTranslation(entry.Text, english[entry.Id]).Select(problem => $"{file.Name}, {entry.Id}: {problem}")));

            Assert.Empty(problems);
        }

        /// <summary>
        /// NVDA's Japanese says the mod's period and colon aloud at its default level of
        /// punctuation, as "ピリオド" and "コロン", where NVDA's other languages of the mod's
        /// keep them for the voice and say nothing (NVDA 2026.3, round 132). So no Japanese
        /// text holds a sign NVDA's Japanese says aloud, and "、" stands before a word or a value.
        /// </summary>
        [Fact]
        public void NoJapaneseText_HoldsASignNvdasJapaneseSaysAloud()
        {
            List<(string Name, string Language, XDocument Strings)> japanese = StringsFiles().Where(file => file.Language == "日本語").ToList();

            IEnumerable<string> spoken = japanese.SelectMany(file => Entries(file.Strings)
                .SelectMany(entry => TextRules.SignsSpokenInJapanese(entry.Text).Select(problem => $"{file.Name}, {entry.Id}: {problem}")));

            Assert.NotEmpty(japanese);
            Assert.Empty(spoken);
        }

        [Theory]
        [InlineData("deploy.ps1")]
        [InlineData("package.ps1")]
        public void ABuildOfTheMod_TakesTheLanguageFilesAlong(string script)
        {
            string text = File.ReadAllText(Path.Combine(Root, "tools", script));

            Assert.Contains("\"_Module\\ModuleData\"", text);
        }
    }
}

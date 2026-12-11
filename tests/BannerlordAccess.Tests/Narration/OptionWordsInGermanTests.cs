using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Fakes.GameOptions;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The translation's second family (round 131, docs/TRANSLATION-FAMILIES.md): with the game's
    /// texts in German, the words an option's row adds to what the game shows are German,
    /// from the mod's own file: what kind of option it is, whether a switch is on, and the
    /// group a group's first row opens. The row keeps the mod's order, and the game's own
    /// words stay as the game gives them. A German line that is broken gives the English
    /// word, and the log says so once.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class OptionWordsInGermanTests
    {
        private static readonly LogService Log = new LogService(new FakeLogSink());

        /// <summary>A tab of the game's options in German: an option of each kind, then a group.</summary>
        private static FakeGroupedCategory GermanTab()
        {
            var tab = new FakeGroupedCategory("Audio");
            tab.BaseOptions.Add(new BooleanOptionDataVM { Name = "Stumm bei Fokusverlust", OptionValueAsBoolean = true });
            var mode = new StringOptionDataVM { Name = "Anzeigemodus" };
            mode.Selector.ItemList.Add(new FakeSelectorItem("Vollbild"));
            mode.Selector.ItemList.Add(new FakeSelectorItem("Fenster"));
            mode.Selector.SelectedIndex = 1;
            tab.BaseOptions.Add(mode);
            tab.BaseOptions.Add(new ActionOptionDataVM { Name = "Tutorials", ActionName = "Zurücksetzen" });
            var volumes = new FakeOptionGroup("Lautstärke");
            volumes.Options.Add(new NumericOptionDataVM { Name = "Gesamtlautstärke", OptionValue = 80, Min = 0, Max = 100, IsDiscrete = true });
            tab.Groups.Add(volumes);
            return tab;
        }

        private static string[] Rows(OptionListSource source) =>
            Enumerable.Range(0, source.List.Count()).Select(source.List.TextAt).ToArray();

        private static List<string> Warnings(SpokenLanguage spoken) =>
            spoken.Sink.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Message).ToList();

        [Fact]
        public void EachKindOfOption_AndTheGroupARowOpens_AreSaidInGerman()
        {
            OptionListSource source = OptionCategorySourceFactory.TryCreate(GermanTab(), Log)!;

            using (SpokenLanguage.German())
            {
                Assert.Equal(
                    new[]
                    {
                        "Stumm bei Fokusverlust, Umschalter, ein",
                        "Anzeigemodus, Auswahl, Fenster, 2 von 2",
                        "Tutorials, Schaltfläche, Zurücksetzen",
                        "Lautstärke Gruppe. Gesamtlautstärke, Schieberegler, 80",
                    },
                    Rows(source));
            }
        }

        /// <summary>
        /// The sign between a group's name and its first row is the language's own (round 132):
        /// it comes from the language file with the word, as a screen reader may speak the
        /// mod's period in another language. A German line with another sign is heard whole.
        /// </summary>
        [Fact]
        public void TheSignAfterAGroupsName_ComesFromTheLanguageFile()
        {
            OptionListSource source = OptionCategorySourceFactory.TryCreate(GermanTab(), Log)!;

            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                spoken.Language.Translations["Deutsch"][OptionWords.FirstRowOfGroupText.Id] = "Gruppe {GROUP}: {ROW}";

                Assert.Equal("Gruppe Lautstärke: Gesamtlautstärke, Schieberegler, 80", source.List.TextAt(3));
                Assert.Empty(Warnings(spoken));
            }
        }

        [Fact]
        public void ASwitch_SaysItsStateInGerman_AndItsNewStateWhenItChanges()
        {
            var item = new BooleanOptionDataVM { Name = "Blut anzeigen" };

            using (SpokenLanguage.German())
            {
                Assert.Equal("aus", OptionItemReader.DescribeValue(item, Log));
                Assert.Equal("ein", OptionItemReader.Adjust(item, +1, Log));
                Assert.Equal("aus", OptionItemReader.Adjust(item, -1, Log));
            }
        }

        /// <summary>The whole way to the player: the options screen reads the focused option, with its place.</summary>
        [Fact]
        public void TheOptionsScreen_ReadsAnOptionInGerman()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeOptionsHost).FullName!, new ScreenDescriptor("Options") { TabbedOptions = new TabbedOptionsDescriptor() });
            var host = new FakeOptionsHost();
            var gameplay = new FakeGroupedCategory("Spielablauf");
            gameplay.BaseOptions.Add(new BooleanOptionDataVM { Name = "Blut anzeigen", OptionValueAsBoolean = true });
            host.Categories.Add(gameplay);
            var reader = new FakeScreenReader();
            var coordinator = new NarrationCoordinator(reader, registry, Log);
            coordinator.OnMovieLoaded("Options", host);

            using (SpokenLanguage.German())
            {
                coordinator.MoveNext();

                Assert.Equal("Blut anzeigen, Umschalter, ein, 1 von 1", reader.Announced.Last().Text);
            }
        }

        /// <summary>The language is asked at every line: back in English, every word of an option is as it always was.</summary>
        [Fact]
        public void BackInEnglish_EveryWordOfAnOptionIsAsItAlwaysWas()
        {
            OptionListSource source = OptionCategorySourceFactory.TryCreate(GermanTab(), Log)!;

            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                Assert.Equal("Stumm bei Fokusverlust, Umschalter, ein", source.List.TextAt(0));

                spoken.Language.ActiveLanguage = "English";

                Assert.Equal(
                    new[]
                    {
                        "Stumm bei Fokusverlust, toggle, on",
                        "Anzeigemodus, selector, Fenster, 2 of 2",
                        "Tutorials, button, Zurücksetzen",
                        "Lautstärke group. Gesamtlautstärke, slider, 80",
                    },
                    Rows(source));
                Assert.Equal("off", source.AdjustAt(0, -1));
                Assert.Empty(Warnings(spoken));
            }
        }

        /// <summary>
        /// A German line the engine cannot give whole: an empty one, one with a stray brace, and
        /// one that names a value the English does not give, which the engine says as nothing.
        /// The row says the English word, and one log line names the text and the language.
        /// </summary>
        [Theory]
        [InlineData("")]
        [InlineData("Umschalter}")]
        [InlineData("{STATE}")]
        public void ABrokenGermanLine_GivesTheEnglishWord_AndOneLogLine(string broken)
        {
            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                spoken.Language.Translations["Deutsch"][OptionWords.ToggleText.Id] = broken;

                Assert.Equal("toggle", OptionItemReader.DescribeType(new BooleanOptionDataVM(), Log));
                Assert.Equal("Auswahl", OptionItemReader.DescribeType(new StringOptionDataVM(), Log));

                string warning = Assert.Single(Warnings(spoken));
                Assert.Contains(OptionWords.ToggleText.Id, warning);
                Assert.Contains("Deutsch", warning);
            }
        }

        /// <summary>
        /// A German line that is not there: the game's engine gives the English from the
        /// text itself, which is a whole line, so the log has nothing to say (round 129). The
        /// language files' guards keep every word of the family in the German file.
        /// </summary>
        [Fact]
        public void AMissingGermanLine_GivesTheEnglishWord_AndTheOthersStayGerman()
        {
            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                spoken.Language.Translations["Deutsch"].Remove(OptionWords.OnText.Id);

                Assert.Equal("on", OptionWords.OnOrOff(true));
                Assert.Equal("aus", OptionWords.OnOrOff(false));
                Assert.Empty(Warnings(spoken));
            }
        }
    }
}

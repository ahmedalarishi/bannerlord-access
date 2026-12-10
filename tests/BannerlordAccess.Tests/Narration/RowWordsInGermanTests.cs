using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Fakes.GameOptions;
using BannerlordAccess.Tests.Services;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The translation's trial (round 129, docs/TRANSLATION.md): with the game's texts in
    /// German, the words a row is built from are German, from the mod's own file. The row
    /// keeps the mod's order: its own words first, then what kind of row it is, then its
    /// place. The game's own words stay as the game gives them.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class RowWordsInGermanTests
    {
        private static readonly LogService Log = new LogService(new FakeLogSink());

        private sealed class Row
        {
            public Row(string text, bool disabled = false, string? reason = null, RowMarks marks = RowMarks.None)
            {
                Text = text;
                Disabled = disabled;
                Reason = reason;
                Marks = marks;
            }

            public string Text { get; }

            public bool Disabled { get; }

            public string? Reason { get; }

            public RowMarks Marks { get; }
        }

        private static ListNavigator Navigator(params Row[] rows) => new ListNavigator(new ListSource(
            count: () => rows.Length,
            textAt: index => rows[index].Text,
            isDisabledAt: index => rows[index].Disabled,
            isHiddenAt: _ => false,
            activateAt: _ => { },
            disabledReasonAt: index => rows[index].Reason,
            marksAt: index => rows[index].Marks));

        [Fact]
        public void ARow_SaysItsPlace_InGerman()
        {
            using (SpokenLanguage.German())
            {
                ListNavigator navigator = Navigator(new Row("Kampagne"), new Row("Optionen"), new Row("Beenden"));

                Assert.Equal("Kampagne, 1 von 3", navigator.MoveNext());
                Assert.Equal("Beenden, 3 von 3", navigator.MoveToLast());
            }
        }

        [Fact]
        public void ADisabledRow_SaysSo_WithTheGameReason_InTheModsOrder()
        {
            using (SpokenLanguage.German())
            {
                ListNavigator navigator = Navigator(
                    new Row("Kampagne"),
                    new Row("Laden", disabled: true, reason: "Kein Spielstand vorhanden."));
                navigator.MoveNext();

                Assert.Equal("Laden, deaktiviert: Kein Spielstand vorhanden, 2 von 2", navigator.MoveNext());
                Assert.Equal("Laden, deaktiviert: Kein Spielstand vorhanden", navigator.Activate().Announcement);
            }
        }

        [Fact]
        public void ADisabledRowWithoutAReason_IsPlainlyDisabled()
        {
            using (SpokenLanguage.German())
            {
                Assert.Equal("Mehrspieler, deaktiviert, 1 von 1", Navigator(new Row("Mehrspieler", disabled: true)).MoveNext());
            }
        }

        [Fact]
        public void AHeadingAndASubmenu_SayWhatKindOfRowTheyAre()
        {
            using (SpokenLanguage.German())
            {
                ListNavigator navigator = Navigator(
                    new Row("Allgemein", marks: RowMarks.Heading),
                    new Row("Mehr", marks: RowMarks.Submenu));

                Assert.Equal("Allgemein, Überschrift, 1 von 2", navigator.MoveNext());
                Assert.Equal("Mehr, Untermenü, 2 von 2", navigator.MoveNext());
            }
        }

        [Fact]
        public void AnEmptyList_AndARowThatIsNotThere_AreSaidInGerman()
        {
            using (SpokenLanguage.German())
            {
                Assert.Equal("Menü ist leer", Navigator().MoveNext());
                Assert.Equal("Nichts im Fokus", Navigator(new Row("Kampagne")).Read(5));
            }
        }

        [Fact]
        public void AnOptionsChoice_SaysItsPlace_InGerman()
        {
            var item = new StringOptionDataVM();
            item.Selector.ItemList.Add(new FakeSelectorItem("Niedrig"));
            item.Selector.ItemList.Add(new FakeSelectorItem("Hoch"));
            item.Selector.SelectedIndex = 1;

            using (SpokenLanguage.German())
            {
                Assert.Equal("Hoch, 2 von 2", OptionItemReader.DescribeValue(item, Log));
            }
        }

        [Fact]
        public void TheChosenRow_IsSaidChosen_InGerman()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Character creation")
            {
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ItemSelectedProperty = "IsSelected",
                ItemDetailProperties = new[] { "DescriptionText" },
            });
            var stage = new FakeCultureStage();
            stage.Cultures.Add(new FakeCulture("Vlandia", "Die Vlandier reiten schwer."));
            stage.Cultures[0].IsSelected = true;
            var reader = new FakeScreenReader();
            var coordinator = new NarrationCoordinator(reader, registry, Log);
            coordinator.OnMovieLoaded("CharacterCreationCultureStage", stage);

            using (SpokenLanguage.German())
            {
                coordinator.MoveNext();

                Assert.Equal("Vlandia, ausgewählt, 1 von 1. Die Vlandier reiten schwer.", reader.Announced.Last().Text);
            }
        }

        /// <summary>The language is asked at every line: back in English, every row is as it always was.</summary>
        [Fact]
        public void BackInEnglish_EveryRowIsAsItAlwaysWas()
        {
            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                ListNavigator navigator = Navigator(
                    new Row("Allgemein", marks: RowMarks.Heading),
                    new Row("Laden", disabled: true, reason: "Kein Spielstand vorhanden."));
                Assert.Equal("Allgemein, Überschrift, 1 von 2", navigator.MoveNext());

                spoken.Language.ActiveLanguage = "English";

                Assert.Equal("Laden, disabled: Kein Spielstand vorhanden, 2 of 2", navigator.MoveNext());
                Assert.Equal("Allgemein, heading, 1 of 2", navigator.MovePrevious());
                Assert.DoesNotContain(spoken.Sink.Entries, entry => entry.Level == LogLevel.Warning);
            }
        }

        /// <summary>
        /// A test that set German hands the mod back in English, whatever runs after it. The
        /// tests after it would otherwise hear German only where the order of the run puts an
        /// English one behind a German one.
        /// </summary>
        [Fact]
        public void AfterGerman_TheModSpeaksEnglishAgain()
        {
            using (SpokenLanguage.German())
            {
                Assert.Equal("1 von 1", RowWords.Position(1, 1));
            }

            Assert.Equal("1 of 1", RowWords.Position(1, 1));
        }

        /// <summary>The trial's file has every word a row is built from.</summary>
        [Fact]
        public void TheGermanFile_HasEveryWordOfTheRow()
        {
            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                Dictionary<string, string> german = spoken.Language.Translations["Deutsch"];
                List<string> rowTexts = ModTextCatalog.All().Where(entry => entry.Where.StartsWith("RowWords.", System.StringComparison.Ordinal)).Select(entry => entry.Text.Id).ToList();

                Assert.NotEmpty(rowTexts);
                Assert.DoesNotContain(rowTexts, id => !german.ContainsKey(id));
            }
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Fakes.GameOptions;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The translation's third family (round 132, docs/TRANSLATION-FAMILIES.md): with the game's texts
    /// in German, the words a screen's tab adds to the game's name for it are German, from the
    /// mod's own file: that it is a tab, and that the mod does not read its rows yet. A tab's
    /// place among the screen's tabs is a row's place, and German too. The line keeps the
    /// mod's order, the game's name first, and the game's own words stay as the game gives
    /// them: the options screen, the kingdom screen, the smithy and the appearance screen.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class TabWordsInGermanTests : ScreenBuilderTests
    {
        /// <summary>The appearance screen as far as its category row reads it: the category shown, and the hair's button.</summary>
        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.FaceGenerator.FaceGenVM")]
        private sealed class FakeFaceGen
        {
            public int Tab { get; set; } = 5;

            public FakeHint HairHint { get; set; } = new FakeHint("Haare");
        }

        private static ScreenDescriptor Registered(string type)
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(type)!;
        }

        private static ScreenDescriptor Kingdom() => Registered(KingdomTypes.Management + "KingdomManagementVM");

        private static ScreenDescriptor Smithy() => Registered(SmithyTypes.Root + "CraftingVM");

        /// <summary>The game's options in German: two tabs the mod reads, and the key bindings, which it does not read yet.</summary>
        private NarrationCoordinator GermanOptions(FakeScreenReader reader)
        {
            var gameplay = new FakeGroupedCategory("Spielablauf");
            gameplay.BaseOptions.Add(new BooleanOptionDataVM { Name = "Blut anzeigen", OptionValueAsBoolean = true });
            var audio = new FakeGroupedCategory("Audio");
            audio.BaseOptions.Add(new NumericOptionDataVM { Name = "Gesamtlautstärke", OptionValue = 80, Min = 0, Max = 100, IsDiscrete = true });
            var host = new FakeOptionsHost();
            host.Categories.Add(gameplay);
            host.Categories.Add(audio);
            host.Categories.Add(new FakeOpaqueCategory { Name = "Tastenbelegung" });
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeOptionsHost).FullName!, new ScreenDescriptor("Options") { TabbedOptions = new TabbedOptionsDescriptor() });
            var coordinator = new NarrationCoordinator(reader, registry, Log);
            coordinator.OnMovieLoaded("Options", host);
            return coordinator;
        }

        private static List<string> Warnings(SpokenLanguage spoken) =>
            spoken.Sink.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Message).ToList();

        [Fact]
        public void TheOptionsScreen_SaysItsTabsInGerman_AndATabItDoesNotReadYet()
        {
            var reader = new FakeScreenReader();

            using (SpokenLanguage.German())
            {
                NarrationCoordinator coordinator = GermanOptions(reader);
                Assert.Equal("Options. Spielablauf Tab", reader.Announced.Last().Text);

                coordinator.NextTab();
                Assert.Equal("Audio Tab", reader.Announced.Last().Text);

                coordinator.NextTab();
                Assert.Equal("Tastenbelegung Tab. Noch nicht vorgelesen", reader.Announced.Last().Text);
            }
        }

        [Fact]
        public void TheKingdomScreen_SaysItsTab_AndItsPlace_InGerman()
        {
            var kingdom = new FakeKingdomScreen { FiefsText = "Lehen" };
            ListSource rows = Kingdom().CustomListSource!(kingdom, Log)!;

            using (SpokenLanguage.German())
            {
                Assert.Equal("Clans Tab, 1 von 5", Kingdom().TabAnnounce!(kingdom, Log));
                Assert.Equal("Clans Tab, 1 von 5", rows.TextAt(0));
                kingdom.SelectNextCategory();
                Assert.Equal("Lehen Tab, 2 von 5", rows.TextAt(0));
            }
        }

        [Fact]
        public void TheSmithy_SaysItsTab_AndItsPlace_InGerman()
        {
            var smithy = new FakeSmithy { CraftingText = "Schmieden" };

            using (SpokenLanguage.German())
            {
                Assert.Equal("Schmieden Tab, 2 von 3", Spoken(Smithy().CustomListSource!(smithy, Log)!)[0]);
                Assert.StartsWith("Schmieden Tab, 2 von 3. ", Smithy().TabAnnounce!(smithy, Log));
            }
        }

        /// <summary>The appearance screen's categories are icons: the game's hover text names the one shown, and its place follows.</summary>
        [Fact]
        public void TheAppearanceScreen_SaysTheCategorysPlace_InGerman()
        {
            using (SpokenLanguage.German())
            {
                Assert.Equal("Haare, 6 von 7", KnownScreens.ComposeFaceGenTab(new FakeFaceGen(), Log));
            }
        }

        /// <summary>The language is asked at every line: back in English, every tab is as it always was.</summary>
        [Fact]
        public void BackInEnglish_EveryTabIsAsItAlwaysWas()
        {
            var reader = new FakeScreenReader();
            var kingdom = new FakeKingdomScreen { FiefsText = "Lehen" };
            var smithy = new FakeSmithy { CraftingText = "Schmieden" };

            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                NarrationCoordinator options = GermanOptions(reader);
                Assert.Equal("Clans Tab, 1 von 5", Kingdom().TabAnnounce!(kingdom, Log));

                spoken.Language.ActiveLanguage = "English";

                options.NextTab();
                Assert.Equal("Audio tab", reader.Announced.Last().Text);
                options.NextTab();
                Assert.Equal("Tastenbelegung tab. Not narrated yet", reader.Announced.Last().Text);
                Assert.Equal("Clans tab, 1 of 5", Kingdom().TabAnnounce!(kingdom, Log));
                Assert.Equal("Schmieden tab, 2 of 3", Spoken(Smithy().CustomListSource!(smithy, Log)!)[0]);
                Assert.Equal("Haare, 6 of 7", KnownScreens.ComposeFaceGenTab(new FakeFaceGen(), Log));
                Assert.Empty(Warnings(spoken));
            }
        }
    }
}

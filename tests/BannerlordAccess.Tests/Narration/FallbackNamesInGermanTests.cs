using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The translation's fifth family (round 139, docs/TRANSLATION-FAMILIES.md): with the game's texts
    /// in German, the names the mod says where the game gives none are German, from the mod's
    /// own file. A row past the end of a list, and a kingdom tab whose label is not read. The
    /// campaign start screen's option and a person without a name are heard in their own
    /// screens' tests; the guard of one home holds that every screen takes them from there.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class FallbackNamesInGermanTests : ScreenBuilderTests
    {
        private const string Kingdom = KingdomTypes.Management + "KingdomManagementVM";

        private static ListSource PanelRows() => PanelRow.ToSource(() => new List<PanelRow> { new PanelRow(() => "Rekrut") });

        /// <summary>The kingdom screen with no label of the game's on any tab, the given tab shown.</summary>
        private ListSource KingdomWithoutLabels(int tab)
        {
            var kingdom = new FakeKingdomScreen
            {
                ClansText = string.Empty,
                FiefsText = string.Empty,
                PoliciesText = string.Empty,
                ArmiesText = string.Empty,
                DiplomacyText = string.Empty,
            };
            kingdom.SetSelectedCategory(tab);
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Kingdom)!.CustomListSource!(kingdom, Log)!;
        }

        [Fact]
        public void InGerman_ARowPastTheEndOfAList_IsAnUnnamedItem()
        {
            ListSource source = PanelRows();

            using (SpokenLanguage.German())
            {
                Assert.Equal("Rekrut", source.TextAt(0));
                Assert.Equal("Unbenannter Eintrag", source.TextAt(1));
            }
        }

        /// <summary>Each tab by the game's own German word for it, as its label would say.</summary>
        [Theory]
        [InlineData(0, "Clans Tab, 1 von 5")]
        [InlineData(1, "Lehen Tab, 2 von 5")]
        [InlineData(2, "Gesetze Tab, 3 von 5")]
        [InlineData(3, "Armeen Tab, 4 von 5")]
        [InlineData(4, "Diplomatie Tab, 5 von 5")]
        public void InGerman_AKingdomTabWithoutTheGamesLabel_IsNamedInGerman(int tab, string expected)
        {
            ListSource source = KingdomWithoutLabels(tab);

            using (SpokenLanguage.German())
            {
                Assert.Equal(expected, source.TextAt(0));
            }
        }

        /// <summary>The language is asked at every row: back in English, every name is as before.</summary>
        [Fact]
        public void BackInEnglish_TheNamesAreAsTheyWere()
        {
            ListSource rows = PanelRows();
            ListSource kingdom = KingdomWithoutLabels(1);

            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                Assert.Equal("Lehen Tab, 2 von 5", kingdom.TextAt(0));

                spoken.Language.ActiveLanguage = "English";

                Assert.Equal("Unnamed item", rows.TextAt(1));
                Assert.Equal("Fiefs tab, 2 of 5", kingdom.TextAt(0));
                Assert.DoesNotContain(spoken.Sink.Entries, entry => entry.Level >= LogLevel.Warning);
            }
        }
    }
}

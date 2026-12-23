using System;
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
    /// The translation's fourth family (round 137, docs/TRANSLATION-FAMILIES.md): with the game's texts
    /// in German, the short words a screen says beside the game's, and the names it says in
    /// place of a name the game does not give, are German, from the mod's own file. A row
    /// keeps the mod's order, the row's own words first, and the game's words stay as the
    /// game gives them: the smithy's weapons to smelt, the options screen's tabs, and a list
    /// of the game's. "you", "Category" and a perk's "locked" are heard as the screens take
    /// them from their home, whose guard holds that they do.
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class ShortWordsInGermanTests : ScreenBuilderTests
    {
        private static ScreenDescriptor Smithy()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(SmithyTypes.Root + "CraftingVM")!;
        }

        /// <summary>The smithy's Smelt tab: a hatchet locked in the inventory, and a falchion that is not.</summary>
        private static FakeSmithy Smelting()
        {
            var smithy = new FakeSmithy();
            smithy.ExecuteSwitchToSmelting();
            smithy.Material("Charcoal").ResourceAmount = 9;
            smithy.Smelting.Add("Beil").IsLocked = true;
            smithy.Smelting.Add("Falchion", quality: "Rostiger");
            return smithy;
        }

        private static int Find(ListSource source, string start) =>
            Array.FindIndex(Spoken(source), row => row.StartsWith(start, StringComparison.Ordinal));

        /// <summary>The options screen in German, with one tab: the category the host gives as its active one.</summary>
        private NarrationCoordinator Options(FakeScreenReader reader, object? category)
        {
            var host = new FakeOptionsHost();
            host.Categories.Add(category!);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeOptionsHost).FullName!, new ScreenDescriptor("Options") { TabbedOptions = new TabbedOptionsDescriptor() });
            var coordinator = new NarrationCoordinator(reader, registry, Log);
            coordinator.OnMovieLoaded("Options", host);
            return coordinator;
        }

        private static FakeGroupedCategory Nameless()
        {
            var category = new FakeGroupedCategory(null!);
            category.BaseOptions.Add(new BooleanOptionDataVM { Name = "Blut anzeigen", OptionValueAsBoolean = true });
            return category;
        }

        /// <summary>A list of the game's, as the main menu's: one row the game gives no name.</summary>
        private ListSource MenuWithANamelessRow()
        {
            var menu = new FakeMenuViewModel();
            menu.MenuOptions.Add(new FakeMenuOption("Kampagne"));
            menu.MenuOptions.Add(new FakeMenuOption(string.Empty));
            var descriptor = new ScreenDescriptor("Main menu") { ListPropertyName = "MenuOptions", ItemTextProperty = "NameText" };
            return ViewModelListSourceFactory.TryCreate(menu, descriptor, Log)!;
        }

        /// <summary>
        /// Round 164: the town's list of governors has no title on the screen, and it opened with
        /// the mod's English. The game's word stands over the button that it opens from.
        /// </summary>
        [Fact]
        public void TheListOfGovernors_OpensWithTheGamesWord()
        {
            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                spoken.Language.Translations[spoken.Language.ActiveLanguage]["Fa2nKXxI"] = "Statthalter";
                var registry = new ScreenDescriptorRegistry();
                KnownScreens.RegisterAll(registry);
                var town = new FakeTownManagement();
                var play = new ScreenInPlay(
                    registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementVM")!, town, Log);
                town.Reports = play.Report;

                string opening = Assert.Single(play.Said(() => town.IsSelectingGovernor = true));

                Assert.StartsWith("Statthalter. Up and down browse", opening, StringComparison.Ordinal);
            }
        }

        private static List<string> Warnings(SpokenLanguage spoken) =>
            spoken.Sink.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Message).ToList();

        [Fact]
        public void TheSmithy_SaysALockedWeapon_AndTheLockTurned_InGerman()
        {
            FakeSmithy smithy = Smelting();
            ListSource source = Smithy().CustomListSource!(smithy, Log)!;

            using (SpokenLanguage.German())
            {
                Assert.StartsWith("Beil, gesperrt, ", Spoken(source)[Find(source, "Beil")]);

                int falchion = Find(source, "Rostiger Falchion");
                Assert.Equal("Rostiger Falchion, gesperrt", source.AlternateAt!(falchion));
                Assert.Equal("Rostiger Falchion, freigegeben", source.AlternateAt!(falchion));
            }
        }

        [Fact]
        public void TheOptionsScreen_NamesATabItCannotName_InGerman()
        {
            var reader = new FakeScreenReader();

            using (SpokenLanguage.German())
            {
                Options(reader, null);
                Assert.Equal("Options. Unbekannt Tab. Noch nicht vorgelesen", reader.Announced.Last().Text);

                Options(reader, Nameless());
                Assert.Equal("Options. Unbeschriftet Tab", reader.Announced.Last().Text);
            }
        }

        [Fact]
        public void AListOfTheGames_NamesARowWithoutAName_InGerman()
        {
            ListSource menu = MenuWithANamelessRow();

            using (SpokenLanguage.German())
            {
                Assert.Equal("Kampagne", menu.TextAt(0));
                Assert.Equal("Unbeschriftet", menu.TextAt(1));
            }
        }

        /// <summary>
        /// The words the tournament, the order of battle, the character sheet and the appearance
        /// screen take: the player's own fighter or hero, a perk not yet in reach or a locked
        /// share, and a category the screen does not name.
        /// </summary>
        [Fact]
        public void TheOtherScreensWords_AreGerman()
        {
            using (SpokenLanguage.German())
            {
                Assert.Equal("Ihr", ShortWords.You());
                Assert.Equal("gesperrt", ShortWords.Locked());
                Assert.Equal("Kategorie", ShortWords.Category());
                Assert.Equal("Unbekannt", ShortWords.Unknown());
            }
        }

        /// <summary>The language is asked at every line: back in English, every word is as it always was.</summary>
        [Fact]
        public void BackInEnglish_EveryWordIsAsItAlwaysWas()
        {
            var reader = new FakeScreenReader();
            FakeSmithy smithy = Smelting();
            ListSource source = Smithy().CustomListSource!(smithy, Log)!;
            ListSource menu = MenuWithANamelessRow();

            using (SpokenLanguage spoken = SpokenLanguage.German())
            {
                Assert.Equal("Unbeschriftet", menu.TextAt(1));

                spoken.Language.ActiveLanguage = "English";

                Assert.StartsWith("Beil, locked, ", Spoken(source)[Find(source, "Beil")]);
                int falchion = Find(source, "Rostiger Falchion");
                Assert.Equal("Rostiger Falchion, locked", source.AlternateAt!(falchion));
                Assert.Equal("Rostiger Falchion, unlocked", source.AlternateAt!(falchion));
                Options(reader, null);
                Assert.Equal("Options. Unknown tab. Not narrated yet", reader.Announced.Last().Text);
                Options(reader, Nameless());
                Assert.Equal("Options. Unnamed tab", reader.Announced.Last().Text);
                Assert.Equal("Unnamed", menu.TextAt(1));
                Assert.Equal("you", ShortWords.You());
                Assert.Equal("Category", ShortWords.Category());
                Assert.Empty(Warnings(spoken));
            }
        }
    }
}

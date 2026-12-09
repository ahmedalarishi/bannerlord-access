using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The texts of the mod's own, as the code declares them (round 129, docs/TRANSLATION.md,
    /// points 3, 5 and 9): each has an id of its own that begins with the mod's name, and its
    /// English names its values and holds nothing else. What depends on a number is chosen in
    /// the code, between two texts.
    /// </summary>
    public class ModTextCatalogTests
    {
        /// <summary>A catalog that found nothing would pass every rule below.</summary>
        [Fact]
        public void TheCatalog_FindsTheWordsARowIsBuiltFrom()
        {
            IReadOnlyList<(string Where, ModText Text)> all = ModTextCatalog.All();

            Assert.Contains(all, entry => entry.Where == "RowWords.PositionText");
            Assert.Contains(all, entry => entry.Text.Id == "BannerlordAccess.Row.Disabled");
        }

        [Fact]
        public void EveryText_HasAnIdOfItsOwn()
        {
            IEnumerable<string> twice = ModTextCatalog.All()
                .GroupBy(entry => entry.Text.Id)
                .Where(group => group.Count() > 1)
                .Select(group => $"{group.Key}: {string.Join(", ", group.Select(entry => entry.Where))}");

            Assert.Empty(twice);
        }

        [Fact]
        public void EveryId_BeginsWithTheModsName_AndHoldsWhatTheGameTakes()
        {
            Assert.Empty(ModTextCatalog.All().SelectMany(entry => TextRules.ProblemsOfId(entry.Text.Id).Select(problem => $"{entry.Where}: {problem}")));
        }

        [Fact]
        public void EveryEnglishText_NamesItsValues_AndHoldsNothingElse()
        {
            Assert.Empty(ModTextCatalog.All().SelectMany(entry => TextRules.ProblemsOfEnglish(entry.Text.English).Select(problem => $"{entry.Where}: {problem}")));
        }
    }
}

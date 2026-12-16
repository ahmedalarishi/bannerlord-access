using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Every text of the mod's own, found where the code declares it (round 129): each static
    /// field of the type ModText, in every type of the mod that loads without the game. The
    /// types built on the game's own types cannot be loaded here, so the texts are declared in
    /// plain types, as RowWords is.
    /// </summary>
    internal static class ModTextCatalog
    {
        /// <summary>Each text with the place it is declared, "Type.Field".</summary>
        public static IReadOnlyList<(string Where, ModText Text)> All() => ModTypes.InStaticFields<ModText>();

        /// <summary>The English of each id, for the rules a translation is held to.</summary>
        public static IReadOnlyDictionary<string, string> EnglishById() =>
            All().GroupBy(entry => entry.Text.Id).ToDictionary(group => group.Key, group => group.First().Text.English);
    }
}

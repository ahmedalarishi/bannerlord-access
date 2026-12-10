using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
        public static IReadOnlyList<(string Where, ModText Text)> All()
        {
            const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            return LoadableTypes(typeof(ModText).Assembly)
                .SelectMany(type => type.GetFields(Statics))
                .Where(IsModText)
                .Select(field => ($"{field.DeclaringType!.Name}.{field.Name}", (ModText)field.GetValue(null)!))
                .ToList();
        }

        /// <summary>The English of each id, for the rules a translation is held to.</summary>
        public static IReadOnlyDictionary<string, string> EnglishById() =>
            All().GroupBy(entry => entry.Text.Id).ToDictionary(group => group.Key, group => group.First().Text.English);

        /// <summary>
        /// Whether a field holds a text of the mod's own. A field whose type is one of the
        /// game's cannot even name its type here, where the game's libraries are not loaded;
        /// it holds no text of the mod's, which is the mod's own type.
        /// </summary>
        private static bool IsModText(FieldInfo field)
        {
            try
            {
                return field.FieldType == typeof(ModText);
            }
            catch (System.IO.FileNotFoundException)
            {
                return false;
            }
        }

        private static IEnumerable<Type> LoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.Where(type => type != null)!;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Services;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The mod's types as a test can look at them: those that load without the game (round
    /// 146; the two tests that looked had this written twice). The ones built on the game's
    /// own types cannot be loaded here; they are the game-facing hooks.
    /// </summary>
    internal static class ModTypes
    {
        /// <summary>The types of a library that load without the game.</summary>
        public static IEnumerable<Type> Loadable(Assembly assembly)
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

        /// <summary>What the mod declares in static fields of one type, each with the place it is declared, "Type.Field".</summary>
        public static IReadOnlyList<(string Where, T Value)> InStaticFields<T>()
        {
            const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            return Loadable(typeof(ModText).Assembly)
                .SelectMany(type => type.GetFields(Statics))
                .Where(Holds<T>)
                .Select(field => ($"{field.DeclaringType!.Name}.{field.Name}", (T)field.GetValue(null)!))
                .ToList();
        }

        /// <summary>
        /// Whether a field is of a type of the mod's. A field whose type is one of the game's
        /// cannot even name its type here, where the game's libraries are not loaded.
        /// </summary>
        private static bool Holds<T>(FieldInfo field)
        {
            try
            {
                return field.FieldType == typeof(T);
            }
            catch (FileNotFoundException)
            {
                return false;
            }
        }
    }
}

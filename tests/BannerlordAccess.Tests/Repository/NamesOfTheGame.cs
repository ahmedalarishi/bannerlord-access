using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Tests.Narration;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The names of the game's that a piece of code writes (round 169). Each begins with the
    /// first part of one of the game's namespaces, as TaleWorlds, or is one of its few types
    /// outside any namespace, as BuildInfo. Both are read from the game's reference assemblies,
    /// so that an update's new ones are known. Harmony, which patches the game, counts as the
    /// game's.
    ///
    /// A pattern, not a proof: it cannot tell whose a word is. A member of the mod's own that is
    /// called Messages or Helpers counts as the game's where no dot stands before it; "this."
    /// before it helps, or another name. A name written with escapes is not seen.
    /// </summary>
    internal static class NamesOfTheGame
    {
        /// <summary>
        /// A type for each such word that those assemblies do not have: Harmony's, and the two of
        /// the naval expansion, whose library does not lie beside the tests.
        /// </summary>
        private static readonly string[] FromElsewhere = { "HarmonyLib.Harmony", "NavalDLC.NavalDLCManager", "DWAHelpers" };

        /// <summary>The public types by their full names as code writes them: one inside another behind a dot, a generic one without its count.</summary>
        private static readonly Lazy<HashSet<string>> Types = new Lazy<HashSet<string>>(() =>
        {
            using var game = new GameMetadata();
            return new HashSet<string>(
                game.Assemblies.SelectMany(assembly => assembly.GetExportedTypes())
                    .Select(type => type.FullName!.Replace('+', '.').Split('`')[0])
                    .Concat(FromElsewhere),
                StringComparer.Ordinal);
        });

        private static readonly Lazy<Regex> Name = new Lazy<Regex>(() =>
        {
            ILookup<bool, string> hasNamespace = Types.Value.ToLookup(type => type.Contains("."));
            string first = string.Join("|", hasNamespace[true].Select(type => type.Split('.')[0]).Distinct());
            string alone = string.Join("|", hasNamespace[false].Select(type => Regex.Replace(type, "Attribute$", "(?:Attribute)?")));

            // Without a dot behind it a namespace can stand in a using line, in a namespace line and in a nameof.
            const string WhereANamespaceStandsAlone = @"(?=\s*[;{)])(?<=\b(?:using\s|namespace\s|nameof\s*\()[^;(){]*)";
            return new Regex($@"(?<!\w|\.\s*)(?:(?:{first})(?:(?:\s*\.\s*@?\w+)+|{WhereANamespaceStandsAlone})|(?:{alone})\b)");
        });

        /// <summary>The names of the game's in code without its comments and texts, each once: a type without the member behind it, any other as it is written.</summary>
        public static IEnumerable<string> In(string code) =>
            Name.Value.Matches(code).Cast<Match>().Select(match => WithoutItsMember(Regex.Replace(match.Value, @"[\s@]", string.Empty))).Distinct();

        private static string WithoutItsMember(string name)
        {
            for (int end = name.Length; end > 0; end = name.LastIndexOf('.', end - 1))
            {
                if (Types.Value.Contains(name.Substring(0, end)))
                {
                    return name.Substring(0, end);
                }
            }

            return name;
        }
    }
}

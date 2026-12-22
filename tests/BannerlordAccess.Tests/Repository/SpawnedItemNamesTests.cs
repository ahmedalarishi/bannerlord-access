using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// What lies about in a scene has its name from one place, with its quality (round 158).
    /// The game's prompt over it says "Rusty Falchion". The bracket list, the words as it is
    /// picked up and the log said "Falchion": each read the plain name for itself. The name can
    /// only be read in the running game, so the source is what is held here. A pattern over it,
    /// not a proof.
    /// </summary>
    public class SpawnedItemNamesTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>The item without its quality, read off a thing that lies about (SpawnedItemEntity.WeaponCopy).</summary>
        private static readonly Regex PlainItem = new Regex(@"\bWeaponCopy\s*\??\.\s*Item\b");

        /// <summary>The lines of a piece of code that read the plain item.</summary>
        internal static IEnumerable<string> PlainReadsIn(string code) => code.Replace("\r\n", "\n").Split('\n')
            .Select(line => line.Trim())
            .Where(line => !line.StartsWith("//", StringComparison.Ordinal) && PlainItem.IsMatch(line));

        [Fact]
        public void No_place_names_what_lies_about_without_its_quality()
        {
            Problems.AssertNone(RepositoryTree.ModSourceFiles(Root)
                .SelectMany(name => PlainReadsIn(File.ReadAllText(RepositoryTree.FullPath(Root, name)))
                    .Select(line => $"{name}: {line} leaves the quality out. SpawnedItemName.Of has the name of the game's own prompt.")));
        }

        // ---- the pattern finds one ----

        [Theory]
        [InlineData("                string? name = item.WeaponCopy.Item?.Name?.ToString();")]
        [InlineData("                string? name = item?.WeaponCopy.Item?.Name?.ToString();")]
        [InlineData("                _log.Debug($\"Taking {nearest.WeaponCopy.Item?.Name}.\");")]
        public void A_plain_name_is_found(string line)
        {
            Assert.Single(PlainReadsIn(line));
        }

        [Theory]
        [InlineData("            MissionWeapon? weapon = thing?.WeaponCopy;")]
        [InlineData("            // item.WeaponCopy.Item?.Name was read here before round 158.")]
        [InlineData("            string? name = SpawnedItemName.Of(item);")]
        public void Anything_else_is_not(string line)
        {
            Assert.Empty(PlainReadsIn(line));
        }
    }
}

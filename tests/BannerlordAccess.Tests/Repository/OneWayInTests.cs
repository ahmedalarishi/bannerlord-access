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
    /// The Harmony patches have one way in to the mod, and nothing else has any (round 132).
    /// A patch is a static method that the game calls, so nothing can be handed to it: it reads
    /// the parts it needs from the patches' way in, which the start opens and closes. Every
    /// other class is handed its parts. Before, the start's own statics were read from the
    /// scene's behavior, the key timing and a search box helper as well as from the patches.
    /// A pattern over the source, not a proof.
    /// </summary>
    public class OneWayInTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private const string Start = "src/BannerlordAccess/SubModule.cs";
        private const string Patches = "src/BannerlordAccess/Hooks/HarmonyPatches/";

        private static readonly Regex StartMember = new Regex(@"\bSubModule\.[A-Z]\w*");
        private static readonly Regex WayIn = new Regex(@"\bPatchContext\b");

        /// <summary>What breaks the rule in one file of the mod, each with its line.</summary>
        internal static IEnumerable<string> ProblemsIn(string name, string code)
        {
            bool isStart = name == Start;
            bool isPatch = name.StartsWith(Patches, StringComparison.Ordinal);
            foreach (string line in code.Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                Match member = StartMember.Match(line);
                if (!isStart && member.Success)
                {
                    yield return $"{name}: {trimmed} reads {member.Value}. The start's parts are its own: have them handed over.";
                }

                if (!isStart && !isPatch && WayIn.IsMatch(line))
                {
                    yield return $"{name}: {trimmed} uses the patches' way in. Only a patch reads it; have the part handed over.";
                }
            }
        }

        [Fact]
        public void Only_the_patches_have_a_static_way_in_and_only_the_start_opens_it()
        {
            List<string> files = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith("src/BannerlordAccess/", StringComparison.Ordinal))
                .ToList();
            Assert.True(files.Count >= 200, $"Only {files.Count} source files of the mod were found.");
            Assert.Contains(Start, files);

            Problems.AssertNone(files.SelectMany(name => ProblemsIn(name, File.ReadAllText(RepositoryTree.FullPath(Root, name)))));
        }

        // ---- the pattern finds one ----

        [Theory]
        [InlineData("src/BannerlordAccess/Hooks/AccessMissionBehavior.cs", "                () => SubModule.Coordinator?.HasFocusedNavigation == true,")]
        [InlineData("src/BannerlordAccess/Hooks/KeyPressTiming.cs", "        public static long Start() => SubModule.OutputCost.BeginKeyPress();")]
        [InlineData("src/BannerlordAccess/Hooks/HarmonyPatches/SmithyEnterPatch.cs", "                SubModule.Log.ErrorOnce(\"The smithy's Enter prefix failed.\", exception);")]
        [InlineData("src/BannerlordAccess/Hooks/EncyclopediaSearchFieldFocus.cs", "            var log = BannerlordAccess.SubModule.Log;")]
        [InlineData("src/BannerlordAccess/Hooks/AccessMissionBehavior.cs", "            PatchContext.Log.Debug(\"A line.\");")]
        [InlineData("src/BannerlordAccess/Narration/NarrationCoordinator.cs", "            if (Hooks.HarmonyPatches.PatchContext.Coordinator == null)")]
        public void A_line_that_breaks_the_rule_is_found(string name, string line)
        {
            Assert.Single(ProblemsIn(name, line));
        }

        [Theory]
        [InlineData("src/BannerlordAccess/SubModule.cs", "            PatchContext.Open(_log, _coordinator, searchField, belt);")]
        [InlineData("src/BannerlordAccess/SubModule.cs", "                SubModule.Log.Info(\"The start may name its own.\");")]
        [InlineData("src/BannerlordAccess/Hooks/HarmonyPatches/CombatInputPatches.cs", "                if (PatchContext.Coordinator?.HasFocusedNavigation == true)")]
        [InlineData("src/BannerlordAccess/Hooks/AccessMissionBehavior.cs", "        /// The patches find it through <see cref=\"PatchContext\"/>, never through SubModule.Log.")]
        [InlineData("src/BannerlordAccess/Hooks/AccessMissionBehavior.cs", "            // SubModule.Coordinator was read here before round 132.")]
        [InlineData("src/BannerlordAccess/Abstractions/Adapters/ModuleFiles.cs", "            string path = Path.GetDirectoryName(typeof(SubModule).Assembly.Location)!;")]
        [InlineData("src/BannerlordAccess/Services/ModuleManifest.cs", "            const string File = \"SubModule.xml\";")]
        public void Anything_else_is_not(string name, string line)
        {
            Assert.Empty(ProblemsIn(name, line));
        }
    }
}

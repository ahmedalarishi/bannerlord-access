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
    /// Static state that can be set is a wire nobody can see: one class fills it, and another
    /// reads it (round 132). The scene's behavior filled two static slots for a delegate, a
    /// patch filled a static field that the encyclopedia's search read, and the start's own
    /// statics were read from everywhere. The mod keeps such state to the patches' one way in
    /// and to the few places listed here, each with its reason. Everything else is handed its
    /// parts, and what belongs to one scene is found through the game's scene.
    ///
    /// A pattern, not a proof: it finds a static field, auto-property or event that can be
    /// set. A readonly field and a property without a setter are not looked at, also when
    /// what they hold can change.
    /// </summary>
    public class StaticStateTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private const string WayIn = "the patches' one way in: a patch is a static method that the game calls, and nothing can be handed to it";
        private const string Library = "one sound library in one process: it reads its settings once and writes one log";

        /// <summary>The static state the mod keeps, as "file: name", with its reason.</summary>
        private static readonly IReadOnlyDictionary<string, string> Kept = new Dictionary<string, string>
        {
            ["src/BannerlordAccess/Hooks/HarmonyPatches/PatchContext.cs: Log"] = WayIn,
            ["src/BannerlordAccess/Hooks/HarmonyPatches/PatchContext.cs: Coordinator"] = WayIn,
            ["src/BannerlordAccess/Hooks/HarmonyPatches/PatchContext.cs: SearchField"] = WayIn,
            ["src/BannerlordAccess/Hooks/HarmonyPatches/PatchContext.cs: Belt"] = WayIn,
            ["src/BannerlordAccess/Hooks/HarmonyPatches/PatchContext.cs: Keys"] = WayIn,
            ["src/BannerlordAccess/Services/Words.cs: _translator"] = "the language is one for the whole mod, as in the game; the start sets it once",
            ["src/BannerlordAccess/Services/KeyNames.cs: _layout"] = "the player's keyboard is one for the whole mod; the start sets it once, and a key's chord says itself anywhere",
            ["src/BannerlordAccess/Abstractions/Adapters/OpenAlDevice.cs: _libraryPrepared"] = Library,
            ["src/BannerlordAccess/Abstractions/Adapters/OpenAlDevice.cs: _libraryLogPath"] = Library,
            ["src/BannerlordAccess/Abstractions/Adapters/OpenAlDevice.cs: _libraryLogRead"] = Library,
        };

        private static readonly Regex Settable = new Regex(
            @"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|new)\s+)*static\s+(?:volatile\s+)?"
            + @"(?!readonly\b|class\b|partial\b|extern\b|void\b|implicit\b|explicit\b)"
            + @"[\w.<>,?\[\] ]+?\s+(?<name>\w+)\s*(?:;|=(?![=>])|\{\s*get;\s*(?:(?:private|internal|protected)\s+)?set;)");

        /// <summary>The names of the static state that can be set in a piece of code.</summary>
        internal static IEnumerable<string> SettableIn(string code)
        {
            foreach (string line in code.Replace("\r\n", "\n").Split('\n'))
            {
                if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                Match match = Settable.Match(line);
                if (match.Success)
                {
                    yield return match.Groups["name"].Value;
                }
            }
        }

        [Fact]
        public void Static_state_that_can_be_set_is_kept_only_where_its_reason_is_written()
        {
            List<string> files = RepositoryTree.ModSourceFiles(Root);

            List<string> found = files
                .SelectMany(name => SettableIn(File.ReadAllText(RepositoryTree.FullPath(Root, name))).Select(member => $"{name}: {member}"))
                .ToList();

            Problems.AssertNone(found.Where(place => !Kept.ContainsKey(place))
                .Select(place => $"{place} is static state that can be set. Hand the part to whoever needs it: a patch reads the patches' way in, and a scene's own state is found through the game's scene.")
                .Concat(Kept.Keys.Where(place => !found.Contains(place))
                    .Select(place => $"{place} is listed as kept static state, and is no longer found: take it off the list.")));
        }

        // ---- the pattern finds one ----

        [Theory]
        [InlineData("        public static System.Func<string?>? DescribeOrderPanel { get; set; }", "DescribeOrderPanel")]
        [InlineData("        internal static Func<bool, NearbyInteractable?>? ChoiceProvider;", "ChoiceProvider")]
        [InlineData("        private static WeakReference<GauntletLayer>? _barLayer;", "_barLayer")]
        [InlineData("        internal static NarrationCoordinator? Coordinator { get; private set; }", "Coordinator")]
        [InlineData("        private static volatile Translator _translator = Translator.InEnglish;", "_translator")]
        [InlineData("        [ThreadStatic] private static int _depth;", "_depth")]
        [InlineData("        public static event Action<string>? Spoken;", "Spoken")]
        [InlineData("        private static Action _done = () => { };", "_done")]
        [InlineData("        internal static Func<bool> Gate { get; private set; } = () => false;", "Gate")]
        [InlineData("        static private Dictionary<string, int> _seen =", "_seen")]
        public void A_static_that_can_be_set_is_found(string line, string name)
        {
            Assert.Equal(new[] { name }, SettableIn(line));
        }

        [Theory]
        [InlineData("        private static readonly Func<int, string> Describe = number => number.ToString();")]
        [InlineData("        internal static OutputCost Shared { get; } = new OutputCost();")]
        [InlineData("        public const int DefaultVoices = 64;")]
        [InlineData("        public static string Say(ModText text, params TextValue[] values) => _translator.Say(text, values);")]
        [InlineData("        private static void Refuse(string what)")]
        [InlineData("        public static bool operator ==(ModText left, ModText right) => Equals(left, right);")]
        [InlineData("        public static int Count => _count;")]
        [InlineData("        public static Func<string?> Make() => () => null;")]
        [InlineData("        private readonly Func<bool> _isOpen;")]
        [InlineData("        internal static class PatchContext")]
        [InlineData("        static AccessMissionBehavior()")]
        [InlineData("        // private static int _openBalance; the sentry's, before round 132")]
        public void Anything_else_is_not(string line)
        {
            Assert.Empty(SettableIn(line));
        }
    }
}

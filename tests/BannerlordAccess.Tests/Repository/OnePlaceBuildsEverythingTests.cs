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
    /// One place builds the mod's parts (round 132, step 7 of docs/PLAN-2026-12.md): the root,
    /// which is made from seams and runs under the tests. The start, SubModule, makes the
    /// game's side and hands it in. Before, one method of the start, 216 lines long, built
    /// everything. The start may still make what has to exist before any part, each listed here
    /// with its reason. A pattern over the source, not a proof: it looks at what the start
    /// makes with "new".
    /// </summary>
    public class OnePlaceBuildsEverythingTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private const string Start = "src/BannerlordAccess/SubModule.cs";
        private const string AdapterFolder = "src/BannerlordAccess/Abstractions/Adapters/";

        /// <summary>The folders of the mod's own parts, which need no game.</summary>
        private static readonly string[] PartFolders =
        {
            "src/BannerlordAccess/Narration/", "src/BannerlordAccess/Input/", "src/BannerlordAccess/Audio/", "src/BannerlordAccess/Services/",
        };

        private const string LogFirst = "the log comes first, so that a failure of the start is written";
        private const string MachineSpeech = "the machine's speech: the screen reader's library, or silence for a tour";

        /// <summary>What the start makes of the mod's own parts, with the reason.</summary>
        private static readonly IReadOnlyDictionary<string, string> MadeByTheStart = new Dictionary<string, string>
        {
            ["LogService"] = LogFirst,
            ["NullLogSink"] = LogFirst,
            ["OutputCost"] = "the log reports its cost to it, and the log comes first",
            ["Translator"] = "the language of the mod's words is set before any part speaks",
            ["SystemClock"] = "the one clock, handed to the root and to every scene",
            ["TolkSpeechProvider"] = MachineSpeech,
            ["SilentSpeechProvider"] = MachineSpeech,
        };

        private static readonly Regex Declared = new Regex(@"\b(?:class|struct|record|interface|enum)\s+(\w+)");
        private static readonly Regex Made = new Regex(@"\bnew\s+(?:\w+\.)*(\w+)\s*(?:<[^>]*>)?\s*[({]");

        /// <summary>A class of the adapters' folder that is made: not a static one, and none inside another.</summary>
        private static readonly Regex Adapter = new Regex(@"^    (?:public|internal) (?:sealed )?(?:partial )?class (\w+)", RegexOptions.Multiline);

        private static readonly Regex Text = new Regex(@"""(?:[^""\\]|\\.)*""");

        /// <summary>The names of the types a piece of code makes with "new", outside its comments and its texts.</summary>
        internal static IEnumerable<string> MadeIn(string code) => code.Replace("\r\n", "\n").Split('\n')
            .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .Select(line => Text.Replace(line, "\"\""))
            .SelectMany(line => Made.Matches(line).Cast<Match>().Select(match => match.Groups[1].Value));

        [Fact]
        public void The_start_makes_the_games_side_and_none_of_the_mods_parts()
        {
            List<string> files = RepositoryTree.Files(Root, ".cs").ToList();
            var parts = new HashSet<string>(files
                .Where(name => PartFolders.Any(folder => name.StartsWith(folder, StringComparison.Ordinal)))
                .SelectMany(name => Declared.Matches(File.ReadAllText(RepositoryTree.FullPath(Root, name))).Cast<Match>())
                .Select(match => match.Groups[1].Value));
            Assert.True(parts.Count >= 200, $"Only {parts.Count} types of the mod's parts were found.");
            Assert.Contains(Start, files);

            List<string> made = MadeIn(File.ReadAllText(RepositoryTree.FullPath(Root, Start))).Distinct().ToList();

            Problems.AssertNone(made.Where(type => parts.Contains(type) && !MadeByTheStart.ContainsKey(type))
                .Select(type => $"{Start} makes {type}, a part of the mod's own. The root makes the parts; the start hands it the game's side.")
                .Concat(MadeByTheStart.Keys.Where(type => !made.Contains(type))
                    .Select(type => $"{type} is listed as made by the start, and no longer is: take it off the list.")));
        }

        /// <summary>
        /// An adapter that nobody makes reads nothing, and what stands before its seam goes on
        /// without it (round 164): without the keyboard's layout, which the start sets for the
        /// whole mod, every key would be said as on a US keyboard, and no other test would fail.
        /// </summary>
        [Fact]
        public void Every_adapter_is_made_by_another_file()
        {
            List<string> files = RepositoryTree.ModSourceFiles(Root).ToList();
            ILookup<string, string> madeBy = files
                .SelectMany(name => MadeIn(File.ReadAllText(RepositoryTree.FullPath(Root, name))).Select(type => (type, name)))
                .ToLookup(made => made.type, made => made.name);
            List<(string Type, string File)> adapters = files
                .Where(name => name.StartsWith(AdapterFolder, StringComparison.Ordinal))
                .SelectMany(name => Adapter.Matches(File.ReadAllText(RepositoryTree.FullPath(Root, name)).Replace("\r\n", "\n")).Cast<Match>()
                    .Select(match => (match.Groups[1].Value, name)))
                .ToList();
            Assert.True(adapters.Count >= 30, $"Only {adapters.Count} adapters were found.");

            Problems.AssertNone(adapters.Where(adapter => madeBy[adapter.Type].All(name => name == adapter.File))
                .Select(adapter => $"{adapter.File}: nobody makes {adapter.Type}, so nothing is read through it."));
        }

        // ---- the pattern finds one ----

        [Theory]
        [InlineData("                _coordinator = new NarrationCoordinator(", "NarrationCoordinator")]
        [InlineData("                var soundDirector = new Audio.SoundDirector(_clock);", "SoundDirector")]
        [InlineData("                var registry = new ScreenDescriptorRegistry();", "ScreenDescriptorRegistry")]
        [InlineData("            var words = new Dictionary<string, int> { [\"one\"] = 1 };", "Dictionary")]
        [InlineData("        private readonly ArrowTurn _arrowTurn = new ArrowTurn();", "ArrowTurn")]
        public void A_thing_made_is_found(string line, string type)
        {
            Assert.Equal(new[] { type }, MadeIn(line));
        }

        [Theory]
        [InlineData("                FileLogSink? sink = FileLogSink.TryCreate(folder, _outputCost, out string? failure);")]
        [InlineData("            // _coordinator = new NarrationCoordinator( was made here before round 132.")]
        [InlineData("                KnownScreens.RegisterAll(registry, settings, ReadOrderPanel);")]
        [InlineData("            string renewed = \"new SoundCheck(\";")]
        public void Anything_else_is_not(string line)
        {
            Assert.Empty(MadeIn(line));
        }
    }
}

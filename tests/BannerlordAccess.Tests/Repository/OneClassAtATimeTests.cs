using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BannerlordAccess.Tests.Audio;
using BannerlordAccess.Tests.Hooks;
using BannerlordAccess.Tests.Narration;
using BannerlordAccess.Tests.Services;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// What there is one of for the whole test run is used by one test class at a time (rounds
    /// 116, 129, 149, 164 and 171). The suite runs its classes side by side, and only classes of one
    /// collection wait for each other. So every test file that uses such a thing names the
    /// collection made for it, and where it would disturb all the others too, that collection
    /// is kept out of the parallel run: the clock, which counts the wait for the processor as
    /// well, the language the mod speaks in, the keyboard its keys are named by, and the count of
    /// the programs that the run has started. The patches' way in is used by a few classes only.
    /// Two of them ran at once in round 149, and one closed it under the other.
    /// </summary>
    public class OneClassAtATimeTests
    {
        private sealed class Shared
        {
            public Shared(string use, Type collection, bool runsAlone, params string[] files)
            {
                Use = new Regex(use);
                Membership = $"[Collection({collection.Name}.Name)]";
                Collection = collection;
                RunsAlone = runsAlone;
                FilesThatOnlyNameIt = files;
            }

            /// <summary>What stands in a file that uses it.</summary>
            public Regex Use { get; }

            public string Membership { get; }

            public Type Collection { get; }

            /// <summary>Whether its tests run after all the others, and not only one class at a time.</summary>
            public bool RunsAlone { get; }

            /// <summary>The files that hold its words and use nothing: the helper itself, or a guard with samples.</summary>
            public string[] FilesThatOnlyNameIt { get; }
        }

        private const string Tests = "tests/BannerlordAccess.Tests/";

        private static readonly Dictionary<string, Shared> ThereIsOneOf = new Dictionary<string, Shared>
        {
            ["the clock"] = new Shared(@"\bStopwatch\.StartNew\(|\bnew Stopwatch\(", typeof(TimedAloneCollection), runsAlone: true),
            ["the language"] = new Shared(
                @"\bSpokenLanguage\.[A-Z]\w*\(|\bWords\.Use\(", typeof(SpokenLanguageCollection), runsAlone: true,
                Tests + "Narration/SpokenLanguage.cs"),
            ["the player's keyboard"] = new Shared(
                @"\bnew PlayersKeyboard\(|\bKeyNames\.Use\(", typeof(PlayersKeyboardCollection), runsAlone: true,
                Tests + "Services/PlayersKeyboard.cs"),
            ["the patches' way in"] = new Shared(
                @"\bPatchContext\.(Open|Close)\(", typeof(PatchContextCollection), runsAlone: false,
                Tests + "Repository/OneWayInTests.cs"),
            ["the count of the programs"] = new Shared(
                @"\bProgramsOfARun\.UntilNow\(", typeof(CountedLastCollection), runsAlone: true),
        };

        private static readonly string Root = RepositoryTree.Root;

        public static TheoryData<string> Names
        {
            get
            {
                var names = new TheoryData<string>();
                foreach (string name in ThereIsOneOf.Keys)
                {
                    names.Add(name);
                }

                return names;
            }
        }

        /// <summary>The files that use it and do not name its collection.</summary>
        private static IEnumerable<string> BesideTheOthers(Shared shared, IEnumerable<(string Name, string Text)> files) =>
            files
                .Where(file => !shared.FilesThatOnlyNameIt.Contains(file.Name)
                    && shared.Use.IsMatch(file.Text) && !file.Text.Contains(shared.Membership))
                .Select(file => file.Name);

        [Theory]
        [MemberData(nameof(Names))]
        public void Its_collection_is_kept_out_of_the_parallel_run_where_it_would_disturb_the_others(string name)
        {
            Shared shared = ThereIsOneOf[name];
            CollectionDefinitionAttribute definition = shared.Collection.GetCustomAttribute<CollectionDefinitionAttribute>()!;

            Assert.Equal(shared.RunsAlone, definition.DisableParallelization);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public void Every_test_that_uses_it_names_its_collection(string name)
        {
            Shared shared = ThereIsOneOf[name];
            List<(string Name, string Text)> tests = RepositoryTree.Files(Root, ".cs")
                .Where(file => file.StartsWith("tests/", StringComparison.Ordinal) && file != Tests + "Repository/OneClassAtATimeTests.cs")
                .Select(file => (file, File.ReadAllText(RepositoryTree.FullPath(Root, file))))
                .ToList();

            // A renamed call must not pass as "nothing uses it".
            Assert.Contains(tests, test => shared.Use.IsMatch(test.Text) && test.Text.Contains(shared.Membership));

            Assert.Empty(BesideTheOthers(shared, tests));
        }

        [Theory]
        [InlineData("the clock", "var clock = Stopwatch.StartNew();", true)]
        [InlineData("the clock", "var clock = new Stopwatch(); clock.Start();", true)]
        [InlineData("the clock", "[Collection(TimedAloneCollection.Name)] var clock = Stopwatch.StartNew();", false)]
        [InlineData("the clock", "long ticks = 5 * Stopwatch.Frequency;", false)]
        [InlineData("the language", "using (SpokenLanguage.German()) { }", true)]
        [InlineData("the language", "using (SpokenLanguage.Japanese()) { }", true)]
        [InlineData("the language", "Words.Use(new Translator(language, log));", true)]
        [InlineData("the language", "[Collection(SpokenLanguageCollection.Name)] using (SpokenLanguage.Japanese()) { }", false)]
        [InlineData("the language", "Assert.Equal(\"3 of 7\", navigator.MoveNext());", false)]
        [InlineData("the player's keyboard", "using (new PlayersKeyboard(FakeKeyboardLayout.German())) { }", true)]
        [InlineData("the player's keyboard", "KeyNames.Use(FakeKeyboardLayout.German());", true)]
        [InlineData("the player's keyboard", "[Collection(PlayersKeyboardCollection.Name)] using (new PlayersKeyboard(FakeKeyboardLayout.German())) { }", false)]
        [InlineData("the player's keyboard", "LayoutKeyNames.Of(Key.Y, FakeKeyboardLayout.German());", false)]
        [InlineData("the patches' way in", "PatchContext.Open(log, null, null, _belt);", true)]
        [InlineData("the patches' way in", "PatchContext.Close();", true)]
        [InlineData("the patches' way in", "[Collection(TimedAloneCollection.Name)] PatchContext.Close();", true)]
        [InlineData("the patches' way in", "[Collection(PatchContextCollection.Name)] PatchContext.Close();", false)]
        [InlineData("the patches' way in", "// It finds its parts through PatchContext.", false)]
        public void One_that_uses_it_beside_the_others_is_named(string name, string text, bool named)
        {
            Assert.Equal(named, BesideTheOthers(ThereIsOneOf[name], new[] { ("tests/Sample.cs", text) }).Any());
        }
    }
}

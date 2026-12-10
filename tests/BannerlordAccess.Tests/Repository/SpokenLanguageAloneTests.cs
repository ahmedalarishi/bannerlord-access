using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// A test that sets the language the mod speaks in runs alone, after the others (round
    /// 129): the collection it joins is kept out of the parallel run, and every test file
    /// that sets the language names that collection. Beside the others, it would change what
    /// they hear.
    /// </summary>
    public class SpokenLanguageAloneTests
    {
        private const string Membership = "[Collection(SpokenLanguageCollection.Name)]";

        /// <summary>The one file that sets the language for the tests, and holds none.</summary>
        private const string Helper = "tests/BannerlordAccess.Tests/Narration/SpokenLanguage.cs";

        /// <summary>A language set by the helper, whichever it is: German since round 129, Japanese since round 132.</summary>
        private static readonly Regex SetsALanguage = new Regex(@"\bSpokenLanguage\.[A-Z]\w*\(");

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>The files that set the language and do not name the collection that runs alone.</summary>
        internal static IEnumerable<string> SetAmongTheOthers(IEnumerable<(string Name, string Text)> files)
        {
            return files
                .Where(file => file.Name != Helper
                    && (SetsALanguage.IsMatch(file.Text) || file.Text.Contains("Words.Use("))
                    && !file.Text.Contains(Membership))
                .Select(file => file.Name);
        }

        [Fact]
        public void The_collection_that_runs_alone_is_kept_out_of_the_parallel_run()
        {
            CollectionDefinitionAttribute definition = typeof(SpokenLanguageCollection).GetCustomAttribute<CollectionDefinitionAttribute>()!;

            Assert.True(definition.DisableParallelization);
        }

        [Fact]
        public void Every_test_that_sets_the_language_runs_alone()
        {
            List<(string Name, string Text)> tests = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith("tests/", StringComparison.Ordinal))
                .Select(name => (name, File.ReadAllText(RepositoryTree.FullPath(Root, name))))
                .ToList();

            // A renamed call must not pass as "nothing sets the language".
            Assert.Contains(tests, test => test.Text.Contains("SpokenLanguage.German(") && test.Text.Contains(Membership));
            Assert.Contains(tests, test => test.Text.Contains("SpokenLanguage.Japanese(") && test.Text.Contains(Membership));

            Assert.Empty(SetAmongTheOthers(tests));
        }

        [Theory]
        [InlineData("using (SpokenLanguage.German()) { }", true)]
        [InlineData("using (SpokenLanguage.Japanese()) { }", true)]
        [InlineData("[Collection(SpokenLanguageCollection.Name)] using (SpokenLanguage.Japanese()) { }", false)]
        [InlineData("Words.Use(new Translator(language, log));", true)]
        [InlineData("[Collection(SpokenLanguageCollection.Name)] using (SpokenLanguage.German()) { }", false)]
        [InlineData("Assert.Equal(\"3 of 7\", navigator.MoveNext());", false)]
        public void A_language_set_outside_the_collection_is_named(string text, bool named)
        {
            Assert.Equal(named, SetAmongTheOthers(new[] { ("tests/Sample.cs", text) }).Any());
        }
    }
}

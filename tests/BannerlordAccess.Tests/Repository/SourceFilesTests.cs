using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Every source file opens with a comment that says what it is (round 113). That is what
    /// lets the project do without a list of files kept by hand: the old list was a third of
    /// the code map and had gone wrong in places. A search of a folder for the comments gives
    /// a list that is always true, as long as every file has one.
    /// </summary>
    public class SourceFilesTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string[] SourceFolders = { "src/", "tools/PrivacyScan/" };

        [Fact]
        public void Every_source_file_opens_with_a_comment_that_says_what_it_is()
        {
            List<string> files = RepositoryTree.Files(Root, ".cs")
                .Where(name => SourceFolders.Any(folder => name.StartsWith(folder, StringComparison.Ordinal)))
                .ToList();

            // A moved folder must not pass as "every file is fine".
            Assert.True(files.Count >= 200, $"Only {files.Count} source files were found.");

            Problems.AssertNone(files.Select(name => DocumentRules.ProblemOfOpening(name, File.ReadAllText(RepositoryTree.FullPath(Root, name)))));
        }
    }
}

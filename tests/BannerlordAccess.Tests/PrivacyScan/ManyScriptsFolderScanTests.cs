using System.IO;
using BannerlordAccess.PrivacyScan;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The privacy scan in a repository whose folder is named in letters of several scripts,
    /// with a file named the same way (round 113). The scan asks git for the repository's
    /// root and for its files and reads git's answers as text. An answer read in the wrong
    /// encoding names a folder or a file that does not exist, and a file that is not found
    /// is a file that is not searched.
    ///
    /// What must make this test fail, tried once in a scratch clone: git's answers read in
    /// the console's own code page.
    /// </summary>
    public class ManyScriptsFolderScanTests
    {
        [Fact]
        public void The_root_is_found_and_a_file_named_in_many_scripts_is_searched()
        {
            using (var folder = new ManyScriptsFolder("scan"))
            {
                string named = "notes " + ManyScriptsFolder.Letters + ".txt";
                var git = new GitRepository(folder.Path);
                git.Run("init", "-q", "-b", "main");
                git.Run("config", "user.name", "Scratch Dev");
                git.Run("config", "user.email", Sample.Mail("dev.box", "corp-mail.io"));
                git.Run("config", "commit.gpgsign", "false");
                git.Run("config", "core.autocrlf", "false");
                File.WriteAllText(Path.Combine(folder.Path, named), "token " + Sample.GitHubToken + "\n");
                File.WriteAllText(folder.File("deep", "plain.txt"), "nothing here\n");
                git.Run("add", "-A");
                git.Run("commit", "-q", "-m", "first");

                // The root, from git's own answer, asked from a folder below it.
                string? root = GitRepository.FindRoot(Path.Combine(folder.Path, "deep"));
                Assert.NotNull(root);
                Assert.EndsWith(ManyScriptsFolder.Letters, root);
                Assert.True(File.Exists(Path.Combine(root!, named)), "The root that git named does not hold the repository's file.");

                ScanReport report = new RepositoryScan(new ScanOptions { RepositoryRoot = folder.Path }).Run();

                Assert.Empty(report.Problems);
                Finding token = Assert.Single(report.Findings, finding => finding.Rule.Id == "github-token");
                Assert.Contains(token.Occurrences, occurrence => occurrence.Place == Place.WorkingTree && occurrence.Path == named);
                Assert.Contains(token.Occurrences, occurrence => occurrence.Place == Place.History && occurrence.Path == named);
            }
        }
    }
}

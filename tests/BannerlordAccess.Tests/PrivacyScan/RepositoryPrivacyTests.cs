using System;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The standing guard: on every test run, the files of this repository as they are now
    /// are searched for credentials. A token pasted into a file fails a test here, before it
    /// can be committed and pushed. The history, this machine's own names and built files
    /// are the full scan's job (tools\privacy-scan.ps1).
    /// </summary>
    public class RepositoryPrivacyTests
    {
        [Fact]
        public void TheFilesOfThisRepositoryHoldNoSecrets()
        {
            string root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");
            var options = new ScanOptions { RepositoryRoot = root, History = false };
            string allowFile = Path.Combine(root, Program.AllowFilePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(allowFile))
            {
                options.Allow = AllowList.Parse(File.ReadAllText(allowFile));
            }

            ScanReport report = new RepositoryScan(options).Run();
            Assert.True(report.Stats.TreeFiles > 0, "The scan found no file to read.");

            // Named by rule and file only: a failing test's output is no place for the secret itself.
            string[] secrets = report.Findings
                .Where(f => f.IsOpen && f.Rule.Severity == Severity.Secret)
                .Select(f => f.Rule.Id + " in " + string.Join(", ", f.Open.Select(o => o.Path).Distinct()))
                .ToArray();
            Assert.True(secrets.Length == 0, "Secrets in the repository's files: " + string.Join("; ", secrets));
            Assert.Empty(report.Problems);
        }
    }
}

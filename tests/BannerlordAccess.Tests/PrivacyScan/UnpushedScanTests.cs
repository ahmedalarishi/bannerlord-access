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
    /// The scan before a push reads what the push would send, and only that (round 115):
    /// the commits that no remote has yet, with their file versions, messages and
    /// signatures. What the remote has was read before it went there; the working folder
    /// and the local git settings are never sent. So the scan takes seconds, and a push
    /// can wait for it.
    /// </summary>
    public sealed class UnpushedScanTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "privacy-unpushed-" + Guid.NewGuid().ToString("N"));
        private readonly string _remote;
        private readonly GitRepository _git;

        private readonly string _pushedAddress = Sample.Mail("pushed", "mailbox.io");
        private readonly string _sentAddress = Sample.Mail("sent", "mailbox.io");
        private readonly string _messageAddress = Sample.Mail("message", "mailbox.io");
        private readonly string _folderAddress = Sample.Mail("folder", "mailbox.io");

        public UnpushedScanTests()
        {
            _remote = _root + "-remote.git";
            Directory.CreateDirectory(_root);
            _git = new GitRepository(_root);
            _git.Run("init", "-q", "-b", "main");
            _git.Run("config", "user.name", "Scratch Dev");
            _git.Run("config", "user.email", Sample.Mail("dev", "users.noreply.github.com"));
            _git.Run("config", "commit.gpgsign", "false");
            _git.Run("config", "core.autocrlf", "false");

            Write("a.txt", "write to " + _pushedAddress + "\n");
            _git.Run("add", "-A");
            _git.Run("commit", "-q", "-m", "first");
            new GitRepository(Path.GetTempPath()).Run("init", "-q", "--bare", "-b", "main", _remote);
            _git.Run("remote", "add", "origin", _remote);
            _git.Run("push", "-q", "origin", "main");

            Write("b.txt", "write to " + _sentAddress + "\n");
            _git.Run("add", "-A");
            _git.Run("commit", "-q", "-m", "second, ask " + _messageAddress);

            // In the folder and never committed: a push does not send it.
            Write("c.txt", "write to " + _folderAddress + "\n");
        }

        public void Dispose()
        {
            foreach (string folder in new[] { _root, _remote })
            {
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                // Git marks its object files read-only; Windows will not delete those as they are.
                foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(folder, recursive: true);
            }
        }

        private void Write(string name, string text) => File.WriteAllText(Path.Combine(_root, name), text);

        private ScanReport Scan(bool unpushed)
        {
            return new RepositoryScan(new ScanOptions { RepositoryRoot = _root, OnlyUnpushed = unpushed }).Run();
        }

        private static string[] Addresses(ScanReport report)
        {
            return report.Findings.Where(finding => finding.Rule.Id == "email").Select(finding => finding.Value).OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        [Fact]
        public void The_scan_before_a_push_finds_only_what_the_push_would_send()
        {
            Assert.Equal(new[] { _messageAddress, _sentAddress }, Addresses(Scan(unpushed: true)));
        }

        [Fact]
        public void The_whole_scan_still_finds_everything()
        {
            Assert.Equal(new[] { _folderAddress, _messageAddress, _pushedAddress, _sentAddress }, Addresses(Scan(unpushed: false)));
        }

        [Fact]
        public void The_report_says_it_read_only_what_no_remote_has_yet()
        {
            string text = Scan(unpushed: true).Render(showValues: false, details: false);

            Assert.Contains("1 file version and 1 commit that no remote has yet", text);
            Assert.DoesNotContain("in the working folder", text);
            Assert.DoesNotContain("local git settings", text);
        }

        [Fact]
        public void The_programs_option_for_it_is_the_one_the_hook_passes_on()
        {
            // The hook starts tools/privacy-scan.ps1 -Unpushed, which hands --unpushed to the program.
            string report = Path.Combine(_root + "-report.txt");
            try
            {
                int exitCode = Program.Main(new[] { "--repo", _root, "--unpushed", "--report", report });

                Assert.Equal(1, exitCode);
                string text = File.ReadAllText(report);
                Assert.Contains("that no remote has yet", text);
                // One address in the file the commit sends, one in its message.
                Assert.Contains("2 personal findings", text);
            }
            finally
            {
                File.Delete(report);
            }
        }

        [Fact]
        public void Once_everything_is_pushed_the_scan_before_a_push_reads_nothing()
        {
            _git.Run("push", "-q", "origin", "main");

            ScanReport report = Scan(unpushed: true);

            Assert.Empty(Addresses(report));
            Assert.Contains("0 file versions and 0 commits that no remote has yet", report.Render(showValues: false, details: false));
        }
    }
}

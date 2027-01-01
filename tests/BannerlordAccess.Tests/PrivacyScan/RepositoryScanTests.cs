using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The whole scan against a small repository made for the test, with one planted finding
    /// in every place a private thing can hide: a file as it is now, a line that was removed
    /// later, a file that was deleted, a branch that is not checked out, a binary file, a
    /// commit message, a tag's message, the signatures, a file not committed yet, the local
    /// git settings, and built files, one of them inside a zip package.
    /// </summary>
    [Collection(ScratchRepositoryCollection.Name)]
    public sealed class RepositoryScanTests
    {
        private readonly ScratchRepository _scratch;

        public RepositoryScanTests(ScratchRepository scratch)
        {
            _scratch = scratch;
        }

        /// <summary>The scan every read-only test looks at, run once.</summary>
        private ScanReport Scanned => _scratch.Scanned;

        private static Finding Only(ScanReport report, string ruleId, string? value = null)
        {
            return Assert.Single(report.Findings, f => f.Rule.Id == ruleId && (value == null || f.Value == value));
        }

        private static List<Place> Places(Finding finding) => finding.Occurrences.Select(o => o.Place).Distinct().OrderBy(p => p).ToList();

        [Fact]
        public void EveryHidingPlaceIsSearched()
        {
            ScanReport report = Scanned;

            Assert.Empty(report.Problems);
            Assert.Equal(5, report.Stats.Commits);
            Assert.Equal(1, report.Stats.UncommittedFiles);
            Assert.Equal(2, report.Stats.BuiltFiles);

            // A line removed later: only the history still has it.
            Finding token = Only(report, "github-token");
            Assert.Equal(new[] { Place.History }, Places(token));
            Assert.All(token.Occurrences, o => Assert.Equal("notes.txt", o.Path));
            Assert.Equal(1, token.Occurrences.Single().Line);

            // This machine's own folder, in the same removed lines, filed under its own rule.
            Finding ownFolder = Only(report, "own-account-folder");
            Assert.Equal(new[] { Place.History }, Places(ownFolder));
            Assert.Equal(Severity.Identity, ownFolder.Rule.Severity);

            // A deleted file whose very name is private.
            Finding envFile = Only(report, "key-file");
            Assert.Equal(".env", envFile.Value);
            Assert.Equal(new[] { Place.History }, Places(envFile));

            // A file as it is now, and its stored version.
            Finding contact = Only(report, "email", _scratch.ContactAddress);
            Assert.Equal(new[] { Place.WorkingTree, Place.History }, Places(contact));

            // A commit message.
            Finding steam = Only(report, "steam-id");
            Occurrence inMessage = Assert.Single(steam.Occurrences);
            Assert.Equal(Place.CommitMessage, inMessage.Place);
            Assert.Equal(3, inMessage.Line);

            // A branch that is not checked out.
            Finding aws = Only(report, "aws-access-key");
            Assert.Equal(new[] { Place.History }, Places(aws));
            Assert.Equal("side.txt", aws.Occurrences.Single().Path);

            // A binary file, read as two-byte text.
            Finding binary = Only(report, "account-folder", "ottilie");
            Assert.Equal(new[] { Place.WorkingTree, Place.History }, Places(binary));
            Assert.All(binary.Occurrences, o => Assert.Equal(0, o.Line));

            // A tag's message.
            Finding tagger = Only(report, "email", _scratch.TaggerAddress);
            Occurrence inTag = Assert.Single(tagger.Occurrences);
            Assert.Equal(Place.CommitMessage, inTag.Place);
            Assert.StartsWith("tag ", inTag.Path);

            // A file that is not committed yet.
            Finding draft = Only(report, "web-token");
            Assert.Equal(new[] { Place.WorkingTree }, Places(draft));
            Assert.Equal("draft.txt", draft.Occurrences.Single().Path);

            // Built files, one of them inside a zip package.
            Assert.Equal("out/raw.dll", Only(report, "account-folder", "rosalind").Occurrences.Single().Path);
            Assert.Equal("out/pkg.zip!bin/app.txt", Only(report, "account-folder", "quentin").Occurrences.Single().Path);
        }

        [Fact]
        public void TheSignaturesAndTheLocalSettingsAreSearchedToo()
        {
            ScanReport report = Scanned;

            Signature signature = Assert.Single(report.Signatures);
            Assert.Equal("Author and committer", signature.Role);
            Assert.Equal("Scratch Dev", signature.Name);
            Assert.Equal(_scratch.SignatureAddress, signature.Email);
            Assert.Equal(5, signature.Commits);

            // Five commits and the tag carry the address; the local settings store it.
            Finding address = Only(report, "email", _scratch.SignatureAddress);
            Assert.Equal(6, address.Occurrences.Count(o => o.Place == Place.CommitSignature));
            Assert.Equal(1, address.Occurrences.Count(o => o.Place == Place.CommitSignature && o.Path.StartsWith("tag ")));
            Assert.Equal(1, address.Occurrences.Count(o => o.Place == Place.LocalGitSettings));
        }

        [Fact]
        public void EachFileVersionRemembersTheCommitThatBroughtItIn()
        {
            Occurrence removedLine = Only(Scanned, "github-token").Occurrences.Single();
            string firstCommit = _scratch.Git.Run("rev-list", "--max-parents=0", "main").Trim();

            Assert.Equal(GitRepository.Short(firstCommit), removedLine.Commit);
            Assert.Matches("^[0-9]{4}-[0-9]{2}-[0-9]{2}$", removedLine.Date);
        }

        /// <summary>
        /// Whoever reads the report goes and looks at the commit that it names. The day alone does
        /// not tell the commits of one day apart (round 178).
        /// </summary>
        [Fact]
        public void OfSeveralCommitsOfOneDay_TheReportNamesTheOneThatBroughtAFindingInFirst()
        {
            using (var scratch = new ManyScriptsFolder("scan-first"))
            {
                var repository = new SmallRepository(Path.Combine(scratch.Path, "repository"));
                string line = "write to " + Sample.Mail("someone", "mailbox.io") + "\n";
                string[] commits = Enumerable.Range(1, 4)
                    .Select(number => repository.Commit("commit " + number, ("notes.txt", string.Concat(Enumerable.Repeat(line, number)))))
                    .ToArray();

                ScanReport report = new RepositoryScan(new ScanOptions { RepositoryRoot = repository.Folder }).Run();

                Assert.Contains("In the history: 4 file versions, first in " + commits[0] + " (2026-01-01).", report.Render(showValues: false, details: false));
            }
        }

        [Fact]
        public void WithoutTheHistory_OnlyWhatIsThereNowIsFound()
        {
            ScanReport report = _scratch.Scan(history: false);

            Assert.DoesNotContain(report.Findings, f => f.Rule.Id == "github-token");
            Assert.DoesNotContain(report.Findings, f => f.Rule.Id == "aws-access-key");
            Assert.Contains(report.Findings, f => f.Rule.Id == "web-token");
            Assert.Contains(report.Findings, f => f.Rule.Id == "email" && f.Value == _scratch.ContactAddress);
            Assert.Empty(report.Signatures);
        }

        [Fact]
        public void TheReportNamesTheFindingsWithoutSpellingASecretOut()
        {
            string text = Scanned.Render(showValues: true, details: true);

            Assert.DoesNotContain(Sample.GitHubToken, text);
            Assert.DoesNotContain(Sample.AwsKey, text);
            Assert.DoesNotContain(Sample.WebToken, text);
            Assert.Contains("Only in the history (gone from the file, or the file is gone): notes.txt (1 version).", text);
            Assert.Contains("Secrets (tokens, keys, passwords): 4 findings.", text);
            Assert.Equal(4, Scanned.OpenCount(Severity.Secret));
        }

        [Fact]
        public void AnAllowListAcceptsByValueAndByPath_AndNamesWhatItNoLongerNeeds()
        {
            string tokenFingerprint = Only(Scanned, "github-token").Fingerprint;
            AllowList allow = AllowList.Parse(
                "github-token value:" + tokenFingerprint + " a revoked sample\n"
                + "account-folder path:built:out/** samples in a test build\n"
                + "email path:docs/** nothing is there\n");

            ScanReport report = _scratch.Scan(allow);

            Assert.False(Only(report, "github-token").IsOpen);
            Assert.False(Only(report, "account-folder", "rosalind").IsOpen);
            Assert.False(Only(report, "account-folder", "quentin").IsOpen);
            Assert.True(Only(report, "account-folder", "ottilie").IsOpen);
            Assert.Contains(report.Notes, n => n.Contains("line 3 (email)"));
        }

        [Fact]
        public void AScanThatDidNotLookEverywhere_CallsNoEntryUnneeded()
        {
            AllowList allow = AllowList.Parse("account-folder path:built:out/** samples in a test build\n");

            ScanReport withoutBuiltFiles = _scratch.Scan(allow, built: false);

            Assert.DoesNotContain(withoutBuiltFiles.Notes, n => n.Contains("accepted nothing"));
            Assert.Equal(0, withoutBuiltFiles.Stats.BuiltFiles);
        }
    }
}

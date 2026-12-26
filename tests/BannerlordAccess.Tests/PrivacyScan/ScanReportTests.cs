using System.Linq;
using BannerlordAccess.PrivacyScan.Core;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    public class ScanReportTests
    {
        private static Rule RuleNamed(string id) => RuleCatalog.Standard.Single(r => r.Id == id);

        private static readonly Rule OwnName = new IdentityTerms("Marisol", null, null).ToRules().Single();

        [Fact]
        public void ACleanScanSaysSo()
        {
            var report = new ScanReport("project");
            report.Stats.TreeFiles = 12;

            string text = report.Render(showValues: false, details: false);

            Assert.Contains("Privacy scan of \"project\"", text);
            Assert.Contains("12 files in the working folder", text);
            Assert.Contains("Secrets (tokens, keys, passwords): nothing found.", text);
            Assert.Contains("Result: nothing open.", text);
            Assert.Equal(0, report.OpenCount(Severity.Review));
            Assert.Equal(0, report.ExitCode);
        }

        /// <summary>
        /// How a scan ends and what its last line says are one answer, whichever class the
        /// finding is of (round 171). The hook before a push goes by that line, and the script
        /// for the three checks by the end.
        /// </summary>
        [Fact]
        public void AFindingOfAnyClassAloneKeepsTheScanFromEndingWell()
        {
            foreach (Rule rule in new[] { RuleNamed("github-token"), OwnName, RuleNamed("email"), RuleNamed("ip-address") })
            {
                var report = new ScanReport("project");
                report.Add(rule, "someone", new Occurrence(Place.WorkingTree, "README.md", 1));

                Assert.True(report.ExitCode == 1, "A finding of the class " + rule.Severity + " alone ended the scan with " + report.ExitCode + ".");
                Assert.DoesNotContain("Result: nothing open.", report.Render(false, false));
            }
        }

        [Fact]
        public void ASecretIsNeverPrintedInFull()
        {
            var report = new ScanReport("project");
            report.Add(RuleNamed("github-token"), Sample.GitHubToken, new Occurrence(Place.WorkingTree, "notes.txt", 3));

            string shown = report.Render(showValues: true, details: true);

            Assert.DoesNotContain(Sample.GitHubToken, shown);
            Assert.Contains(Sample.GitHubToken.Substring(0, 4) + "... (hidden, " + Sample.GitHubToken.Length + " characters)", shown);
            Assert.Contains("A GitHub access token", shown);
            Assert.Contains("notes.txt (line 3)", shown);
            Assert.Equal(1, report.OpenCount(Severity.Secret));
        }

        [Fact]
        public void ThisMachinesNamesAreMaskedUnlessAsked()
        {
            var report = new ScanReport("project");
            report.Add(OwnName, "marisol", new Occurrence(Place.WorkingTree, "README.md", 1));

            Assert.DoesNotContain("marisol", report.Render(showValues: false, details: false));
            Assert.Contains("ma***", report.Render(showValues: false, details: false));
            Assert.Contains("marisol", report.Render(showValues: true, details: false));
        }

        [Fact]
        public void OneValueInManyPlacesIsOneFinding_WithNowAndHistoryToldApart()
        {
            var report = new ScanReport("project");
            Rule rule = RuleNamed("account-folder");
            report.Add(rule, "leopold", new Occurrence(Place.WorkingTree, "docs/guide.md", 4));
            report.Add(rule, "leopold", new Occurrence(Place.WorkingTree, "docs/guide.md", 9));
            report.Add(rule, "leopold", new Occurrence(Place.History, "docs/guide.md", 4, "v1", "aaaaaaa", "2026-02-01"));
            report.Add(rule, "leopold", new Occurrence(Place.History, "docs/guide.md", 4, "v2", "bbbbbbb", "2026-03-01"));
            report.Add(rule, "leopold", new Occurrence(Place.History, "old/setup.json", 1, "v3", "ccccccc", "2026-01-15"));
            report.Add(rule, "leopold", new Occurrence(Place.CommitMessage, "ddddddd", 2, commit: "ddddddd", date: "2026-03-02"));

            Finding finding = Assert.Single(report.Findings);
            string text = report.Render(showValues: false, details: false);

            Assert.Equal(6, finding.Occurrences.Count);
            Assert.Contains("Personal data: 1 finding.", text);
            Assert.Contains("Now in 1 file: docs/guide.md (2 lines).", text);
            Assert.Contains("Only in the history (gone from the file, or the file is gone): old/setup.json (1 version).", text);
            Assert.Contains("In the history: 3 file versions, first in ccccccc (2026-01-15).", text);
            Assert.Contains("In 1 commit message: ddddddd.", text);
            Assert.Contains("[account-folder " + finding.Fingerprint + "]", text);
        }

        [Fact]
        public void DetailsGiveTheLineNumbers()
        {
            var report = new ScanReport("project");
            Rule rule = RuleNamed("email");
            report.Add(rule, "someone", new Occurrence(Place.WorkingTree, "a.md", 9));
            report.Add(rule, "someone", new Occurrence(Place.WorkingTree, "a.md", 4));

            Assert.Contains("a.md (lines 4, 9)", report.Render(showValues: false, details: true));
        }

        [Fact]
        public void LongListsAreShortenedUnlessDetailsAreAsked()
        {
            var report = new ScanReport("project");
            Rule rule = RuleNamed("email");
            for (int i = 1; i <= 9; i++)
            {
                report.Add(rule, "someone", new Occurrence(Place.WorkingTree, "file" + i + ".md", 1));
            }

            Assert.Contains("Now in 9 files: ", report.Render(false, false));
            Assert.Contains(", and 3 more.", report.Render(false, false));
            Assert.DoesNotContain("more.", report.Render(false, true));
            Assert.Contains("file9.md", report.Render(false, true));
        }

        [Fact]
        public void BuiltFilesAndLocalSettingsAreNamedAsSuch()
        {
            var report = new ScanReport("project");
            Rule rule = RuleNamed("account-folder");
            report.Add(rule, "leopold", new Occurrence(Place.BuiltFile, "dist/app.dll"));
            report.Add(rule, "leopold", new Occurrence(Place.BuiltFile, "dist/app.zip!bin/app.pdb"));
            report.Add(RuleNamed("github-token"), Sample.GitHubToken, new Occurrence(Place.LocalGitSettings, ".git/config", 7));

            string text = report.Render(false, false);

            Assert.Contains("In 2 built files: dist/app.dll, dist/app.zip!bin/app.pdb.", text);
            Assert.Contains("In the repository's local git settings", text);
        }

        [Fact]
        public void AnAcceptedFindingIsCountedAndNotListed()
        {
            var report = new ScanReport("project") { AllowListName = "tools/privacy-allow.txt" };
            Rule rule = RuleNamed("ip-address");
            string address = Sample.Address(10, 1, 2, 3);
            report.Add(rule, address, new Occurrence(Place.WorkingTree, "README.md", 2));
            report.Add(RuleNamed("email"), "someone", new Occurrence(Place.WorkingTree, "README.md", 5));

            report.Apply(AllowList.Parse("ip-address value:" + Fingerprint.Of("ip-address", address) + " a version number"));
            string text = report.Render(false, false);

            Assert.DoesNotContain(address, text);
            Assert.Contains("Accepted earlier (tools/privacy-allow.txt): 1 finding.", text);
            Assert.Equal(1, report.OpenCount(Severity.Review));
            Assert.Equal(1, report.OpenCount(Severity.Personal));
            Assert.Equal(0, report.OpenCount(Severity.Secret));
        }

        [Fact]
        public void AFindingAcceptedInSomeFilesStaysOpenForTheOthers()
        {
            var report = new ScanReport("project");
            Rule rule = RuleNamed("email");
            report.Add(rule, "someone", new Occurrence(Place.WorkingTree, "libs/vendor/LICENSE.txt", 3));
            report.Add(rule, "someone", new Occurrence(Place.WorkingTree, "README.md", 8));

            report.Apply(AllowList.Parse("email path:libs/vendor/** third-party text"));
            string text = report.Render(false, false);

            Assert.Contains("Now in 1 file: README.md (1 line).", text);
            Assert.DoesNotContain("LICENSE.txt", text);
            Assert.Equal(1, report.OpenCount(Severity.Personal));
        }

        [Fact]
        public void PublicNamesAreCountedAndNeverAFailure()
        {
            var report = new ScanReport("project");
            Rule publicName = new IdentityTerms(null, null, null, null, new[] { "marisol-quint" }).ToRules().Single();
            report.Add(publicName, "marisol-quint", new Occurrence(Place.WorkingTree, "README.md", 1));

            string text = report.Render(false, false);

            Assert.Contains("Public by design (counted, never a failure): 1 finding.", text);
            Assert.Equal(0, report.OpenCount(Severity.Public));
            Assert.Contains("Result: nothing open.", text);
            Assert.Equal(0, report.ExitCode);
        }

        [Fact]
        public void SignaturesSayWhetherTheirAddressIsARealOne()
        {
            var report = new ScanReport("project");
            report.Signatures.Add(new Signature("Author and committer", "marisol-quint", Sample.Mail("123+marisol-quint", "users.noreply.github.com"), 40));
            report.Signatures.Add(new Signature("Author", "Marisol", Sample.Mail("m.quint", "mailbox.io"), 2));

            string masked = report.Render(false, false);
            string shown = report.Render(true, false);

            Assert.Contains("Author and committer of 40 commits: marisol-quint <" + Sample.Mail("123+marisol-quint", "users.noreply.github.com") + "> (a no-reply address, public by design).", masked);
            Assert.Contains("Author of 2 commits: Marisol <m.***@mailbox.io> (a real address: it becomes public with the commits).", masked);
            Assert.Contains(Sample.Mail("m.quint", "mailbox.io"), shown);
        }

        [Fact]
        public void AProblemIsPrinted_AndTheResultIsNotClean()
        {
            var report = new ScanReport("project");
            report.Problems.Add("big.bin is too large to read; it was not examined.");

            string text = report.Render(false, false);

            Assert.Contains("PROBLEM: big.bin is too large to read; it was not examined.", text);
            Assert.DoesNotContain("Result: nothing open.", text);
            Assert.Contains("1 problem", text);
            Assert.Equal(2, report.ExitCode);

            // Beside a finding too: what was not examined can hold more.
            report.Add(RuleNamed("email"), "someone", new Occurrence(Place.WorkingTree, "README.md", 1));
            Assert.Equal(2, report.ExitCode);
        }
    }
}

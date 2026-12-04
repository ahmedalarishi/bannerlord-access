using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan.Core;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    public class TextScannerTests
    {
        private static readonly TextScanner Scanner = new TextScanner(RuleCatalog.Standard);

        [Fact]
        public void FindingsCarryTheirLine_WhateverTheLineBreaks()
        {
            string text = "first\r\nsecond " + Sample.GitHubToken + "\n\nfourth " + Sample.Mail("someone", "mailbox.io") + "\rsixth " + Sample.SteamId;

            List<TextHit> hits = Scanner.ScanText(text, "a test").ToList();

            Assert.Equal(new[] { 2, 4, 5 }, hits.Select(h => h.Line).ToArray());
            Assert.Equal(new[] { "github-token", "email", "steam-id" }, hits.Select(h => h.Hit.Rule.Id).ToArray());
        }

        [Fact]
        public void TwoFindingsOnOneLineAreBothReported_InOrder()
        {
            IReadOnlyList<RuleHit> hits = Scanner.ScanLine(Sample.Mail("someone", "mailbox.io") + " uses " + Sample.Profile("Leopold"));

            Assert.Equal(new[] { "email", "account-folder" }, hits.Select(h => h.Rule.Id).ToArray());
        }

        [Fact]
        public void OneSecretIsReportedOnce_UnderItsMostSpecificName()
        {
            // A token is also "a value assigned to a name that says token".
            string line = "github_token = \"" + Sample.GitHubToken + "\"";

            IReadOnlyList<RuleHit> hits = Scanner.ScanLine(line);

            RuleHit hit = Assert.Single(hits);
            Assert.Equal("github-token", hit.Rule.Id);
            Assert.Equal(Sample.GitHubToken, hit.Value);
        }

        [Fact]
        public void ASecretInsideAFolderPathBeatsThePath()
        {
            var scanner = new TextScanner(RuleCatalog.Standard);
            string line = Sample.Windows('E', "backup", Sample.AwsKey, "x");

            Assert.Equal(new[] { "aws-access-key" }, scanner.ScanLine(line).Select(h => h.Rule.Id).ToArray());
        }

        [Fact]
        public void ALineARuleCannotFinishIsAProblem_NotACleanLine()
        {
            // Nested repetition: the classic pattern that takes forever on a near miss.
            var slow = new Rule("slow", "a slow rule", Severity.Review, "^(a+)+$", matchTimeout: TimeSpan.FromMilliseconds(40));
            var scanner = new TextScanner(new[] { slow });

            IReadOnlyList<RuleHit> hits = scanner.ScanLine(new string('a', 4000) + "!", "notes.txt, line 7");

            Assert.Empty(hits);
            string problem = Assert.Single(scanner.Problems);
            Assert.Contains("'slow'", problem);
            Assert.Contains("notes.txt, line 7", problem);
            Assert.Contains("not examined", problem);
        }

        [Fact]
        public void ALineThatARuleGivesUpOnIsNamedWithItsSourceAndItsLineNumber()
        {
            // The name of a line is put together only when a rule gives up on it, never for
            // the lines that pass: a program read as text has a million of them.
            var slow = new Rule("slow", "a slow rule", Severity.Review, "^(a+)+$", matchTimeout: TimeSpan.FromMilliseconds(40));
            var scanner = new TextScanner(new[] { slow });

            Assert.Empty(scanner.ScanText("fine\r\n" + new string('a', 4000) + "!\nfine", "notes.txt").ToList());

            string problem = Assert.Single(scanner.Problems);
            Assert.Contains("notes.txt, line 2", problem);
        }

        [Fact]
        public void AHintOnlySkipsLinesThatCannotMatch()
        {
            var rule = new Rule("word", "a word", Severity.Review, "needle[0-9]+", hints: new[] { "needle" });

            Assert.Empty(rule.Find("a haystack"));
            Assert.Single(rule.Find("a needle42 here"));
            Assert.Empty(rule.Find("a needle here"));
        }

        [Fact]
        public void EmptyTextAndTextEndingInALineBreakAreFine()
        {
            Assert.Empty(Scanner.ScanText("", "nothing"));
            Assert.Single(Scanner.ScanText(Sample.SteamId + "\n", "one line"));
        }

        [Fact]
        public void AVeryLongLineIsScannedInFull()
        {
            var line = new StringBuilder();
            for (int i = 0; i < 4000; i++)
            {
                line.Append("word ").Append(i).Append(' ');
            }

            line.Append(Sample.Profile("Leopold"));

            Assert.Equal(new[] { "account-folder" }, Scanner.ScanLine(line.ToString()).Select(h => h.Rule.Id).ToArray());
        }
    }
}

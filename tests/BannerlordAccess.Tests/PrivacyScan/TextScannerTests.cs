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

        /// <summary>
        /// A rule sees one line and nothing around it, so what it finds in a line it finds wherever
        /// the line stands. In a history nearly every line of a file's version stood in the version
        /// before it, so a scan that examines each of them anew does hardly anything else (round 178).
        /// </summary>
        [Fact]
        public void ALineIsExaminedOnce_AndItsFindingsAreReportedWhereverItStands()
        {
            int examined = 0;
            var rule = new Rule("word", "a word", Severity.Review, "needle[0-9]+", select: (match, line) =>
            {
                examined++;
                return match.Value;
            });
            var scanner = new TextScanner(new[] { rule });

            Assert.Equal(new[] { 1, 3 }, scanner.ScanText("a needle42\nhay\na needle42", "one text").Select(h => h.Line).ToArray());
            Assert.Equal(new[] { 2 }, scanner.ScanText("\r\na needle42", "another text").Select(h => h.Line).ToArray());
            Assert.Equal("needle42", Assert.Single(scanner.ScanLine("a needle42")).Value);
            Assert.Equal(1, examined);
        }

        [Fact]
        public void LinesThatDifferInCaseAloneAreExaminedEachByItself()
        {
            var scanner = new TextScanner(new[] { new Rule("word", "a word", Severity.Review, "needle") });

            Assert.Empty(scanner.ScanLine("a NEEDLE here"));
            Assert.Single(scanner.ScanLine("a needle here"));
            Assert.Empty(scanner.ScanLine("a NEEDLE here"));
        }

        /// <summary>A line that a rule gave up on was not examined for it, so each of its places is a problem of its own.</summary>
        [Fact]
        public void ALineThatARuleGivesUpOnIsAProblemWhereverItStands_AndKeepsWhatTheOthersFound()
        {
            Rule Slow(string id) => new Rule(id, "a slow rule", Severity.Review, "^(a+)+$", matchTimeout: TimeSpan.FromMilliseconds(20));
            var end = new Rule("end", "the line's end", Severity.Review, "!");
            var scanner = new TextScanner(new[] { Slow("slow"), end, Slow("slower") });
            string line = new string('a', 4000) + "!";

            List<TextHit> hits = scanner.ScanText(line + "\nfine\n" + line + "\n" + line.ToUpperInvariant(), "notes.txt").ToList();
            hits.AddRange(scanner.ScanText("\n" + line, "more.txt"));

            Assert.Equal(new[] { 1, 3, 4, 2 }, hits.Select(h => h.Line).ToArray());
            Assert.Collection(
                scanner.Problems,
                problem => Assert.Contains("'slow' gave up on notes.txt, line 1 ", problem),
                problem => Assert.Contains("'slower' gave up on notes.txt, line 1 ", problem),
                problem => Assert.Contains("'slow' gave up on notes.txt, line 3 ", problem),
                problem => Assert.Contains("'slower' gave up on notes.txt, line 3 ", problem),
                problem => Assert.Contains("'slow' gave up on more.txt, line 2 ", problem),
                problem => Assert.Contains("'slower' gave up on more.txt, line 2 ", problem));
        }

        /// <summary>A rule's own regex is dear. It is asked only about a line with a word or a sign that its findings hold.</summary>
        [Fact]
        public void ARuleIsAskedOnlyAboutALineInWhichAHintOrASignStands()
        {
            var scanner = new TextScanner(new[]
            {
                new Rule("word", "a word", Severity.Review, "box", hints: new[] { "needle", "pin" }),
                new Rule("sign", "a sign", Severity.Review, "wood", signs: new[] { "x[0-9]", "#[0-9]" }),
            });

            List<TextHit> hits = scanner.ScanText("a box of wood\na box of wood and a pin\na box of wood, 12x30\na box of wood, #7", "a test").ToList();

            Assert.Equal(new[] { "2 word", "3 sign", "4 sign" }, hits.Select(h => h.Line + " " + h.Hit.Rule.Id).ToArray());
        }

        /// <summary>
        /// A rule's hints and signs are looked for in all lines of a text together, and only
        /// the lines in which one stands are given to its own pattern. So what a text gives is held
        /// against that pattern on each line by itself: a finding at a line's beginning and at its
        /// end, twice in a line, in any case, and behind a line that holds hints, ends as a hint
        /// begins, and has no finding.
        /// </summary>
        [Theory]
        [InlineData("\n")]
        [InlineData("\r")]
        [InlineData("\r\n")]
        public void ATextGivesWhatEachRulesOwnPatternFindsInItsLines(string lineBreak)
        {
            List<Rule> rules = RuleCatalog.Standard
                .Concat(new IdentityTerms("Marisol", Sample.Profile("Marisol"), "WORKBENCH-7Q", new[] { "Zub" }, new[] { "marisol-quint" }).ToRules())
                .ToList();
            List<string> findings = RuleLengthTests.Shortest.Values.Concat(new[]
            {
                Sample.Forward(Sample.Windows('D', "Library")),
                "/mnt" + Sample.Shell('d', "GameLibrary", "apps"),
                Sample.Shell('e', "GameLibrary", "apps"),
                Sample.Address(10, 0, 0, 0),
                Sample.Address(199, 99, 9, 90),
                string.Join(":", Enumerable.Repeat("ab", 6)),
                string.Join("-", Enumerable.Repeat("CD", 6)),
                "PASSWORD = \"" + Sample.Mixed(20) + "\"",
                Sample.Profile("MARISOL"),
                Sample.Shell('c', "Users", "Marisol"),
                "marisol",
                "workbench-7q",
                "ZUB",
                "Marisol-Quint",
            }).ToList();
            var lines = new List<string>();
            for (int i = 0; i < findings.Count; i++)
            {
                lines.Add(findings[i]);
                lines.Add("");
                lines.Add($"a key, a token and a secret at 1.5 of 10:20:{i:00}, and nothing more \\");
                lines.Add(findings[i] + " " + findings[(i + 1) % findings.Count]);
                lines.Add(findings[i] + " and " + findings[i]);
            }

            lines.AddRange(Enumerable.Reverse(lines).ToList());
            string text = string.Join(lineBreak, lines);
            string Said(int line, RuleHit hit) => $"line {line}: {hit.Rule.Id} at {hit.Index}, {hit.Length} long, {hit.Value}";
            foreach (Rule rule in rules)
            {
                List<string> alone = lines.SelectMany((line, i) => rule.Find(line).Select(hit => Said(i + 1, hit))).ToList();
                Assert.True(alone.Count >= 8, $"{rule.Id} finds {alone.Count} places here, too few to hold a text against.");
                Assert.Equal(alone, new TextScanner(new[] { rule }).ScanText(text, "a test").Select(hit => Said(hit.Line, hit.Hit)));
            }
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

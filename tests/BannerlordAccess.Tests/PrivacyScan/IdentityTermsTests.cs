using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.PrivacyScan.Core;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The rules made from one machine's own names. The names here are invented and handed
    /// in; the real scan reads them from the machine it runs on.
    /// </summary>
    public class IdentityTermsTests
    {
        private const string Account = "Marisol";
        private const string Login = "marisol-quint";

        private static TextScanner ScannerFor(IdentityTerms terms)
        {
            return new TextScanner(RuleCatalog.Standard.Concat(terms.ToRules()));
        }

        private static IdentityTerms Machine(IEnumerable<string>? privateTerms = null, IEnumerable<string>? publicNames = null)
        {
            return new IdentityTerms(Account, Sample.Profile(Account), "WORKBENCH-7Q", privateTerms, publicNames);
        }

        private static List<string> Rules(TextScanner scanner, string line)
        {
            return scanner.ScanLine(line).Select(h => h.Rule.Id).ToList();
        }

        [Fact]
        public void TheOwnAccountFolderIsFound_InEverySpelling_AndOutranksTheGeneralRule()
        {
            TextScanner scanner = ScannerFor(Machine());
            string path = Sample.Profile(Account, "Documents", "project");

            Assert.Equal(new[] { "own-account-folder" }, Rules(scanner, "cd " + path));
            Assert.Equal(new[] { "own-account-folder" }, Rules(scanner, "\"" + Sample.Escaped(path) + "\""));
            Assert.Equal(new[] { "own-account-folder" }, Rules(scanner, Sample.Forward(path).ToLowerInvariant()));
            Assert.Equal(new[] { "own-account-folder" }, Rules(scanner, "ls " + Sample.Shell('c', "Users", Account, "Documents")));
        }

        [Fact]
        public void EachOwnNameRuleKnowsItsShortestFinding_AndFindsIt()
        {
            // The account folder is shortest with one separator between its parts, and the
            // shell's spelling, a slash and the drive's letter in place of the drive, is as long.
            IdentityTerms terms = Machine(privateTerms: new[] { "Zub" });
            IReadOnlyList<Rule> rules = terms.ToRules();
            TextScanner scanner = ScannerFor(terms);
            string windows = Sample.Profile(Account).ToLowerInvariant();
            string shell = Sample.Shell('c', "Users", Account);

            Assert.Equal(windows.Length, rules.Single(rule => rule.Id == "own-account-folder").MinimumLength);
            Assert.Equal(shell.Length, windows.Length);
            Assert.Equal(new[] { "own-account-folder" }, Rules(scanner, windows));
            Assert.Equal(new[] { "own-account-folder" }, Rules(scanner, shell));
            Assert.Contains(scanner.ScanText(windows, "a test"), hit => hit.Hit.Rule.Id == "own-account-folder");

            // A name is as long as itself; a private term of three letters is found alone on its line.
            Assert.Equal(Account.Length, rules.Single(rule => rule.Id == "own-account-name").MinimumLength);
            Assert.Equal("WORKBENCH-7Q".Length, rules.Single(rule => rule.Id == "own-computer-name").MinimumLength);
            Assert.Equal(3, rules.Single(rule => rule.Id == "private-term").MinimumLength);
            Assert.Contains(scanner.ScanText("zub", "a test"), hit => hit.Hit.Rule.Id == "private-term");
        }

        [Fact]
        public void SomeoneElsesAccountFolderStaysUnderTheGeneralRule()
        {
            TextScanner scanner = ScannerFor(Machine());

            Assert.Equal(new[] { "account-folder" }, Rules(scanner, Sample.Profile("Leopold", "x")));
        }

        [Fact]
        public void TheOwnAccountNameIsFoundAsAWord_NotInsideALongerOne()
        {
            TextScanner scanner = ScannerFor(Machine());

            Assert.Equal(new[] { "own-account-name" }, Rules(scanner, "signed off by marisol today"));
            Assert.Empty(Rules(scanner, "the Marisolita build"));
            Assert.Empty(Rules(scanner, "xmarisol"));
        }

        [Fact]
        public void WhatLiesInsideAPublicNameIsNotALeak()
        {
            TextScanner scanner = ScannerFor(Machine(publicNames: new[] { Login }));

            IReadOnlyList<RuleHit> hits = scanner.ScanLine("https://github.com/" + Login + "/project and " + Login + " again");

            Assert.Equal(new[] { "public-name", "public-name" }, hits.Select(h => h.Rule.Id).ToArray());
            Assert.All(hits, h => Assert.Equal(Severity.Public, h.Rule.Severity));
        }

        [Fact]
        public void TheSameWordOutsideThePublicNameStillCounts()
        {
            TextScanner scanner = ScannerFor(Machine(publicNames: new[] { Login }));

            Assert.Equal(
                new[] { "public-name", "own-account-name" },
                Rules(scanner, "by " + Login + ", written on " + Account + "'s machine"));
        }

        [Fact]
        public void AGenericAccountNameIsSearchedOnlyAsItsFolder()
        {
            var terms = new IdentityTerms("user", Sample.Profile("user"), null);
            TextScanner scanner = ScannerFor(terms);

            Assert.Empty(Rules(scanner, "ask the user to press a key"));
            Assert.Equal(new[] { "own-account-folder" }, Rules(scanner, Sample.Profile("user", "x")));
        }

        [Fact]
        public void TheComputerNameIsFound()
        {
            TextScanner scanner = ScannerFor(Machine());

            Assert.Equal(new[] { "own-computer-name" }, Rules(scanner, "built on workbench-7q at noon"));
        }

        [Fact]
        public void APrivateTermOutranksTheGeneralRuleForTheSameText()
        {
            string address = Sample.Mail("m.quint", "mailbox.io");
            TextScanner scanner = ScannerFor(Machine(privateTerms: new[] { address }));

            IReadOnlyList<RuleHit> hits = scanner.ScanLine("Contact: " + address.ToUpperInvariant());

            RuleHit hit = Assert.Single(hits);
            Assert.Equal("private-term", hit.Rule.Id);
            Assert.Equal(Severity.Identity, hit.Rule.Severity);
            Assert.Equal(address, hit.Value);
        }

        [Fact]
        public void APrivateTermIsFoundInAnyCase_AlsoInLettersThatEnglishLacks()
        {
            TextScanner scanner = ScannerFor(Machine(privateTerms: new[] { "Zo\u00eb Quint" }));

            Assert.Equal(new[] { "private-term" }, Rules(scanner, "by zo\u00eb quint"));
            Assert.Equal(new[] { "private-term" }, Rules(scanner, "by ZO\u00cb QUINT"));
        }

        [Fact]
        public void NoNames_NoIdentityRules()
        {
            Assert.Empty(IdentityTerms.None.ToRules());
        }

        [Fact]
        public void TheTermsFileIsOneTermPerLine_WithCommentsAndTooShortTermsLeftOut()
        {
            IReadOnlyList<string> terms = IdentityTerms.ParseTermsFile(
                "# my own names\r\n\r\n  Marisol Quint  \nmq\n" + Sample.Mail("m.quint", "mailbox.io") + "\n# end\n");

            Assert.Equal(new[] { "Marisol Quint", Sample.Mail("m.quint", "mailbox.io") }, terms);
        }

        [Theory]
        [InlineData("https://github.com/marisol-quint/project.git", "marisol-quint")]
        [InlineData("https://github.com/marisol-quint/project", "marisol-quint")]
        [InlineData("git@github.com:marisol-quint/project.git", "marisol-quint")]
        [InlineData("ssh://git@host.invalid/team/project.git/", "team")]
        public void TheOwnerIsReadFromAHostingAddress(string remote, string owner)
        {
            Assert.Equal(owner, IdentityTerms.OwnerFromRemote(remote));
        }

        [Fact]
        public void AnAddressWithNoOwnerGivesNone()
        {
            Assert.Null(IdentityTerms.OwnerFromRemote("project"));
        }
    }
}

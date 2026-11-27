using System;
using BannerlordAccess.PrivacyScan.Core;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    public class AllowListTests
    {
        [Fact]
        public void AValueEntryAcceptsThatValueEverywhere_AndOnlyForItsRule()
        {
            string fingerprint = Fingerprint.Of("ip-address", Sample.Address(10, 1, 2, 3));
            AllowList allow = AllowList.Parse("# versions\nip-address  value:" + fingerprint + "  a version number, not an address\n");

            Assert.Equal("a version number, not an address", allow.ReasonFor("ip-address", fingerprint, "README.md"));
            Assert.Equal("a version number, not an address", allow.ReasonFor("ip-address", fingerprint, "docs/old/notes.md"));
            Assert.Null(allow.ReasonFor("email", fingerprint, "README.md"));
            Assert.Null(allow.ReasonFor("ip-address", Fingerprint.Of("ip-address", Sample.Address(10, 1, 2, 4)), "README.md"));
        }

        [Fact]
        public void APathEntryAcceptsARulesFindingsInThoseFiles()
        {
            AllowList allow = AllowList.Parse("email\tpath:libs/vendor/**\tthird-party licence texts, published as they are");

            Assert.NotNull(allow.ReasonFor("email", "0123456789ab", "libs/vendor/LICENSE.txt"));
            Assert.NotNull(allow.ReasonFor("email", "0123456789ab", "libs\\vendor\\x64\\tool.dll"));
            Assert.Null(allow.ReasonFor("email", "0123456789ab", "libs/other/LICENSE.txt"));
            Assert.Null(allow.ReasonFor("account-folder", "0123456789ab", "libs/vendor/LICENSE.txt"));
        }

        [Fact]
        public void AStarAsTheRuleCoversEveryRule()
        {
            AllowList allow = AllowList.Parse("*  path:tests/**/Fixtures/*.txt  planted samples");

            Assert.NotNull(allow.ReasonFor("github-token", "0123456789ab", "tests/Unit/Fixtures/sample.txt"));
            Assert.NotNull(allow.ReasonFor("email", "0123456789ab", "tests/Fixtures/sample.txt"));
            Assert.Null(allow.ReasonFor("email", "0123456789ab", "tests/Fixtures/deeper/sample.txt"));
        }

        [Theory]
        [InlineData("docs/*.md", "docs/guide.md", true)]
        [InlineData("docs/*.md", "docs/more/guide.md", false)]
        [InlineData("docs/**", "docs/more/guide.md", true)]
        [InlineData("**/*.dll", "libs/x64/tool.dll", true)]
        [InlineData("**/*.dll", "tool.dll", true)]
        [InlineData("file?.txt", "file1.txt", true)]
        [InlineData("file?.txt", "file12.txt", false)]
        [InlineData("commit:*", "commit:1a2b3c4", true)]
        public void GlobsReadAsGitIgnoreReadsThem(string glob, string path, bool expected)
        {
            AllowList allow = AllowList.Parse("* path:" + glob + " a reason");

            Assert.Equal(expected, allow.ReasonFor("any", "0123456789ab", path) != null);
        }

        [Fact]
        public void AnEntryWithoutAReasonIsRefused()
        {
            FormatException problem = Assert.Throws<FormatException>(() => AllowList.Parse("email path:docs/**"));

            Assert.Contains("line 1", problem.Message);
            Assert.Contains("reason", problem.Message);
        }

        [Fact]
        public void ATargetThatIsNeitherAValueNorAPathIsRefused()
        {
            Assert.Throws<FormatException>(() => AllowList.Parse("email docs/** because"));
            Assert.Throws<FormatException>(() => AllowList.Parse("email value: because it is fine"));
        }

        [Fact]
        public void EntriesThatAcceptedNothingAreNamed()
        {
            AllowList allow = AllowList.Parse("email path:docs/** reason one\n\nemail path:src/** reason two");
            allow.ReasonFor("email", "0123456789ab", "docs/a.md");

            Assert.Equal(new[] { "line 3 (email)" }, allow.UnusedEntries());
        }

        [Fact]
        public void TheSameValueUnderTwoRulesHasTwoFingerprints()
        {
            Assert.NotEqual(Fingerprint.Of("email", "x"), Fingerprint.Of("private-term", "x"));
            Assert.Equal(12, Fingerprint.Of("email", "x").Length);
            Assert.Equal(Fingerprint.Of("email", "x"), Fingerprint.Of("email", "x"));
        }
    }
}

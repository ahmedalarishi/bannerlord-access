using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    public class GitRepositoryTests
    {
        private static readonly string AuthorAddress = Sample.Mail("author", "mailbox.io");
        private static readonly string CommitterAddress = Sample.Mail("committer", "mailbox.io");

        private static CommitInfo Parse(string stored) => GitRepository.ParseCommit(Encoding.UTF8.GetBytes(stored));

        [Fact]
        public void ACommitGivesItsSignaturesItsDayAndItsMessage()
        {
            // 1767225600 is the first second of 2026 in UTC.
            CommitInfo info = Parse(
                "tree 0123\nparent 4567\n"
                + "author Scratch Dev <" + AuthorAddress + "> 1767225600 +0300\n"
                + "committer Other One <" + CommitterAddress + "> 1767229200 +0300\n"
                + "\nSubject line\n\nBody line\n");

            Assert.Equal("Scratch Dev", info.AuthorName);
            Assert.Equal(AuthorAddress, info.AuthorEmail);
            Assert.Equal("Other One", info.CommitterName);
            Assert.Equal(CommitterAddress, info.CommitterEmail);
            Assert.Equal("2026-01-01", info.Date);
            Assert.Equal("Subject line\n\nBody line\n", info.Message);
            Assert.Equal("", info.Further);
        }

        [Fact]
        public void TheDayIsTheAuthorsOwn_NotTheUtcDay()
        {
            CommitInfo info = Parse("tree 0123\nauthor A B <" + AuthorAddress + "> 1767225600 -0500\ncommitter A B <" + AuthorAddress + "> 1767225600 -0500\n\nx\n");

            Assert.Equal("2025-12-31", info.Date);
        }

        [Fact]
        public void ATagGivesItsTaggerAndItsMessage()
        {
            CommitInfo info = Parse("object 0123\ntype commit\ntag v1\ntagger Scratch Dev <" + AuthorAddress + "> 1767225600 +0000\n\nRelease notes\n");

            Assert.Equal("Scratch Dev", info.AuthorName);
            Assert.Equal(AuthorAddress, info.AuthorEmail);
            Assert.Equal("2026-01-01", info.Date);
            Assert.Equal("Release notes\n", info.Message);
            Assert.Equal("type commit\ntag v1\n", info.Further);
        }

        /// <summary>They stand by themselves: no line of a commit is passed over, but for those that only name another object.</summary>
        [Fact]
        public void ASignedCommitsSignatureLinesAreNotTheMessage()
        {
            CommitInfo info = Parse(
                "tree 0123\nauthor A B <" + AuthorAddress + "> 1767225600 +0000\ncommitter A B <" + AuthorAddress + "> 1767225600 +0000\n"
                + "gpgsig -----BEGIN PGP SIGNATURE-----\n \n iQEz\n -----END PGP SIGNATURE-----\n"
                + "\nThe subject\n");

            Assert.Equal("The subject\n", info.Message);
            Assert.Equal("gpgsig -----BEGIN PGP SIGNATURE-----\n \n iQEz\n -----END PGP SIGNATURE-----\n", info.Further);
        }

        /// <summary>
        /// Git is asked for things behind a console that nobody sees. Where it asked back there, for
        /// a name or a password of a remote, the scan would wait for good (round 171).
        /// </summary>
        [Fact]
        public void GitAsksForNoNameAndNoPasswordWhereNobodySeesIt()
        {
            using (var scratch = new ManyScriptsFolder("git-questions"))
            {
                GitRepository git = new SmallRepository(scratch.Path).Git;
                git.Run("config", "alias.may-ask", "!echo $GIT_TERMINAL_PROMPT");

                Assert.Equal("0", git.Run("may-ask").Trim());
            }
        }

        [Fact]
        public void AFolderOutsideAnyRepositoryHasNoRoot()
        {
            Assert.Null(GitRepository.FindRoot(System.IO.Path.GetPathRoot(System.IO.Path.GetTempPath())!));
        }
    }
}

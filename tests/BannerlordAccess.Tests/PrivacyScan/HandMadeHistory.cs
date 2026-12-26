using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// A small history that a test writes commit by commit, each with the parents, the minute and
    /// the signature that the test asks for. Git's own commands would set two of the three.
    /// </summary>
    internal sealed class HandMadeHistory
    {
        private readonly SmallRepository _repository;

        public HandMadeHistory(string folder)
        {
            _repository = new SmallRepository(folder);
        }

        public GitRepository Git => _repository.Git;

        /// <summary>The branch's last commit; the files of the working folder are not written.</summary>
        public string Tip { get; private set; } = string.Empty;

        /// <summary>One more commit, with these files and no others. What comes back is its id.</summary>
        public string Commit(string who, int minute, string message, string[] parents, params (string File, string Text)[] files)
        {
            return Commit(who, who, minute, message, parents, files);
        }

        /// <summary>One more commit that one signed as its author and another as its committer.</summary>
        public string Commit(string author, string committer, int minute, string message, string[] parents, (string File, string Text)[] files)
        {
            string Signed(string who) => who + " <" + who + "@example.com> " + (1700000000 + minute * 60) + " +0200";
            Tip = _repository.AsideSignedBy(Signed(author), Signed(committer), message, parents, files);
            _repository.Stand("refs/heads/main", Tip);
            return Tip;
        }

        /// <summary>Writes a file into git's own folder, where the plan of a scrub lies.</summary>
        public void WriteInfo(string file, string text) => _repository.Write(".git/info/" + file, text);
    }
}

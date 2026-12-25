using System.IO;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Repository;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A small git repository that a test makes in a folder of its own, for a script or a scan
    /// that reads one. Its commits carry a name and an address that are nobody's, nothing is
    /// signed with a key, and a file is stored as it was written, whatever this machine's own
    /// git settings say.
    /// </summary>
    internal sealed class SmallRepository
    {
        /// <summary>The address on a commit where a test asks for no other: one that GitHub gives out for nobody's mail.</summary>
        internal const string NobodysAddress = "scratch@users.noreply.github.com";

        public SmallRepository(string folder, string address = NobodysAddress)
        {
            Folder = folder;
            Directory.CreateDirectory(folder);
            Git = new GitRepository(folder);
            Git.Run("init", "-q", "-b", "main");
            Git.Run("config", "user.name", "Scratch Dev");
            Git.Run("config", "user.email", address);
            Git.Run("config", "commit.gpgsign", "false");
            Git.Run("config", "tag.gpgsign", "false");
            Git.Run("config", "core.autocrlf", "false");
        }

        public string Folder { get; }

        public GitRepository Git { get; }

        /// <summary>Writes a file of the working folder, named from its root with forward slashes, and makes the folders on the way.</summary>
        public void Write(string file, string text)
        {
            string path = RepositoryTree.FullPath(Folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        /// <summary>
        /// One more commit of everything in the working folder, after these files were written; a
        /// text of null deletes its file. What comes back is the commit's short name.
        /// </summary>
        public string Commit(string subject, params (string File, string? Text)[] files)
        {
            foreach ((string file, string? text) in files)
            {
                if (text != null)
                {
                    Write(file, text);
                }
                else
                {
                    File.Delete(RepositoryTree.FullPath(Folder, file));
                }
            }

            Git.Run("add", "-A");
            Git.Run("commit", "-q", "-m", subject);
            return Git.Run("rev-parse", "--short", "HEAD").Trim();
        }
    }
}

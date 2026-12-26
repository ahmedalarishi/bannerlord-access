using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Repository;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A small git repository that a test makes in a folder of its own, for a script or a scan
    /// that reads one. Its commits carry a name and an address that are nobody's, nothing is
    /// signed with a key, and a file is stored as it was written, whatever this machine's own
    /// git settings say. Starting a program is the slow part on Windows. So the few files of a
    /// repository that holds nothing yet are written here by hand, and git is started only for
    /// what comes after.
    /// </summary>
    internal sealed class SmallRepository
    {
        /// <summary>The address on a commit where a test asks for no other: one that GitHub gives out for nobody's mail.</summary>
        internal const string NobodysAddress = "scratch@users.noreply.github.com";

        public SmallRepository(string folder, string address = NobodysAddress)
        {
            Folder = folder;
            Git = new GitRepository(folder);
            WriteEmpty(
                Path.Combine(folder, ".git"),
                "\tbare = false\n\tlogallrefupdates = true\n\tautocrlf = false\n"
                    + "[user]\n\tname = Scratch Dev\n\temail = " + address + "\n[commit]\n\tgpgsign = false\n[tag]\n\tgpgsign = false\n");
        }

        /// <summary>A repository to push to, as a remote is one: it holds nothing yet and has no working folder. What comes back is the folder.</summary>
        public static string Remote(string folder)
        {
            WriteEmpty(folder, "\tbare = true\n");
            return folder;
        }

        /// <summary>
        /// What "git init" writes on Windows, without its samples of hooks: a branch "main" that has
        /// no commit yet, and git's own settings. More of them may follow in the same section. One
        /// is not git's own: it keeps git from starting one more program after every commit and
        /// every push, which looks whether the repository wants tidying up.
        /// </summary>
        private static void WriteEmpty(string gitFolder, string moreSettings)
        {
            Directory.CreateDirectory(Path.Combine(gitFolder, "objects"));
            Directory.CreateDirectory(Path.Combine(gitFolder, "refs", "heads"));
            File.WriteAllText(Path.Combine(gitFolder, "HEAD"), "ref: refs/heads/main\n");
            File.WriteAllText(
                Path.Combine(gitFolder, "config"),
                "[maintenance]\n\tauto = false\n[core]\n\trepositoryformatversion = 0\n\tfilemode = false\n\tsymlinks = false\n\tignorecase = true\n" + moreSettings);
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

            // Git answers with "[main 1a2b3c4] the subject", so it need not be asked for the name again.
            string answer = Git.Run("commit", "-m", subject);
            Match named = Regex.Match(answer, @"^\[[^\]]* ([0-9a-f]{4,40})\]");
            return named.Success ? named.Groups[1].Value : throw new GitException("git named no commit in its answer: " + answer);
        }
    }
}

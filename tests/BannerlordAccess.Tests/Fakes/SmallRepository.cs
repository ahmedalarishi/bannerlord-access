using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Repository;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A small git repository that a test makes in a folder of its own, for a script or a scan
    /// that reads one. Its commits carry a name and an address that are nobody's, nothing is
    /// signed with a key, and a file is stored as it was written, whatever this machine's own
    /// git settings say. Starting a program is the slow part on Windows. So the repository, its
    /// commits, and what a push would bring to a remote are written by hand here, in the forms
    /// in which git stores them, and a test starts git only for what it asks of git.
    /// </summary>
    internal sealed class SmallRepository
    {
        /// <summary>The address on a commit where a test asks for no other: one that GitHub gives out for nobody's mail.</summary>
        internal const string NobodysAddress = "scratch@users.noreply.github.com";

        private const string Head = "HEAD";
        private const string ReferenceMark = "ref: ";

        private readonly string _gitFolder;
        private readonly string _signature;
        private int _commits;

        public SmallRepository(string folder, string address = NobodysAddress)
        {
            const string name = "Scratch Dev";
            Folder = folder;
            Git = new GitRepository(folder);
            _gitFolder = Path.Combine(folder, ".git");
            _signature = name + " <" + address + "> ";

            // Git would begin a record of where each branch stood at the first push, and a test looks at what a script leaves behind.
            WriteEmpty(
                _gitFolder,
                "\tbare = false\n\tlogallrefupdates = false\n\tautocrlf = false\n"
                    + "[user]\n\tname = " + name + "\n\temail = " + address + "\n[commit]\n\tgpgsign = false\n[tag]\n\tgpgsign = false\n");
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
        /// every push, which looks whether the repository wants tidying up. The folders for the
        /// objects and for the branches hold a file each that says nothing to git: empty folders
        /// can be cleared out of the temp folder, and without these two git sees no repository.
        /// Git passes over a branch's file that ends so, and only wants it to read like one.
        /// </summary>
        private static void WriteEmpty(string gitFolder, string moreSettings)
        {
            Directory.CreateDirectory(Path.Combine(gitFolder, "objects", "info"));
            File.WriteAllText(Path.Combine(gitFolder, "objects", "info", "alternates"), string.Empty);
            Directory.CreateDirectory(Path.Combine(gitFolder, "refs", "heads"));
            File.WriteAllText(Path.Combine(gitFolder, "refs", "heads", "nobody.lock"), ReferenceMark + "refs/heads/main\n");
            File.WriteAllText(Path.Combine(gitFolder, Head), ReferenceMark + "refs/heads/main\n");
            File.WriteAllText(
                Path.Combine(gitFolder, "config"),
                "[maintenance]\n\tauto = false\n[core]\n\trepositoryformatversion = 0\n\tfilemode = false\n\tsymlinks = false\n\tignorecase = true\n" + moreSettings);
        }

        public string Folder { get; }

        public GitRepository Git { get; }

        /// <summary>Adds to the repository's own settings, in the form in which git keeps them.</summary>
        public void Set(string settings) => File.AppendAllText(Path.Combine(_gitFolder, "config"), settings);

        /// <summary>Writes a file of the working folder, named from its root with forward slashes, and makes the folders on the way.</summary>
        public void Write(string file, string text)
        {
            string path = RepositoryTree.FullPath(Folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        /// <summary>
        /// One more commit of everything in the working folder, after these files were written; a
        /// text of null deletes its file. No file is passed over, whatever a .gitignore says. What
        /// comes back is the commit's short name.
        /// </summary>
        public string Commit(string message, params (string File, string? Text)[] files)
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

            List<(string File, string Id)> all = Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories)
                .Where(path => !path.StartsWith(_gitFolder + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                .Select(path => (path.Substring(Folder.Length + 1).Replace(Path.DirectorySeparatorChar, '/'), Store("blob", File.ReadAllBytes(path))))
                .OrderBy(file => InGitsOrder(file.Item1), StringComparer.Ordinal)
                .ToList();
            WriteIndex(all);
            string? before = Id(Head);
            (string author, string committer) = NextSignatures();
            string id = StoreCommit(author, committer, message, before == null ? new string[0] : new[] { before }, new string[0], all);
            Stand(_gitFolder, CheckedOut, id);
            return GitRepository.Short(id);
        }

        /// <summary>
        /// A commit that no branch reaches: with these parents, with these lines more in its head,
        /// and with these files and no others. The working folder stays as it is. What comes back is
        /// the commit's whole name.
        /// </summary>
        public string Aside(string message, string[] parents, string[] moreInItsHead, params (string File, string Text)[] files)
        {
            (string author, string committer) = NextSignatures();
            return StoreCommit(author, committer, message, parents, moreInItsHead, Stored(files));
        }

        /// <summary>The same with two signatures of the test's own, each written as git keeps it: a name, an address and a time.</summary>
        public string AsideSignedBy(string author, string committer, string message, string[] parents, params (string File, string Text)[] files)
        {
            return StoreCommit(author, committer, message, parents, new string[0], Stored(files));
        }

        private IEnumerable<(string File, string Id)> Stored(IEnumerable<(string File, string Text)> files)
        {
            return files.Select(file => (file.File, Store("blob", Encoding.UTF8.GetBytes(file.Text))));
        }

        /// <summary>The whole name of what a branch or a tag stands at, or the commit that is checked out; null where there is none yet.</summary>
        public string? Id(string name)
        {
            string file = FileOf(_gitFolder, name == Head ? CheckedOut : name);
            if (File.Exists(file))
            {
                return File.ReadAllText(file).Trim();
            }

            return File.Exists(FileOf(_gitFolder, "packed-refs")) ? throw new InvalidOperationException("Git has packed the branches, and here each is read out of a file of its own.") : null;
        }

        /// <summary>Lets a branch, a tag, or what is remembered of a remote's branch stand at a commit.</summary>
        public void Stand(string name, string id) => Stand(_gitFolder, name, id);

        /// <summary>
        /// Brings to a remote what a push would bring there: all objects that are here, and these
        /// branches, each at its commit. Where the remote has a name here, git remembers under that
        /// name what it pushed to a branch, and so does this. A push to a bare address leaves nothing.
        /// </summary>
        public void Bring(string remote, string? name, params (string Name, string Id)[] branches)
        {
            string objects = Path.Combine(_gitFolder, "objects") + Path.DirectorySeparatorChar;
            foreach (string file in Directory.EnumerateFiles(objects, "*", SearchOption.AllDirectories))
            {
                string there = Path.Combine(remote, "objects", file.Substring(objects.Length));
                if (!File.Exists(there))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(there)!);
                    File.Copy(file, there);
                }
            }

            const string branchMark = "refs/heads/";
            foreach ((string branch, string id) in branches)
            {
                Stand(remote, branch, id);
                if (name != null && branch.StartsWith(branchMark, StringComparison.Ordinal))
                {
                    Stand("refs/remotes/" + name + "/" + branch.Substring(branchMark.Length), id);
                }
            }
        }

        /// <summary>The branch that is checked out, or HEAD itself where a commit is.</summary>
        private string CheckedOut
        {
            get
            {
                string head = File.ReadAllText(Path.Combine(_gitFolder, Head)).Trim();
                return head.StartsWith(ReferenceMark, StringComparison.Ordinal) ? head.Substring(ReferenceMark.Length) : Head;
            }
        }

        private static string FileOf(string gitFolder, string name) => RepositoryTree.FullPath(gitFolder, name);

        private static void Stand(string gitFolder, string name, string id)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FileOf(gitFolder, name))!);
            File.WriteAllText(FileOf(gitFolder, name), id + "\n");
        }

        private string Store(string type, byte[] content) => GitObjects.Write(_gitFolder, type, content);

        /// <summary>
        /// Every commit is a minute younger than the one before it, from one fixed day on. So the
        /// same commits have the same names in every run. The committer has a time and a zone of
        /// its own, so that one that is lost or exchanged shows.
        /// </summary>
        private (string Author, string Committer) NextSignatures()
        {
            long written = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero).AddMinutes(_commits++).ToUnixTimeSeconds();
            return (_signature + written + " +0530", _signature + (written + 20) + " -0200");
        }

        private string StoreCommit(
            string author, string committer, string message, IEnumerable<string> parents, IEnumerable<string> moreInItsHead, IEnumerable<(string File, string Id)> files)
        {
            var head = new List<string> { "tree " + StoreFolder(files) };
            head.AddRange(parents.Select(parent => "parent " + parent));
            head.Add("author " + author);
            head.Add("committer " + committer);
            head.AddRange(moreInItsHead);
            return Store("commit", GitObjects.SerializeCommit(new StoredCommit(head, Encoding.UTF8.GetBytes(message + "\n"))));
        }

        /// <summary>A folder with all that lies in it. Its lines stand in git's order, where a slash ends a folder's name.</summary>
        private string StoreFolder(IEnumerable<(string File, string Id)> files)
        {
            string FirstStep(string file) => file.Substring(0, file.IndexOf('/') + 1);
            return Store("tree", GitObjects.SerializeTree(files
                .GroupBy(file => FirstStep(file.File).Length > 0 ? FirstStep(file.File) : file.File)
                .OrderBy(group => InGitsOrder(group.Key), StringComparer.Ordinal)
                .Select(group => FirstStep(group.Key).Length > 0
                    ? new TreeEntry("40000", Encoding.UTF8.GetBytes(group.Key.TrimEnd('/')), StoreFolder(group.Select(file => (file.File.Substring(group.Key.Length), file.Id))))
                    : new TreeEntry("100644", Encoding.UTF8.GetBytes(group.Key), group.Single().Id))));
        }

        /// <summary>Git orders names by their bytes.</summary>
        private static string InGitsOrder(string name) => BitConverter.ToString(Encoding.UTF8.GetBytes(name));

        /// <summary>
        /// The list of the files that are checked out, as "git read-tree" writes it: each with its
        /// object, and with zeros for the file's size and times. Git looks these up at its next question.
        /// </summary>
        private void WriteIndex(IReadOnlyCollection<(string File, string Id)> files)
        {
            const int plainFile = 0x81A4; // the mode 100644, which is written in eights
            var index = new List<byte>(Encoding.ASCII.GetBytes("DIRC"));
            void Number(int number)
            {
                for (int shift = 24; shift >= 0; shift -= 8)
                {
                    index.Add((byte)(number >> shift));
                }
            }

            Number(2);
            Number(files.Count);
            foreach ((string file, string id) in files)
            {
                byte[] name = Encoding.UTF8.GetBytes(file);
                int start = index.Count;
                index.AddRange(new byte[24]);
                Number(plainFile);
                index.AddRange(new byte[12]);
                index.AddRange(Enumerable.Range(0, id.Length / 2).Select(at => Convert.ToByte(id.Substring(at * 2, 2), 16)));
                index.Add((byte)(name.Length >> 8));
                index.Add((byte)name.Length);
                index.AddRange(name);
                index.AddRange(new byte[8 - (index.Count - start) % 8]);
            }

            using (SHA1 sha = SHA1.Create())
            {
                index.AddRange(sha.ComputeHash(index.ToArray()));
            }

            File.WriteAllBytes(Path.Combine(_gitFolder, "index"), index.ToArray());
        }
    }
}

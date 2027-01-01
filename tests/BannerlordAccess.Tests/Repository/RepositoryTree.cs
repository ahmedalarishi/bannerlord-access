using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The files of the repository's working folder as the guards see them (round 113): one
    /// walk, and one list of the folders it passes over, so that no guard looks at a
    /// different repository than the others. Files are named from the root with forward
    /// slashes, as documents and git name them.
    /// </summary>
    internal static class RepositoryTree
    {
        private const string GitFolder = ".git";

        private static readonly Lazy<string> Asked = new Lazy<string>(() =>
            GitRepository.FindRoot(AppContext.BaseDirectory) ?? throw new InvalidOperationException("The tests are not running inside the repository."));

        /// <summary>
        /// The top folder of the repository that the tests run in. Git is asked for it once in a run,
        /// for all the classes that read a file of the repository: to ask is to start a program.
        /// </summary>
        public static string Root => Asked.Value;

        // Build output, and what an editor, a test run or a package restore leaves behind.
        // Each is a folder that git ignores here; a test holds the list against the ignore file.
        private static readonly string[] PassedOver = { "bin", "obj", "artifacts", "dist", ".vs", ".vscode", ".idea", "TestResults", "packages", GitFolder };

        private static readonly Lazy<IReadOnlyList<string>> Walked = new Lazy<IReadOnlyList<string>>(() => Walk(Root));

        private static readonly ConcurrentDictionary<string, Lazy<string>> Read = new ConcurrentDictionary<string, Lazy<string>>(StringComparer.Ordinal);

        /// <summary>
        /// The text of a file of the repository, named from its root. It is read once in a run, for
        /// all the guards that look at it: many of them go through the mod's whole source.
        /// </summary>
        public static string Text(string name) => Read.GetOrAdd(name, named => new Lazy<string>(() => File.ReadAllText(FullPath(Root, named)))).Value;

        /// <summary>
        /// Every file under the root, in order, outside the folders that hold nothing of the project.
        /// The repository itself is walked once in a run.
        /// </summary>
        public static IReadOnlyList<string> Files(string root) => root == Root ? Walked.Value : Walk(root);

        private static IReadOnlyList<string> Walk(string root)
        {
            string trimmed = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var found = new List<string>();
            Collect(trimmed, trimmed, found);
            found.Sort(StringComparer.Ordinal);
            return found;
        }

        /// <summary>Those of the files whose name ends with an ending such as ".md", whatever the case of its letters.</summary>
        public static IReadOnlyList<string> Files(string root, string ending)
        {
            return Files(root).Where(name => name.EndsWith(ending, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        /// <summary>The folder of the mod's own source, named from the root.</summary>
        public const string ModSource = "src/BannerlordAccess/";

        /// <summary>
        /// The places of the mod's source that need the running game: the adapters over it, the
        /// hooks into it, and the start, which makes the game's side. All the rest works without
        /// it, ModRoot too, so that a test can run it.
        /// </summary>
        private static readonly string[] NeedingTheGame =
        {
            ModSource + "Abstractions/Adapters/", ModSource + "Hooks/", ModSource + "SubModule.cs",
        };

        /// <summary>Whether a file, named from the root, is of the code that needs the running game.</summary>
        public static bool NeedsTheGame(string name) => NeedingTheGame.Any(place => name.StartsWith(place, StringComparison.Ordinal));

        /// <summary>
        /// The mod's own source files, which the guards over its code read (round 132). A reading
        /// that finds next to nothing fails here, so that no guard passes on an empty list.
        /// </summary>
        public static List<string> ModSourceFiles(string root)
        {
            List<string> files = Files(root, ".cs").Where(name => name.StartsWith(ModSource, StringComparison.Ordinal)).ToList();

            // 234 were counted when round 132 had moved the types; a floor well under that
            // still fails a reading that finds next to nothing.
            Xunit.Assert.True(files.Count >= 200, $"Only {files.Count} source files of the mod were found.");
            return files;
        }

        /// <summary>The path on this system of a file or folder that is named from the root with forward slashes.</summary>
        public static string FullPath(string root, string name)
        {
            return Path.Combine(root, name.Replace('/', Path.DirectorySeparatorChar));
        }

        /// <summary>
        /// The folders the walk passes over that an ignore file of git does not name as a
        /// folder to ignore. The folder of git itself is left out: git never lists it.
        /// </summary>
        public static IReadOnlyList<string> PassedOverButNotIgnored(string ignoreFile)
        {
            var ignored = new HashSet<string>(
                ignoreFile.Replace("\r\n", "\n").Split('\n').Select(line => line.Trim()).Where(line => line.EndsWith("/", StringComparison.Ordinal)).Select(line => line.TrimEnd('/')),
                StringComparer.Ordinal);
            return PassedOver.Where(folder => folder != GitFolder && !ignored.Contains(folder)).ToList();
        }

        private static void Collect(string root, string folder, List<string> found)
        {
            foreach (string file in Directory.GetFiles(folder))
            {
                found.Add(file.Substring(root.Length + 1).Replace(Path.DirectorySeparatorChar, '/'));
            }

            foreach (string sub in Directory.GetDirectories(folder))
            {
                if (!PassedOver.Contains(Path.GetFileName(sub)) && !IsAWorktree(sub))
                {
                    Collect(root, sub, found);
                }
            }
        }

        /// <summary>
        /// Whether a folder is a worktree of git's, such as an agent's (round 152): its ".git" is
        /// a file that points back to the repository, and git does not look into it.
        /// </summary>
        private static bool IsAWorktree(string folder) => File.Exists(Path.Combine(folder, GitFolder));
    }
}

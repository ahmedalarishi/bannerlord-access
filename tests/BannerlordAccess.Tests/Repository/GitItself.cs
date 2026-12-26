using System;
using System.IO;
using System.Linq;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// Where the tests and their scripts look for git (round 171). Git for Windows puts a small
    /// program into the list of the folders that Windows looks in. It lies in the folder "cmd" and
    /// starts git itself, so each question to git is two programs. With git's own folder in front,
    /// as Git Bash has it, a question is one.
    /// </summary>
    internal static class GitItself
    {
        /// <summary>Where git itself lies beside the folder "cmd", for each kind of processor.</summary>
        private static readonly string[] Kinds = { "mingw64", "clangarm64", "mingw32" };

        /// <summary>
        /// The list of the folders, with git's own in front of it where the first git in the list is
        /// the small program. Any other git, and a list without one, stay as they are.
        /// </summary>
        public static string InFrontOf(string folders, Func<string, bool> isThere)
        {
            bool HasGit(string folder) => isThere(folder + @"\git.exe");
            string? found = folders.Split(Path.PathSeparator).Select(folder => folder.Trim('"')).FirstOrDefault(HasGit);
            string? itself = found == null
                ? null
                : Kinds.Select(kind => Path.GetFullPath(Path.Combine(found, "..", kind, "bin"))).FirstOrDefault(HasGit);
            return itself == null ? folders : itself + Path.PathSeparator + folders;
        }
    }
}

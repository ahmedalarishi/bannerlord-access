using System.IO;
using System.Text;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// A copy of one of the developers' scripts that build and test in a fresh clone, beside a
    /// stand-in for dotnet, so that a test builds nothing. Such a script starts every program
    /// through the module fresh_clone.py, which lies beside it. Beside the copy lies another one: it
    /// hands git on to the real module, and dotnet to a function of the test's. The script's runs
    /// are then threads of one Python, and can meet and wait for each other there.
    /// </summary>
    internal static class StandInForDotnet
    {
        /// <summary>
        /// The test's function follows below these lines: dotnet(words, folder) gives back what
        /// dotnet says there. By that it ends with 0 or with 1, as dotnet does: with 1 after an
        /// error, after a test that failed, and where the run of the tests broke off. Where it has to
        /// end in another way, the function gives back a pair, with the end behind the words. It
        /// has until(seen), which waits for something to be seen, for 40 seconds at the most, and
        /// says whether it was.
        /// </summary>
        private const string Module = @"import os, subprocess, time
from fresh_clone_itself import make_clone, refuse_what_is_there, remove_clones, run as start


def run(args, cwd=None):
    if args[0] != 'dotnet':
        return start(args, cwd)
    said = dotnet(args[1:], cwd)
    said, end = said if isinstance(said, tuple) else (said, int(any(word in said for word in ('error', 'Failed!', 'Aborted'))))
    return subprocess.CompletedProcess(args, end, said)


def until(seen):
    end = time.time() + 40
    while not seen() and time.time() < end:
        time.sleep(0.01)
    return seen()


";

        /// <summary>
        /// Follows below the test's function where another run has to be a moment faster: it takes
        /// the last of the clones' names for itself as soon as the script has found them all free.
        /// </summary>
        internal const string AnotherRunIsFaster = @"

def refuse_what_is_there(folders):
    os.makedirs(folders[-1])
    open(os.path.join(folders[-1], 'kept.txt'), 'w').close()
";

        /// <summary>Copies the script, named from the repository's root, to the same place under a scratch folder, and gives back the copy's path.</summary>
        internal static string Copy(string scratch, string script, string dotnet)
        {
            string copy = RepositoryTree.FullPath(scratch, script);
            string folder = Path.GetDirectoryName(copy)!;
            Directory.CreateDirectory(folder);
            File.Copy(RepositoryTree.FullPath(RepositoryTree.Root, script), copy);
            File.Copy(RepositoryTree.FullPath(RepositoryTree.Root, "tools/dev/fresh_clone.py"), Path.Combine(folder, "fresh_clone_itself.py"));
            File.WriteAllText(Path.Combine(folder, "fresh_clone.py"), Module + dotnet, new UTF8Encoding(false));
            return copy;
        }
    }
}

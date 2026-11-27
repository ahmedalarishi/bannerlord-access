using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;

namespace BannerlordAccess.PrivacyScan
{
    /// <summary>
    /// The command line of the privacy scan. It reads, reports, and changes nothing.
    ///
    /// Exit code 0: nothing open. 1: findings to decide on. 2: the scan could not run, or
    /// could not examine something (never to be read as "clean").
    /// </summary>
    public static class Program
    {
        /// <summary>Where the owner's private terms live: inside .git, so git can never commit them.</summary>
        public const string TermsFileName = "privacy-terms.txt";

        public const string AllowFilePath = "tools/privacy-allow.txt";

        public static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            try
            {
                return Run(args);
            }
            catch (GitException problem)
            {
                Console.Error.WriteLine("The scan could not run: " + problem.Message);
                return 2;
            }
            catch (FormatException problem)
            {
                Console.Error.WriteLine("The scan could not run: " + problem.Message);
                return 2;
            }
        }

        private static int Run(string[] args)
        {
            string folder = Directory.GetCurrentDirectory();
            string? termsFile = null;
            string? allowFile = null;
            string? reportFile = null;
            bool showValues = false;
            bool details = false;
            Severity failOn = Severity.Personal;
            var options = new ScanOptions();

            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                switch (argument)
                {
                    case "--repo":
                        folder = Next(args, ref i);
                        break;
                    case "--built":
                        options.BuiltPaths.Add(Next(args, ref i));
                        break;
                    case "--no-history":
                        options.History = false;
                        break;
                    case "--terms":
                        termsFile = Next(args, ref i);
                        break;
                    case "--allow":
                        allowFile = Next(args, ref i);
                        break;
                    case "--report":
                        reportFile = Next(args, ref i);
                        break;
                    case "--show-values":
                        showValues = true;
                        break;
                    case "--details":
                        details = true;
                        break;
                    case "--fail-on":
                        failOn = ParseSeverity(Next(args, ref i));
                        break;
                    case "--help":
                    case "-h":
                    case "/?":
                        Console.WriteLine(Usage);
                        return 0;
                    default:
                        throw new FormatException("Unknown option " + argument + ". Use --help for the list.");
                }
            }

            string? root = GitRepository.FindRoot(folder);
            if (root == null)
            {
                throw new GitException(folder + " is not inside a git repository.");
            }

            var repository = new GitRepository(root);
            options.RepositoryRoot = root;

            // The allow list travels with the repository; the private terms never do.
            allowFile = allowFile ?? Path.Combine(root, AllowFilePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(allowFile))
            {
                options.Allow = AllowList.Parse(File.ReadAllText(allowFile));
                options.AllowListName = AllowFilePath;
            }

            termsFile = termsFile ?? Path.Combine(repository.GitFolder(), "info", TermsFileName);
            IReadOnlyList<string> privateTerms = File.Exists(termsFile)
                ? IdentityTerms.ParseTermsFile(File.ReadAllText(termsFile))
                : new string[0];
            options.Terms = IdentityTerms.FromMachine(privateTerms, PublicNames(repository));

            ScanReport report = new RepositoryScan(options).Run();
            report.Notes.Insert(0, "Names searched for: this machine's account name, account folder and computer name; "
                + privateTerms.Count + " private term" + (privateTerms.Count == 1 ? "" : "s")
                + (File.Exists(termsFile) ? " from the local terms file" : " (no local terms file at .git/info/" + TermsFileName + ")") + ".");

            Console.Write(report.Render(showValues, details));
            if (reportFile != null)
            {
                File.WriteAllText(reportFile, report.Render(showValues, details: true), new UTF8Encoding(false));
                Console.WriteLine("The full list is in " + reportFile + ".");
            }

            if (report.Problems.Count > 0)
            {
                return 2;
            }

            return report.OpenCount(failOn) > 0 ? 1 : 0;
        }

        /// <summary>What the repository shows by design: its owners' logins and the name commits are signed with.</summary>
        private static IEnumerable<string> PublicNames(GitRepository repository)
        {
            var names = new List<string>();
            foreach (string remote in (repository.TryRun("remote") ?? "").Split('\n'))
            {
                string name = remote.Trim();
                if (name.Length == 0)
                {
                    continue;
                }

                string? owner = IdentityTerms.OwnerFromRemote(repository.TryRun("remote", "get-url", name) ?? "");
                if (owner != null)
                {
                    names.Add(owner);
                }
            }

            string? signedAs = repository.TryRun("config", "user.name");
            if (!string.IsNullOrWhiteSpace(signedAs))
            {
                names.Add(signedAs!.Trim());
            }

            return names;
        }

        private static string Next(string[] args, ref int index)
        {
            if (index + 1 >= args.Length)
            {
                throw new FormatException(args[index] + " needs a value.");
            }

            return args[++index];
        }

        private static Severity ParseSeverity(string text)
        {
            switch (text.ToLowerInvariant())
            {
                case "secret":
                    return Severity.Secret;
                case "identity":
                    return Severity.Identity;
                case "personal":
                    return Severity.Personal;
                case "review":
                    return Severity.Review;
                default:
                    throw new FormatException("--fail-on takes secret, identity, personal or review, not " + text + ".");
            }
        }

        private const string Usage =
@"Looks for private things in a git repository and changes nothing.

  --repo <folder>     the repository (default: the current folder's)
  --built <path>      also read built files there: programs, libraries, zip packages (repeatable)
  --no-history        only the files as they are now, not every version in the history
  --terms <file>      private terms to search for, one per line (default: .git/info/privacy-terms.txt)
  --allow <file>      accepted findings (default: tools/privacy-allow.txt)
  --details           line numbers and every file, not the short lists
  --report <file>     also write the detailed list to a file
  --show-values       show this machine's names in full (secrets are never shown in full)
  --fail-on <level>   secret, identity, personal (default) or review: what makes the exit code 1

Exit code 0: nothing open. 1: findings to decide on. 2: something could not be examined.";
    }
}

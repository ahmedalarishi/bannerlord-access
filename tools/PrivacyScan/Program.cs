using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.PrivacyScan.Scrub;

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

        /// <summary>What a scrub takes out; it names private things, so it lives inside .git as well.</summary>
        public const string ScrubPlanFileName = "privacy-scrub.txt";

        public static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            try
            {
                return Run(args, Console.Out);
            }
            catch (Exception problem) when (problem is GitException || problem is FormatException || problem is IOException)
            {
                Console.Error.WriteLine("The scan could not run: " + problem.Message);
                return 2;
            }
        }

        /// <summary>Does what the words of the command line ask for, and says it in the writer. What comes back is how the program ends.</summary>
        public static int Run(string[] args, TextWriter said)
        {
            if (args.Length > 0 && args[0] == "scrub")
            {
                return RunScrub(args, said);
            }

            string folder = Directory.GetCurrentDirectory();
            string? termsFile = null;
            string? allowFile = null;
            string? reportFile = null;
            bool showValues = false;
            bool details = false;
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
                    case "--push":
                        options.Push = Push.Parse(File.ReadAllText(Next(args, ref i)));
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
                    case "--help":
                    case "-h":
                    case "/?":
                        said.WriteLine(Usage);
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

            options.RepositoryRoot = root;
            return Scan(options, new GitRepository(root), said, termsFile, allowFile, showValues, details, reportFile);
        }

        /// <summary>
        /// Every scan goes through here, that of a scrub's copy too. The repository gives the private
        /// terms and the accepted list: the one that is scanned, or the one that the copy was made of.
        /// The report is written, and how the program ends is what the report says.
        /// </summary>
        private static int Scan(
            ScanOptions options,
            GitRepository repository,
            TextWriter said,
            string? termsFile = null,
            string? allowFile = null,
            bool showValues = false,
            bool details = false,
            string? reportFile = null)
        {
            // The allow list travels with the repository; the private terms never do.
            allowFile = allowFile ?? Path.Combine(repository.Root, AllowFilePath.Replace('/', Path.DirectorySeparatorChar));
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

            said.Write(report.Render(showValues, details));
            if (reportFile != null)
            {
                File.WriteAllText(reportFile, report.Render(showValues, details: true), new UTF8Encoding(false));
                said.WriteLine("The full list is in " + reportFile + ".");
            }

            return report.ExitCode;
        }

        /// <summary>
        /// "scrub --into FOLDER [--branch NAME] [--plan FILE] [--repo FOLDER]": a scrubbed copy
        /// of the repository in a new folder, proven against the original, then scanned.
        /// The original is only read.
        /// </summary>
        private static int RunScrub(string[] args, TextWriter said)
        {
            string folder = Directory.GetCurrentDirectory();
            string? into = null;
            string? branch = null;
            string? planFile = null;
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--repo":
                        folder = Next(args, ref i);
                        break;
                    case "--into":
                        into = Next(args, ref i);
                        break;
                    case "--branch":
                        branch = Next(args, ref i);
                        break;
                    case "--plan":
                        planFile = Next(args, ref i);
                        break;
                    default:
                        throw new FormatException("Unknown option " + args[i] + " for scrub.");
                }
            }

            string root = GitRepository.FindRoot(folder) ?? throw new GitException(folder + " is not inside a git repository.");
            var repository = new GitRepository(root);
            if (into == null)
            {
                throw new FormatException("scrub needs --into, the new folder for the copy.");
            }

            branch = branch ?? repository.Run("rev-parse", "--abbrev-ref", "HEAD").Trim();
            planFile = planFile ?? Path.Combine(repository.GitFolder(), "info", ScrubPlanFileName);
            if (!File.Exists(planFile))
            {
                throw new FormatException("There is no scrub plan at " + planFile + ".");
            }

            ScrubPlan plan = ScrubPlan.Parse(File.ReadAllText(planFile));
            string target = Path.GetFullPath(into);
            said.WriteLine("Scrubbing a copy of branch " + branch + " into " + target + ".");
            said.WriteLine("The plan: " + plan.ReplacementCount + " texts to replace, " + plan.RemovedPaths.Count + " files to remove, "
                + plan.ChecksumFiles.Count + " files of checksums to renew.");
            return EndOfScrub(ScrubCommand.Run(root, branch, target, plan), repository, said);
        }

        /// <summary>
        /// What a scrub did, and how the program ends after it: with 2 where the copy is not proven,
        /// and else as a scan of the copy does. Whoever started it goes by that.
        /// </summary>
        public static int EndOfScrub(ScrubResult result, GitRepository original, TextWriter said)
        {
            said.WriteLine("Rewritten: " + result.Outcome.Commits + " commits; " + result.Outcome.ChangedFileVersions
                + " file versions changed; " + result.Outcome.RemovedFileVersions + " file entries removed; "
                + result.Outcome.ChangedMessages + " commit messages and " + result.Outcome.ChangedSignatures + " signatures changed.");
            said.WriteLine("Carried over: " + result.Outcome.CarriedNames + " names of commits in the texts; "
                + result.Outcome.RenewedChecksumFiles + " versions of files of checksums.");
            if (result.Problems.Count > 0)
            {
                said.WriteLine("NOT PROVEN. The copy differs from the original in ways the plan does not explain:");
                foreach (string problem in result.Problems)
                {
                    said.WriteLine("- " + problem);
                }

                return 2;
            }

            said.WriteLine("Proven: every commit of the copy is its original with the plan applied and nothing else,"
                + " and none of the plan's texts is left anywhere in it.");
            said.WriteLine();
            return Scan(new ScanOptions { RepositoryRoot = result.Folder }, original, said);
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

        private const string Usage =
@"Looks for private things in a git repository and changes nothing.

  --repo <folder>     the repository (default: the current folder's)
  --built <path>      also read built files there: programs, libraries, zip packages (repeatable)
  --no-history        only the files as they are now, not every version in the history
  --push <file>       only what a push sends, as the hook before it tells it in that file (tools/hooks/pre-push)
  --terms <file>      private terms to search for, one per line (default: .git/info/privacy-terms.txt)
  --allow <file>      accepted findings (default: tools/privacy-allow.txt)
  --details           line numbers and every file, not the short lists
  --report <file>     also write the detailed list to a file
  --show-values       show this machine's names in full (secrets are never shown in full)

Exit code 0: nothing open, in any class. 1: findings to decide on. 2: something could not be examined.";
    }
}

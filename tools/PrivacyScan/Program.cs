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
            if (args.Length > 0 && args[0] == "scrub")
            {
                return RunScrub(args);
            }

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
                    case "--unpushed":
                        options.OnlyUnpushed = true;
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

        /// <summary>
        /// "scrub --into FOLDER [--branch NAME] [--plan FILE] [--repo FOLDER]": a scrubbed copy
        /// of the repository in a new folder, proven against the original, then scanned.
        /// The original is only read.
        /// </summary>
        private static int RunScrub(string[] args)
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
            Console.WriteLine("Scrubbing a copy of branch " + branch + " into " + target + ".");
            Console.WriteLine("The plan: " + plan.ReplacementCount + " texts to replace, " + plan.RemovedPaths.Count + " files to remove.");

            ScrubResult result = ScrubCommand.Run(root, branch, target, plan);
            Console.WriteLine("Rewritten: " + result.Outcome.Commits + " commits; " + result.Outcome.ChangedFileVersions
                + " file versions changed; " + result.Outcome.RemovedFileVersions + " file entries removed; "
                + result.Outcome.ChangedMessages + " commit messages changed.");
            if (result.Problems.Count > 0)
            {
                Console.WriteLine("NOT PROVEN. The copy differs from the original in ways the plan does not explain:");
                foreach (string problem in result.Problems)
                {
                    Console.WriteLine("- " + problem);
                }

                return 2;
            }

            Console.WriteLine("Proven: every commit of the copy is its original with the plan applied and nothing else,"
                + " and none of the plan's texts is left anywhere in it.");
            Console.WriteLine();

            // What a scan of the copy still finds, with the same names and the same accepted list.
            var options = new ScanOptions { RepositoryRoot = target };
            string allowFile = Path.Combine(root, AllowFilePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(allowFile))
            {
                options.Allow = AllowList.Parse(File.ReadAllText(allowFile));
                options.AllowListName = AllowFilePath;
            }

            string termsFile = Path.Combine(repository.GitFolder(), "info", TermsFileName);
            IReadOnlyList<string> privateTerms = File.Exists(termsFile)
                ? IdentityTerms.ParseTermsFile(File.ReadAllText(termsFile))
                : new string[0];
            options.Terms = IdentityTerms.FromMachine(privateTerms, PublicNames(repository));
            ScanReport report = new RepositoryScan(options).Run();
            Console.Write(report.Render(showValues: false, details: false));
            return report.Problems.Count > 0 ? 2 : report.OpenCount(Severity.Personal) > 0 ? 1 : 0;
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
  --unpushed          only what a push would send: the commits no remote has yet (the scan before a push)
  --terms <file>      private terms to search for, one per line (default: .git/info/privacy-terms.txt)
  --allow <file>      accepted findings (default: tools/privacy-allow.txt)
  --details           line numbers and every file, not the short lists
  --report <file>     also write the detailed list to a file
  --show-values       show this machine's names in full (secrets are never shown in full)
  --fail-on <level>   secret, identity, personal (default) or review: what makes the exit code 1

Exit code 0: nothing open. 1: findings to decide on. 2: something could not be examined.";
    }
}

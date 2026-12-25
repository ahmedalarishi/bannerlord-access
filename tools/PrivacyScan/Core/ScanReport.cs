using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace BannerlordAccess.PrivacyScan.Core
{
    /// <summary>Where a finding stands.</summary>
    public enum Place
    {
        /// <summary>A file in the working folder as it is now.</summary>
        WorkingTree,

        /// <summary>A version of a file somewhere in the history.</summary>
        History,

        /// <summary>The message of a commit or of a tag, and what else it says beside its signatures.</summary>
        CommitMessage,

        /// <summary>The name and address a commit is signed with.</summary>
        CommitSignature,

        /// <summary>The repository's own .git/config: local, but it can hold a token.</summary>
        LocalGitSettings,

        /// <summary>A built file: a program, a library, a debug file, a package.</summary>
        BuiltFile,
    }

    public sealed class Occurrence
    {
        public Occurrence(Place place, string path, int line = 0, string? version = null, string? commit = null, string? date = null)
        {
            Place = place;
            Path = path;
            Line = line;
            Version = version;
            Commit = commit;
            Date = date;
        }

        public Place Place { get; }

        /// <summary>The file, or the commit for a message or a signature.</summary>
        public string Path { get; }

        /// <summary>1 is the first line; 0 where lines mean nothing (a binary file, a file's name).</summary>
        public int Line { get; }

        /// <summary>For the history: which version of the file (its object id).</summary>
        public string? Version { get; }

        /// <summary>The commit that brought this version in, or the commit itself for a message.</summary>
        public string? Commit { get; }

        public string? Date { get; }

        /// <summary>The allow list's reason when this place was accepted; null while it is open.</summary>
        public string? AcceptedBecause { get; set; }

        /// <summary>What an allow list's path entry is compared with.</summary>
        public string AllowPath
        {
            get
            {
                switch (Place)
                {
                    case Place.CommitMessage:
                    case Place.CommitSignature:
                        return "commit:" + Path;
                    case Place.BuiltFile:
                        return "built:" + Path;
                    case Place.LocalGitSettings:
                        return "git-settings";
                    default:
                        return Path;
                }
            }
        }
    }

    /// <summary>One private thing (a rule and a value) with every place it stands.</summary>
    public sealed class Finding
    {
        public Finding(Rule rule, string value)
        {
            Rule = rule;
            Value = value;
            Fingerprint = Core.Fingerprint.Of(rule.Id, value);
        }

        public Rule Rule { get; }

        public string Value { get; }

        public string Fingerprint { get; }

        public List<Occurrence> Occurrences { get; } = new List<Occurrence>();

        public IEnumerable<Occurrence> Open => Occurrences.Where(o => o.AcceptedBecause == null);

        public bool IsOpen => Open.Any();
    }

    /// <summary>A name and address commits carry, and how many.</summary>
    public sealed class Signature
    {
        public Signature(string role, string name, string email, int commits)
        {
            Role = role;
            Name = name;
            Email = email;
            Commits = commits;
        }

        public string Role { get; }

        public string Name { get; }

        public string Email { get; }

        public int Commits { get; }
    }

    public sealed class ScanStats
    {
        public int TreeFiles { get; set; }

        public int UncommittedFiles { get; set; }

        public int Commits { get; set; }

        public int FileVersions { get; set; }

        public int BuiltFiles { get; set; }

        public bool HistoryScanned { get; set; }

        public bool GitSettingsScanned { get; set; }

        /// <summary>The remote, by its name here, where only what a push to it sends was read; null for a scan of the repository.</summary>
        public string? PushedTo { get; set; }
    }

    /// <summary>Everything a scan found, grouped so that one private thing is one entry.</summary>
    public sealed class ScanReport
    {
        private const int NamesShown = 6;

        private readonly Dictionary<string, Finding> _findings = new Dictionary<string, Finding>(StringComparer.Ordinal);

        public ScanReport(string repositoryName)
        {
            RepositoryName = repositoryName;
        }

        public string RepositoryName { get; }

        public ScanStats Stats { get; } = new ScanStats();

        public List<Signature> Signatures { get; } = new List<Signature>();

        /// <summary>Things the scan could not examine. A scan with problems is not a clean scan.</summary>
        public List<string> Problems { get; } = new List<string>();

        public List<string> Notes { get; } = new List<string>();

        public string? AllowListName { get; set; }

        public IReadOnlyList<Finding> Findings => _findings.Values
            .OrderBy(f => (int)f.Rule.Severity)
            .ThenBy(f => f.Rule.Id, StringComparer.Ordinal)
            .ThenBy(f => f.Value, StringComparer.Ordinal)
            .ToList();

        public void Add(Rule rule, string value, Occurrence occurrence)
        {
            string key = rule.Id + "\n" + value;
            if (!_findings.TryGetValue(key, out Finding? finding))
            {
                finding = new Finding(rule, value);
                _findings.Add(key, finding);
            }

            finding.Occurrences.Add(occurrence);
        }

        public void Apply(AllowList allow)
        {
            foreach (Finding finding in _findings.Values)
            {
                foreach (Occurrence occurrence in finding.Occurrences)
                {
                    occurrence.AcceptedBecause = allow.ReasonFor(finding.Rule.Id, finding.Fingerprint, occurrence.AllowPath);
                }
            }
        }

        /// <summary>Open findings at this severity or more serious. Public names never count.</summary>
        public int OpenCount(Severity leastSerious)
        {
            return _findings.Values.Count(f => f.IsOpen && f.Rule.Severity <= leastSerious && f.Rule.Severity != Severity.Public);
        }

        /// <summary>
        /// How the scan ends, for whoever goes by that alone: 0 where nothing is open, in any
        /// class, 1 where there are findings to decide on, 2 where something could not be
        /// examined. The report's last line says the same (round 171).
        /// </summary>
        public int ExitCode => Problems.Count > 0 ? 2 : OpenCount(Severity.Review) > 0 ? 1 : 0;

        /// <param name="showValues">
        /// Shows this machine's names in full. Secrets are never shown in full, whatever is asked.
        /// </param>
        /// <param name="details">Adds the line numbers and every history file.</param>
        public string Render(bool showValues, bool details)
        {
            var text = new StringBuilder();
            text.AppendLine("Privacy scan of \"" + RepositoryName + "\"");
            text.AppendLine();
            text.AppendLine("Looked at:");
            if (Stats.PushedTo != null)
            {
                text.AppendLine("- " + Count(Stats.FileVersions, "file version") + " and " + Count(Stats.Commits, "commit")
                    + " that the push to " + Stats.PushedTo + " sends, with their messages and signatures.");
            }
            else
            {
                text.AppendLine("- " + Count(Stats.TreeFiles, "file") + " in the working folder ("
                    + Stats.UncommittedFiles.ToString("N0", CultureInfo.InvariantCulture) + " not committed yet).");
                if (Stats.HistoryScanned)
                {
                    text.AppendLine("- " + Count(Stats.FileVersions, "file version") + " and " + Count(Stats.Commits, "commit")
                        + " in the history, with their messages and signatures.");
                }
            }

            if (Stats.GitSettingsScanned)
            {
                text.AppendLine("- The repository's local git settings.");
            }

            if (Stats.BuiltFiles > 0)
            {
                text.AppendLine("- " + Count(Stats.BuiltFiles, "built file") + ".");
            }

            text.AppendLine();
            RenderSection(text, Severity.Secret, "Secrets (tokens, keys, passwords)", showValues, details);
            RenderSection(text, Severity.Identity, "This machine's own names", showValues, details);
            RenderSection(text, Severity.Personal, "Personal data", showValues, details);
            RenderSection(text, Severity.Review, "Worth a look (one machine's folders and addresses)", showValues, details);
            RenderSection(text, Severity.Public, "Public by design (counted, never a failure)", showValues, details);

            if (Signatures.Count > 0)
            {
                text.AppendLine("Commit signatures:");
                foreach (Signature signature in Signatures.OrderByDescending(s => s.Commits))
                {
                    bool noReply = RuleCatalog.IsNoReply(signature.Email);
                    string email = noReply || showValues ? signature.Email : MaskEmail(signature.Email);
                    text.AppendLine("- " + signature.Role + " of " + Count(signature.Commits, "commit") + ": "
                        + signature.Name + " <" + email + ">"
                        + (noReply ? " (a no-reply address, public by design)." : " (a real address: it becomes public with the commits)."));
                }

                text.AppendLine();
            }

            int accepted = _findings.Values.Count(f => !f.IsOpen);
            int partly = _findings.Values.Count(f => f.IsOpen && f.Occurrences.Any(o => o.AcceptedBecause != null));
            if (accepted > 0 || partly > 0)
            {
                text.AppendLine("Accepted earlier" + (AllowListName == null ? "" : " (" + AllowListName + ")") + ": "
                    + Count(accepted, "finding") + (partly > 0 ? ", and some places of " + partly + " more" : "") + ".");
            }

            foreach (string note in Notes)
            {
                text.AppendLine("Note: " + note);
            }

            foreach (string problem in Problems)
            {
                text.AppendLine("PROBLEM: " + problem);
            }

            text.AppendLine();
            if (ExitCode == 0)
            {
                text.AppendLine("Result: nothing open.");
            }
            else
            {
                text.AppendLine("Result: " + Count(OpenOf(Severity.Secret), "secret")
                    + ", " + Count(OpenOf(Severity.Identity), "of this machine's names", plural: "of this machine's names")
                    + ", " + Count(OpenOf(Severity.Personal), "personal finding")
                    + ", " + Count(OpenOf(Severity.Review), "thing") + " worth a look"
                    + (Problems.Count > 0 ? ", " + Count(Problems.Count, "problem") : "") + ".");
            }

            return text.ToString();
        }

        private int OpenOf(Severity severity) => _findings.Values.Count(f => f.IsOpen && f.Rule.Severity == severity);

        private void RenderSection(StringBuilder text, Severity severity, string heading, bool showValues, bool details)
        {
            List<Finding> open = Findings.Where(f => f.Rule.Severity == severity && f.IsOpen).ToList();
            if (open.Count == 0)
            {
                text.AppendLine(heading + ": nothing found.");
                text.AppendLine();
                return;
            }

            text.AppendLine(heading + ": " + Count(open.Count, "finding") + ".");
            int number = 0;
            foreach (Finding finding in open)
            {
                number++;
                text.AppendLine(number + ". " + Capitalize(finding.Rule.Title) + ": " + Display(finding, showValues)
                    + "  [" + finding.Rule.Id + " " + finding.Fingerprint + "]");
                RenderPlaces(text, finding, details);
            }

            text.AppendLine();
        }

        private static void RenderPlaces(StringBuilder text, Finding finding, bool details)
        {
            List<Occurrence> open = finding.Open.ToList();

            List<IGrouping<string, Occurrence>> now = open
                .Where(o => o.Place == Place.WorkingTree)
                .GroupBy(o => o.Path, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (now.Count > 0)
            {
                text.AppendLine("   Now in " + Count(now.Count, "file") + ": "
                    + Shorten(now.Select(g => DescribeFile(g, details)), details) + ".");
            }

            var nowPaths = new HashSet<string>(now.Select(g => g.Key), StringComparer.OrdinalIgnoreCase);
            List<Occurrence> history = open.Where(o => o.Place == Place.History).ToList();
            List<IGrouping<string, Occurrence>> gone = history
                .Where(o => !nowPaths.Contains(o.Path))
                .GroupBy(o => o.Path, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (gone.Count > 0)
            {
                text.AppendLine("   Only in the history (gone from the file, or the file is gone): "
                    + Shorten(gone.Select(g => g.Key + " (" + Count(Versions(g), "version") + ")"), details) + ".");
            }

            if (history.Count > 0)
            {
                Occurrence first = history
                    .OrderBy(o => o.Date ?? "9999", StringComparer.Ordinal)
                    .First();
                text.AppendLine("   In the history: " + Count(Versions(history), "file version")
                    + (first.Commit == null ? "" : ", first in " + first.Commit + (first.Date == null ? "" : " (" + first.Date + ")"))
                    + ".");
            }

            List<Occurrence> messages = open.Where(o => o.Place == Place.CommitMessage).ToList();
            if (messages.Count > 0)
            {
                text.AppendLine("   In " + Count(messages.Select(o => o.Path).Distinct().Count(), "commit message") + ": "
                    + Shorten(messages.Select(o => o.Path).Distinct(), details) + ".");
            }

            List<Occurrence> signatures = open.Where(o => o.Place == Place.CommitSignature).ToList();
            if (signatures.Count > 0)
            {
                text.AppendLine("   In the signature of " + Count(signatures.Select(o => o.Path).Distinct().Count(), "commit") + ".");
            }

            if (open.Any(o => o.Place == Place.LocalGitSettings))
            {
                text.AppendLine("   In the repository's local git settings (.git/config; never pushed, still a stored copy).");
            }

            List<string> built = open.Where(o => o.Place == Place.BuiltFile).Select(o => o.Path).Distinct().ToList();
            if (built.Count > 0)
            {
                text.AppendLine("   In " + Count(built.Count, "built file") + ": " + Shorten(built, details) + ".");
            }
        }

        private static int Versions(IEnumerable<Occurrence> occurrences)
        {
            return occurrences.Select(o => (o.Version ?? "") + "\n" + o.Path).Distinct().Count();
        }

        private static string DescribeFile(IGrouping<string, Occurrence> group, bool details)
        {
            List<int> lines = group.Select(o => o.Line).Where(l => l > 0).Distinct().OrderBy(l => l).ToList();
            if (lines.Count == 0)
            {
                return group.Key;
            }

            if (details)
            {
                return group.Key + " (line" + (lines.Count == 1 ? " " : "s ") + string.Join(", ", lines) + ")";
            }

            return group.Key + " (" + Count(lines.Count, "line") + ")";
        }

        private static string Shorten(IEnumerable<string> names, bool details)
        {
            List<string> all = names.ToList();
            if (details || all.Count <= NamesShown)
            {
                return string.Join(", ", all);
            }

            return string.Join(", ", all.Take(NamesShown)) + ", and " + (all.Count - NamesShown) + " more";
        }

        /// <summary>What the report prints for a finding's value.</summary>
        public static string Display(Finding finding, bool showValues)
        {
            string value = finding.Value;
            switch (finding.Rule.Severity)
            {
                case Severity.Secret:
                    // Never in full: a report is pasted, saved and read aloud.
                    return value.Length <= 8
                        ? "(hidden, " + value.Length + " characters)"
                        : value.Substring(0, 4) + "... (hidden, " + value.Length + " characters)";
                case Severity.Identity:
                    return showValues ? value : Mask(value);
                default:
                    return value;
            }
        }

        private static string Mask(string value)
        {
            return value.Length <= 2 ? "***" : value.Substring(0, 2) + "***";
        }

        private static string MaskEmail(string email)
        {
            int at = email.IndexOf('@');
            return at <= 0 ? Mask(email) : Mask(email.Substring(0, at)) + email.Substring(at);
        }

        private static string Capitalize(string text)
        {
            return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string Count(int number, string noun, string? plural = null)
        {
            string digits = number.ToString("N0", CultureInfo.InvariantCulture);
            return digits + " " + (number == 1 ? noun : plural ?? noun + "s");
        }
    }
}

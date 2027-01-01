using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BannerlordAccess.PrivacyScan.Core
{
    /// <summary>
    /// The names that are private on the machine the scan runs on: the Windows account, its
    /// folder, the computer's name, and whatever the owner listed in a local terms file.
    /// They are read when the scan runs and are never written into the repository, so the
    /// scanner itself gives nothing away.
    ///
    /// Public names are the opposite list: what the repository shows by design (the owner's
    /// login in its address, the name commits are signed with). Occurrences of those are
    /// counted and never treated as leaks, and a private name found INSIDE one
    /// is not reported.
    /// </summary>
    public sealed class IdentityTerms
    {
        /// <summary>Shorter names would match ordinary words everywhere.</summary>
        public const int MinimumTermLength = 3;

        private readonly string? _accountName;
        private readonly string? _profileFolder;
        private readonly string? _machineName;
        private readonly List<string> _privateTerms;
        private readonly List<string> _publicNames;

        public IdentityTerms(
            string? accountName,
            string? profileFolder,
            string? machineName,
            IEnumerable<string>? privateTerms = null,
            IEnumerable<string>? publicNames = null)
        {
            _accountName = Clean(accountName);
            _profileFolder = Clean(profileFolder);
            _machineName = Clean(machineName);
            _privateTerms = Distinct(privateTerms);
            _publicNames = Distinct(publicNames);
        }

        /// <summary>No names at all: only the rules that hold on every machine apply.</summary>
        public static IdentityTerms None { get; } = new IdentityTerms(null, null, null);

        /// <summary>This machine's own names, from the environment.</summary>
        public static IdentityTerms FromMachine(IEnumerable<string>? privateTerms, IEnumerable<string>? publicNames)
        {
            return new IdentityTerms(
                Environment.UserName,
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Environment.MachineName,
                privateTerms,
                publicNames);
        }

        public int PrivateTermCount => _privateTerms.Count;

        public IReadOnlyList<string> PublicNames => _publicNames;

        /// <summary>
        /// One term per line; a line starting with # is a comment. Terms shorter than
        /// <see cref="MinimumTermLength"/> are left out, since they would match everywhere.
        /// </summary>
        public static IReadOnlyList<string> ParseTermsFile(string text)
        {
            var terms = new List<string>();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length < MinimumTermLength || line[0] == '#')
                {
                    continue;
                }

                terms.Add(line);
            }

            return terms;
        }

        /// <summary>
        /// The owner's login in a hosting address: "https://host/owner/repo.git" and
        /// "git@host:owner/repo.git" both give "owner". Null when the address has no such shape.
        /// </summary>
        public static string? OwnerFromRemote(string remoteUrl)
        {
            Match match = Regex.Match(
                remoteUrl.Trim(),
                @"[:/](?<owner>[A-Za-z0-9][A-Za-z0-9\-]{0,38})/[A-Za-z0-9._\-]+?(?:\.git)?/?$",
                RegexOptions.CultureInvariant);
            return match.Success ? match.Groups["owner"].Value : null;
        }

        /// <summary>The rules for this machine's names, most specific first.</summary>
        public IReadOnlyList<Rule> ToRules()
        {
            var rules = new List<Rule>();

            if (_profileFolder != null)
            {
                string canonical = _profileFolder;
                rules.Add(new Rule(
                    "own-account-folder", "this machine's own account folder", Severity.Identity,
                    ProfileFolderPattern(_profileFolder),
                    ignoreCase: true,
                    hints: new[] { PartsOf(_profileFolder).Last() },
                    select: (match, line) => canonical,
                    minimumLength: ShortestProfileFolder(_profileFolder)));
            }

            // The bare account name is searched for only when it is a name of its own; an
            // account called "user" or "admin" is still caught inside its folder path above.
            if (_accountName != null
                && _accountName.Length > MinimumTermLength
                && !RuleCatalog.IsGenericAccount(_accountName))
            {
                rules.Add(Literal("own-account-name", "this machine's own account name", Severity.Identity, _accountName));
            }

            if (_machineName != null && _machineName.Length > MinimumTermLength)
            {
                rules.Add(Literal("own-computer-name", "this computer's name", Severity.Identity, _machineName));
            }

            foreach (string term in _privateTerms)
            {
                rules.Add(Literal("private-term", "a private term from the local terms file", Severity.Identity, term));
            }

            foreach (string name in _publicNames)
            {
                rules.Add(Literal("public-name", "the repository's own public name", Severity.Public, name));
            }

            return rules;
        }

        private static Rule Literal(string id, string title, Severity severity, string term)
        {
            string canonical = term.ToLowerInvariant();
            return new Rule(
                id, title, severity,
                Bounded(term),
                ignoreCase: true,
                hints: new[] { term },
                select: (match, line) => canonical,
                minimumLength: term.Length);
        }

        /// <summary>
        /// The account folder at its shortest: its parts with one separator between each two.
        /// The shell's spelling is as long: "/c/" stands where "C:\" stood.
        /// </summary>
        private static int ShortestProfileFolder(string folder)
        {
            string[] parts = PartsOf(folder);
            return parts.Sum(part => part.Length) + parts.Length - 1;
        }

        private static string[] PartsOf(string folder) => folder.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>The literal, not glued to more letters or digits where it starts or ends with one.</summary>
        private static string Bounded(string literal)
        {
            string pattern = Regex.Escape(literal);
            if (char.IsLetterOrDigit(literal[0]))
            {
                pattern = "(?<![A-Za-z0-9])" + pattern;
            }

            if (char.IsLetterOrDigit(literal[literal.Length - 1]))
            {
                pattern += "(?![A-Za-z0-9])";
            }

            return pattern;
        }

        /// <summary>
        /// The account folder however it is spelled: any number of slashes of either kind
        /// between its parts (program text doubles them), and the shell's "/c/..." form.
        /// </summary>
        private static string ProfileFolderPattern(string folder)
        {
            string[] parts = PartsOf(folder);
            string joined = string.Join(@"[\\/]+", parts.Select(Regex.Escape));
            string pattern = "(?<![A-Za-z0-9])" + joined + "(?![A-Za-z0-9])";

            if (parts.Length > 1 && parts[0].Length == 2 && parts[0][1] == ':' && char.IsLetter(parts[0][0]))
            {
                string shell = "/(?:mnt/)?" + Regex.Escape(parts[0].Substring(0, 1)) + "/"
                    + string.Join("/", parts.Skip(1).Select(Regex.Escape)) + "(?![A-Za-z0-9])";
                pattern = "(?:" + pattern + "|" + shell + ")";
            }

            return pattern;
        }

        private static string? Clean(string? value)
        {
            string? trimmed = value?.Trim();
            return string.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        private static List<string> Distinct(IEnumerable<string>? values)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<string>();
            foreach (string value in values ?? Enumerable.Empty<string>())
            {
                string trimmed = value.Trim();
                if (trimmed.Length >= MinimumTermLength && seen.Add(trimmed))
                {
                    result.Add(trimmed);
                }
            }

            return result;
        }
    }
}

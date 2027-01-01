using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace BannerlordAccess.PrivacyScan.Core
{
    /// <summary>A rule about a file's NAME: some files are private whatever they hold.</summary>
    public sealed class FileNameRule
    {
        private readonly Regex _regex;

        public FileNameRule(string id, string title, Severity severity, string pattern)
        {
            Rule = new Rule(id, title, severity, "$^");
            _regex = new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        }

        /// <summary>The rule a finding is filed under (it never matches text itself).</summary>
        public Rule Rule { get; }

        /// <param name="path">Repository path with forward slashes.</param>
        public bool Matches(string path) => _regex.IsMatch(path.Replace('\\', '/'));
    }

    /// <summary>
    /// The rules that hold on every machine: credentials by their published shapes, account
    /// folders, e-mail addresses, account numbers, and folders or addresses that belong to
    /// one machine. Rules about THIS machine's own names come from <see cref="IdentityTerms"/>,
    /// read when the scan runs, so no private name is ever written into this file.
    /// </summary>
    public static class RuleCatalog
    {
        /// <summary>Characters that end a path or an address when it is quoted in prose or code.</summary>
        private static readonly char[] Tail = { '.', ',', ';', ':', ')', ']', '}', '\'', '"', '`', '!', '\\', '/' };

        /// <summary>Account names that say nothing about anyone.</summary>
        private static readonly HashSet<string> GenericAccounts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Public", "Default", "All", "user", "users", "username", "user_name", "name", "yourname", "your_name",
            "you", "me", "someone", "somebody", "example", "test", "tester", "foo", "bar", "john", "jane", "alice",
            "bob", "admin", "administrator", "runner", "runneradmin", "vagrant", "ubuntu", "root", "home", "xxx",
            "abc", "player", "account", "profile", "shared", "guest",
        };

        /// <summary>First folders under a drive that every Windows machine has, or that only stand for "some folder".</summary>
        private static readonly HashSet<string> GenericRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Program", "Windows", "ProgramData", "Users", "Documents", "Temp", "tmp", "path", "folder", "dir",
            "directory", "foo", "bar", "some", "your", "example",
        };

        private static readonly HashSet<string> PublicAddresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "noreply@anthropic.com", "noreply@github.com", "git@github.com", "git@gitlab.com", "git@bitbucket.org",
        };

        /// <summary>Endings that make "name@2x.png" a file name, not an address.</summary>
        private static readonly HashSet<string> FileEndings = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "png", "jpg", "jpeg", "gif", "svg", "ico", "bmp", "dll", "exe", "pdb", "cs", "json", "xml", "txt", "md",
            "ps", "zip", "css", "js", "ts", "html",
        };

        private static readonly Regex PlaceholderSecret = new Regex(
            @"^(?:x+|\*+|\.+|pass(?:word)?|pwd|secret|token|key|changeme|redacted|hidden)$",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static IReadOnlyList<Rule> Standard { get; } = BuildStandard();

        public static IReadOnlyList<FileNameRule> FileNames { get; } = BuildFileNames();

        /// <summary>True for an account name that stands for "any account" (Public, username, runner).</summary>
        public static bool IsGenericAccount(string name) => GenericAccounts.Contains(name);

        private static IReadOnlyList<Rule> BuildStandard()
        {
            // Each rule's minimumLength is the length of the shortest line that can hold one of
            // its findings, worked out from its pattern and from what its filter lets through.
            // RuleLengthTests holds that shortest finding for every rule and requires it found:
            // a minimum set one too high fails there, because a shorter line is not examined.
            return new[]
            {
                // ---- Credentials, by the shapes their issuers publish ---------------------------
                new Rule(
                    "github-token", "a GitHub access token", Severity.Secret,
                    @"(?<![A-Za-z0-9_])(?:gh[pousr]_[A-Za-z0-9]{36,}|github_pat_[A-Za-z0-9_]{22,})",
                    hints: new[] { "ghp_", "gho_", "ghu_", "ghs_", "ghr_", "github_pat_" },
                    minimumLength: 33),
                new Rule(
                    "anthropic-key", "an Anthropic API key", Severity.Secret,
                    @"(?<![A-Za-z0-9_\-])sk-ant-[A-Za-z0-9_\-]{24,}",
                    hints: new[] { "sk-ant-" },
                    minimumLength: 31),
                new Rule(
                    "openai-key", "an OpenAI API key", Severity.Secret,
                    @"(?<![A-Za-z0-9_\-])sk-(?!ant-)(?:proj-|svcacct-|admin-)?[A-Za-z0-9_\-]{32,}",
                    hints: new[] { "sk-" },
                    minimumLength: 35),
                new Rule(
                    "aws-access-key", "an AWS access key id", Severity.Secret,
                    @"(?<![A-Za-z0-9])(?:AKIA|ASIA)[A-Z0-9]{16}(?![A-Za-z0-9])",
                    hints: new[] { "AKIA", "ASIA" },
                    minimumLength: 20),
                new Rule(
                    "google-api-key", "a Google API key", Severity.Secret,
                    @"(?<![A-Za-z0-9_\-])AIza[0-9A-Za-z_\-]{35}(?![A-Za-z0-9_\-])",
                    hints: new[] { "AIza" },
                    minimumLength: 39),
                new Rule(
                    "slack-token", "a Slack token", Severity.Secret,
                    @"(?<![A-Za-z0-9])xox[abeprs]-[A-Za-z0-9\-]{10,}",
                    hints: new[] { "xox" },
                    minimumLength: 15),
                new Rule(
                    "stripe-key", "a Stripe live key", Severity.Secret,
                    @"(?<![A-Za-z0-9])[rs]k_live_[A-Za-z0-9]{16,}",
                    hints: new[] { "k_live_" },
                    minimumLength: 24),
                new Rule(
                    "nuget-key", "a NuGet API key", Severity.Secret,
                    @"(?<![A-Za-z0-9])oy2[a-z0-9]{43}(?![A-Za-z0-9])",
                    hints: new[] { "oy2" },
                    minimumLength: 46),
                new Rule(
                    "private-key", "a private key block", Severity.Secret,
                    @"-----BEGIN (?:[A-Z0-9]+ )*PRIVATE KEY(?: BLOCK)?-----",
                    hints: new[] { "PRIVATE KEY" },
                    minimumLength: 27),
                new Rule(
                    "web-token", "a signed web token (JWT)", Severity.Secret,
                    @"(?<![A-Za-z0-9_\-])eyJ[A-Za-z0-9_\-]{8,}\.eyJ[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]{8,}",
                    hints: new[] { "eyJ" },
                    minimumLength: 32),
                new Rule(
                    "address-with-password", "a password inside a web address", Severity.Secret,
                    @"\b[a-z][a-z0-9+.\-]{1,15}://[^\s/:@'""<>]+:([^\s/@'""<>]+)@[A-Za-z0-9\[]",
                    ignoreCase: true,
                    hints: new[] { "://" },
                    select: SelectUrlPassword,
                    minimumLength: 10),
                new Rule(
                    "named-secret", "a value assigned to a name that says password, secret, token or key", Severity.Secret,
                    // In quotes (program text, JSON), or bare as settings files write it: KEY=value.
                    // A bare value followed by a dot or a bracket is program text calling something.
                    @"(?:password|passwd|secret|token|api_?key|access_?key|private_?key)[A-Za-z0-9_]{0,24}[""']?\s{0,4}(?:=>|[:=])\s{0,4}"
                    + @"(?:[""'](?<value>[^""'\s]{12,200})[""']|(?<value>[A-Za-z0-9+/_\-=]{16,200})(?![A-Za-z0-9(.\[""']))",
                    ignoreCase: true,
                    hints: new[] { "password", "passwd", "secret", "token", "key" },
                    select: SelectNamedSecret,
                    minimumLength: 20),
                new Rule(
                    "authorization-header", "a credential in an authorization header", Severity.Secret,
                    @"authorization[""']?\s{0,4}[:=]\s{0,4}[""']?(?:bearer|basic|token)\s+([A-Za-z0-9+/_\-.=]{16,})",
                    ignoreCase: true,
                    hints: new[] { "authorization" },
                    select: (match, line) => match.Groups[1].Value,
                    minimumLength: 36),

                // ---- Personal data of anyone ----------------------------------------------------
                new Rule(
                    "account-folder", "a Windows account name in a folder path", Severity.Personal,
                    @"(?:(?<![A-Za-z0-9])[a-z]:[\\/]+(?:Users|Documents and Settings)[\\/]+(?<name>[^\\/\s""'<>|:*?\x00-\x1f%$`]+)"
                    + @"|(?<![A-Za-z0-9./:\\])/(?:mnt/)?[a-z]/Users/(?<name>[^\\/\s""'<>|:*?\x00-\x1f%$`]+))",
                    ignoreCase: true,
                    hints: new[] { "Users", "Documents and Settings" },
                    select: (match, line) => SelectAccount(match.Groups["name"].Value, lower: true),
                    minimumLength: 10),
                new Rule(
                    "home-folder", "an account name in a home folder path", Severity.Personal,
                    @"(?<![A-Za-z0-9._\-:])/(?:home|Users)/([A-Za-z0-9._\-]{1,64})",
                    hints: new[] { "/home/", "/Users/" },
                    select: (match, line) => SelectAccount(match.Groups[1].Value, lower: false),
                    minimumLength: 7),
                new Rule(
                    "email", "an e-mail address", Severity.Personal,
                    @"(?<![A-Za-z0-9._%+\-])[A-Za-z0-9._%+\-]{1,64}@(?:[A-Za-z0-9\-]{1,63}\.){1,8}[A-Za-z]{2,24}(?![A-Za-z0-9\-])",
                    hints: new[] { "@" },
                    select: (match, line) => SelectEmail(match.Value),
                    minimumLength: 6),
                new Rule(
                    "steam-id", "a Steam account id", Severity.Personal,
                    @"(?<![0-9])7656119[0-9]{10}(?![0-9])",
                    hints: new[] { "7656119" },
                    // The number every Steam id is counted from is arithmetic, not an account.
                    select: (match, line) => match.Value == "76561197960265728" ? null : match.Value,
                    minimumLength: 17),
                new Rule(
                    "steam-account-folder", "a Steam account number in a userdata folder path", Severity.Personal,
                    @"userdata[\\/]+([0-9]{3,12})(?![0-9A-Za-z])",
                    ignoreCase: true,
                    hints: new[] { "userdata" },
                    select: (match, line) => match.Groups[1].Value,
                    minimumLength: 12),
                new Rule(
                    "windows-sid", "a Windows account identifier (SID)", Severity.Personal,
                    @"(?<![A-Za-z0-9\-])S-1-5-21-[0-9]{5,12}-[0-9]{5,12}-[0-9]{5,12}-[0-9]{3,10}(?![0-9])",
                    hints: new[] { "S-1-5-21-" },
                    minimumLength: 30),

                // ---- Worth a look: one machine's layout ------------------------------------------
                new Rule(
                    "machine-folder", "a folder path on one machine's drive", Severity.Review,
                    // Two spellings of one thing: a drive letter with its colon, and the shell's
                    // "/e/folder/..." for the same drive.
                    @"(?:(?<![A-Za-z0-9])(?<drive>[a-z]):(?<sep>[\\/]+)(?!(?:Users|Documents and Settings)[\\/])(?<rest>[^\s""'<>|*?\x00-\x1f`]+)"
                    + @"|(?-i:(?<![A-Za-z0-9./:\\])/(?:mnt/)?(?<drive>[a-z])/)(?!Users/)(?<rest>[A-Za-z0-9._\-]+/[^\s""'<>|*?\x00-\x1f`]+))",
                    ignoreCase: true,
                    signs: new[] { @":[\\/]", "/[a-z]/" },
                    select: SelectMachineFolder,
                    minimumLength: 5),
                new Rule(
                    "cloud-folder", "a cloud-synced folder path", Severity.Review,
                    @"(?<![A-Za-z0-9])(OneDrive(?: - [^\\/\r\n""'<>|*?]{1,60}?)?|Dropbox|Google Drive|iCloudDrive)[\\/]+([^\\/\s""'<>|*?\x00-\x1f`]+)",
                    ignoreCase: true,
                    hints: new[] { "OneDrive", "Dropbox", "Google Drive", "iCloudDrive" },
                    select: SelectCloudFolder,
                    minimumLength: 9),
                new Rule(
                    "network-share", "a network share path", Severity.Review,
                    // Two backslashes, a host, one backslash; or, in program text that doubles
                    // every backslash, four, a host, two. Two-host-two is a relative path in
                    // such text (a folder below the current one, as code spells it), not a share.
                    @"(?<![\\:A-Za-z0-9/.%])(?:\\\\\\\\(?<host>[A-Za-z0-9][A-Za-z0-9._\-]{1,62})\\\\|\\\\(?<host>[A-Za-z0-9][A-Za-z0-9._\-]{1,62})\\)(?=[A-Za-z0-9$])",
                    hints: new[] { @"\\" },
                    select: SelectShareHost,
                    minimumLength: 6),
                new Rule(
                    "ip-address", "a network address", Severity.Review,
                    @"(?<![0-9A-Za-z.\-])(?:(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])\.){3}(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])(?![0-9A-Za-z\-]|\.[0-9])",
                    signs: new[] { @"\.[0-9]" },
                    select: SelectIpAddress,
                    minimumLength: 7),
                new Rule(
                    "network-card-address", "a network card address (MAC)", Severity.Review,
                    // One separator throughout: "10:18:31-10:18:45" is two times of day, not an address.
                    @"(?<![0-9A-Za-z:\-])(?:(?:[0-9A-Fa-f]{2}:){5}|(?:[0-9A-Fa-f]{2}-){5})[0-9A-Fa-f]{2}(?![0-9A-Za-z:\-])",
                    signs: new[] { ":[0-9A-Fa-f]{2}:", "-[0-9A-Fa-f]{2}-" },
                    select: (match, line) => match.Value.ToLowerInvariant(),
                    minimumLength: 17),
            };
        }

        private static IReadOnlyList<FileNameRule> BuildFileNames()
        {
            return new[]
            {
                new FileNameRule(
                    "key-file", "a file that normally holds a key or a password", Severity.Secret,
                    @"(?:^|/)(?:id_(?:rsa|dsa|ecdsa|ed25519)|[^/]*\.(?:pem|pfx|p12|key|ppk|kdbx|jks|keystore|snk)|\.git-credentials|\.netrc|\.npmrc|\.pypirc|\.env(?:\.[^/]*)?|credentials(?:\.json)?|secrets?\.(?:json|ya?ml|txt|config))$"),
                new FileNameRule(
                    "local-settings-file", "a file of one person's local settings or state", Severity.Personal,
                    @"(?:^|/)(?:settings\.local\.json|[^/]*\.user|[^/]*\.suo|launchSettings\.json|localconfig\.vdf|loginusers\.vdf|[^/]*\.log)$"),
                new FileNameRule(
                    "editor-state-file", "a file of an editor's own state", Severity.Review,
                    @"(?:^|/)(?:\.vs|\.idea|\.vscode)/"),
            };
        }

        private static string TrimTail(string text) => text.TrimEnd(Tail);

        private static string? SelectAccount(string captured, bool lower)
        {
            string name = TrimTail(captured);
            if (name.Length == 0 || IsGenericAccount(name))
            {
                return null;
            }

            // Placeholders such as {user} or [name] stand for an account; they name none.
            if ("{[(".IndexOf(name[0]) >= 0)
            {
                return null;
            }

            return lower ? name.ToLowerInvariant() : name;
        }

        private static string? SelectEmail(string matched)
        {
            string address = matched.ToLowerInvariant();
            string domain = address.Substring(address.IndexOf('@') + 1);
            if (PublicAddresses.Contains(address) || IsNoReply(address))
            {
                return null;
            }

            string ending = domain.Substring(domain.LastIndexOf('.') + 1);
            if (FileEndings.Contains(ending))
            {
                return null;
            }

            // Reserved for documentation (RFC 2606 and 6761): they can never reach anyone.
            if (domain == "example.com" || domain == "example.org" || domain == "example.net"
                || domain.StartsWith("example.", StringComparison.Ordinal)
                || ending == "example" || ending == "test" || ending == "invalid" || ending == "localhost")
            {
                return null;
            }

            return address;
        }

        /// <summary>
        /// True for the addresses a hosting service hands out so that a commit does not
        /// carry a private one: public by design.
        /// </summary>
        public static bool IsNoReply(string address)
        {
            string lower = address.ToLowerInvariant();
            return lower.EndsWith("@users.noreply.github.com", StringComparison.Ordinal)
                || lower.EndsWith("@noreply.github.com", StringComparison.Ordinal)
                || lower.EndsWith("@users.noreply.gitlab.com", StringComparison.Ordinal)
                || PublicAddresses.Contains(lower);
        }

        private static string? SelectUrlPassword(Match match, string line)
        {
            string password = match.Groups[1].Value;
            if (PlaceholderSecret.IsMatch(password) || password.IndexOfAny(new[] { '{', '$', '%' }) >= 0)
            {
                return null;
            }

            return password;
        }

        private static string? SelectNamedSecret(Match match, string line)
        {
            string value = match.Groups["value"].Value;
            bool letter = false;
            bool digit = false;
            var distinct = new HashSet<char>();
            foreach (char c in value)
            {
                letter |= char.IsLetter(c);
                digit |= char.IsDigit(c);
                distinct.Add(c);
            }

            // A real secret mixes letters and digits; a word, a member name or a file path does not.
            if (!letter || !digit || distinct.Count < 6)
            {
                return null;
            }

            if (value.IndexOfAny(new[] { '<', '>', '{', '}', '$', '%', '*', '\\' }) >= 0)
            {
                return null;
            }

            return value;
        }

        private static string? SelectMachineFolder(Match match, string line)
        {
            string rest = TrimTail(match.Groups["rest"].Value);
            if (rest.Length < 2 || rest.StartsWith("..", StringComparison.Ordinal))
            {
                return null;
            }

            string[] segments = rest.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
            {
                return null;
            }

            string first = segments[0];
            if (first.Length < 2 || GenericRoots.Contains(first))
            {
                return null;
            }

            // Text of a regex or a placeholder, not a folder.
            if (first.IndexOfAny(new[] { '{', '}', '(', ')', '[', ']', '+', '^', '$', '%', '#', '=', ',' }) >= 0)
            {
                return null;
            }

            // "G:\nNext" in program text is a colon and a line break, not drive G.
            if (segments.Length == 1 && match.Groups["sep"].Value == "\\" && "nrt0".IndexOf(first[0]) >= 0)
            {
                return null;
            }

            return match.Groups["drive"].Value.ToUpperInvariant() + @":\" + first;
        }

        private static string? SelectCloudFolder(Match match, string line)
        {
            string inside = TrimTail(match.Groups[2].Value);
            if (inside.Length == 0)
            {
                return null;
            }

            return match.Groups[1].Value + @"\" + inside;
        }

        private static string? SelectShareHost(Match match, string line)
        {
            string host = match.Groups["host"].Value;
            if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || host.Equals("server", StringComparison.OrdinalIgnoreCase)
                || host.Equals("host", StringComparison.OrdinalIgnoreCase)
                || host.Equals("Users", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return host.ToLowerInvariant();
        }

        private static string? SelectIpAddress(Match match, string line)
        {
            string value = match.Value;
            string[] parts = value.Split('.');
            int first = int.Parse(parts[0]);
            int last = int.Parse(parts[3]);

            // Unspecified, loopback, multicast and broadcast addresses belong to no machine.
            if (first == 0 || first == 127 || first >= 224)
            {
                return null;
            }

            // "1.0.0.0" and "2.4.2.0" are how assembly versions are written.
            if (last == 0 && first < 10)
            {
                return null;
            }

            int from = Math.Max(0, match.Index - 24);
            string before = line.Substring(from, match.Index - from);
            if (before.IndexOf("ersion", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return null;
            }

            return value;
        }
    }
}

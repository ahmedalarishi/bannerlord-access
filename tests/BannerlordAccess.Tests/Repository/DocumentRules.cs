using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// What the repository's documents have to keep to (round 113), as functions that take
    /// a text and hand back what is wrong with it. The same checks run over the real
    /// documents and over samples with a fault planted in them.
    ///
    /// A document's size follows from how it is used. One that is opened whole when a task
    /// calls for it should mostly matter to that task. One that is searched and never read
    /// whole may be as long as its subject; there the size of a line counts, because a
    /// search returns whole lines and an edit has to match them.
    /// </summary>
    internal static class DocumentRules
    {
        /// <summary>The longest line a document may have, in characters.</summary>
        public const int LineLimit = 600;

        /// <summary>The size limit of the documents the owner reads.</summary>
        public const int OwnerReadLimit = 20000;

        /// <summary>The size limit of the status. Every session loads it, and it counts what is open where it once listed it.</summary>
        public const int StatusLimit = 5000;

        /// <summary>The most lines the status may have.</summary>
        public const int StatusLines = 45;

        /// <summary>What to do about a status that has outgrown its limit.</summary>
        public const string StatusRemedy = "The status says where things stand, counts what awaits a test and names what is first in line. "
            + "What is open by name stands in the field-test files, and a round's story in its record.";

        /// <summary>The size limit of a document that is opened whole when a task calls for it.</summary>
        public const int OpenedWholeLimit = 40000;

        /// <summary>The size limit of one round's record.</summary>
        public const int RecordLimit = 25000;

        /// <summary>The size limit of a rule file, which loads whenever a matching file is opened.</summary>
        public const int RuleFileLimit = 4000;

        /// <summary>The record up to round 112: frozen, and under no rule but its checksums.</summary>
        public const string FrozenRecord = "docs/history/0001-0112";

        /// <summary>The file every session loads, with the files it pulls in.</summary>
        public const string AlwaysLoaded = "CLAUDE.md";

        /// <summary>The status, which the always-loaded file pulls in.</summary>
        public const string Status = "docs/STATUS.md";

        /// <summary>The most lines the always-loaded file and what it pulls in may have together.</summary>
        public const int AlwaysLoadedLines = 200;

        /// <summary>The most characters the always-loaded file and what it pulls in may have together.</summary>
        public const int AlwaysLoadedCharacters = 20000;

        /// <summary>How the name of the field tests and of each of their parts begins: a new part is one by its name.</summary>
        public const string FieldTests = "docs/FIELD-TESTS";

        /// <summary>The document of what awaits the owner's word.</summary>
        public const string OpenQuestions = "docs/OPEN-QUESTIONS.md";

        // Besides the field tests, which the owner reads too.
        private static readonly string[] OwnerRead = { OpenQuestions };

        // Searched, never read whole. A limit on its size would press someone to trim what players need.
        private static readonly string[] Searched = { "PLAYING.md" };

        private static readonly string[] RootFiles =
        {
            "README.md", "PLAYING.md", "CLAUDE.md", "LICENSE", "THIRD-PARTY-NOTICES.md", "Directory.Build.props", "BannerlordAccess.sln",
            ".gitattributes", ".editorconfig", ".gitignore",
        };

        private static readonly string[] RootPrefixes = { "src/", "tests/", "tools/", "docs/", "libs/", ".claude/", "_Module/" };

        // Folders of the mod's own source, which documents name without the path that leads to them.
        private static readonly string[] SourceFolders = { "Narration", "Services", "Input", "Audio", "Abstractions", "Hooks" };

        private const string SourceRoot = "src/BannerlordAccess/";

        // What stands before a document's first heading, as a problem names it.
        private const string Opening = "the opening";

        private static readonly Regex Ticked = new Regex(@"`([^`\n]+)`");
        // A link's file, which is empty for a place in the same document, and the heading it leads to.
        private static readonly Regex MarkdownLink = new Regex(@"\]\((?<file>[^)\s#]*)(?:#(?<heading>[^)\s]*))?\)");
        private static readonly Regex Record = new Regex(@"^docs/history/\d{4}-\d{4}/round-\d{4}-[^/]+\.md$");
        private static readonly Regex RoundMaterial = new Regex(@"^docs/history/\d{4}-\d{4}/round-\d{4}-[^/]+/");
        // An item that is named by itself, such as "- **S4.** ...".
        private static readonly Regex ShortName = new Regex(@"^- \*\*([A-Z]+\d+)\.\*\*", RegexOptions.Multiline);
        private static readonly Regex Import = new Regex(@"^@(\S+)[ \t]*$", RegexOptions.Multiline);
        private static readonly Regex PinnedVersion = new Regex(@"<GameVersion>(\d+\.\d+\.\d+\.\d+)</GameVersion>");
        private static readonly Regex NamedGameVersion = new Regex(@"Mount and Blade II: Bannerlord,? (?:v|version )(\d+\.\d+\.\d+)");
        private static readonly Regex NamedChangeset = new Regex(@"changeset (\d+)");
        // A line's blanks are passed once: no type is found by going back into them.
        private static readonly Regex TypeDeclaration = new Regex(
            @"^(?>[ \t]*)(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|unsafe|ref)[ \t]+)*(?:class|interface|enum|struct|record)[ \t]+(?<name>\w+)",
            RegexOptions.Multiline | RegexOptions.Compiled);

        /// <summary>
        /// Every Markdown document the rules apply to, as paths from the root with forward
        /// slashes: all of them outside build output and outside the frozen record.
        /// </summary>
        public static IReadOnlyList<string> Documents(string root)
        {
            return RepositoryTree.Files(root, ".md").Where(name => !name.StartsWith(FrozenRecord + "/", StringComparison.Ordinal)).ToList();
        }

        /// <summary>Tables, long dashes and lines that are too long, outside fenced blocks of code.</summary>
        public static IReadOnlyList<string> ProblemsOfForm(string name, string text)
        {
            var problems = new List<string>();
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            bool fenced = false;
            for (int index = 0; index < lines.Length; index++)
            {
                string line = lines[index];
                if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    fenced = !fenced;
                    continue;
                }

                if (fenced)
                {
                    continue;
                }

                if (line.TrimStart().StartsWith("|", StringComparison.Ordinal))
                {
                    problems.Add($"{name}, line {index + 1}: a table. A screen reader reads a table cell by cell, and one line of it means little alone: write a list.");
                }

                if (line.IndexOf('—') >= 0)
                {
                    problems.Add($"{name}, line {index + 1}: a long dash. The documents are written for the ear as well as for the eye, and their rule has none: "
                        + "write a comma, a colon or a full stop.");
                }

                if (line.Length > LineLimit)
                {
                    problems.Add($"{name}, line {index + 1}: {line.Length} characters, more than {LineLimit}. "
                        + "A search returns whole lines and an edit has to match them: give each sentence or each item a line of its own.");
                }
            }

            return problems;
        }

        /// <summary>
        /// The stretches between two headings that are too long. A listener moves through a
        /// long document by its headings, and a search lands in the middle of a stretch: the
        /// distance between headings is what a reader meets, whatever the document's size.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfSections(string name, string text, int limit)
        {
            return Stretches(text)
                .Where(stretch => stretch.Value.Length > limit)
                .Select(stretch => $"{name}: \"{stretch.Key}\" runs for {stretch.Value.Length} characters before the next heading, more than {limit}. "
                    + "Give its parts headings of their own.")
                .ToList();
        }

        /// <summary>
        /// A document cut at its headings: each stretch under the heading it begins with, the
        /// heading's own line included. What stands before the first heading is "the
        /// opening". A line in a fenced block of code is never a heading. A line counts with
        /// its line end.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<string, string>> Stretches(string text)
        {
            var stretches = new List<KeyValuePair<string, string>>();
            string heading = Opening;
            var stretch = new StringBuilder();
            bool fenced = false;
            foreach (string line in (text.Replace("\r\n", "\n") + "\n#").Split('\n'))
            {
                if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    fenced = !fenced;
                }

                if (!fenced && line.StartsWith("#", StringComparison.Ordinal))
                {
                    stretches.Add(new KeyValuePair<string, string>(heading, stretch.ToString()));
                    heading = line.TrimStart('#').Trim();
                    stretch.Clear();
                }

                stretch.Append(line).Append('\n');
            }

            return stretches;
        }

        /// <summary>
        /// What stands under one heading of a document, the heading's own line first, up to
        /// the next heading of any level. Null where the document has no such heading.
        /// </summary>
        public static string? StretchUnder(string text, string heading)
        {
            foreach (KeyValuePair<string, string> stretch in Stretches(text))
            {
                // What stands before the first heading begins with no heading's line.
                if (stretch.Key == heading && stretch.Value.StartsWith("#", StringComparison.Ordinal))
                {
                    return stretch.Value;
                }
            }

            return null;
        }

        /// <summary>
        /// The names that a document does not write under one of its headings. A name counts
        /// where it stands in backticks by itself: a longer name that holds it is another
        /// name. A document that tells a reader about a file or a folder says it by the name
        /// the code gives it, and has to follow when that name changes.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfNamesUnder(string name, string text, string heading, IEnumerable<string> names)
        {
            string? stretch = StretchUnder(text, heading);
            if (stretch == null)
            {
                return new[] { $"{name} has no heading \"{heading}\"." };
            }

            return names
                .Where(wanted => !stretch.Contains("`" + wanted + "`"))
                .Select(wanted => $"{name} does not name `{wanted}` under \"{heading}\". The code names it so: "
                    + "say it there by that name, or change the name in the code and in the document together.")
                .ToList();
        }

        /// <summary>The most characters a document may have, by how it is used; null where size is no measure.</summary>
        public static int? LimitFor(string name)
        {
            if (Searched.Contains(name))
            {
                return null;
            }

            if (name == Status)
            {
                return StatusLimit;
            }

            if (OwnerRead.Contains(name) || name.StartsWith(FieldTests, StringComparison.Ordinal))
            {
                return OwnerReadLimit;
            }

            if (Record.IsMatch(name))
            {
                return RecordLimit;
            }

            return name.StartsWith(".claude/rules/", StringComparison.Ordinal) ? RuleFileLimit : OpenedWholeLimit;
        }

        /// <summary>What to do about a document that has outgrown its use, or null when it has not.</summary>
        public static string? ProblemOfSize(string name, int characters)
        {
            int? limit = LimitFor(name);
            if (limit == null || characters <= limit.Value)
            {
                return null;
            }

            string remedy;
            if (Record.IsMatch(name))
            {
                remedy = "A round's record holds the owner's notes in the assistant's words, decisions with their reasons, what was verified and how, "
                    + "measurements, and pointers. An inventory, a list of keys or a standing rule belongs in its own document.";
            }
            else if (name == Status)
            {
                remedy = StatusRemedy;
            }
            else if (limit.Value == RuleFileLimit)
            {
                remedy = "A rule file loads whenever a matching file is opened: keep what must be known before the first edit, and point to the area's document for the rest.";
            }
            else
            {
                remedy = "Split it by purpose, or move what is far off into a second file. Never trim a tracked item to make it fit.";
            }

            return $"{name} has {characters} characters, more than {limit.Value}. {remedy}";
        }

        /// <summary>
        /// The files and folders a document names that are not in the repository: paths in
        /// backticks, and the targets of Markdown links. And the links to a heading that is not
        /// there: GitHub then opens the page at its top and says nothing, and a listener cannot
        /// tell that the place is missing.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfLinks(string root, string name, string text)
        {
            var problems = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match match in Ticked.Matches(text))
            {
                string? path = AsRepositoryPath(match.Groups[1].Value);
                if (path != null && seen.Add(path) && !Exists(root, path))
                {
                    problems.Add($"{name} names `{match.Groups[1].Value}`, which is not in the repository.");
                }
            }

            string folder = Path.GetDirectoryName(RepositoryTree.FullPath(root, name))!;
            foreach (Match match in MarkdownLink.Matches(text))
            {
                string target = match.Groups["file"].Value;
                string heading = match.Groups["heading"].Value;
                if (target.Contains("://") || target.StartsWith("mailto:", StringComparison.Ordinal))
                {
                    continue;
                }

                string full = target.Length == 0 ? RepositoryTree.FullPath(root, name) : Path.GetFullPath(RepositoryTree.FullPath(folder, Uri.UnescapeDataString(target)));
                if (target.Length > 0 && !File.Exists(full) && !Directory.Exists(full))
                {
                    problems.Add($"{name} links to {target}, which is not there.");
                }
                else if (heading.Length > 0 && !HeadingsOf(target.Length == 0 ? text : File.Exists(full) ? File.ReadAllText(full) : string.Empty).Contains(heading))
                {
                    problems.Add($"{name} links to {target}#{heading}, and no heading there has that name.");
                }
            }

            return problems;
        }

        /// <summary>The headings of a document, by their names in a link. The first stretch is what stands before them, and nothing leads there.</summary>
        private static IEnumerable<string> HeadingsOf(string text) => Stretches(text).Skip(1).Select(stretch => NameInALink(stretch.Key));

        /// <summary>A heading's name in a link, as GitHub makes it: small letters, no signs but the hyphen, and a hyphen for each blank.</summary>
        private static string NameInALink(string heading) =>
            new string(heading.ToLowerInvariant().Where(letter => char.IsLetterOrDigit(letter) || letter == ' ' || letter == '-' || letter == '_').ToArray()).Replace(' ', '-');

        /// <summary>
        /// The path inside the repository that a text in backticks names, or null when it
        /// names none: a member, a command that is no script, a pattern with a placeholder,
        /// or a path somewhere else, such as the game's folder.
        /// </summary>
        public static string? AsRepositoryPath(string ticked)
        {
            string first = ticked.Trim().Split(' ')[0].Replace('\\', '/').TrimEnd('/');
            if (first.Length == 0 || first.IndexOfAny(new[] { '<', '>', '*', '{', '(', '|', '"' }) >= 0 || first.Contains("..."))
            {
                return null;
            }

            if (RootFiles.Contains(first) || RootPrefixes.Any(prefix => first.StartsWith(prefix, StringComparison.Ordinal)))
            {
                return first;
            }

            string head = first.Split('/')[0];
            return SourceFolders.Contains(head) ? SourceRoot + first : null;
        }

        /// <summary>
        /// What is wrong with how a source file says what it is, or null. Every source file
        /// says it in the comment above the type it is named after, so a list of a folder's
        /// files can be made from the files themselves (tools/dev/list-files.py), and no list
        /// has to be kept by hand. A file that declares no type of its own name says it above
        /// its first type; a small helper type that comes first does not stand for its file.
        /// </summary>
        public static string? ProblemOfOpening(string name, string text)
        {
            string normalized = text.Replace("\r\n", "\n");
            MatchCollection types = TypeDeclaration.Matches(normalized);
            if (types.Count == 0)
            {
                return null;
            }

            string file = name.Substring(name.LastIndexOf('/') + 1);
            string own = file.Split('.')[0];
            Match type = types.Cast<Match>().FirstOrDefault(match => match.Groups["name"].Value == own) ?? types[0];

            // The lines right above the declaration: attributes are passed over, then the comment has to stand there.
            string[] above = normalized.Substring(0, type.Index).TrimEnd('\n').Split('\n');
            int line = above.Length - 1;
            while (line >= 0 && above[line].TrimStart().StartsWith("[", StringComparison.Ordinal))
            {
                line--;
            }

            bool said = false;
            while (line >= 0 && above[line].TrimStart().StartsWith("///", StringComparison.Ordinal))
            {
                said |= above[line].Contains("<summary>");
                line--;
            }

            return said
                ? null
                : $"{name} does not say what it is. Put a /// <summary> right above the type {type.Groups["name"].Value}.";
        }

        /// <summary>The game version that the build settings pin, such as "1.5.7.125802": version, then changeset. Null when they pin none.</summary>
        public static string? PinnedGameVersion(string buildSettings)
        {
            Match match = PinnedVersion.Match(buildSettings);
            return match.Success ? match.Groups[1].Value : null;
        }

        /// <summary>
        /// What is wrong with how a document names the version of the game that the mod is
        /// built for, held against the pinned one. A document has to name it once at least,
        /// with the game's full name before it, and must not name another one that way.
        /// A changeset, where a document gives one, has to be the pinned one too.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfGameVersion(string name, string text, string pinned)
        {
            var problems = new List<string>();
            int lastDot = pinned.LastIndexOf('.');
            string version = pinned.Substring(0, lastDot);
            string changeset = pinned.Substring(lastDot + 1);

            MatchCollection named = NamedGameVersion.Matches(text);
            if (named.Count == 0)
            {
                problems.Add($"{name} does not say which version of the game the mod is built for. It should name \"Mount and Blade II: Bannerlord v{version}\".");
            }

            foreach (string other in named.Cast<Match>().Select(match => match.Groups[1].Value).Where(found => found != version).Distinct())
            {
                problems.Add($"{name} names Bannerlord v{other}, and the build is pinned to v{version} in Directory.Build.props.");
            }

            foreach (string other in NamedChangeset.Matches(text).Cast<Match>().Select(match => match.Groups[1].Value).Where(found => found != changeset).Distinct())
            {
                problems.Add($"{name} names changeset {other}, and the build is pinned to changeset {changeset} in Directory.Build.props.");
            }

            return problems;
        }

        /// <summary>
        /// The lines of a text that hold a control character: anything below a space that is
        /// no tab and no line end, and the delete character. Nobody types one on purpose. It
        /// arrives when a script's text goes through a shell first and a backslash with the
        /// letter after it is taken for an escape; a reader does not see it, and a screen
        /// reader does not speak it.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfControlCharacters(string name, string text)
        {
            var problems = new List<string>();
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int index = 0; index < lines.Length; index++)
            {
                List<string> found = lines[index]
                    .Where(character => (character < ' ' && character != '\t' && character != '\r') || character == (char)127)
                    .Select(character => "U+" + ((int)character).ToString("X4"))
                    .Distinct()
                    .ToList();
                if (found.Count > 0)
                {
                    problems.Add($"{name}, line {index + 1}: a control character ({string.Join(", ", found)}). "
                        + "Where it is meant, write it as an escape. Where it is not, a backslash and the letter after it were taken for an escape "
                        + "on the way into the file: write the text again, from a file and not through a shell.");
                }
            }

            return problems;
        }

        /// <summary>
        /// The short names that begin more than one item, over all the documents together. The
        /// owner answers by these names and a record closes an item by its name, so a name
        /// stands for one item, whichever file holds it. The history is left out: a record
        /// tells of an item by the name it has.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfShortNames(IEnumerable<KeyValuePair<string, string>> documents)
        {
            return documents
                .Where(document => !document.Key.StartsWith("docs/history/", StringComparison.Ordinal))
                .SelectMany(document => ShortName.Matches(document.Value).Cast<Match>(), (document, match) => new { Name = match.Groups[1].Value, File = document.Key })
                .GroupBy(item => item.Name, item => item.File)
                .Where(files => files.Count() > 1)
                .Select(files => $"{files.Key} begins {files.Count()} items, in {string.Join(" and ", files.Distinct())}. The newer one takes the next free number.")
                .ToList();
        }

        /// <summary>The files a text pulls in: each line that is an at sign and a path, and nothing else.</summary>
        public static IReadOnlyList<string> Imports(string text)
        {
            return Import.Matches(text.Replace("\r\n", "\n")).Cast<Match>().Select(match => match.Groups[1].Value.Replace('\\', '/')).ToList();
        }

        /// <summary>
        /// What is wrong with what every session loads: the always-loaded file and the files
        /// it pulls in, together, against their budget. Every line of them is paid for at
        /// every step of every session, so this is the one place where the smallest size wins.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfWhatAlwaysLoads(string root)
        {
            var problems = new List<string>();
            var loaded = new List<string> { AlwaysLoaded };
            int lines = 0;
            int characters = 0;
            for (int index = 0; index < loaded.Count; index++)
            {
                string path = RepositoryTree.FullPath(root, loaded[index]);
                if (!File.Exists(path))
                {
                    problems.Add($"{loaded[index]} is pulled in by what always loads, and is not there.");
                    continue;
                }

                string text = File.ReadAllText(path).Replace("\r\n", "\n");
                lines += text.TrimEnd('\n').Split('\n').Length;
                characters += text.Length;
                foreach (string import in Imports(text))
                {
                    if (!loaded.Contains(import))
                    {
                        loaded.Add(import);
                    }
                }
            }

            if (!loaded.Contains(Status))
            {
                problems.Add($"{AlwaysLoaded} does not pull in {Status} with a line \"@{Status}\". A session would start without knowing where the work stands.");
            }

            const string remedy = "Every session loads all of it. Move what one area needs into that area's rule file, a procedure into a skill, and a fact into its document.";
            string what = string.Join(" with ", loaded);
            if (lines > AlwaysLoadedLines)
            {
                problems.Add($"{what}: {lines} lines, more than {AlwaysLoadedLines}. {remedy}");
            }

            if (characters > AlwaysLoadedCharacters)
            {
                problems.Add($"{what}: {characters} characters, more than {AlwaysLoadedCharacters}. {remedy}");
            }

            return problems;
        }

        /// <summary>
        /// The documents that cannot be reached from the always-loaded file in one or two
        /// steps. A document that nothing points to is a document that no session opens.
        /// A round's record and its material are found through their folder's index and are
        /// left out.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfReach(string root)
        {
            IReadOnlyList<string> documents = Documents(root);
            var reached = new HashSet<string>(StringComparer.Ordinal) { AlwaysLoaded };
            var frontier = new List<string> { AlwaysLoaded };
            for (int hop = 0; hop < 2; hop++)
            {
                var next = new List<string>();
                foreach (string name in frontier)
                {
                    string path = RepositoryTree.FullPath(root, name);
                    if (!File.Exists(path))
                    {
                        continue;
                    }

                    foreach (string named in NamedDocuments(name, File.ReadAllText(path), documents))
                    {
                        if (reached.Add(named))
                        {
                            next.Add(named);
                        }
                    }
                }

                frontier = next;
            }

            return documents
                .Where(name => !Record.IsMatch(name) && !RoundMaterial.IsMatch(name) && !reached.Contains(name))
                .Select(name => $"{name} cannot be reached from {AlwaysLoaded} in two steps. Name it there, or in a document that is named there, or take it out.")
                .ToList();
        }

        /// <summary>
        /// The documents a text names: by path in backticks, as a link, as a line that pulls a
        /// file in, by the folder they are the index of, or, for a skill, by its name.
        /// </summary>
        private static IEnumerable<string> NamedDocuments(string name, string text, IReadOnlyList<string> documents)
        {
            var named = new HashSet<string>(Imports(text), StringComparer.Ordinal);
            foreach (Match match in Ticked.Matches(text))
            {
                string ticked = match.Groups[1].Value.Trim();
                string? path = AsRepositoryPath(ticked);
                if (path != null)
                {
                    named.Add(path);
                    named.Add(path + "/README.md");
                }

                named.Add(".claude/skills/" + ticked + "/SKILL.md");
            }

            string folder = name.Contains("/") ? name.Substring(0, name.LastIndexOf('/') + 1) : string.Empty;
            foreach (Match match in MarkdownLink.Matches(text))
            {
                string target = match.Groups[1].Value;
                if (!target.Contains("://"))
                {
                    named.Add(Normalize(folder + Uri.UnescapeDataString(target)));
                }
            }

            return documents.Where(named.Contains);
        }

        /// <summary>A path with its "." and ".." parts resolved, with forward slashes.</summary>
        private static string Normalize(string path)
        {
            var parts = new List<string>();
            foreach (string part in path.Replace('\\', '/').Split('/'))
            {
                if (part == ".." && parts.Count > 0)
                {
                    parts.RemoveAt(parts.Count - 1);
                }
                else if (part.Length > 0 && part != "." && part != "..")
                {
                    parts.Add(part);
                }
            }

            return string.Join("/", parts);
        }

        private static bool Exists(string root, string path)
        {
            string full = RepositoryTree.FullPath(root, path);
            return File.Exists(full) || Directory.Exists(full) || (Path.GetExtension(full).Length == 0 && File.Exists(full + ".cs"));
        }
    }
}

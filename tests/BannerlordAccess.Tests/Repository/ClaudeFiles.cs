using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// What a rule file and a skill have to keep to (round 113), as functions over their text.
    /// A rule file under .claude/rules loads when a file is opened that one of its patterns
    /// matches: a pattern that matches nothing, after a folder was renamed, switches the rule
    /// off without a word. A skill under .claude/skills is offered by its description alone:
    /// one whose name or description cannot be read is never offered.
    /// </summary>
    internal static class ClaudeFiles
    {
        /// <summary>The most characters a skill's description may have.</summary>
        public const int DescriptionLimit = 1024;

        private static readonly string[] SkippedFolders = { "bin", "obj", ".git", ".vs", "dist", "TestResults", "artifacts", "packages" };

        private static readonly Regex CheckWord = new Regex(@"^Check word of this file: ([a-z]+)\.$", RegexOptions.Multiline);
        private static readonly Regex SkillName = new Regex(@"^[a-z0-9]+(?:-[a-z0-9]+)*$");

        /// <summary>The lines between the two "---" lines a file opens with, or null when it opens otherwise.</summary>
        public static IReadOnlyList<string>? FrontMatter(string text)
        {
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length == 0 || lines[0] != "---")
            {
                return null;
            }

            int end = Array.IndexOf(lines, "---", 1);
            return end < 0 ? null : lines.Skip(1).Take(end - 1).ToList();
        }

        /// <summary>The patterns a rule file's front matter lists under "paths:".</summary>
        public static IReadOnlyList<string> Patterns(string text)
        {
            var patterns = new List<string>();
            IReadOnlyList<string>? front = FrontMatter(text);
            if (front == null)
            {
                return patterns;
            }

            bool inPaths = false;
            foreach (string line in front)
            {
                if (line.StartsWith("paths:", StringComparison.Ordinal))
                {
                    inPaths = true;
                }
                else if (inPaths && line.TrimStart().StartsWith("- ", StringComparison.Ordinal))
                {
                    patterns.Add(line.TrimStart().Substring(2).Trim().Trim('"', '\''));
                }
                else if (line.Length > 0 && !char.IsWhiteSpace(line[0]))
                {
                    inPaths = false;
                }
            }

            return patterns;
        }

        /// <summary>The word a rule file ends with, by which a session can show that the file has loaded; null without one.</summary>
        public static string? CheckWordOf(string text)
        {
            Match match = CheckWord.Match(text.Replace("\r\n", "\n"));
            return match.Success ? match.Groups[1].Value : null;
        }

        /// <summary>Whether a path, with forward slashes from the root, is matched by a pattern.</summary>
        public static bool Matches(string pattern, string path)
        {
            string expression = Regex.Escape(pattern.Replace('\\', '/'))
                .Replace(@"\*\*/", "(?:.*/)?")
                .Replace(@"\*\*", ".*")
                .Replace(@"\*", "[^/]*")
                .Replace(@"\?", "[^/]");
            return Regex.IsMatch(path, "^" + expression + "$");
        }

        /// <summary>What is wrong with a rule file: no patterns, a pattern that matches no file, no check word.</summary>
        public static IReadOnlyList<string> ProblemsOfRuleFile(string name, string text, IReadOnlyCollection<string> repositoryFiles)
        {
            var problems = new List<string>();
            if (FrontMatter(text) == null)
            {
                problems.Add($"{name} does not open with front matter between two lines of three hyphens.");
                return problems;
            }

            IReadOnlyList<string> patterns = Patterns(text);
            if (patterns.Count == 0)
            {
                problems.Add($"{name} lists no pattern under \"paths:\". It would load into every session, whatever is opened.");
            }

            foreach (string pattern in patterns)
            {
                if (!repositoryFiles.Any(file => Matches(pattern, file)))
                {
                    problems.Add($"{name}: the pattern \"{pattern}\" matches no file. The rule would never load. Was a folder renamed?");
                }
            }

            if (CheckWordOf(text) == null)
            {
                problems.Add($"{name} has no line \"Check word of this file: <word>.\" A session shows by that word that the file has loaded.");
            }

            return problems;
        }

        /// <summary>What is wrong with a skill's file: its front matter, its name, its description.</summary>
        public static IReadOnlyList<string> ProblemsOfSkill(string folderName, string text)
        {
            var problems = new List<string>();
            string name = $".claude/skills/{folderName}/SKILL.md";
            IReadOnlyList<string>? front = FrontMatter(text);
            if (front == null)
            {
                problems.Add($"{name} does not open with front matter between two lines of three hyphens.");
                return problems;
            }

            string? declared = Value(front, "name");
            if (declared != folderName)
            {
                problems.Add($"{name} declares the name \"{declared}\", and its folder is \"{folderName}\". The two have to be the same.");
            }

            if (!SkillName.IsMatch(folderName) || folderName.Length > 64)
            {
                problems.Add($"{name}: a skill's name is small letters, digits and hyphens, 64 characters at most.");
            }

            string? description = Value(front, "description");
            if (string.IsNullOrWhiteSpace(description))
            {
                problems.Add($"{name} has no description. A skill is offered by its description alone.");
            }
            else if (description!.Length > DescriptionLimit)
            {
                problems.Add($"{name}: the description has {description.Length} characters, more than {DescriptionLimit}.");
            }

            return problems;
        }

        /// <summary>Every file of the repository outside build output, as paths with forward slashes from the root.</summary>
        public static IReadOnlyCollection<string> RepositoryFiles(string root)
        {
            var found = new List<string>();
            Collect(root.TrimEnd(Path.DirectorySeparatorChar), root, found);
            return found;
        }

        private static string? Value(IReadOnlyList<string> front, string key)
        {
            string? line = front.FirstOrDefault(candidate => candidate.StartsWith(key + ":", StringComparison.Ordinal));
            return line?.Substring(key.Length + 1).Trim();
        }

        private static void Collect(string root, string folder, List<string> found)
        {
            foreach (string file in Directory.GetFiles(folder))
            {
                found.Add(file.Substring(root.Length + 1).Replace(Path.DirectorySeparatorChar, '/'));
            }

            foreach (string sub in Directory.GetDirectories(folder))
            {
                if (!SkippedFolders.Contains(Path.GetFileName(sub)))
                {
                    Collect(root, sub, found);
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The rule files and the skills stay in working order (round 113). A rule file is
    /// switched off without a word when its patterns match nothing; a skill is never offered
    /// when its name or description cannot be read. Each check is also run over a sample
    /// with the fault planted in it.
    /// </summary>
    public class ClaudeFilesTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string Rules = Path.Combine(Root, ".claude", "rules");
        private static readonly string Skills = Path.Combine(Root, ".claude", "skills");

        private static readonly string[] Files = { "src/BannerlordAccess/Audio/PathBeacon.cs", "docs/KEYS.md", "docs/history/README.md", "tests/A/B/C.cs" };

        // ---- the real files ----

        [Fact]
        public void Every_rule_file_has_patterns_that_match_files_and_a_check_word()
        {
            string[] rules = Directory.GetFiles(Rules, "*.md");
            IReadOnlyCollection<string> files = ClaudeFiles.RepositoryFiles(Root);

            // A moved folder must not pass as "every rule file is fine".
            Assert.True(rules.Length >= 8, $"Only {rules.Length} rule files were found.");
            Problems.AssertNone(rules.SelectMany(rule =>
                ClaudeFiles.ProblemsOfRuleFile(".claude/rules/" + Path.GetFileName(rule), File.ReadAllText(rule), files)));
        }

        [Fact]
        public void No_two_rule_files_share_a_check_word()
        {
            List<string?> words = Directory.GetFiles(Rules, "*.md").Select(rule => ClaudeFiles.CheckWordOf(File.ReadAllText(rule))).ToList();

            Assert.Equal(words.Count, words.Distinct().Count());
        }

        [Fact]
        public void Every_skill_has_a_name_that_is_its_folders_and_a_description()
        {
            string[] skills = Directory.GetDirectories(Skills);

            Assert.True(skills.Length >= 7, $"Only {skills.Length} skills were found.");
            Problems.AssertNone(skills.SelectMany(skill => File.Exists(Path.Combine(skill, "SKILL.md"))
                ? ClaudeFiles.ProblemsOfSkill(Path.GetFileName(skill), File.ReadAllText(Path.Combine(skill, "SKILL.md")))
                : new[] { $".claude/skills/{Path.GetFileName(skill)} has no SKILL.md." }));
        }

        [Fact]
        public void The_release_skill_can_only_be_started_by_a_person()
        {
            IReadOnlyList<string> front = ClaudeFiles.FrontMatter(File.ReadAllText(Path.Combine(Skills, "release", "SKILL.md")))!;

            Assert.Contains("disable-model-invocation: true", front);
        }

        // ---- the checks can fail: patterns ----

        [Theory]
        [InlineData("src/BannerlordAccess/Audio/**", "src/BannerlordAccess/Audio/PathBeacon.cs", true)]
        [InlineData("src/BannerlordAccess/Audio/**", "src/BannerlordAccess/Audio/Deep/Thing.cs", true)]
        [InlineData("src/BannerlordAccess/Audio/**", "src/BannerlordAccess/Input/Key.cs", false)]
        [InlineData("docs/*.md", "docs/KEYS.md", true)]
        [InlineData("docs/*.md", "docs/history/README.md", false)]
        [InlineData("docs/history/**", "docs/history/README.md", true)]
        [InlineData("tests/**", "tests/A/B/C.cs", true)]
        [InlineData("src/**/OpenAl*.cs", "src/BannerlordAccess/Abstractions/Adapters/OpenAlDevice.cs", true)]
        [InlineData("src/**/OpenAl*.cs", "src/BannerlordAccess/Abstractions/Adapters/OpenAlDevice.txt", false)]
        [InlineData("README.md", "README.md", true)]
        [InlineData("README.md", "docs/README.md", false)]
        [InlineData("tools/?.ps1", "tools/a.ps1", true)]
        [InlineData("tools/?.ps1", "tools/ab.ps1", false)]
        public void A_pattern_matches_what_it_should_and_nothing_else(string pattern, string path, bool expected)
        {
            Assert.Equal(expected, ClaudeFiles.Matches(pattern, path));
        }

        // ---- the checks can fail: rule files ----

        [Fact]
        public void A_rule_file_in_order_has_no_problems()
        {
            string text = "---\npaths:\n  - \"src/BannerlordAccess/Audio/**\"\n  - 'docs/*.md'\n---\n\n# Rules\n\nA rule.\n\nCheck word of this file: heron.\n";

            Assert.Equal(new[] { "src/BannerlordAccess/Audio/**", "docs/*.md" }, ClaudeFiles.Patterns(text));
            Assert.Equal("heron", ClaudeFiles.CheckWordOf(text));
            Assert.Empty(ClaudeFiles.ProblemsOfRuleFile(".claude/rules/sound.md", text, Files));
        }

        [Fact]
        public void A_pattern_that_matches_no_file_is_found_and_named()
        {
            string text = "---\npaths:\n  - \"src/BannerlordAccess/Sound/**\"\n---\n\nCheck word of this file: heron.\n";

            string problem = Assert.Single(ClaudeFiles.ProblemsOfRuleFile(".claude/rules/sound.md", text, Files));
            Assert.Contains("the pattern \"src/BannerlordAccess/Sound/**\" matches no file", problem);
        }

        [Fact]
        public void A_rule_file_without_patterns_is_found()
        {
            string text = "---\ndescription: rules\n---\n\nCheck word of this file: heron.\n";

            string problem = Assert.Single(ClaudeFiles.ProblemsOfRuleFile(".claude/rules/sound.md", text, Files));
            Assert.Contains("lists no pattern", problem);
        }

        [Fact]
        public void A_rule_file_without_front_matter_is_found()
        {
            string problem = Assert.Single(ClaudeFiles.ProblemsOfRuleFile(".claude/rules/sound.md", "# Rules\n\nA rule.\n", Files));

            Assert.Contains("does not open with front matter", problem);
        }

        [Fact]
        public void A_rule_file_without_a_check_word_is_found()
        {
            string text = "---\npaths:\n  - \"docs/*.md\"\n---\n\n# Rules\n";

            string problem = Assert.Single(ClaudeFiles.ProblemsOfRuleFile(".claude/rules/docs.md", text, Files));
            Assert.Contains("has no line \"Check word of this file", problem);
        }

        // ---- the checks can fail: skills ----

        [Fact]
        public void A_skill_in_order_has_no_problems()
        {
            string text = "---\nname: finish-round\ndescription: Close a round of work.\n---\n\n# Finishing a round\n";

            Assert.Empty(ClaudeFiles.ProblemsOfSkill("finish-round", text));
        }

        [Fact]
        public void A_skill_whose_name_is_not_its_folders_is_found()
        {
            string text = "---\nname: finish\ndescription: Close a round of work.\n---\n";

            string problem = Assert.Single(ClaudeFiles.ProblemsOfSkill("finish-round", text));
            Assert.Contains("declares the name \"finish\", and its folder is \"finish-round\"", problem);
        }

        [Theory]
        [InlineData("---\nname: finish-round\n---\n")]
        [InlineData("---\nname: finish-round\ndescription:\n---\n")]
        public void A_skill_without_a_description_is_found(string text)
        {
            string problem = Assert.Single(ClaudeFiles.ProblemsOfSkill("finish-round", text));

            Assert.Contains("has no description", problem);
        }

        [Fact]
        public void A_skill_whose_description_is_too_long_is_found()
        {
            string text = "---\nname: finish-round\ndescription: " + new string('a', ClaudeFiles.DescriptionLimit + 1) + "\n---\n";

            string problem = Assert.Single(ClaudeFiles.ProblemsOfSkill("finish-round", text));
            Assert.Contains("more than 1024", problem);
        }

        [Fact]
        public void A_skill_with_a_name_in_capitals_is_found()
        {
            string text = "---\nname: Finish_Round\ndescription: Close a round of work.\n---\n";

            string problem = Assert.Single(ClaudeFiles.ProblemsOfSkill("Finish_Round", text));
            Assert.Contains("small letters, digits and hyphens", problem);
        }

        [Fact]
        public void A_skill_without_front_matter_is_found()
        {
            string problem = Assert.Single(ClaudeFiles.ProblemsOfSkill("finish-round", "# Finishing a round\n"));

            Assert.Contains("does not open with front matter", problem);
        }
    }
}

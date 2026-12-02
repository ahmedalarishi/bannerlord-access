using System;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// What every session loads stays small, and leads to everything else (round 113).
    /// CLAUDE.md and the status it pulls in are paid for at every step of every session: the
    /// old file was 740,000 characters. And a document that cannot be reached from there in
    /// two steps is a document no session will open. Each check is also run over a scratch
    /// repository with the fault planted in it.
    /// </summary>
    public sealed class AlwaysLoadedTests : IDisposable
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly string _scratch = Path.Combine(Path.GetTempPath(), "bannerlord-access-loaded-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_scratch))
            {
                Directory.Delete(_scratch, recursive: true);
            }
        }

        // ---- the real repository ----

        [Fact]
        public void What_every_session_loads_stays_within_its_budget()
        {
            Problems.AssertNone(DocumentRules.ProblemsOfWhatAlwaysLoads(Root));
        }

        [Fact]
        public void Every_document_can_be_reached_from_what_always_loads_in_two_steps()
        {
            Problems.AssertNone(DocumentRules.ProblemsOfReach(Root));
        }

        // ---- the checks can fail: the budget ----

        [Fact]
        public void A_small_file_that_pulls_in_the_status_has_no_problems()
        {
            Write("CLAUDE.md", "# Instructions\n\nA rule.\n\n@docs/STATUS.md\n");
            Write("docs/STATUS.md", "# Status\n\nRound 200.\n");

            Assert.Equal(new[] { "docs/STATUS.md" }, DocumentRules.Imports(File.ReadAllText(Path.Combine(_scratch, "CLAUDE.md"))));
            Assert.Empty(DocumentRules.ProblemsOfWhatAlwaysLoads(_scratch));
        }

        [Fact]
        public void The_lines_of_what_is_pulled_in_count_and_one_line_too_many_is_found()
        {
            Write("docs/STATUS.md", Lines(50));
            Write("CLAUDE.md", Lines(DocumentRules.AlwaysLoadedLines - 50 - 1) + "@docs/STATUS.md\n");
            Assert.Empty(DocumentRules.ProblemsOfWhatAlwaysLoads(_scratch));

            Write("CLAUDE.md", Lines(DocumentRules.AlwaysLoadedLines - 50) + "@docs/STATUS.md\n");
            string problem = Assert.Single(DocumentRules.ProblemsOfWhatAlwaysLoads(_scratch));
            Assert.StartsWith("CLAUDE.md with docs/STATUS.md: 201 lines, more than 200.", problem);
            Assert.Contains("Move what one area needs into that area's rule file", problem);
        }

        [Fact]
        public void Too_many_characters_are_found()
        {
            Write("docs/STATUS.md", "# Status\n");
            Write("CLAUDE.md", new string('a', DocumentRules.AlwaysLoadedCharacters) + "\n@docs/STATUS.md\n");

            string problem = Assert.Single(DocumentRules.ProblemsOfWhatAlwaysLoads(_scratch));
            Assert.Contains("characters, more than 20000", problem);
        }

        [Fact]
        public void A_file_that_does_not_pull_in_the_status_is_found()
        {
            Write("CLAUDE.md", "# Instructions\n\nThe status is in `docs/STATUS.md`.\n");
            Write("docs/STATUS.md", "# Status\n");

            string problem = Assert.Single(DocumentRules.ProblemsOfWhatAlwaysLoads(_scratch));
            Assert.Contains("does not pull in docs/STATUS.md", problem);
        }

        [Fact]
        public void A_file_that_is_pulled_in_and_is_not_there_is_found()
        {
            Write("CLAUDE.md", "# Instructions\n\n@docs/STATUS.md\n@docs/GONE.md\n");
            Write("docs/STATUS.md", "# Status\n");

            string problem = Assert.Single(DocumentRules.ProblemsOfWhatAlwaysLoads(_scratch));
            Assert.Equal("docs/GONE.md is pulled in by what always loads, and is not there.", problem);
        }

        // ---- the checks can fail: reach ----

        [Fact]
        public void A_document_two_steps_away_is_reached_and_one_three_steps_away_is_not()
        {
            Write("CLAUDE.md", "# Instructions\n\nSee `docs/ONE.md`.\n\n@docs/STATUS.md\n");
            Write("docs/STATUS.md", "# Status\n");
            Write("docs/ONE.md", "# One\n\nSee `docs/TWO.md`.\n");
            Write("docs/TWO.md", "# Two\n\nSee `docs/THREE.md`.\n");
            Write("docs/THREE.md", "# Three\n");

            string problem = Assert.Single(DocumentRules.ProblemsOfReach(_scratch));
            Assert.StartsWith("docs/THREE.md cannot be reached from CLAUDE.md in two steps.", problem);
        }

        [Fact]
        public void A_document_is_reached_by_a_link_by_its_folder_and_a_skill_by_its_name()
        {
            Write("CLAUDE.md", "# Instructions\n\nSee [the guide](docs/GUIDE.md), the folder `libs/thing`, and the skill `finish-round`.\n\n@docs/STATUS.md\n");
            Write("docs/STATUS.md", "# Status\n");
            Write("docs/GUIDE.md", "# Guide\n\nSee [the notes](../NOTES.md).\n");
            Write("NOTES.md", "# Notes\n");
            Write("libs/thing/README.md", "# A library\n");
            Write(".claude/skills/finish-round/SKILL.md", "---\nname: finish-round\ndescription: Close a round.\n---\n");

            Assert.Empty(DocumentRules.ProblemsOfReach(_scratch));
        }

        [Fact]
        public void A_document_that_nothing_names_is_found()
        {
            Write("CLAUDE.md", "# Instructions\n\n@docs/STATUS.md\n");
            Write("docs/STATUS.md", "# Status\n");
            Write("docs/ORPHAN.md", "# Nobody points here\n");

            string problem = Assert.Single(DocumentRules.ProblemsOfReach(_scratch));
            Assert.StartsWith("docs/ORPHAN.md cannot be reached", problem);
        }

        [Fact]
        public void A_rounds_record_and_its_material_need_no_one_to_name_them()
        {
            Write("CLAUDE.md", "# Instructions\n\nSearch `docs/history`.\n\n@docs/STATUS.md\n");
            Write("docs/STATUS.md", "# Status\n");
            Write("docs/history/README.md", "# History\n\n- [Rounds 200 to 299](0200-0299/README.md)\n");
            Write("docs/history/0200-0299/README.md", "# Rounds 200 to 299\n");
            Write("docs/history/0200-0299/round-0200-first.md", "# Round 200: the first\n");
            Write("docs/history/0200-0299/round-0200-first-material/notes.md", "# Notes\n");

            Assert.Empty(DocumentRules.ProblemsOfReach(_scratch));
        }

        private static string Lines(int count)
        {
            return string.Concat(Enumerable.Repeat("a line\n", count));
        }

        private void Write(string name, string text)
        {
            string path = Path.Combine(_scratch, name.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }
    }
}

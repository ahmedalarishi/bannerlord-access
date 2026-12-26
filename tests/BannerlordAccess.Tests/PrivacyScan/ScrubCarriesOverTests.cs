using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.PrivacyScan.Scrub;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// What a scrub has to carry over, because the rewrite itself makes it wrong: the names of
    /// commits in texts, and the checksums of files. One small history is written twice by hand, as
    /// it is and as it has to come out, down to the last commit's id. Two checks judge a copy, the
    /// tool's own and a script that shares no code with it, and each has to say everything that is
    /// wrong with a wrong copy.
    /// </summary>
    public sealed class ScrubCarriesOverTests : IClassFixture<ScrubCarriesOverTests.Histories>
    {
        private readonly Histories _histories;

        public ScrubCarriesOverTests(Histories histories)
        {
            _histories = histories;
        }

        [Fact]
        public void The_copy_is_the_history_that_was_written_by_hand()
        {
            ScrubResult result = _histories.Scrubbed.Value;
            var copy = new GitRepository(result.Folder);
            string tip = copy.Run("rev-parse", "main").Trim();

            if (tip != _histories.After.Tip)
            {
                // The same id means the same history to the byte. Where it is another one, this shows where they part.
                string[] all = { "log", "-p", "--diff-merges=separate", "--full-index", "--root", "--date-order", "--format=%P|%an|%ae|%ad|%cn|%ce|%cd|%B", "main" };
                Assert.Equal(_histories.After.Git.Run(all), copy.Run(all));
            }

            Assert.Equal(_histories.After.Tip, tip);
            Assert.Empty(result.Problems);
        }

        [Fact]
        public void What_was_carried_over_is_counted()
        {
            RewriteOutcome outcome = _histories.Scrubbed.Value.Outcome;

            Assert.Equal(4, outcome.Commits);
            Assert.Equal(4, outcome.ChangedSignatures);
            Assert.Equal(6, outcome.CarriedNames); // four in files, two in messages
            Assert.Equal(1, outcome.RenewedChecksumFiles);
        }

        [Fact]
        public void The_script_finds_nothing_wrong_with_a_right_copy_and_keeps_the_plan_to_itself()
        {
            (int exitCode, string output) = Check(_histories.Before, _histories.After);

            Assert.True(exitCode == 0 && output.Contains("PROBLEMS: 0"), output);
            Assert.DoesNotContain("marisol", output);
            Assert.DoesNotContain("planted", output);
        }

        [Theory]
        [InlineData("lib/old.dll was to be removed", "commit 1: the file lists differ")]
        [InlineData("Commit 2 (", "commit 2: the author line")] // it kept its name; the committer did not
        [InlineData("): the message is not", "commit 3: the message is not")] // it names the old commit
        [InlineData("notes.md differs by more", "notes.md is not the original")] // it names the old commit too
        [InlineData("docs/old/same.md differs by more", "docs/old/same.md is not the original")] // another word
        [InlineData("SHA256SUMS.txt differs by more", "SHA256SUMS.txt is not the original")] // the sums of other texts
        [InlineData("Commit 4 (", "commit 4: the committer line")] // signed a minute later
        public void Everything_that_is_wrong_with_a_copy_is_told_by_both(string tool, string script)
        {
            Assert.Contains(_histories.ToolOnWrong.Value, problem => problem.Contains(tool));
            Assert.Contains(script, _histories.ScriptOnWrong.Value.Output);
            Assert.Equal(1, _histories.ScriptOnWrong.Value.ExitCode);
        }

        [Fact]
        public void A_copy_that_lacks_commits_is_told_by_both()
        {
            HandMadeHistory cut = _histories.Write(Kind.CutShort);

            Assert.Contains("The original has 4 commits and the copy 2.", Verify(_histories.Before, cut));

            (int exitCode, string output) = Check(_histories.Before, cut);
            Assert.Equal(1, exitCode);
            Assert.Contains("commit counts differ: 4 and 2", output);
        }

        [Fact]
        public void A_name_that_fits_two_commits_of_the_copy_is_told_by_both()
        {
            HandMadeHistory before = WriteAlike("marisol", out _, out _);
            HandMadeHistory after = WriteAlike("someone", out string left, out string right);

            Assert.Equal(left.Substring(0, 7), right.Substring(0, 7));
            Assert.Contains(Verify(before, after), problem => problem.Contains(left.Substring(0, 7) + ", and that fits more"));

            (int exitCode, string output) = Check(before, after);
            Assert.Equal(1, exitCode);
            Assert.Contains(left.Substring(0, 7) + ", and that fits several", output);
        }

        [Fact]
        public void A_text_that_names_a_commit_after_it_stops_the_scrub()
        {
            var history = new HandMadeHistory(_histories.NewFolder());
            string first = history.Commit("marisol", 1, "first", new string[0], ("a.md", "one"));
            string later = history.Commit("marisol", 3, "later", new[] { first }, ("a.md", "two"));
            string earlier = history.Commit("marisol", 2, "earlier", new[] { first }, ("a.md", "see " + later));
            history.Commit("marisol", 4, "both", new[] { earlier, later }, ("a.md", "three"));

            GitException problem = Assert.Throws<GitException>(() => HistoryRewriter.Rewrite(history.Git, Histories.Plan));

            Assert.Contains(later, problem.Message);
        }

        /// <summary>
        /// Two commits side by side and a third that names the left one. The minutes were searched
        /// for: signed by "someone", the two have ids that begin with the same seven letters.
        /// </summary>
        private HandMadeHistory WriteAlike(string who, out string left, out string right)
        {
            var history = new HandMadeHistory(_histories.NewFolder());
            string first = history.Commit(who, 1, "first", new string[0], ("a.md", "one"));
            left = history.Commit(who, 6834, "left", new[] { first }, ("a.md", "left"));
            right = history.Commit(who, 4575, "right", new[] { first }, ("a.md", "right"));
            history.Commit(who, 6835, "both", new[] { left, right }, ("a.md", "see " + left.Substring(0, 7)));
            history.WriteInfo("privacy-scrub.txt", Histories.PlanText);
            return history;
        }

        private static List<string> Verify(HandMadeHistory original, HandMadeHistory copy)
        {
            return ScrubVerifier.Verify(original.Git, "main", copy.Git, Histories.Plan);
        }

        private static (int ExitCode, string Output) Check(HandMadeHistory original, HandMadeHistory copy)
        {
            return DevToolsTests.Python(RepositoryTree.Root, "tools/privacy-scrub-check.py", original.Git.Root, copy.Git.Root);
        }

        /// <summary>
        /// The small history as it is, and its copies: the right one, one that is wrong in everything
        /// that the checks have to see, and one that ends before the last commit.
        /// </summary>
        internal enum Kind
        {
            AsItIs,
            Right,
            Wrong,
            CutShort,
        }

        /// <summary>The history as it is, the one that has to come out of it, and what the tool made of it.</summary>
        public sealed class Histories : IDisposable
        {
            internal const string PlanText = "find: marisol\nwith: someone\nfind: planted\nwith: <gone>\nremove: lib/old.dll\nsums: docs/old/SHA256SUMS.txt\n";

            internal static readonly ScrubPlan Plan = ScrubPlan.Parse(PlanText);

            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("scrub-carries-over");

            /// <summary>The id that the commit beside the main line has in the history as it is.</summary>
            private string _oldSide = string.Empty;

            public Histories()
            {
                Before = Write(Kind.AsItIs);
                Before.WriteInfo("privacy-scrub.txt", PlanText);
                After = Write(Kind.Right);
                Scrubbed = new Lazy<ScrubResult>(() => ScrubCommand.Run(Before.Git.Root, "main", NewFolder(), Plan));
                var wrong = new Lazy<HandMadeHistory>(() => Write(Kind.Wrong));
                ToolOnWrong = new Lazy<List<string>>(() => Verify(Before, wrong.Value));
                ScriptOnWrong = new Lazy<(int ExitCode, string Output)>(() => Check(Before, wrong.Value));
            }

            internal HandMadeHistory Before { get; }

            internal HandMadeHistory After { get; }

            internal Lazy<ScrubResult> Scrubbed { get; }

            internal Lazy<List<string>> ToolOnWrong { get; }

            internal Lazy<(int ExitCode, string Output)> ScriptOnWrong { get; }

            public void Dispose() => _scratch.Dispose();

            public string NewFolder() => _scratch.File(Guid.NewGuid().ToString("N").Substring(0, 8));

            /// <summary>A first commit, one beside the main line, one on it, and one that joins the two.</summary>
            internal HandMadeHistory Write(Kind kind)
            {
                bool wrong = kind == Kind.Wrong;
                (string who, string word) = kind == Kind.AsItIs ? ("marisol", "planted") : ("someone", "<gone>");
                var history = new HandMadeHistory(NewFolder());
                (string, string)[] removed = kind == Kind.AsItIs || wrong ? new[] { ("lib/old.dll", "library") } : new (string, string)[0];

                string first = history.Commit(who, 1, "the first, " + word, new string[0], removed.Append(("notes.md", "first notes, " + word + "\n")).ToArray());
                string side = history.Commit(
                    wrong ? "marisol" : who, who, 2, "the side", new[] { first }, new[] { ("notes.md", "first notes, " + word + "\n"), ("side.md", "of the side\n") });
                _oldSide = kind == Kind.AsItIs ? side : _oldSide;

                // The main line names both commits before it, and one of them is no parent of its own.
                string named = wrong ? _oldSide : side;
                (string File, string Text)[] files =
                {
                    ("notes.md", "The side is " + named + ", the first is " + first.Substring(0, 8) + " (" + first.Substring(0, 7) + ").\n"),
                    ("docs/old/README.md", "As it stood in " + first + ".\n"),
                    ("docs/old/part.md", word + "\n"),
                    ("docs/old/same.md", wrong ? "nothing to change here\n" : "nothing to change\n"),
                };
                string sums = string.Concat(files.Skip(1).Select(file => Sha256(wrong ? file.Text + "old" : file.Text) + "  " + Path.GetFileName(file.File) + "\n"));
                files = files.Append(("docs/old/SHA256SUMS.txt", sums)).ToArray();
                string line = history.Commit(who, 3, "after " + named.Substring(0, 7), new[] { first }, files);
                if (kind != Kind.CutShort)
                {
                    history.Commit(who, wrong ? 5 : 4, "both lines, " + side, new[] { line, side }, files.Append(("side.md", "of the side\n")).ToArray());
                }

                return history;
            }

            private static string Sha256(string text)
            {
                using (SHA256 sha = SHA256.Create())
                {
                    return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
                }
            }
        }
    }
}

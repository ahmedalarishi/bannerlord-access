using System;
using System.IO;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The script that breaks a rule on purpose, tools/dev/break-on-purpose.py, run the way a
    /// person runs it. Whether a test protects its rule is decided by this script, so it is held
    /// to its own lines: what it refuses, and what it says of each break.
    /// </summary>
    public sealed class BreakOnPurposeScriptTests : IDisposable
    {
        private const string Script = "tools/dev/break-on-purpose.py";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("break-on-purpose");

        public void Dispose()
        {
            _scratch.Dispose();
        }

        /// <summary>A breaks file in the scratch folder, with this text.</summary>
        private string Breaks(string text)
        {
            string path = _scratch.File("breaks.py");
            File.WriteAllText(path, text, new UTF8Encoding(false));
            return path;
        }

        [Fact]
        public void The_break_runner_refuses_the_repository_it_lives_in_and_a_folder_that_is_no_checkout()
        {
            string breaks = Breaks("MUTATIONS = []\n");

            (int ownCode, string own) = DevToolsTests.Python(Root, Script, Root, breaks);
            (int plainCode, string plain) = DevToolsTests.Python(Root, Script, _scratch.Path, breaks);

            Assert.NotEqual(0, ownCode);
            Assert.Contains("Refused: this is the repository the script lives in", own);
            Assert.NotEqual(0, plainCode);
            Assert.Contains("is not a git checkout", plain);
        }

        [Fact]
        public void The_break_runner_does_not_end_on_a_name_that_the_consoles_code_page_cannot_write()
        {
            // A theory over infinity is shown with its sign, and a run of many breaks once
            // ended on writing that name into a file (round 144). The break here is one
            // whose text is not in the file, so nothing is built: its name is written and the run goes on.
            string clone = Path.Combine(_scratch.Path, "clone");
            Directory.CreateDirectory(Path.Combine(clone, ".git"));
            File.WriteAllText(Path.Combine(clone, "Rule.cs"), "the rule\n");
            string breaks = Breaks("MUTATIONS = [(\"a pace of \\u221e\", \"Rule.cs\", \"a text that is not there\", \"\", \"NoTests\")]\n");

            (int exitCode, string output) = DevToolsTests.Python(Root, Script, clone, breaks);

            Assert.True(exitCode == 0, output);
            Assert.Contains("NOT APPLIED", output);
            Assert.Contains("--- 1 mutations, 0 caught", output);
        }
    }
}

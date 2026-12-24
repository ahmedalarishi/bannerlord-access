using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The scripts that start the privacy tool know whether it ran (round 166). A scan once ended
    /// after a second with the exit code 0 and without a word, and its program ran on unheard:
    /// Windows PowerShell had not waited for it, and the exit code that was read was the build's.
    /// The hook before every push goes by that exit code alone, so such a scan would let a push
    /// through that nobody looked at.
    ///
    /// The shell does the same at every start with a program that has windows, so that is what
    /// stands in here for the rare moment in which it takes the tool for one.
    /// </summary>
    public sealed class PrivacyToolScriptTests : IDisposable
    {
        private static readonly string Tools = Path.Combine(
            GitRepository.FindRoot(AppContext.BaseDirectory) ?? throw new InvalidOperationException("The tests are not running inside the repository."),
            "tools");

        private static readonly string System32 = Environment.GetFolderPath(Environment.SpecialFolder.System);

        private readonly string _scratch = Path.Combine(Path.GetTempPath(), "bannerlord-access-tool-script-" + Guid.NewGuid().ToString("N"));

        public PrivacyToolScriptTests() => Directory.CreateDirectory(_scratch);

        public void Dispose() => Directory.Delete(_scratch, recursive: true);

        /// <summary>Runs a script that has loaded the functions, as the tool's own scripts do. An earlier program has ended with 0.</summary>
        private (int ExitCode, string Output) Run(string body)
        {
            string script = Path.Combine(_scratch, Guid.NewGuid().ToString("N") + ".ps1");
            File.WriteAllText(script, string.Join(
                Environment.NewLine,
                "$ErrorActionPreference = \"Stop\"",
                ". \"" + Path.Combine(Tools, "Invoke-PrivacyTool.ps1") + "\"",
                "cmd /c \"exit 0\"",
                body,
                "exit $LASTEXITCODE"));
            var info = new ProcessStartInfo("powershell.exe", $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{script}\"");
            return OtherProcess.Run(info, 120000, "A script that starts a program");
        }

        [Fact]
        public void A_program_that_was_not_waited_for_is_a_failure_and_says_so()
        {
            (int exitCode, string output) = Run($"Invoke-ToItsEnd -Program \"{Path.Combine(System32, "rundll32.exe")}\"");

            Assert.NotEqual(0, exitCode);
            Assert.Contains("rundll32.exe did not run to its end", output);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void What_a_program_says_and_its_exit_code_are_handed_on(int own)
        {
            string program = Path.Combine(System32, "cmd.exe");

            (int exitCode, string output) = Run($"Invoke-ToItsEnd -Program \"{program}\" -Arguments @(\"/c\", \"echo Result: as it is & exit {own}\")");

            Assert.Equal(own, exitCode);
            Assert.Contains("Result: as it is", output);
        }

        /// <summary>Two scans that are started together each build the tool, into one folder: the second one waits.</summary>
        [Fact]
        public void One_build_waits_for_another()
        {
            string name = "BannerlordAccess.Test." + Guid.NewGuid().ToString("N");
            string asks = Path.Combine(_scratch, "asks");
            string done = Path.Combine(_scratch, "done");
            using (var turn = new Mutex(true, name))
            {
                (int ExitCode, string Output) ended = default;
                var other = new Thread(() => ended = Run(
                    $"Set-Content \"{asks}\" x{Environment.NewLine}Invoke-InTurn -Name \"{name}\" -Do {{ Set-Content \"{done}\" x }}"));
                other.Start();
                Assert.True(SpinWait.SpinUntil(() => File.Exists(asks) || !other.IsAlive, 60000));
                bool waited = !SpinWait.SpinUntil(() => File.Exists(done) || !other.IsAlive, 1500);

                turn.ReleaseMutex();
                other.Join();

                Assert.True(ended.ExitCode == 0, ended.Output);
                Assert.True(File.Exists(done));
                Assert.True(waited, "It did not wait for its turn.");
            }
        }

        /// <summary>A build that was ended in the middle leaves its turn behind, and nobody waits for it for good.</summary>
        [Fact]
        public void A_turn_that_was_left_behind_is_taken()
        {
            string name = "BannerlordAccess.Test." + Guid.NewGuid().ToString("N");
            using (var turn = new Mutex(false, name))
            {
                var whoLeaves = new Thread(() => turn.WaitOne());
                whoLeaves.Start();
                whoLeaves.Join();

                (int exitCode, string output) = Run($"Invoke-InTurn -Name \"{name}\" -Do {{ \"its turn\" }}");

                Assert.True(exitCode == 0, output);
                Assert.Contains("its turn", output);
            }
        }

        /// <summary>Whoever starts the tool does it through the one function: a script with a start of its own would be back at what round 166 found.</summary>
        [Fact]
        public void No_script_starts_the_tool_by_itself()
        {
            List<string> who = Directory.GetFiles(Tools, "*.ps1")
                .Where(path => File.ReadAllText(path).IndexOf("BannerlordAccess.PrivacyScan.exe", StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(path => Path.GetFileName(path))
                .ToList();

            Assert.Equal(new[] { "Invoke-PrivacyTool.ps1" }, who);
            foreach (string script in new[] { "privacy-scan.ps1", "privacy-scrub.ps1" })
            {
                string text = File.ReadAllText(Path.Combine(Tools, script)).Replace("\r\n", "\n");
                Assert.EndsWith("\nInvoke-PrivacyTool -Arguments $arguments\nexit $LASTEXITCODE\n", text);
            }
        }
    }
}

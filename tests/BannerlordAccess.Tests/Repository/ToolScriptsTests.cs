using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The tool scripts are plain ASCII (round 113). Windows PowerShell 5.1 reads a script
    /// that has no byte order mark in the machine's own code page, so a character outside
    /// ASCII inside a string would be read as something else on a machine with another
    /// code page, and nothing would say so. One rule is simpler to keep than a byte order
    /// mark on every script: nothing outside ASCII.
    /// </summary>
    public class ToolScriptsTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        public static IEnumerable<object[]> Scripts()
        {
            return Directory.GetFiles(Path.Combine(Root, "tools"), "*.ps1")
                .Select(Path.GetFileName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .Select(name => new object[] { name! });
        }

        [Fact]
        public void There_are_tool_scripts_to_check()
        {
            // A moved folder must not pass as "every script is fine".
            Assert.True(Scripts().Count() >= 9, "Fewer tool scripts than the repository is known to have were found under tools.");
        }

        /// <summary>
        /// Every script that takes parameters takes named ones only (round 115). Without that,
        /// a plain word goes to the next parameter in line and a misspelled switch is passed
        /// over: a second file after -Built became the file the privacy scan wrote its report
        /// to, and a stray word would become the deploy's configuration or the scrub's target.
        /// </summary>
        [Theory]
        [MemberData(nameof(Scripts))]
        public void A_tool_script_with_parameters_takes_named_ones_only(string script)
        {
            string text = File.ReadAllText(Path.Combine(Root, "tools", script));
            int parameters = text.IndexOf("\nparam(", StringComparison.Ordinal);
            if (parameters < 0)
            {
                return; // a script of functions only, loaded with a dot
            }

            string before = text.Substring(0, parameters);
            Assert.True(
                before.TrimEnd().EndsWith("[CmdletBinding(PositionalBinding = $false)]", StringComparison.Ordinal),
                $"tools/{script} takes parameters by position: put [CmdletBinding(PositionalBinding = $false)] right above its param.");
        }

        [Fact]
        public void The_hook_before_a_push_runs_the_scan_of_what_the_push_sends_and_answers_with_its_result()
        {
            // Git runs the hook with a shell, which takes a carriage return for part of a
            // command: one Windows line end, and the hook fails before it scans anything.
            byte[] bytes = File.ReadAllBytes(Path.Combine(Root, "tools", "hooks", "pre-push"));
            Assert.DoesNotContain(bytes, value => value == (byte)'\r' || value > 127);

            string[] lines = System.Text.Encoding.ASCII.GetString(bytes).Split('\n').Where(line => line.Length > 0).ToArray();
            Assert.Equal("#!/bin/sh", lines[0]);

            // The scan is the last command, so its exit code is the hook's: a finding stops the push.
            string last = lines.Last(line => !line.StartsWith("#", StringComparison.Ordinal));
            Assert.Contains("tools/privacy-scan.ps1", last);
            Assert.EndsWith(" -Unpushed", last);
        }

        [Theory]
        [MemberData(nameof(Scripts))]
        public void A_tool_script_holds_nothing_outside_ASCII(string script)
        {
            byte[] bytes = File.ReadAllBytes(Path.Combine(Root, "tools", script));

            var lines = new List<int>();
            int line = 1;
            foreach (byte value in bytes)
            {
                if (value == (byte)'\n')
                {
                    line++;
                }
                else if (value > 127 && (lines.Count == 0 || lines[lines.Count - 1] != line))
                {
                    lines.Add(line);
                }
            }

            Assert.True(
                lines.Count == 0,
                $"tools/{script} has characters outside ASCII on line {string.Join(", ", lines)}. "
                + "Windows PowerShell reads a script without a byte order mark in the machine's own code page: "
                + "write the text with plain characters.");
        }
    }
}

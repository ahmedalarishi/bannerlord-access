using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The tool scripts are plain ASCII (round 113). Windows PowerShell 5.1 reads a script
    /// that has no byte order mark in the machine's own code page, so a character outside
    /// ASCII inside a string would be read as something else on a machine with another
    /// code page, and nothing would say so. One rule is simpler to keep than a byte order
    /// mark on every script: nothing outside ASCII. How a script begins that is started by
    /// itself is held here too.
    /// </summary>
    public class ToolScriptsTests
    {
        private const string Parameters = "\nparam(";

        private static readonly string Root = RepositoryTree.Root;

        public static IEnumerable<object[]> Scripts()
        {
            return Directory.GetFiles(Path.Combine(Root, "tools"), "*.ps1")
                .Select(Path.GetFileName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .Select(name => new object[] { name! });
        }

        /// <summary>The scripts that are started by themselves: they take parameters. The others hold functions only and are loaded with a dot.</summary>
        public static IEnumerable<object[]> StartedScripts() => Scripts().Where(script => Text((string)script[0]).Contains(Parameters));

        private static string Text(string script) => File.ReadAllText(Path.Combine(Root, "tools", script));

        [Fact]
        public void There_are_tool_scripts_to_check()
        {
            // A moved folder must not pass as "every script is fine".
            Assert.True(StartedScripts().Count() >= 9, "Fewer tool scripts than the repository is known to have were found under tools.");
        }

        /// <summary>
        /// Every script that takes parameters takes named ones only (round 115). Without that,
        /// a plain word goes to the next parameter in line and a misspelled switch is passed
        /// over: a second file after -Built became the file the privacy scan wrote its report
        /// to, and a stray word would become the deploy's configuration or the scrub's target.
        /// </summary>
        [Theory]
        [MemberData(nameof(StartedScripts))]
        public void A_tool_script_with_parameters_takes_named_ones_only(string script)
        {
            string text = Text(script);
            string before = text.Substring(0, text.IndexOf(Parameters, StringComparison.Ordinal));

            Assert.True(
                before.TrimEnd().EndsWith("[CmdletBinding(PositionalBinding = $false)]", StringComparison.Ordinal),
                $"tools/{script} takes parameters by position: put [CmdletBinding(PositionalBinding = $false)] right above its param.");
        }

        /// <summary>
        /// Every script stops at its first error (round 171). Without that line a statement that
        /// fails ends alone, and the script goes on: the look through a log that is not there would
        /// say that nothing private is in it. It is held by the text, because a case that runs
        /// through one of the tests' drivers does not show it: the driver sets the same for itself,
        /// and a script that it calls has it from there.
        /// </summary>
        [Theory]
        [MemberData(nameof(StartedScripts))]
        public void A_tool_script_stops_at_its_first_error(string script)
        {
            string text = Text(script);
            string behind = text.Substring(text.IndexOf("\n)", text.IndexOf(Parameters, StringComparison.Ordinal), StringComparison.Ordinal) + 2);
            string first = behind.Split('\n').Select(line => line.Trim()).First(line => line.Length > 0 && line[0] != '#');

            Assert.Equal("$ErrorActionPreference = 'Stop'", first.Replace('"', '\''));
        }

        /// <summary>
        /// What that line says stays so to the script's end (round 171). A later one that sets
        /// something else would let the script go past an error that nobody caught, and no case that
        /// runs through a driver would show it. So the name stands once in a script, in whatever way
        /// it is set. A file that is loaded with a dot runs in the script that loads it, and one such
        /// line there would count for all that follows: it holds the name not at all.
        /// </summary>
        [Theory]
        [MemberData(nameof(Scripts))]
        public void No_later_line_lets_a_tool_script_go_past_an_error(string script)
        {
            string text = Text(script);

            int named = Regex.Matches(text, "ErrorActionPreference", RegexOptions.IgnoreCase).Count;

            Assert.True(
                named == (text.Contains(Parameters) ? 1 : 0),
                $"tools/{script} names ErrorActionPreference {named} times. A script that is started names it once, in its first statement, and a file that is loaded with a dot not at all.");
        }

        /// <summary>What the hook and its starter do is held by real pushes, in PrePushHookTests.</summary>
        [Theory]
        [InlineData("pre-push")]
        [InlineData("starter")]
        public void The_hook_before_a_push_is_written_for_the_shell_that_runs_it(string file)
        {
            // Git runs it with a shell, which takes a carriage return for part of a
            // command: one Windows line end, and the hook fails before it scans anything.
            byte[] bytes = File.ReadAllBytes(Path.Combine(Root, "tools", "hooks", file));

            Assert.DoesNotContain(bytes, value => value == (byte)'\r' || value > 127);
            Assert.StartsWith("#!/bin/sh\n", System.Text.Encoding.ASCII.GetString(bytes));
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

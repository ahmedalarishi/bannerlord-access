using System;
using System.Diagnostics;
using System.Linq;
using Xunit;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// What another program wrote comes back as it wrote it (round 116): no line is added,
    /// and none is lost. Each of its two outputs ends with a sign that is not a line; taken
    /// for one, it once put a blank line first in about one run of six, and a test that read
    /// the first line failed by chance.
    /// </summary>
    public class OtherProcessTests
    {
        private static (int ExitCode, string Output) Command(string line)
        {
            return OtherProcess.Run(new ProcessStartInfo("cmd.exe", "/d /c " + line), 30000, "the command line");
        }

        [Fact]
        public void A_program_that_writes_one_line_gives_back_that_line_alone()
        {
            (int exitCode, string output) = Command("echo one");

            Assert.Equal(0, exitCode);
            Assert.Equal("one" + Environment.NewLine, output);
        }

        [Fact]
        public void Lines_on_both_outputs_are_all_kept()
        {
            (int exitCode, string output) = Command("(echo one) & (echo two)1>&2 & (echo three)");

            Assert.Equal(0, exitCode);
            string[] lines = output.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
            Assert.Equal(new[] { "one", "three", "two" }, lines.Where(line => line.Length > 0).OrderBy(line => line, StringComparer.Ordinal));
            Assert.Equal(4, lines.Length);
        }
    }
}

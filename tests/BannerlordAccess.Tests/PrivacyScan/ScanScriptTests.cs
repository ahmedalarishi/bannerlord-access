using System;
using System.Diagnostics;
using System.IO;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.PrivacyScan
{
    /// <summary>
    /// The privacy scan's script takes no word it was not asked for (round 113). The build
    /// guide once started it with two built files after -Built, a comma and a space between
    /// them. Started from a file, the shell does not read that as a list: it handed the
    /// second file's name to the next parameter in line, and that is the file the report is
    /// written to. The scan would have written its report over the release's package.
    /// A word that belongs to no parameter now stops the script before it does anything.
    /// </summary>
    public sealed class ScanScriptTests : IDisposable
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly string _scratch = Path.Combine(Path.GetTempPath(), "bannerlord-access-scan-script-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_scratch))
            {
                Directory.Delete(_scratch, recursive: true);
            }
        }

        [Fact]
        public void A_second_file_after_Built_stops_the_script_and_is_not_written_over()
        {
            Directory.CreateDirectory(_scratch);
            string one = Path.Combine(_scratch, "one.exe");
            string two = Path.Combine(_scratch, "two.zip");
            File.WriteAllText(one, "the first built file");
            File.WriteAllText(two, "the second built file");

            string script = Path.Combine(Root, "tools", "privacy-scan.ps1");
            var info = new ProcessStartInfo(
                "powershell.exe",
                $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"{script}\" -NoHistory -Built \"{one}\", \"{two}\"")
            {
                WorkingDirectory = _scratch,
            };

            (int exitCode, string output) = OtherProcess.Run(info, 300000, "The privacy scan's script");

            Assert.True(File.ReadAllText(two) == "the second built file", "The second file was written over. The script said: " + output);
            Assert.NotEqual(0, exitCode);

            // It was the second file's name that stopped it. The shell gives this error the same
            // name in every language, and another one where there is no script or none it can read.
            Assert.True(output.Contains("PositionalParameterNotFound"), "Something else stopped the script. It said: " + output);

            // The scan itself never ran: its last line is its result.
            Assert.DoesNotContain("Result:", output);
        }
    }
}

using System.Diagnostics;
using System.Text;
using Xunit;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// Runs another program for a test and waits for it, with a limit on the time: its exit
    /// code and everything it wrote. For what can only be seen from outside this process:
    /// the sound library, which reads its settings once in a process, and a tool script
    /// started the way a person starts it.
    /// </summary>
    internal static class OtherProcess
    {
        /// <summary>
        /// Runs it without a window and reads both of its outputs. A program that does not
        /// finish within the limit is ended, and the test fails with what it had written.
        /// </summary>
        public static (int ExitCode, string Output) Run(ProcessStartInfo info, int limitMilliseconds, string what)
        {
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;

            using (Process process = Process.Start(info)!)
            {
                var output = new StringBuilder();

                // The two outputs are read on two threads, so one line is written at a time.
                // Each output ends with a null in place of a line, and that is no line.
                void Take(string? line)
                {
                    if (line != null)
                    {
                        lock (output)
                        {
                            output.AppendLine(line);
                        }
                    }
                }

                process.OutputDataReceived += (_, line) => Take(line.Data);
                process.ErrorDataReceived += (_, line) => Take(line.Data);
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                if (!process.WaitForExit(limitMilliseconds))
                {
                    process.Kill();
                    lock (output)
                    {
                        Assert.Fail($"{what} did not finish within {limitMilliseconds / 1000} seconds. Its output: {output}");
                    }
                }

                // Once more without a limit: only then have both outputs been read to their end.
                process.WaitForExit();
                return (process.ExitCode, output.ToString());
            }
        }
    }
}

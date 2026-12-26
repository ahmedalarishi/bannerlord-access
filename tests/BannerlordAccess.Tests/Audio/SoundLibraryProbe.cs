using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// Opens the sound library in a process of its own and writes down what happened
    /// (round 113). The library reads its settings once, at its first use in a process, so a
    /// test that wants it to start from another folder cannot do that inside the test run:
    /// <see cref="OpenAlManyScriptsFolderTests"/> starts a second process and has this
    /// method called there. It is public and uses nothing of the test framework, so that it
    /// can be called by name from outside.
    /// </summary>
    public static class SoundLibraryProbe
    {
        /// <summary>
        /// Opens a device that renders into memory with the mod's own head model, with the
        /// library file and everything the mod writes for it in <paramref name="folder"/>,
        /// and writes the outcome into <paramref name="resultFile"/> as lines of "key=value".
        /// It never throws: a failure is one of the lines.
        /// </summary>
        public static void Run(string folder, string resultFile)
        {
            var lines = new List<string> { "program's folder=" + AppContext.BaseDirectory };
            try
            {
                var sink = new FakeLogSink();
                using (OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(folder, new LogService(sink), RenderLayout.BinauralHeadModel))
                {
                    AudioDeviceReport? report = device.Open(out string? failure);
                    lines.Add("opened=" + (report != null));
                    lines.Add("failure=" + failure);
                    if (report != null)
                    {
                        lines.Add("rendering=" + report.Rendering);
                        foreach (string warning in report.Warnings)
                        {
                            lines.Add("warning=" + warning);
                        }
                    }
                }

                foreach (var entry in sink.Entries)
                {
                    if (entry.Level == LogLevel.Warning || entry.Level == LogLevel.Error)
                    {
                        lines.Add("logged=" + entry.Message);
                    }
                }
            }
            catch (Exception exception)
            {
                lines.Add("exception=" + exception);
            }

            File.WriteAllLines(resultFile, lines, new UTF8Encoding(false));
        }
    }
}

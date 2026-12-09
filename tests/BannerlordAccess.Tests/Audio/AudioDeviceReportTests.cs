using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The log's line about an opened sound device, word for word, and what the real device
    /// puts into it about its opening (round 124): "opened in four seconds" named no cause,
    /// so the line says what each step took.
    ///
    /// The line does not name the device (round 127, the owner's word): a headset's name
    /// can hold a person's, and a player who sends a log would send it.
    /// </summary>
    public class AudioDeviceReportTests
    {
        [Fact]
        public void The_line_says_how_the_device_renders_and_how_long_it_took_to_open_and_not_its_name()
        {
            var report = new AudioDeviceReport("1.1 ALSOFT 1.25.2", "binaural", 48000, 100, 12);

            Assert.Equal(
                "library '1.1 ALSOFT 1.25.2', binaural, 48000 Hz, 100 mixing blocks a second, opened in 12 ms.",
                report.Describe());
        }

        [Fact]
        public void The_steps_of_the_opening_stand_right_after_its_whole_time()
        {
            var report = new AudioDeviceReport(
                "1.1 ALSOFT 1.25.2", "binaural", 48000, 100, 12,
                notes: new[] { "ear data 'Built-In HRTF'" },
                warnings: new[] { "the binaural rendering is not the precise kind" },
                openSteps: "5 ms loading the library, 7 ms opening the device");

            Assert.Equal(
                "library '1.1 ALSOFT 1.25.2', binaural, 48000 Hz, 100 mixing blocks a second, "
                + "opened in 12 ms (5 ms loading the library, 7 ms opening the device); ear data 'Built-In HRTF'; "
                + "WARNING: the binaural rendering is not the precise kind.",
                report.Describe());
        }

        [Fact]
        public void The_real_device_names_every_step_of_its_opening_in_their_order()
        {
            using (OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(
                AppContext.BaseDirectory, new LogService(new FakeLogSink()), RenderLayout.Binaural))
            {
                AudioDeviceReport? report = device.Open(out string? failure);
                Assert.True(report != null, "The library could not open a device that renders into memory: " + failure);

                Match steps = Regex.Match(
                    report!.OpenSteps ?? "",
                    "^(\\d+) ms finding the library, (\\d+) ms waiting for another opening, (\\d+) ms on the library's files, "
                    + "(\\d+) ms loading the library, (\\d+) ms opening the device, (\\d+) ms finding the ear data, "
                    + "(\\d+) ms making the context$");
                Assert.True(steps.Success, "The steps read: '" + report.OpenSteps + "'");

                // The steps are read from the stopwatch that gives the whole time, so they
                // can never be more than it.
                long together = Enumerable.Range(1, 7).Sum(step => long.Parse(steps.Groups[step].Value, CultureInfo.InvariantCulture));
                Assert.True(
                    together <= report.OpenMilliseconds,
                    $"The steps took {together} ms together, the whole opening {report.OpenMilliseconds} ms.");
                Assert.Contains("opened in " + report.OpenMilliseconds + " ms (" + report.OpenSteps + ")", report.Describe());
            }
        }
    }
}

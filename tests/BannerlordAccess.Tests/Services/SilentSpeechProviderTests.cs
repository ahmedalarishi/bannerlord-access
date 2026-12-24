using System;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using HarmonyLib;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The speech of an unattended tour (round 131): by the owner's word a tour speaks
    /// nothing, and every line still goes through the one speech pipeline into the log.
    /// </summary>
    public sealed class SilentSpeechProviderTests
    {
        private readonly FakeLogSink _sink = new FakeLogSink();

        private ScreenReaderService Pipeline(SilentSpeechProvider provider)
        {
            var log = new LogService(_sink);
            var controller = new SpeechController(provider, new FakeClock(), log);
            controller.Initialize();
            return new ScreenReaderService(controller, new NarrationScheduler(new FakeClock(), TimeSpan.FromMilliseconds(500)), log);
        }

        [Fact]
        public void Every_line_goes_into_the_log_as_spoken()
        {
            ScreenReaderService speech = Pipeline(new SilentSpeechProvider());

            speech.Announce("Inventory. Sword, 1 of 3", AnnouncementPriority.Interrupt);
            speech.Announce("Shield, 2 of 3", AnnouncementPriority.Interrupt);

            Assert.Contains("Spoke [Interrupt]: Inventory. Sword, 1 of 3", _sink.Entries.Select(entry => entry.Message));
            Assert.Contains("Spoke [Interrupt]: Shield, 2 of 3", _sink.Entries.Select(entry => entry.Message));
            Assert.DoesNotContain(_sink.Entries, entry => entry.Level == LogLevel.Error || entry.Level == LogLevel.Warning);
        }

        [Fact]
        public void The_log_says_that_a_tour_speaks_into_the_log_only()
        {
            Pipeline(new SilentSpeechProvider());

            Assert.Contains(
                "Speech provider initialized. Detected screen reader: none, an unattended tour speaks into the log only.",
                _sink.Entries.Select(entry => entry.Message));
        }

        [Fact]
        public void Before_it_starts_it_names_no_screen_reader()
        {
            var provider = new SilentSpeechProvider();

            Assert.Null(provider.DetectedScreenReader);
            Assert.True(provider.Initialize());
            Assert.Equal(SilentSpeechProvider.Name, provider.DetectedScreenReader);
        }

        [Fact]
        public void Silence_and_the_end_ask_nothing_of_anyone()
        {
            var provider = new SilentSpeechProvider();
            provider.Initialize();

            provider.Speak("Sword", interrupt: true);
            provider.Silence();
            Assert.Equal(SilentSpeechProvider.Name, provider.DetectedScreenReader);

            provider.Dispose();
            provider.Speak("Shield", interrupt: false);
            Assert.Null(provider.DetectedScreenReader);

            // The same reading finds what the screen reader's own provider asks.
            Assert.Empty(AskedBy(typeof(SilentSpeechProvider)));
            Assert.Contains("Tolk_Silence", AskedBy(typeof(TolkSpeechProvider)));
        }

        /// <summary>
        /// Everything that a provider's own methods call, by name, read from their compiled code.
        /// The speech library is called by its name and through no seam, so no fake can stand in
        /// its place and be asked.
        /// </summary>
        private static string[] AskedBy(Type provider) => provider
            .GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .SelectMany(method => PatchProcessor.ReadMethodBody(method))
            .Select(step => step.Value)
            .OfType<MethodBase>()
            .Select(called => called.Name)
            .ToArray();
    }
}

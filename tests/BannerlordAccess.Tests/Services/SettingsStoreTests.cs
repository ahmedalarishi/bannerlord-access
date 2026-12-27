using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The settings as the running mod has them (round 110): read through the options
    /// table, changed one option at a time, written to the settings file at each change,
    /// and announced to whoever listens, so that a change made on the options screen
    /// takes hold while the game runs.
    /// </summary>
    public class SettingsStoreTests
    {
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly List<string> _saved = new List<string>();
        private string _file = string.Empty;
        private bool _saveFails;

        private SettingsStore Create()
        {
            return new SettingsStore(
                ModOptions.All,
                () => ModSettings.Parse(_file),
                settings =>
                {
                    if (_saveFails)
                    {
                        throw new UnauthorizedAccessException("the file is held");
                    }

                    _file = settings.Serialize();
                    _saved.Add(_file);
                },
                new LogService(_logSink));
        }

        /// <summary>A store whose file is read at its start and is held by another program from then on.</summary>
        private SettingsStore CreateWithAFileThatCanBeReadOnlyOnce()
        {
            int loads = 0;
            return new SettingsStore(
                ModOptions.All,
                () =>
                {
                    loads++;
                    if (loads > 1)
                    {
                        throw new UnauthorizedAccessException("the file is held");
                    }

                    return ModSettings.Parse(_file);
                },
                settings => _saved.Add(settings.Serialize()),
                new LogService(_logSink));
        }

        private static string[] SettingLines(string file) =>
            file.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith("#")).ToArray();

        [Fact]
        public void WithNothingStored_AnOptionHasItsDefault()
        {
            SettingsStore store = Create();

            Assert.All(ModOptions.All, option => Assert.Equal(option.DefaultValue, store.Get(option)));
            Assert.True(store.IsOn(ModOptions.PathBeacon));
            Assert.False(store.IsOn(ModOptions.FleetRefusalInScenes));
        }

        /// <summary>Each line says the other of the two that its option has without a line, so that only a line that was read passes.</summary>
        [Theory]
        [InlineData("SpeakFleetRefusalInScenes=true", "true")]
        [InlineData("SpeakFleetRefusalInScenes=on", "true")]
        [InlineData("speakfleetrefusalinscenes=YES", "true")]
        [InlineData("PathBeacon=0", "false")]
        [InlineData("pathbeacon=Off", "false")]
        public void AStoredSwitchIsReadTolerantly(string line, string expected)
        {
            ModOption option = ModOptions.All.Single(row => line.StartsWith(row.Key + "=", StringComparison.OrdinalIgnoreCase));
            Assert.NotEqual(expected, option.DefaultValue);
            _file = line;

            Assert.Equal(expected, Create().Get(option));
        }

        [Fact]
        public void AStoredChoiceIsReadWhateverItsCase()
        {
            _file = "PathBeaconOffCourseSound=ping";

            Assert.Equal(CueSounds.PingName, Create().Get(ModOptions.BeaconOffCourseSound));
        }

        [Fact]
        public void AStoredValueThatIsNoChoice_IsTheDefault_AndTheLogSaysSoOnce()
        {
            _file = "PathBeaconBehindSound=Gong\nPathBeacon=perhaps";
            SettingsStore store = Create();

            Assert.Equal(ModOptions.BeaconBehindSound.DefaultValue, store.Get(ModOptions.BeaconBehindSound));
            Assert.Equal(ModOptions.BeaconBehindSound.DefaultValue, store.Get(ModOptions.BeaconBehindSound));
            Assert.Equal(ModOptions.PathBeacon.DefaultValue, store.Get(ModOptions.PathBeacon));

            Assert.Single(_logSink.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("PathBeaconBehindSound") && entry.Message.Contains("Gong"));
            Assert.Single(_logSink.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("PathBeacon=") && entry.Message.Contains("perhaps"));
        }

        [Fact]
        public void AChangeIsWrittenAtOnce_HeldFromThenOn_AndAnnounced()
        {
            SettingsStore store = Create();
            var changed = new List<string>();
            store.Changed += option => changed.Add(option.Key);

            SettingChange result = store.Set(ModOptions.BeaconOffCourseSound, CueSounds.PingName);

            Assert.Equal(SettingChange.Saved, result);
            Assert.Equal(CueSounds.PingName, store.Get(ModOptions.BeaconOffCourseSound));
            Assert.Equal(new[] { "PathBeaconOffCourseSound=Ping" }, SettingLines(_file));
            Assert.Equal(new[] { ModOptions.BeaconOffCourseSound.Key }, changed);
        }

        [Fact]
        public void AChangeToTheValueItAlreadyHas_WritesNothingAndAnnouncesNothing()
        {
            _file = "PathBeacon=false";
            SettingsStore store = Create();
            int announced = 0;
            store.Changed += _ => announced++;

            Assert.Equal(SettingChange.Saved, store.Set(ModOptions.PathBeacon, "false"));

            Assert.Empty(_saved);
            Assert.Equal(0, announced);
        }

        [Fact]
        public void AValueThatIsNoChoiceIsRefused_AndNothingChanges()
        {
            SettingsStore store = Create();
            int announced = 0;
            store.Changed += _ => announced++;

            Assert.Equal(SettingChange.Refused, store.Set(ModOptions.BeaconBehindSound, "Gong"));

            Assert.Equal(ModOptions.BeaconBehindSound.DefaultValue, store.Get(ModOptions.BeaconBehindSound));
            Assert.Empty(_saved);
            Assert.Equal(0, announced);
        }

        [Fact]
        public void TheFileIsReadAfreshBeforeAChangeIsWritten_SoWhatAnotherProgramWroteMeanwhileStays()
        {
            SettingsStore store = Create();

            // The setup program switches achievements on while the game runs.
            _file = "EnableAchievements=true\nSomethingOfALaterVersion=7";
            store.Set(ModOptions.PathBeacon, "false");

            Assert.Equal(
                new[] { "EnableAchievements=true", "PathBeacon=false", "SomethingOfALaterVersion=7" },
                SettingLines(_file).OrderBy(line => line, StringComparer.Ordinal));
        }

        [Fact]
        public void AChangeThatCannotBeWritten_HoldsForThisSession_AndTheLogSaysWhy()
        {
            SettingsStore store = Create();
            var changed = new List<string>();
            store.Changed += option => changed.Add(option.Key);
            _saveFails = true;

            SettingChange result = store.Set(ModOptions.StartInFirstPerson, "false");

            Assert.Equal(SettingChange.HeldForThisSession, result);
            Assert.False(store.IsOn(ModOptions.StartInFirstPerson));
            Assert.Equal(new[] { ModOptions.StartInFirstPerson.Key }, changed);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("StartInFirstPerson"));
        }

        [Fact]
        public void ASettingsFileThatCannotBeReadAtAChange_IsNotOverwritten()
        {
            _file = "EnableAchievements=true";
            SettingsStore store = CreateWithAFileThatCanBeReadOnlyOnce();

            Assert.Equal(SettingChange.HeldForThisSession, store.Set(ModOptions.PathBeacon, "false"));

            Assert.Empty(_saved); // what cannot be read is not replaced by what the mod happens to remember
            Assert.False(store.IsOn(ModOptions.PathBeacon));
        }

        // ---- the file is the truth: what another hand wrote into it is taken up ------------------

        [Fact]
        public void WhatAnotherHandWroteIntoTheFile_IsTakenUpAtTheNextChange_AndItsListenersAreTold()
        {
            SettingsStore store = Create();
            var changed = new List<string>();
            store.Changed += option => changed.Add(option.Key);

            _file = "PathBeacon=false"; // edited by hand while the game runs
            store.Set(ModOptions.StartInFirstPerson, "false");

            Assert.False(store.IsOn(ModOptions.PathBeacon));
            Assert.False(store.IsOn(ModOptions.StartInFirstPerson));
            Assert.Equal(new[] { ModOptions.PathBeacon.Key, ModOptions.StartInFirstPerson.Key }, changed);
        }

        [Fact]
        public void Refreshed_TheStoreHasWhatTheFileSaysNow_AndTellsWhatChanged()
        {
            SettingsStore store = Create();
            var changed = new List<string>();
            store.Changed += option => changed.Add(option.Key);

            _file = "PathBeaconBehindSound=Ping";
            store.Refresh();

            Assert.Equal(CueSounds.PingName, store.Get(ModOptions.BeaconBehindSound));
            Assert.Equal(new[] { ModOptions.BeaconBehindSound.Key }, changed);
            Assert.Empty(_saved); // a refresh reads; it never writes
        }

        [Fact]
        public void A_store_tells_of_the_options_of_its_own_table_in_that_order_and_of_no_other()
        {
            var offOrOn = new[] { new ModOptionChoice("false", "off"), new ModOptionChoice("true", "on") };
            var alpha = new ModOption("Alpha", "Tab", "Alpha", "The first.", offOrOn, "false", isSwitch: true);
            var beta = new ModOption("Beta", "Tab", "Beta", "The second.", offOrOn, "false", isSwitch: true);
            var store = new SettingsStore(
                new[] { beta, alpha }, () => ModSettings.Parse(_file), settings => _file = settings.Serialize(), new LogService(_logSink));
            var changed = new List<string>();
            store.Changed += option => changed.Add(option.Key);

            _file = "Alpha=true\nBeta=true\nPathBeacon=true";
            store.Refresh();

            Assert.Equal(new[] { "Beta", "Alpha" }, changed);
        }

        [Fact]
        public void RefreshedWithNothingChangedInTheFile_NothingIsTold()
        {
            _file = "PathBeacon=false";
            SettingsStore store = Create();
            int told = 0;
            store.Changed += _ => told++;

            store.Refresh();

            Assert.Equal(0, told);
            Assert.False(store.IsOn(ModOptions.PathBeacon));
        }

        [Fact]
        public void ARefreshThatCannotReadTheFile_KeepsWhatTheStoreHad_AndTheLogSaysSo()
        {
            _file = "PathBeacon=false";
            SettingsStore store = CreateWithAFileThatCanBeReadOnlyOnce();
            int told = 0;
            store.Changed += _ => told++;

            store.Refresh();

            Assert.False(store.IsOn(ModOptions.PathBeacon));
            Assert.Equal(0, told);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("could not be read"));
        }

        [Fact]
        public void AChangeHeldForTheSession_IsNotUndoneByALaterRefresh()
        {
            // The file cannot be written: the change holds until the game closes. The file
            // still says the old value, and reading it again must not take the change back.
            SettingsStore store = Create();
            _saveFails = true;
            store.Set(ModOptions.PathBeacon, "false");
            var changed = new List<string>();
            store.Changed += option => changed.Add(option.Key);

            store.Refresh();

            Assert.False(store.IsOn(ModOptions.PathBeacon));
            Assert.Empty(changed);
        }

        [Fact]
        public void AChangeHeldForTheSession_IsWrittenWithTheNextChangeThatCanBeWritten()
        {
            SettingsStore store = Create();
            _saveFails = true;
            store.Set(ModOptions.PathBeacon, "false");

            _saveFails = false;
            Assert.Equal(SettingChange.Saved, store.Set(ModOptions.StartInFirstPerson, "false"));

            Assert.Equal(
                new[] { "PathBeacon=false", "StartInFirstPerson=false" },
                SettingLines(_file).OrderBy(line => line, StringComparer.Ordinal));
        }

        [Fact]
        public void AListenerThatThrowsDoesNotUndoTheChange_AndIsLogged()
        {
            SettingsStore store = Create();
            store.Changed += _ => throw new InvalidOperationException("boom");

            Assert.Equal(SettingChange.Saved, store.Set(ModOptions.PathBeacon, "false"));

            Assert.False(store.IsOn(ModOptions.PathBeacon));
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error);
        }
    }
}

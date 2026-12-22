using System.Linq;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The settings file the setup program writes and the mod reads: key=value lines,
    /// comments, tolerant booleans, defaults when absent, unknown keys preserved.
    /// </summary>
    public class ModSettingsTests
    {
        [Fact]
        public void TheDefaultIsAchievementsOff()
        {
            Assert.False(ModSettings.Parse(null).EnableAchievements);
            Assert.False(ModSettings.Parse(string.Empty).EnableAchievements);
            Assert.False(ModSettings.Parse("# nothing here\n").EnableAchievements);
        }

        /// <summary>The filter under the combat mode (round 148), a line of the file alone since round 153: on unless the line says off.</summary>
        [Theory]
        [InlineData("", true)]
        [InlineData("CombatMode=true", true)]
        [InlineData("CombatMode=false", false)]
        [InlineData("combatmode = off", false)]
        [InlineData("CombatMode=maybe", true)]
        public void TheCombatModesFilter_IsOnUnlessItsLineSwitchesItOff(string line, bool expected)
        {
            Assert.Equal(expected, ModSettings.Parse("# comment\n" + line + "\n").CombatMode);
        }

        [Theory]
        [InlineData("EnableAchievements=true", true)]
        [InlineData("enableachievements = YES", true)]
        [InlineData("EnableAchievements=1", true)]
        [InlineData("EnableAchievements=false", false)]
        [InlineData("EnableAchievements=maybe", false)]
        public void ReadsTheAchievementSwitchTolerantly(string line, bool expected)
        {
            Assert.Equal(expected, ModSettings.Parse("# comment\n" + line + "\n").EnableAchievements);
        }

        /// <summary>
        /// Round 94: the board game says a move once by default; one line in the settings
        /// file brings the earlier, fuller wording back.
        /// </summary>
        /// <summary>
        /// Round 98: in a scene the game's fleet refusal on U is left unspoken by default;
        /// one line in the settings file brings it back.
        /// </summary>
        [Fact]
        public void ThePathBeaconIsOffByDefault_AndRoundTrips()
        {
            Assert.False(new ModSettings().PathBeacon);
            Assert.False(ModSettings.Parse("EnableAchievements=true").PathBeacon);
            Assert.True(ModSettings.Parse("PathBeacon=true").PathBeacon);

            var settings = new ModSettings { PathBeacon = true };
            string text = settings.Serialize();

            Assert.Contains("PathBeacon=true", text);
            Assert.Contains("# PathBeacon:", text);
            Assert.True(ModSettings.Parse(text).PathBeacon);

            settings.PathBeacon = false;
            Assert.False(ModSettings.Parse(settings.Serialize()).PathBeacon);
        }

        [Fact]
        public void TheAttackTimingLogIsOffByDefault_AndRoundTrips()
        {
            Assert.False(ModSettings.Parse(null).LogAttackTiming);
            Assert.True(ModSettings.Parse("LogAttackTiming=true\n").LogAttackTiming);

            ModSettings settings = ModSettings.Parse("EnableAchievements=true\n");
            settings.LogAttackTiming = true;
            ModSettings again = ModSettings.Parse(settings.Serialize());

            Assert.True(again.LogAttackTiming);
            Assert.True(again.EnableAchievements);
            Assert.Contains("LogAttackTiming", settings.Serialize());
        }

        [Fact]
        public void TheFleetRefusalSettingIsOffByDefault_AndRoundTrips()
        {
            Assert.False(ModSettings.Parse(null).SpeakFleetRefusalInScenes);
            Assert.True(ModSettings.Parse("SpeakFleetRefusalInScenes=true\n").SpeakFleetRefusalInScenes);

            ModSettings settings = ModSettings.Parse("BoardGameRepeatsMoves=true\n");
            settings.SpeakFleetRefusalInScenes = true;
            ModSettings again = ModSettings.Parse(settings.Serialize());

            Assert.True(again.SpeakFleetRefusalInScenes);
            Assert.True(again.BoardGameRepeatsMoves);
            Assert.Contains("SpeakFleetRefusalInScenes", settings.Serialize());
        }

        [Fact]
        public void TheBoardGameRepeatSettingIsOffByDefault_AndRoundTrips()
        {
            Assert.False(ModSettings.Parse(null).BoardGameRepeatsMoves);
            Assert.True(ModSettings.Parse("BoardGameRepeatsMoves=true\n").BoardGameRepeatsMoves);

            ModSettings settings = ModSettings.Parse("EnableAchievements=true\n");
            settings.BoardGameRepeatsMoves = true;
            ModSettings again = ModSettings.Parse(settings.Serialize());

            Assert.True(again.BoardGameRepeatsMoves);
            Assert.True(again.EnableAchievements);
        }

        /// <summary>
        /// Round 110: the game starts every session in third person and has no option
        /// for it; the mod's own is off until the player switches it on.
        /// </summary>
        [Fact]
        public void StartingInFirstPersonIsOffByDefault_AndRoundTrips()
        {
            Assert.False(new ModSettings().StartInFirstPerson);
            Assert.True(ModSettings.Parse("StartInFirstPerson=on").StartInFirstPerson);

            var settings = new ModSettings { StartInFirstPerson = true };
            string text = settings.Serialize();

            Assert.Contains("StartInFirstPerson=true", text);
            Assert.Contains("# StartInFirstPerson:", text);
            Assert.True(ModSettings.Parse(text).StartInFirstPerson);
        }

        [Fact]
        public void ASettingCanBeReadAndSetByItsKey_WhateverTheKeysCase()
        {
            ModSettings settings = ModSettings.Parse("PathBeaconOffCourseSound=Ping");

            Assert.Equal("Ping", settings.Get(ModSettings.BeaconOffCourseSoundKey));
            Assert.Equal("Ping", settings.Get("pathbeaconoffcoursesound"));
            Assert.Null(settings.Get(ModSettings.BeaconBehindSoundKey));

            settings.Set(ModSettings.BeaconBehindSoundKey, "Tick");
            string text = settings.Serialize();

            Assert.Contains("PathBeaconBehindSound=Tick", text);
            Assert.Contains("PathBeaconOffCourseSound=Ping", text);
            Assert.Contains("# PathBeaconOnCourseSound, PathBeaconOffCourseSound, PathBeaconBehindSound:", text);
        }

        [Fact]
        public void TheSweepsSoundsHaveTheirLineOfExplanationInTheFile()
        {
            var settings = new ModSettings();
            settings.Set(ModSettings.SweepSoundKey, "Tock");

            string text = settings.Serialize();

            Assert.Contains("SweepSound=Tock", text);
            Assert.Contains("# SweepHostileSound, SweepFriendlySound, SweepNeutralSound, SweepSound:", text);
            Assert.Equal("Tock", ModSettings.Parse(text).Get(ModSettings.SweepSoundKey));
        }

        [Fact]
        public void PulsesAndTheirKindsHaveTheirLinesOfExplanationInTheFile()
        {
            var settings = new ModSettings();
            settings.Set(ModSettings.PulsesKey, "true");
            settings.Set(ModSettings.PulsesThingsKey, "true");

            string text = settings.Serialize();

            Assert.Contains("Pulses=true", text);
            Assert.Contains("PulsesThings=true", text);
            Assert.Contains("# Pulses:", text);
            Assert.Contains("# PulsesHostile, PulsesFriendly, PulsesNeutral, PulsesThings:", text);
            Assert.Contains("# PulsesCalmSeconds: 1, 1.5 or 2, the seconds from one sound to the next for whatever is no enemy. Left out, 1.5.", text);
            Assert.DoesNotContain("their own", text); // round 147: the calm pace is the same for everyone
            Assert.Equal("true", ModSettings.Parse(text).Get(ModSettings.PulsesKey));
            Assert.Equal("true", ModSettings.Parse(text).Get(ModSettings.PulsesThingsKey));
            Assert.Null(ModSettings.Parse(text).Get(ModSettings.PulsesHostileKey));
        }

        [Fact]
        public void ThePartiesInSightHaveTheirLineOfExplanationInTheFile()
        {
            var settings = new ModSettings();
            settings.Set(ModSettings.CaravansInSightKey, "true");

            string text = settings.Serialize();

            Assert.Contains("CaravansInSight=true", text);
            Assert.Contains("# EnemiesInSight, LordsInSight, CaravansInSight, VillagersInSight, OtherPartiesInSight:", text);
            Assert.Contains("Left out, enemies are said and the others are not.", text);
        }

        [Fact]
        public void TheFileNamesEveryCueSoundWhereOneIsChosen()
        {
            // The settings are shared with the setup program, which knows no sounds. So the
            // names are written out there, and held to the mod's list here.
            string[] lines = new ModSettings().Serialize()
                .Split('\n')
                .Where(line => line.Contains("BehindSound") || line.Contains("SweepSound"))
                .ToArray();

            Assert.Equal(2, lines.Length);
            Assert.All(lines, line => Assert.All(CueSounds.All, cue => Assert.Contains(cue.Key, line)));
        }

        [Theory]
        [InlineData("true", true, true)]
        [InlineData(" On ", true, true)]
        [InlineData("1", true, true)]
        [InlineData("no", true, false)]
        [InlineData("0", true, false)]
        [InlineData("perhaps", false, false)]
        [InlineData("", false, false)]
        [InlineData(null, false, false)]
        public void ASwitchsTextIsReadTolerantly_AndWhatIsNoSwitchIsToldApart(string? text, bool isASwitch, bool on)
        {
            Assert.Equal(isASwitch, ModSettings.TryParseSwitch(text, out bool value));
            Assert.Equal(on, value);
        }

        [Fact]
        public void RoundTripsAndKeepsUnknownKeys()
        {
            ModSettings settings = ModSettings.Parse("Future=keep me\nEnableAchievements=false\n");
            settings.EnableAchievements = true;

            string text = settings.Serialize();
            ModSettings again = ModSettings.Parse(text);

            Assert.True(again.EnableAchievements);
            Assert.Contains("Future=keep me", text);
            Assert.StartsWith("#", text);
        }
    }
}

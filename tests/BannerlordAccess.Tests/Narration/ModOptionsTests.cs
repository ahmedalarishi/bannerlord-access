using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The table of the mod's options (round 110): one entry for each thing a player can
    /// switch or choose. The options screen, the settings file and the reading of a
    /// stored value all go by this table, so a new option is one entry in it.
    /// </summary>
    public class ModOptionsTests
    {
        [Fact]
        public void EveryOptionIsWhole_AKeyAPlaceWordsAndAnExplanation()
        {
            Assert.NotEmpty(ModOptions.All);
            Assert.All(ModOptions.All, option =>
            {
                Assert.False(string.IsNullOrWhiteSpace(option.Key));
                Assert.False(string.IsNullOrWhiteSpace(option.Label));
                Assert.EndsWith(".", option.Explanation);
                Assert.Contains(option.Section, ModOptions.Sections);
                Assert.True(option.Choices.Count >= 2, option.Key);
                Assert.All(option.Choices, choice => Assert.False(string.IsNullOrWhiteSpace(choice.Words)));
            });
        }

        [Fact]
        public void NoKeyAndNoLabelIsThereTwice()
        {
            Assert.Equal(ModOptions.All.Count, ModOptions.All.Select(option => option.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.Equal(ModOptions.All.Count, ModOptions.All.Select(option => option.Label).Distinct().Count());
        }

        [Fact]
        public void EveryDefaultIsOneOfTheChoices()
        {
            Assert.All(ModOptions.All, option => Assert.Contains(option.Choices, choice => choice.Value == option.DefaultValue));
        }

        [Fact]
        public void TheOptionsStandTogetherBySection_InTheOrderOfTheSections()
        {
            int[] sectionOfEach = ModOptions.All.Select(option => ModOptions.Sections.ToList().IndexOf(option.Section)).ToArray();

            Assert.Equal(sectionOfEach.OrderBy(index => index), sectionOfEach);
            Assert.Equal(new[] { "Sound", "Scenes", "Speech", "Diagnostics" }, ModOptions.Sections);
            Assert.All(ModOptions.Sections, section => Assert.Contains(ModOptions.All, option => option.Section == section));
        }

        [Fact]
        public void ASwitchIsOnOrOff_AndOffUntilThePlayerSaysOtherwise_ButForTheOneTheOwnerStartsSwitchedOn()
        {
            List<ModOption> switches = ModOptions.All.Where(option => option.IsSwitch).ToList();

            Assert.NotEmpty(switches);
            Assert.All(switches, option =>
            {
                Assert.Equal(new[] { "false", "true" }, option.Choices.Select(choice => choice.Value));
                Assert.Equal(new[] { "off", "on" }, option.Choices.Select(choice => choice.Words));
                Assert.Equal(option == ModOptions.BeaconDuringSweep ? "true" : "false", option.DefaultValue); // round 122
            });
        }

        [Fact]
        public void TheBeaconsThreeSoundsAreChosenAmongTheModsCueSounds_AndStartAsTheBeaconHasThem()
        {
            ModOption[] sounds = { ModOptions.BeaconOnCourseSound, ModOptions.BeaconOffCourseSound, ModOptions.BeaconBehindSound };

            Assert.All(sounds, option =>
            {
                Assert.False(option.IsSwitch);
                Assert.True(option.PreviewsSound);
                Assert.Equal(CueSounds.All.Select(cue => cue.Key).OrderBy(name => name), option.Choices.Select(choice => choice.Value).OrderBy(name => name));
                Assert.All(option.Choices, choice => Assert.Equal(CueSounds.SpokenWord(choice.Value), choice.Words));
            });
            Assert.Equal(PathBeacon.OnCourseCue, ModOptions.BeaconOnCourseSound.DefaultValue);
            Assert.Equal(PathBeacon.OffCourseCue, ModOptions.BeaconOffCourseSound.DefaultValue);
            Assert.Equal(PathBeacon.BehindCue, ModOptions.BeaconBehindSound.DefaultValue);
        }

        [Fact]
        public void EachKindOfASweepHasItsSound_ChosenAmongTheModsCueSounds_AndStartsAsTheSweepHasIt()
        {
            // One row for each kind the sweep knows, so a new kind cannot be left without one.
            Assert.Equal(SweepKind.All, ModOptions.SweepSounds.Select(sound => sound.Value));
            Assert.Equal(
                new[] { "SweepHostileSound", "SweepFriendlySound", "SweepNeutralSound", "SweepSound" }, // the last since round 111
                ModOptions.SweepSounds.Select(sound => sound.Key.Key));
            Assert.Equal(
                new[] { "Hostile in a sweep", "Friendly in a sweep", "Neutral in a sweep", "Things in a sweep" },
                ModOptions.SweepSounds.Select(sound => sound.Key.Label));

            Assert.All(ModOptions.SweepSounds, sound =>
            {
                ModOption option = sound.Key;
                Assert.Equal(ModOptions.Sound, option.Section);
                Assert.False(option.IsSwitch);
                Assert.True(option.PreviewsSound);
                Assert.Null(option.TakesEffect); // it holds from the next sweep on
                Assert.Equal(sound.Value.DefaultCue, option.DefaultValue);
                Assert.Equal(CueSounds.All.Select(cue => cue.Key), option.Choices.Select(choice => choice.Value));
                Assert.Contains("Slash", option.Explanation); // the row says which key starts a sweep
                Assert.Contains(option, ModOptions.All);
            });
        }

        [Fact]
        public void TheBeaconGoesOnDuringASweep_UnlessThePlayerSwitchesThatOff()
        {
            ModOption option = ModOptions.BeaconDuringSweep;

            Assert.Equal("PathBeaconDuringSweep", option.Key);
            Assert.Equal("Path beacon during a sweep", option.Label);
            Assert.Equal(ModOptions.Sound, option.Section);
            Assert.True(option.IsSwitch);
            Assert.Null(option.TakesEffect); // it holds from the next sweep on
            Assert.Contains(option, ModOptions.All);
            Assert.Contains("# PathBeaconDuringSweep:", new ModSettings().Serialize());
        }

        [Fact]
        public void TheArrowTurnOptionsAreDegrees_AndStartAsTheKeysAlwaysTurned()
        {
            Assert.Equal(ArrowTurn.DefaultStepDegrees, ModOptions.ArrowTurnStep.DefaultValue);
            Assert.Equal(ArrowTurn.DefaultRateDegrees, ModOptions.ArrowTurnRate.DefaultValue);
            Assert.Equal("15 degrees", ModOptions.ArrowTurnStep.WordsFor("15"));
            Assert.Equal("60 degrees a second", ModOptions.ArrowTurnRate.WordsFor("60"));
            Assert.All(new[] { ModOptions.ArrowTurnStep, ModOptions.ArrowTurnRate }, option =>
            {
                Assert.False(option.IsSwitch);
                Assert.False(option.PreviewsSound);
                Assert.Null(option.TakesEffect); // it holds at the next press
                Assert.Equal(ModOptions.Scenes, option.Section);
                // From small to large, so that Right always means more.
                int[] degrees = option.Choices.Select(choice => int.Parse(choice.Value)).ToArray();
                Assert.Equal(degrees.OrderBy(value => value), degrees);
                Assert.True(degrees.Length >= 4);
            });
        }

        [Fact]
        public void TheCueSoundsHaveSpokenWords()
        {
            Assert.Equal("tick", CueSounds.SpokenWord(CueSounds.TickName));
            Assert.Equal("ping", CueSounds.SpokenWord(CueSounds.PingName));
            Assert.Equal("knock", CueSounds.SpokenWord(CueSounds.TockName));
            Assert.All(CueSounds.All, cue => Assert.False(string.IsNullOrWhiteSpace(CueSounds.SpokenWord(cue.Key))));
        }

        [Fact]
        public void TheKeysAreTheSettingsFilesOwn()
        {
            Assert.Equal(ModSettings.PathBeaconKey, ModOptions.PathBeacon.Key);
            Assert.Equal(ModSettings.StartInFirstPersonKey, ModOptions.StartInFirstPerson.Key);
            Assert.Equal(ModSettings.SpeakFleetRefusalInScenesKey, ModOptions.FleetRefusalInScenes.Key);
            Assert.Equal(ModSettings.BoardGameRepeatsMovesKey, ModOptions.BoardGameRepeatsMoves.Key);
            Assert.Equal(ModSettings.LogAttackTimingKey, ModOptions.AttackTimingLog.Key);
            Assert.Equal(ModSettings.ArrowTurnStepKey, ModOptions.ArrowTurnStep.Key);
            Assert.Equal(ModSettings.ArrowTurnRateKey, ModOptions.ArrowTurnRate.Key);
        }

        [Fact]
        public void AnOptionThatDoesNotApplyAtOnceSaysWhen()
        {
            // Read once when the game starts, or when a scene starts: the screen says so after a change.
            Assert.Null(ModOptions.PathBeacon.TakesEffect);
            Assert.Null(ModOptions.BeaconOffCourseSound.TakesEffect);
            Assert.Null(ModOptions.FleetRefusalInScenes.TakesEffect);
            Assert.Equal("the next time the game starts", ModOptions.BoardGameRepeatsMoves.TakesEffect);
            Assert.Equal("in the next scene", ModOptions.AttackTimingLog.TakesEffect);
            Assert.Equal("in the next scene", ModOptions.StartInFirstPerson.TakesEffect);
        }

        [Fact]
        public void TheAchievementSwitchIsNotAmongThem()
        {
            // It stays in the setup program, where it is asked about with its warning first.
            Assert.DoesNotContain(ModOptions.All, option => option.Key == ModSettings.EnableAchievementsKey);
        }

        [Fact]
        public void AnOptionKnowsItsWords()
        {
            Assert.Equal("on", ModOptions.PathBeacon.WordsFor("true"));
            Assert.Equal("off", ModOptions.PathBeacon.WordsFor("false"));
            Assert.Equal("knock", ModOptions.BeaconBehindSound.WordsFor(CueSounds.TockName));
            Assert.Equal(1, ModOptions.PathBeacon.IndexOf("TRUE"));
            Assert.Equal(-1, ModOptions.PathBeacon.IndexOf("perhaps"));
        }
    }
}

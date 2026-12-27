using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The table of the mod's options (round 110): one entry for each thing a player can
    /// switch or choose. The options screen, the settings file and the reading of a
    /// stored value all go by this table, so a new option is one entry in it. An entry
    /// names the tab it stands on, and the heading inside that tab where the tab has
    /// headings (round 146).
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
                Assert.Contains(option.Tab, ModOptions.Tabs);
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
        public void TheOptionsStandTogetherByTab_InTheOrderOfTheTabs()
        {
            int[] tabOfEach = ModOptions.All.Select(option => ModOptions.Tabs.ToList().IndexOf(option.Tab)).ToArray();

            Assert.Equal(tabOfEach.OrderBy(index => index), tabOfEach);
            Assert.Equal(new[] { "Sound", "Scenes", "Speech", "Controls", "Diagnostics" }, ModOptions.Tabs);

            // The Controls tab has the keys a player can change, and no option (round 153).
            Assert.All(ModOptions.Tabs.Where(tab => tab != ModOptions.Controls), tab => Assert.Contains(ModOptions.All, option => option.Tab == tab));
            Assert.DoesNotContain(ModOptions.All, option => option.Tab == ModOptions.Controls);
        }

        /// <summary>The labels of the options under one heading of the Sound tab, in the screen's order.</summary>
        private static string[] Under(string heading) =>
            ModOptions.All.Where(option => option.Tab == ModOptions.Sound && option.Heading == heading).Select(option => option.Label).ToArray();

        [Fact]
        public void TheSoundTabHasFourHeadings_AndTheOtherTabsNone()
        {
            // Round 146: the long tab is cut by what a sound is for. The other three are short.
            Assert.Equal(
                new[] { "Path beacon", "Sweep", "Pulses", "Output" },
                ModOptions.All.Where(option => option.Tab == ModOptions.Sound).Select(option => option.Heading).Distinct());
            Assert.Equal(new[] { "Path beacon", "On course sound", "Off course sound", "Behind sound" }, Under("Path beacon"));
            Assert.Equal(
                new[] { "Hostile in a sweep", "Friendly in a sweep", "Neutral in a sweep", "Things in a sweep", "Path beacon during a sweep" },
                Under("Sweep"));
            Assert.Equal(
                new[] { "Pulses", "Hostile in pulses", "Friendly in pulses", "Neutral in pulses", "Things in pulses", "Calm pace in pulses" },
                Under("Pulses"));
            Assert.Equal(new[] { "Sound rendering" }, Under("Output"));

            Assert.All(ModOptions.All.Where(option => option.Tab != ModOptions.Sound), option => Assert.Null(option.Heading));
        }

        /// <summary>
        /// What breaks the rule the screen's headings go by: in a tab that has headings, an
        /// option without one, and a heading that comes back after another.
        /// </summary>
        private static List<string> HeadingProblems(IReadOnlyList<ModOption> options, IReadOnlyList<string> tabs)
        {
            var problems = new List<string>();
            foreach (string tab in tabs)
            {
                List<ModOption> onTab = options.Where(option => option.Tab == tab).ToList();
                if (onTab.All(option => option.Heading == null))
                {
                    continue;
                }

                var seen = new List<string>();
                string? last = null;
                foreach (ModOption option in onTab)
                {
                    if (option.Heading == null)
                    {
                        problems.Add($"'{option.Label}' on the {tab} tab has no heading, and the tab has headings.");
                    }
                    else if (option.Heading != last && seen.Contains(option.Heading))
                    {
                        problems.Add($"The heading '{option.Heading}' comes back at '{option.Label}' on the {tab} tab.");
                    }
                    else if (option.Heading != last)
                    {
                        seen.Add(option.Heading);
                    }

                    last = option.Heading;
                }
            }

            return problems;
        }

        [Fact]
        public void InATabWithHeadings_EveryOptionHasOne_AndTheOptionsOfAHeadingStandTogether()
        {
            // The screen says a heading where it changes from one row to the next. An option
            // without one in such a tab would read as the last heading's, and a heading that
            // came back further down would be said twice.
            Assert.Empty(HeadingProblems(ModOptions.All, ModOptions.Tabs));
        }

        [Fact]
        public void TheRuleOfTheHeadingsFindsAnOptionWithoutOne_AndAHeadingThatComesBack()
        {
            var choices = new[] { new ModOptionChoice("false", "off"), new ModOptionChoice("true", "on") };
            ModOption Made(string label, string tab, string? heading) =>
                new ModOption(label, tab, label, "An option.", choices, "false", isSwitch: true, heading: heading);
            var tabs = new[] { "One", "Two" };

            Assert.Empty(HeadingProblems(
                new[] { Made("a", "One", "First"), Made("b", "One", "First"), Made("c", "One", "Second"), Made("d", "Two", null) }, tabs));

            string without = Assert.Single(HeadingProblems(
                new[] { Made("a", "One", "First"), Made("b", "One", null) }, tabs));
            Assert.Contains("b", without);
            Assert.Contains("no heading", without);

            string again = Assert.Single(HeadingProblems(
                new[] { Made("a", "One", "First"), Made("b", "One", "Second"), Made("c", "One", "First") }, tabs));
            Assert.Contains("First", again);
            Assert.Contains("comes back", again);

            // The same heading on two tabs is two headings.
            Assert.Empty(HeadingProblems(new[] { Made("a", "One", "First"), Made("b", "Two", "First") }, tabs));
        }

        [Fact]
        public void ASwitchIsOnOrOff_AndOffUntilThePlayerSaysOtherwise_ButForTheOnesTheOwnerStartsSwitchedOn()
        {
            List<ModOption> switches = ModOptions.All.Where(option => option.IsSwitch).ToList();

            // On the owner's word: the path beacon, pulses and the start in first person (round
            // 174), the beacon during a sweep (round 122), the three kinds of people once pulses
            // are on (round 143), the console that speaks (round 149), and enemies who come into
            // sight on the campaign map (round 158).
            string[] startOn = switches.Where(option => option.DefaultValue == "true").Select(option => option.Key).ToArray();

            Assert.NotEmpty(switches);
            Assert.All(switches, option =>
            {
                Assert.Equal(new[] { "false", "true" }, option.Choices.Select(choice => choice.Value));
                Assert.Equal(new[] { "off", "on" }, option.Choices.Select(choice => choice.Words));
                Assert.Contains(option.DefaultValue, new[] { "false", "true" });
            });
            Assert.Equal(
                new[]
                {
                    "PathBeacon", "PathBeaconDuringSweep", "Pulses", "PulsesHostile", "PulsesFriendly", "PulsesNeutral",
                    "StartInFirstPerson", "SpeakingConsole", "EnemiesInSight",
                },
                startOn);
        }

        /// <summary>
        /// The owner's word of round 153: the combat mode has no row. It comes on where you
        /// fight, Ctrl plus Tilde switches it by hand, and the Controls tab has its keys; the
        /// filter under it is switched off, for a game update that breaks it, by a line of
        /// settings.txt alone.
        /// </summary>
        [Fact]
        public void TheCombatModeHasNoRow_ItsFiltersSwitchIsALineOfTheSettingsFileAlone()
        {
            Assert.DoesNotContain(ModOptions.All, option => option.Key == ModSettings.CombatModeKey);
            Assert.True(new ModSettings().CombatMode);
            Assert.Contains("# CombatMode: false switches the combat mode off", new ModSettings().Serialize());
        }

        /// <summary>The owner's word of round 149: a row gives the game's own window back.</summary>
        [Fact]
        public void TheSpeakingConsoleIsASwitch_On_AndItsRowNamesItsKey()
        {
            ModOption option = ModOptions.SpeakingConsole;

            Assert.Equal("SpeakingConsole", option.Key);
            Assert.Equal("Speaking console", option.Label);
            Assert.Equal(ModOptions.Speech, option.Tab);
            Assert.True(option.IsSwitch);
            Assert.Equal("true", option.DefaultValue);
            Assert.Null(option.TakesEffect); // the next press of the key
            Assert.Contains("Alt plus Tilde", option.Explanation, StringComparison.Ordinal);
            Assert.Contains("# SpeakingConsole:", new ModSettings().Serialize());
        }

        /// <summary>Round 158, the owner's word: enemies who come into sight are said from the start, and every other type of party has a row of its own, off.</summary>
        [Fact]
        public void EachTypeOfPartyInSightHasItsRow_EnemiesOn_AndTheOthersOff()
        {
            // One row for each type, so a new type cannot be left without one.
            Assert.Equal(Enum.GetValues(typeof(PartyType)).Cast<PartyType>(), ModOptions.PartiesInSight.Select(row => row.Value));
            Assert.Equal(
                new[] { "Enemies in sight", "Lords and armies in sight", "Caravans in sight", "Villagers in sight", "Other parties in sight" },
                ModOptions.PartiesInSight.Select(row => row.Key.Label));
            Assert.Equal(new[] { "true", "false", "false", "false", "false" }, ModOptions.PartiesInSight.Select(row => row.Key.DefaultValue));

            Assert.All(ModOptions.PartiesInSight, row =>
            {
                ModOption option = row.Key;
                Assert.Equal(ModOptions.Speech, option.Tab);
                Assert.True(option.IsSwitch);
                Assert.Null(option.TakesEffect); // the next party that comes
                Assert.Contains("on the campaign map", option.Explanation, StringComparison.Ordinal);
                Assert.Contains(option, ModOptions.All);
                Assert.Same(option, ModOptions.InSight(row.Value));
            });

            // An enemy's caravan is an enemy: whoever switches caravans on does not hear it twice.
            Assert.All(ModOptions.PartiesInSight.Skip(1), row => Assert.Contains("not hostile", row.Key.Explanation, StringComparison.Ordinal));
        }

        [Fact]
        public void PulsesAreOneSwitch_On_AndSwitchedOnThisScreenOnly()
        {
            ModOption option = ModOptions.Pulses;

            Assert.Equal("Pulses", option.Key);
            Assert.Equal("Pulses", option.Label);
            Assert.Equal(ModOptions.Sound, option.Tab);
            Assert.True(option.IsSwitch);
            Assert.Equal("true", option.DefaultValue);
            Assert.Null(option.TakesEffect); // heard at once in a scene
            Assert.Contains(option, ModOptions.All);

            // The numbers a player is told are the ones the choice goes by.
            Assert.Contains("The nearest " + PulseChoice.MostThings + " sound", option.Explanation, StringComparison.Ordinal);
            Assert.Contains("farther than " + new CueCoding().FarMeters.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " meters", option.Explanation, StringComparison.Ordinal);

            // Round 146: whoever is no enemy keeps a calm pace by themselves, no longer one
            // after the other. How long it is, is the row's that follows the kinds. Since
            // round 149 a thing keeps it too, and the words for an enemy are the enemy's alone.
            Assert.Contains("People on your side, people on no side and things keep a calm pace", option.Explanation, StringComparison.Ordinal);
            Assert.Contains("each by themselves", option.Explanation, StringComparison.Ordinal);
            Assert.Contains("The row " + ModOptions.PulsesCalmPace.Label, option.Explanation, StringComparison.Ordinal);
            Assert.DoesNotContain("one after the other", option.Explanation, StringComparison.Ordinal);
            Assert.DoesNotContain("second", option.Explanation, StringComparison.Ordinal);

            // No key of their own (the owner's word, round 143): the row names none.
            Assert.DoesNotContain("Ctrl", option.Explanation, StringComparison.Ordinal);
            Assert.DoesNotContain("Shift", option.Explanation, StringComparison.Ordinal);
            Assert.DoesNotContain("Alt", option.Explanation, StringComparison.Ordinal);
        }

        [Fact]
        public void EachKindHasItsSwitchForPulses_ThePeopleOn_AndThingsOff()
        {
            // One row for each kind, so a new kind cannot be left without one.
            Assert.Equal(SweepKind.All, ModOptions.PulseKinds.Select(kind => kind.Value));
            Assert.Equal(
                new[] { "PulsesHostile", "PulsesFriendly", "PulsesNeutral", "PulsesThings" },
                ModOptions.PulseKinds.Select(kind => kind.Key.Key));
            Assert.Equal(
                new[] { "Hostile in pulses", "Friendly in pulses", "Neutral in pulses", "Things in pulses" },
                ModOptions.PulseKinds.Select(kind => kind.Key.Label));
            Assert.Equal(new[] { "true", "true", "true", "false" }, ModOptions.PulseKinds.Select(kind => kind.Key.DefaultValue));

            Assert.All(ModOptions.PulseKinds, kind =>
            {
                ModOption option = kind.Key;
                Assert.Equal(ModOptions.Sound, option.Tab);
                Assert.True(option.IsSwitch);
                Assert.False(option.PreviewsSound);
                Assert.Null(option.TakesEffect); // heard, or silent, at once
                Assert.Equal(Pulses.StartsOnFor(kind.Value) ? "true" : "false", option.DefaultValue); // as pulses themselves start
                Assert.Contains("pulses", option.Explanation, StringComparison.Ordinal);
                Assert.Contains(option, ModOptions.All);
            });
        }

        [Fact]
        public void TheCalmPaceOfPulsesIsARowOfSeconds_AndStartsAsTheModsOwn()
        {
            // Round 146, the owner's word: a row for the calm pace, with two seconds, one
            // and a half, and one. It started at two, and since round 149 at one and a half.
            ModOption option = ModOptions.PulsesCalmPace;

            Assert.Equal("PulsesCalmSeconds", option.Key);
            Assert.Equal("Calm pace in pulses", option.Label);
            Assert.Equal(ModOptions.Sound, option.Tab);
            Assert.False(option.IsSwitch);
            Assert.False(option.PreviewsSound);
            Assert.Null(option.TakesEffect); // it holds at once
            Assert.Contains(option, ModOptions.All);

            // From short to long, so that Right always means more, as on the rows of the arrow turn.
            Assert.Equal(new[] { "1", "1.5", "2" }, option.Choices.Select(choice => choice.Value));
            Assert.Equal(new[] { "1 second", "1.5 seconds", "2 seconds" }, option.Choices.Select(choice => choice.Words));
            Assert.Equal("1.5", option.DefaultValue);

            // What the row stores is what pulses read: each choice gives the pace it names,
            // and the one the row starts with is the mod's own.
            Assert.Equal(
                new[] { 1.0, 1.5, 2.0 },
                option.Choices.Select(choice => PulsePace.FromSetting(choice.Value).SecondsFor(SweepKind.Neutral, 0.3)));
            Assert.Equal(
                PulsePace.CalmSeconds,
                PulsePace.FromSetting(option.DefaultValue).SecondsFor(SweepKind.Neutral, 0.3));

            // It says whom it is for, that it is the same for all of them (round 147), and
            // that an enemy's pace is not its to change.
            Assert.Contains("on your side or on no side, or a thing,", option.Explanation, StringComparison.Ordinal);
            Assert.Contains("the same for all of them", option.Explanation, StringComparison.Ordinal);
            Assert.DoesNotContain("their own", option.Explanation, StringComparison.Ordinal);
            Assert.Contains("enemy", option.Explanation, StringComparison.Ordinal);
            Assert.Contains("# PulsesCalmSeconds:", new ModSettings().Serialize());
        }

        [Fact]
        public void ThePulsesRowsStandTogether_AfterTheSweepsRows_TheSwitchFirst_TheCalmPaceLast()
        {
            List<ModOption> all = ModOptions.All.ToList();
            int first = all.IndexOf(ModOptions.Pulses);

            Assert.Equal(all.IndexOf(ModOptions.BeaconDuringSweep) + 1, first);
            Assert.Equal(
                ModOptions.PulseKinds.Select(kind => kind.Key),
                all.Skip(first + 1).Take(ModOptions.PulseKinds.Count));
            Assert.Equal(ModOptions.PulsesCalmPace, all[first + 1 + ModOptions.PulseKinds.Count]);
            Assert.Equal(ModOptions.SoundRendering, all[first + 2 + ModOptions.PulseKinds.Count]);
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
                Assert.Equal(ModOptions.Sound, option.Tab);
                Assert.False(option.IsSwitch);
                Assert.True(option.PreviewsSound);
                Assert.Null(option.TakesEffect); // it holds from the next sweep on
                Assert.Equal(sound.Value.DefaultCue, option.DefaultValue);
                Assert.Equal(CueSounds.All.Select(cue => cue.Key), option.Choices.Select(choice => choice.Value));
                // The row says which key starts a sweep: the player's, after the explanation (round 153).
                Assert.Contains("Slash", ModOptionsScreen.Explain(option, new KeyBindings(KeyActions.All)));
                Assert.Contains(option, ModOptions.All);
            });
        }

        [Fact]
        public void TheBeaconGoesOnDuringASweep_UnlessThePlayerSwitchesThatOff()
        {
            ModOption option = ModOptions.BeaconDuringSweep;

            Assert.Equal("PathBeaconDuringSweep", option.Key);
            Assert.Equal("Path beacon during a sweep", option.Label);
            Assert.Equal(ModOptions.Sound, option.Tab);
            Assert.True(option.IsSwitch);
            Assert.Null(option.TakesEffect); // it holds from the next sweep on
            Assert.Contains(option, ModOptions.All);
            Assert.Contains("# PathBeaconDuringSweep:", new ModSettings().Serialize());
        }

        /// <summary>Fifteen degrees a press, and a half turn in a second while the key is held: the owner's word (round 174).</summary>
        [Fact]
        public void TheArrowTurnOptionsAreDegrees_AndAHeldArrowStartsAtAHalfTurnASecond()
        {
            Assert.Equal("15", ModOptions.ArrowTurnStep.DefaultValue);
            Assert.Equal("180", ModOptions.ArrowTurnRate.DefaultValue);
            Assert.Equal("15 degrees", ModOptions.ArrowTurnStep.WordsFor("15"));
            Assert.Equal("180 degrees a second", ModOptions.ArrowTurnRate.WordsFor("180"));
            Assert.All(new[] { ModOptions.ArrowTurnStep, ModOptions.ArrowTurnRate }, option =>
            {
                Assert.False(option.IsSwitch);
                Assert.False(option.PreviewsSound);
                Assert.Null(option.TakesEffect); // it holds at the next press
                Assert.Equal(ModOptions.Scenes, option.Tab);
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

        /// <summary>
        /// The name each option has in settings.txt, written out. The lines in the players' files
        /// begin with these names: under another one, what a player chose would not be found.
        /// </summary>
        [Fact]
        public void TheKeysAreTheSettingsFilesOwn()
        {
            ModOption InASweep(SweepKind kind) => ModOptions.SweepSounds.Single(row => row.Value == kind).Key;
            ModOption InPulses(SweepKind kind) => ModOptions.PulseKinds.Single(row => row.Value == kind).Key;

            var names = new (ModOption Option, string Name)[]
            {
                (ModOptions.PathBeacon, "PathBeacon"),
                (ModOptions.BeaconOnCourseSound, "PathBeaconOnCourseSound"),
                (ModOptions.BeaconOffCourseSound, "PathBeaconOffCourseSound"),
                (ModOptions.BeaconBehindSound, "PathBeaconBehindSound"),
                (InASweep(SweepKind.Hostile), "SweepHostileSound"),
                (InASweep(SweepKind.Friendly), "SweepFriendlySound"),
                (InASweep(SweepKind.Neutral), "SweepNeutralSound"),
                (InASweep(SweepKind.Thing), "SweepSound"),
                (ModOptions.BeaconDuringSweep, "PathBeaconDuringSweep"),
                (ModOptions.Pulses, "Pulses"),
                (InPulses(SweepKind.Hostile), "PulsesHostile"),
                (InPulses(SweepKind.Friendly), "PulsesFriendly"),
                (InPulses(SweepKind.Neutral), "PulsesNeutral"),
                (InPulses(SweepKind.Thing), "PulsesThings"),
                (ModOptions.PulsesCalmPace, "PulsesCalmSeconds"),
                (ModOptions.SoundRendering, "SoundRendering"),
                (ModOptions.StartInFirstPerson, "StartInFirstPerson"),
                (ModOptions.ArrowTurnStep, "ArrowTurnStepDegrees"),
                (ModOptions.ArrowTurnRate, "ArrowTurnDegreesPerSecond"),
                (ModOptions.FleetRefusalInScenes, "SpeakFleetRefusalInScenes"),
                (ModOptions.SpeakingConsole, "SpeakingConsole"),
                (ModOptions.BoardGameRepeatsMoves, "BoardGameRepeatsMoves"),
                (ModOptions.InSight(PartyType.Enemy), "EnemiesInSight"),
                (ModOptions.InSight(PartyType.LordOrArmy), "LordsInSight"),
                (ModOptions.InSight(PartyType.Caravan), "CaravansInSight"),
                (ModOptions.InSight(PartyType.Villagers), "VillagersInSight"),
                (ModOptions.InSight(PartyType.Other), "OtherPartiesInSight"),
                (ModOptions.AttackTimingLog, "LogAttackTiming"),
            };

            Assert.Equal(names.Select(row => row.Name), names.Select(row => row.Option.Key));

            // Every option is among them, so a new one's name is written down here too.
            Assert.Equal(ModOptions.All, names.Select(row => row.Option));
        }

        [Fact]
        public void AnOptionThatDoesNotApplyAtOnceSaysWhen()
        {
            // Read once when the game starts, or when a scene starts: the screen says so after a change.
            Assert.Null(ModOptions.PathBeacon.TakesEffect);
            Assert.Null(ModOptions.Pulses.TakesEffect);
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

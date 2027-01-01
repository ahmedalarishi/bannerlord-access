using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The mod's options (round 110, the user's go for an options screen of the mod's
    /// own). The list a player meets on that screen, in its order, each on its tab and,
    /// where the tab is long, under a heading (round 146). A switch is off until the player
    /// says otherwise, but for those the owner has start switched on: the path beacon, pulses
    /// and the start in first person (round 174), the path beacon during a sweep (round 122),
    /// the three kinds of people in pulses (round 143), the speaking console (round 149), and
    /// enemies who come into sight on the campaign map (round 158). A default is the owner's
    /// to change, never an update's. A row that is no switch starts as the mod behaves
    /// without it.
    ///
    /// Not here on purpose: the Steam achievements switch. It is a decision with a
    /// warning attached, and the setup program asks about it before it is made. Nor the start
    /// with the expansion War Sails, which only the setup program's own start reads. Nor the
    /// combat mode, by the owner's word of round 153: it comes on where you fight, its key
    /// switches it by hand, and the filter under it is switched off, for a game update
    /// that breaks it, by a line of settings.txt alone (<see cref="ModSettings.CombatMode"/>).
    ///
    /// It stands beside the options screen that shows it (round 132): its choices are the
    /// sound system's own cues and renderings, so it comes after Audio in the folders' order.
    /// The settings store is handed it, and so stays before Audio.
    /// </summary>
    internal static class ModOptions
    {
        public const string Sound = "Sound";
        public const string Scenes = "Scenes";
        public const string Speech = "Speech";

        /// <summary>The keys a player can change (round 153): its rows are the catalog's, not options (<see cref="ControlsTab"/>).</summary>
        public const string Controls = "Controls";
        public const string Diagnostics = "Diagnostics";

        /// <summary>The headings inside the Sound tab, the one long tab: what a sound is for.</summary>
        private const string BeaconHeading = "Path beacon";
        private const string SweepHeading = "Sweep";
        private const string PulsesHeading = "Pulses";
        private const string OutputHeading = "Output";

        public const string AtTheNextStart = "the next time the game starts";
        public const string InTheNextScene = "in the next scene";

        /// <summary>The tabs of the options screen, in its order.</summary>
        public static readonly IReadOnlyList<string> Tabs = new[] { Sound, Scenes, Speech, Controls, Diagnostics };

        private static readonly IReadOnlyList<ModOptionChoice> OffOrOn = new[]
        {
            new ModOptionChoice("false", "off"),
            new ModOptionChoice("true", "on"),
        };

        private static IReadOnlyList<ModOptionChoice> CueChoices => CueSounds.All
            .Select(cue => new ModOptionChoice(cue.Key, CueSounds.SpokenWord(cue.Key)))
            .ToArray();

        public static readonly ModOption PathBeacon = Switch(
            ModSettings.PathBeaconKey, Sound, "Path beacon",
            "A sound that plays where the walking path to the tracked target leads.",
            startsOn: true, heading: BeaconHeading,
            keys: KeySentence.Of(SceneActions.ToggleBeacon, "{0} switches it in a scene as well."));

        public static readonly ModOption BeaconOnCourseSound = CueChoice(
            ModSettings.BeaconOnCourseSoundKey, BeaconHeading, "On course sound", Audio.PathBeacon.OnCourseCue,
            "What the path beacon plays while you head along the path, from straight ahead.");

        public static readonly ModOption BeaconOffCourseSound = CueChoice(
            ModSettings.BeaconOffCourseSoundKey, BeaconHeading, "Off course sound", Audio.PathBeacon.OffCourseCue,
            "What the path beacon plays while you head away from the path, from the side the path lies on.");

        public static readonly ModOption BeaconBehindSound = CueChoice(
            ModSettings.BeaconBehindSoundKey, BeaconHeading, "Behind sound", Audio.PathBeacon.BehindCue,
            "What the path beacon plays while the path lies behind you.");

        /// <summary>The key that starts a sweep, after what one plays for a kind of thing (round 153: the player's).</summary>
        private static readonly KeySentence StartsASweep = KeySentence.Of(SceneActions.Sweep, "{0} in a scene starts a sweep.");

        /// <summary>The sound of each kind of thing a sweep plays (round 121), in the order of the options screen.</summary>
        public static readonly IReadOnlyList<KeyValuePair<ModOption, SweepKind>> SweepSounds = new[]
        {
            SweepChoice(
                SweepKind.Hostile, ModSettings.SweepHostileSoundKey, "Hostile in a sweep",
                "What a sweep plays for each enemy. A sweep plays first what is ahead of you and beside you, from left to right, "
                + "then after a pause what is behind you. A line with the counts follows.",
                KeySentence.OfEach(
                    "Slash in a scene starts a sweep of everything around you, Shift plus Slash one of enemies only.", null,
                    SceneActions.Sweep, SceneActions.SweepEnemies)),
            SweepChoice(
                SweepKind.Friendly, ModSettings.SweepFriendlySoundKey, "Friendly in a sweep",
                "What a sweep plays for each person on your side.", StartsASweep),
            SweepChoice(
                SweepKind.Neutral, ModSettings.SweepNeutralSoundKey, "Neutral in a sweep",
                "What a sweep plays for each person on no side, such as townsfolk and guards.", StartsASweep),
            SweepChoice(
                SweepKind.Thing, ModSettings.SweepSoundKey, "Things in a sweep",
                "What a sweep plays for whatever is no person: a door, a seat, an item, a horse.", StartsASweep),
        };

        public static readonly ModOption BeaconDuringSweep = Switch(
            ModSettings.BeaconDuringSweepKey, Sound, "Path beacon during a sweep",
            "On, the path beacon goes on sounding while a sweep plays. Off, it rests meanwhile, so that every sound you hear is the sweep's.",
            startsOn: true, heading: SweepHeading);

        /// <summary>The label of the row for the calm pace, which the row of pulses names.</summary>
        private const string PulsesCalmPaceLabel = "Calm pace in pulses";

        /// <summary>Pulses (round 144). They have no key: this row is their one switch (the owner's word, round 143).</summary>
        public static readonly ModOption Pulses = Switch(
            ModSettings.PulsesKey, Sound, "Pulses",
            "Everyone near you makes their sound again and again, each from where they stand. The nearer someone is, the higher and the louder. "
            + "An enemy also repeats faster the nearer they are. People on your side, people on no side and things keep a calm pace however near they are, "
            + "each by themselves. The row " + PulsesCalmPaceLabel + " sets how long it is. "
            + "An enemy, someone on your side and someone on no side each have the sound they have in a sweep. "
            + "The nearest " + PulseChoice.MostThings.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " sound, and nobody farther than " + new CueCoding().FarMeters.ToString("0", System.Globalization.CultureInfo.InvariantCulture)
            + " meters. Pulses rest while a sweep plays, in a conversation and on a screen.",
            startsOn: true, heading: PulsesHeading);

        /// <summary>
        /// Which kinds sound while pulses are on, in the order of the options screen: a
        /// switch for each kind. They start as <see cref="Audio.Pulses.StartsOnFor"/> has it,
        /// the people on and things off.
        /// </summary>
        public static readonly IReadOnlyList<KeyValuePair<ModOption, SweepKind>> PulseKinds = new[]
        {
            PulseKind(
                SweepKind.Hostile, ModSettings.PulsesHostileKey, "Hostile in pulses",
                "Whether enemies sound while pulses are on."),
            PulseKind(
                SweepKind.Friendly, ModSettings.PulsesFriendlyKey, "Friendly in pulses",
                "Whether the people on your side sound while pulses are on."),
            PulseKind(
                SweepKind.Neutral, ModSettings.PulsesNeutralKey, "Neutral in pulses",
                "Whether people on no side sound while pulses are on, such as townsfolk and guards."),
            PulseKind(
                SweepKind.Thing, ModSettings.PulsesThingsKey, "Things in pulses",
                "Whether what is no person sounds while pulses are on: a door, a seat, an item, a horse. A town has many of them."),
        };

        /// <summary>
        /// The calm pace of pulses (round 146, the owner's word): how long whatever is no
        /// enemy waits from one sound to the next. One and a half seconds as the mod starts,
        /// the one of the three that the owner kept after playing (round 149). It holds at once.
        /// </summary>
        public static readonly ModOption PulsesCalmPace = Choice(
            ModSettings.PulsesCalmSecondsKey, Sound, PulsesCalmPaceLabel,
            "How long someone on your side or on no side, or a thing, waits from one sound to the next while pulses are on. "
            + "It is the same for all of them, however near they are. "
            + "An enemy's pace is not changed by this: it follows how near they are.",
            Seconds(1, PulsePace.CalmSeconds, 2), Plain(PulsePace.CalmSeconds),
            heading: PulsesHeading);

        public static readonly ModOption SoundRendering = Choice(
            ModSettings.SoundRenderingKey, Sound, "Sound rendering",
            "How the mod's sounds are placed around you. The sound library's ear data is the most lifelike. "
            + "The mod's own head model is simpler: left and right differ more when a sound is only a little to one side. "
            + "Plain stereo is for speakers.",
            new[]
            {
                new ModOptionChoice(Audio.SoundRendering.Library, "headphones, the sound library's ear data"),
                new ModOptionChoice(Audio.SoundRendering.HeadModel, "headphones, the mod's own head model"),
                new ModOptionChoice(Audio.SoundRendering.Stereo, "speakers, plain stereo"),
            },
            Audio.SoundRendering.Library,
            AtTheNextStart,
            heading: OutputHeading,
            keys: KeySentence.Of(AnywhereActions.SoundCheck, "{0} says which one is on."));

        public static readonly ModOption StartInFirstPerson = Switch(
            ModSettings.StartInFirstPersonKey, Scenes, "Start in first person",
            "The game starts every session in third person, where it hears from the camera behind your character. "
            + "With this on, the mod switches to first person in the first scene of a session. {R} still switches at any time.",
            InTheNextScene, startsOn: true);

        public static readonly ModOption ArrowTurnStep = Choice(
            ModSettings.ArrowTurnStepKey, Scenes, "Arrow turn, one press",
            "How far one press of Left or Right turns you in a scene. With Shift held it is a third of this. "
            + "The path beacon's on course zone is twenty degrees wide, so a bigger step can jump over it.",
            Degrees(" degrees", 5, 10, 15, 20, 30, 45), ArrowTurn.DefaultStepDegrees);

        public static readonly ModOption ArrowTurnRate = Choice(
            ModSettings.ArrowTurnRateKey, Scenes, "Arrow turn, held",
            "How fast you turn in a scene while Left or Right is held. With Shift held it is a third of this.",
            Degrees(" degrees a second", 30, 45, 60, 90, 120, 180), ArrowTurn.DefaultRateDegrees);

        public static readonly ModOption FleetRefusalInScenes = Switch(
            ModSettings.SpeakFleetRefusalInScenesKey, Scenes, "Fleet key message in scenes",
            "The game answers the {U} key in a scene with a line about the fleet menu. Off, the mod leaves that line unspoken.");

        /// <summary>The mod's console in the place of the engine's silent window (round 149).</summary>
        public static readonly ModOption SpeakingConsole = Switch(
            ModSettings.SpeakingConsoleKey, Speech, "Speaking console",
            "Alt plus {Tilde} opens a console of the mod's own, for the game's commands, and it reads their answers. "
            + "Off, the same keys open the game's own window. No screen reader can read that one, "
            + "and while it is open the game hears no key.",
            startsOn: true);

        public static readonly ModOption BoardGameRepeatsMoves = Switch(
            ModSettings.BoardGameRepeatsMovesKey, Speech, "Board game repeats moves",
            "On, the game's own move messages are read in a board game and your move is said again in the turn line, as it was at first.",
            AtTheNextStart);

        /// <summary>
        /// Which parties the mod names as they come into sight on the campaign map, a row for each
        /// type (round 158, the owner's word: enemies from the start, the others off). Each holds
        /// on the open map and in every menu that waits.
        /// </summary>
        public static readonly IReadOnlyList<KeyValuePair<ModOption, PartyType>> PartiesInSight = new[]
        {
            SightRow(PartyType.Enemy, ModSettings.EnemiesInSightKey, "Enemies in sight",
                "Says when a party that is hostile to you comes into sight, on the campaign map and in a menu that waits there: "
                + "Hostile Looters in sight. The line comes at once, also over the message log, but never over the answer to a key.",
                startsOn: true),
            SightRow(PartyType.LordOrArmy, ModSettings.LordsInSightKey, "Lords and armies in sight",
                "Says when a lord's party or an army that is not hostile comes into sight on the campaign map."),
            SightRow(PartyType.Caravan, ModSettings.CaravansInSightKey, "Caravans in sight",
                "Says when a caravan that is not hostile comes into sight on the campaign map."),
            SightRow(PartyType.Villagers, ModSettings.VillagersInSightKey, "Villagers in sight",
                "Says when villagers who are not hostile come into sight on the campaign map."),
            SightRow(PartyType.Other, ModSettings.OtherPartiesInSightKey, "Other parties in sight",
                "Says when any other party that is not hostile comes into sight on the campaign map, such as a town's patrol."),
        };

        /// <summary>The row for a type of party that comes into sight.</summary>
        public static ModOption InSight(PartyType type) => PartiesInSight.First(row => row.Value == type).Key;

        public static readonly ModOption AttackTimingLog = Switch(
            ModSettings.LogAttackTimingKey, Diagnostics, "Attack timing log",
            "Writes the times of every nearby enemy attack into the mod's log, for the work on warning sounds. Nothing is spoken.",
            InTheNextScene);

        /// <summary>Every option, in the order of the options screen.</summary>
        public static readonly IReadOnlyList<ModOption> All =
            new[] { PathBeacon, BeaconOnCourseSound, BeaconOffCourseSound, BeaconBehindSound }
            .Concat(SweepSounds.Select(sound => sound.Key))
            .Concat(new[] { BeaconDuringSweep, Pulses })
            .Concat(PulseKinds.Select(kind => kind.Key))
            .Concat(new[]
            {
                PulsesCalmPace,
                SoundRendering,
                StartInFirstPerson, ArrowTurnStep, ArrowTurnRate, FleetRefusalInScenes,
                SpeakingConsole, BoardGameRepeatsMoves,
            })
            .Concat(PartiesInSight.Select(row => row.Key))
            .Concat(new[] { AttackTimingLog })
            .ToArray();

        private static ModOption Switch(
            string key, string tab, string label, string explanation, string? takesEffect = null, bool startsOn = false,
            string? heading = null, KeySentence? keys = null)
        {
            return new ModOption(
                key, tab, label, explanation, OffOrOn, startsOn ? "true" : "false", isSwitch: true, takesEffect: takesEffect,
                heading: heading, keys: keys);
        }

        private static ModOption Choice(
            string key, string tab, string label, string explanation, IReadOnlyList<ModOptionChoice> choices, string defaultValue,
            string? takesEffect = null, string? heading = null, KeySentence? keys = null)
        {
            return new ModOption(key, tab, label, explanation, choices, defaultValue, takesEffect: takesEffect, heading: heading, keys: keys);
        }

        /// <summary>Choices that are whole numbers of degrees, said with their unit.</summary>
        private static IReadOnlyList<ModOptionChoice> Degrees(string unit, params int[] values)
        {
            return values
                .Select(value => new ModOptionChoice(
                    value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    value.ToString(System.Globalization.CultureInfo.InvariantCulture) + unit))
                .ToArray();
        }

        /// <summary>Choices that are lengths of time in seconds, said with their unit.</summary>
        private static IReadOnlyList<ModOptionChoice> Seconds(params double[] values)
        {
            return values
                .Select(value => new ModOptionChoice(Plain(value), Plain(value) + (value == 1.0 ? " second" : " seconds")))
                .ToArray();
        }

        /// <summary>A number as the settings file holds it and as it is said: no more digits than it has.</summary>
        private static string Plain(double value) => value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        private static KeyValuePair<ModOption, SweepKind> SweepChoice(SweepKind kind, string key, string label, string explanation, KeySentence keys)
        {
            return new KeyValuePair<ModOption, SweepKind>(CueChoice(key, SweepHeading, label, kind.DefaultCue, explanation, keys), kind);
        }

        private static KeyValuePair<ModOption, SweepKind> PulseKind(SweepKind kind, string key, string label, string explanation)
        {
            return new KeyValuePair<ModOption, SweepKind>(
                Switch(key, Sound, label, explanation, startsOn: Audio.Pulses.StartsOnFor(kind), heading: PulsesHeading), kind);
        }

        private static KeyValuePair<ModOption, PartyType> SightRow(
            PartyType type, string key, string label, string explanation, bool startsOn = false)
        {
            return new KeyValuePair<ModOption, PartyType>(Switch(key, Speech, label, explanation, startsOn: startsOn), type);
        }

        private static ModOption CueChoice(
            string key, string heading, string label, string defaultCue, string explanation, KeySentence? keys = null)
        {
            return new ModOption(key, Sound, label, explanation, CueChoices, defaultCue, previewsSound: true, heading: heading, keys: keys);
        }
    }
}

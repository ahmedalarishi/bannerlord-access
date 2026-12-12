using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The mod's options (round 110, the user's go for an options screen of the mod's
    /// own). The list a player meets on that screen, in its order. A switch is off until
    /// the player says otherwise: nothing the mod does by itself changes with an update.
    /// A few start switched on, on the owner's word: the path beacon during a sweep
    /// (round 122), and the three kinds of people in pulses (round 143), which do
    /// nothing while pulses themselves are off.
    ///
    /// Not here on purpose: the Steam achievements switch. It is a decision with a
    /// warning attached, and the setup program asks about it before it is made.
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
        public const string Diagnostics = "Diagnostics";

        public const string AtTheNextStart = "the next time the game starts";
        public const string InTheNextScene = "in the next scene";

        public static readonly IReadOnlyList<string> Sections = new[] { Sound, Scenes, Speech, Diagnostics };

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
            "A sound that plays where the walking path to the tracked target leads. Ctrl plus M switches it in a scene as well.");

        public static readonly ModOption BeaconOnCourseSound = CueChoice(
            ModSettings.BeaconOnCourseSoundKey, "On course sound", Audio.PathBeacon.OnCourseCue,
            "What the path beacon plays while you head along the path, from straight ahead.");

        public static readonly ModOption BeaconOffCourseSound = CueChoice(
            ModSettings.BeaconOffCourseSoundKey, "Off course sound", Audio.PathBeacon.OffCourseCue,
            "What the path beacon plays while you head away from the path, from the side the path lies on.");

        public static readonly ModOption BeaconBehindSound = CueChoice(
            ModSettings.BeaconBehindSoundKey, "Behind sound", Audio.PathBeacon.BehindCue,
            "What the path beacon plays while the path lies behind you.");

        /// <summary>The sound of each kind of thing a sweep plays (round 121), in the order of the options screen.</summary>
        public static readonly IReadOnlyList<KeyValuePair<ModOption, SweepKind>> SweepSounds = new[]
        {
            SweepChoice(
                SweepKind.Hostile, ModSettings.SweepHostileSoundKey, "Hostile in a sweep",
                "What a sweep plays for each enemy. Slash in a scene starts a sweep of everything around you, Shift plus Slash one of enemies only: "
                + "first what is ahead of you and beside you, from left to right, then after a pause what is behind you. A line with the counts follows."),
            SweepChoice(
                SweepKind.Friendly, ModSettings.SweepFriendlySoundKey, "Friendly in a sweep",
                "What a sweep, Slash in a scene, plays for each person on your side."),
            SweepChoice(
                SweepKind.Neutral, ModSettings.SweepNeutralSoundKey, "Neutral in a sweep",
                "What a sweep, Slash in a scene, plays for each person on no side, such as townsfolk and guards."),
            SweepChoice(
                SweepKind.Thing, ModSettings.SweepSoundKey, "Things in a sweep",
                "What a sweep, Slash in a scene, plays for whatever is no person: a door, a seat, an item, a horse."),
        };

        public static readonly ModOption BeaconDuringSweep = Switch(
            ModSettings.BeaconDuringSweepKey, Sound, "Path beacon during a sweep",
            "On, the path beacon goes on sounding while a sweep plays. Off, it rests meanwhile, so that every sound you hear is the sweep's.",
            startsOn: true);

        /// <summary>Pulses (round 144). They have no key: this row is their one switch (the owner's word, round 143).</summary>
        public static readonly ModOption Pulses = Switch(
            ModSettings.PulsesKey, Sound, "Pulses",
            "Everyone near you makes their sound again and again, each from where they stand. The nearer someone is, the higher and the louder. "
            + "An enemy also repeats faster the nearer they are. People on your side and people on no side keep one calm pace: each once in "
            + PulsePace.CalmSeconds.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " seconds, one after the other. "
            + "An enemy, someone on your side and someone on no side each have the sound they have in a sweep. "
            + "The nearest " + PulseChoice.MostThings.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " sound, and nobody farther than " + new CueCoding().FarMeters.ToString("0", System.Globalization.CultureInfo.InvariantCulture)
            + " meters. Pulses rest while a sweep plays, in a conversation and on a screen.");

        /// <summary>
        /// Which kinds sound while pulses are on, in the order of the options screen: a
        /// switch for each kind. They start as pulses themselves do, the people on and
        /// things off.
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

        public static readonly ModOption SoundRendering = Choice(
            ModSettings.SoundRenderingKey, Sound, "Sound rendering",
            "How the mod's sounds are placed around you. The sound library's ear data is the most lifelike. "
            + "The mod's own head model is simpler: left and right differ more when a sound is only a little to one side. "
            + "Plain stereo is for speakers. F11 says which one is on.",
            new[]
            {
                new ModOptionChoice(Audio.SoundRendering.Library, "headphones, the sound library's ear data"),
                new ModOptionChoice(Audio.SoundRendering.HeadModel, "headphones, the mod's own head model"),
                new ModOptionChoice(Audio.SoundRendering.Stereo, "speakers, plain stereo"),
            },
            Audio.SoundRendering.Library,
            AtTheNextStart);

        public static readonly ModOption StartInFirstPerson = Switch(
            ModSettings.StartInFirstPersonKey, Scenes, "Start in first person",
            "The game starts every session in third person, where it hears from the camera behind your character. "
            + "With this on, the mod switches to first person in the first scene of a session. R still switches at any time.",
            InTheNextScene);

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
            "The game answers the U key in a scene with a line about the fleet menu. Off, the mod leaves that line unspoken.");

        public static readonly ModOption BoardGameRepeatsMoves = Switch(
            ModSettings.BoardGameRepeatsMovesKey, Speech, "Board game repeats moves",
            "On, the game's own move messages are read in a board game and your move is said again in the turn line, as it was at first.",
            AtTheNextStart);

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
                SoundRendering,
                StartInFirstPerson, ArrowTurnStep, ArrowTurnRate, FleetRefusalInScenes,
                BoardGameRepeatsMoves,
                AttackTimingLog,
            })
            .ToArray();

        private static ModOption Switch(
            string key, string section, string label, string explanation, string? takesEffect = null, bool startsOn = false)
        {
            return new ModOption(
                key, section, label, explanation, OffOrOn, startsOn ? "true" : "false", isSwitch: true, takesEffect: takesEffect);
        }

        private static ModOption Choice(
            string key, string section, string label, string explanation, IReadOnlyList<ModOptionChoice> choices, string defaultValue,
            string? takesEffect = null)
        {
            return new ModOption(key, section, label, explanation, choices, defaultValue, takesEffect: takesEffect);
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

        private static KeyValuePair<ModOption, SweepKind> SweepChoice(SweepKind kind, string key, string label, string explanation)
        {
            return new KeyValuePair<ModOption, SweepKind>(CueChoice(key, label, kind.DefaultCue, explanation), kind);
        }

        private static KeyValuePair<ModOption, SweepKind> PulseKind(SweepKind kind, string key, string label, string explanation)
        {
            return new KeyValuePair<ModOption, SweepKind>(
                Switch(key, Sound, label, explanation, startsOn: Audio.Pulses.StartsOnFor(kind)), kind);
        }

        private static ModOption CueChoice(string key, string label, string defaultCue, string explanation)
        {
            return new ModOption(key, Sound, label, explanation, CueChoices, defaultCue, previewsSound: true);
        }
    }
}

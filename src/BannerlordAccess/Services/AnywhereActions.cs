using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using static BannerlordAccess.Services.KeyChord;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a player can do with a key anywhere in the game: hear the objectives, check the
    /// sound, and open the mod's own two screens. The game binds F11 in no single-player
    /// category of v1.5.7; its only use of it is a multiplayer poll. Its keys take no notice
    /// of Shift or Ctrl.
    /// </summary>
    internal static class AnywhereActions
    {
        private static readonly KeyActionList Here = new KeyActionList(KeyPlace.Anywhere);

        /// <summary>
        /// The mod's alone: in a scene the game's taunt wheel is on O and takes no notice of Ctrl,
        /// so it opened with this key (round 155, the owner's answer to Q82). A plain O stays the
        /// game's.
        /// </summary>
        internal static readonly KeyAction Objectives = Here.Mod(
            "Objectives", "Objectives and hints",
            "Reads the objectives and hints that are showing, in a battle the formation cards, and in an arena's practice round its panel.",
            TakenIn(KeyMode.Always, Ctrl(Key.O)));

        /// <summary>F11 with nothing else held: with Ctrl it is the options' key, with Ctrl and Shift the quiz's, and with Shift alone nobody's (round 120).</summary>
        internal static readonly KeyAction SoundCheck = Here.Mod(
            "SoundCheck", "Sound check",
            "Opens the sound output and says how it renders. Pressed again, it plays a tick on the left, then one on the right.",
            Only(Key.F11));

        /// <summary>The user's choice in round 111; it was Shift plus F11 before. The screen closes as the key comes up. A player cannot change it: it is the way to the keys (round 153).</summary>
        internal static readonly KeyAction Options = Here.Fixed(
            "Options", "The mod's options",
            "Opens the mod's options screen, and closes it.",
            KeyReads.WentDown | KeyReads.CameUp, Ctrl(Key.F11));

        /// <summary>The owner's choice in round 120; it was Shift plus F11 before.</summary>
        internal static readonly KeyAction HearingQuiz = Here.Mod(
            "HearingQuiz", "Hearing quiz",
            "Opens the hearing quiz at the main menu, and closes it.",
            CtrlShift(Key.F11));

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}

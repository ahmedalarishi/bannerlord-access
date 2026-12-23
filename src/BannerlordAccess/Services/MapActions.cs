using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using static BannerlordAccess.Services.KeyChord;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a player can do with a key on the campaign map. The game binds none of the mod's
    /// own keys there: docs/KEYS.md names what it leaves free.
    /// </summary>
    internal static class MapActions
    {
        private static readonly KeyActionList Here = new KeyActionList(KeyPlace.Map);

        /// <summary>The zoom goes by the key that is held. Its going down is asked behind a story notice, where every key says that it rests (round 158).</summary>
        private const KeyReads WhileHeld = KeyReads.Held | KeyReads.WentDown;

        // The four status keys answer in character creation as well: the hero exists there, and
        // the game binds none of them there either (v1.4.8, every key category). The user's
        // choice in round 86; the cluster was F6 to F9 before.
        internal static readonly KeyAction DateAndTime = Here.Mod(
            "DateAndTime", "Date and time", "Reads the date, the time and whether time is paused.", Key.F1);

        internal static readonly KeyAction Resources = Here.Mod(
            "Resources", "Gold, party and speed", "Reads your gold, your influence, your party's size and morale, and its speed.", Key.F2);

        internal static readonly KeyAction WhereYouAre = Here.Mod(
            "WhereYouAre", "Where you are", "Reads where your party is.", Key.F3);

        /// <summary>In character creation it reads the panel of the choices, as F1 does there (round 150): the game keeps the hero at 2 in every attribute until creation ends.</summary>
        internal static readonly KeyAction Character = Here.Mod(
            "Character", "Your character",
            "Reads your character's level, attributes and best skills. In character creation, the panel of your choices.", Key.F4);

        internal static readonly KeyAction NextDestination = Here.Mod(
            "NextDestination", "Next destination", "Chooses the next destination of the category, the nearest first.", Key.CloseBraces);

        internal static readonly KeyAction PreviousDestination = Here.Mod(
            "PreviousDestination", "Previous destination", "Chooses the destination before.", Key.OpenBraces);

        internal static readonly KeyAction NextCategory = Here.Mod(
            "NextCategory", "Next category", "Goes to the next category of destinations.", Shift(Key.CloseBraces));

        internal static readonly KeyAction PreviousCategory = Here.Mod(
            "PreviousCategory", "Previous category", "Goes to the category of destinations before.", Shift(Key.OpenBraces));

        internal static readonly KeyAction RepeatDestination = Here.Mod(
            "RepeatDestination", "Repeat the destination", "Reads the chosen destination again.", Key.M);

        internal static readonly KeyAction Travel = Here.Mod(
            "Travel", "Travel", "Travels to the chosen destination.", Key.G);

        /// <summary>The user's choice in round 86: the game itself clicks there only with the mouse.</summary>
        internal static readonly KeyAction ClickUnderTheCamera = Here.Mod(
            "ClickUnderTheCamera", "Click under the camera",
            "The map's click where the camera looks. It travels to that spot, or holds position when the camera is on your party.", Shift(Key.G));

        /// <summary>
        /// The game's own pan (round 162, the owner's word): nothing is said while one of these keys is
        /// held, and the point under the camera as the last one is let go.
        /// </summary>
        internal static readonly KeyAction MoveTheCamera = Here.Game(
            "MoveTheCamera", "Move the camera", "The game's keys to move the camera. When you let go, the mod says what is under it.", KeyReads.Held,
            OfTheGame(GameKeyId.MapMoveUp), OfTheGame(GameKeyId.MapMoveLeft), OfTheGame(GameKeyId.MapMoveDown), OfTheGame(GameKeyId.MapMoveRight));

        internal static readonly KeyAction BackToParty = Here.Mod(
            "BackToParty", "Camera to your party", "Moves the camera back to your party.", Key.Home);

        /// <summary>
        /// Round 158, the owner's word: it reads what the player turned to last. It keeps the name
        /// it is stored by from the time it read the spot under the camera only, so that a player's
        /// own key for it stays.
        /// </summary>
        internal static readonly KeyAction Spot = Here.Mod(
            "Spot", "Details",
            "Reads the details of the place or the party you chose last, or of the spot under the camera after you moved the camera.",
            Key.Period);

        internal static readonly KeyAction EncyclopediaPage = Here.Mod(
            "EncyclopediaPage", "Encyclopedia page",
            "Opens the encyclopedia page of the place you chose last, or of the lord whose party it is.",
            Ctrl(Key.Period));

        internal static readonly KeyAction ZoomIn = Here.Mod(
            "ZoomIn", "Zoom in", "Moves the camera closer, one notch at a press, and on while the key is held.", WhileHeld, Key.PageUp);

        internal static readonly KeyAction ZoomOut = Here.Mod(
            "ZoomOut", "Zoom out", "Moves the camera away, one notch at a press, and on while the key is held.", WhileHeld, Key.PageDown);

        /// <summary>
        /// The owner's choice in round 158. The game reads Slash nowhere on the map. While the player
        /// is in an army the key opens a short list of the two, the notices and the army's panel
        /// (round 160, the owner's choice). Under a menu the same key is the screens' own, which goes
        /// on to what this one opens behind the menu's panel.
        /// It gives the keyboard back as it comes up, as every key does that closes a screen of
        /// the mod's own.
        /// </summary>
        internal static readonly KeyAction Notices = Here.Mod(
            "Notices", "Notices", "Opens the list of the map's notices, in an army also the army's panel, and closes it.",
            KeyReads.WentDown | KeyReads.CameUp, Key.Slash);

        /// <summary>
        /// From a menu to the map's keys, and back (round 158, the owner's word); since round 159
        /// also from one that does not wait, and on Ctrl plus M since round 162. The game reads M
        /// nowhere on the map or in a menu, with Ctrl or without (read from the game's code,
        /// v1.5.7). A player can give the turn a key that the game does read there: so the table
        /// takes only a press that the mod alone acts on (<see cref="KeyReader.WentDownAlone"/>),
        /// and the key is kept from the game where that can be done, as one a player chose is. In
        /// a scene the same key is the path beacon's (<see cref="SceneActions.ToggleBeacon"/>).
        /// </summary>
        internal static readonly KeyAction TurnToTheMap = Here.Mod(
            "TurnToTheMap", "Turn to the map", "In a menu: the map's keys, and back to the menu.",
            TakenIn(KeyMode.Always, Ctrl(Key.M)));

        /// <summary>Each on the key the game binds to it now (round 153): a player can move one in the game's options.</summary>
        internal static readonly KeyAction Time = Here.Game(
            "Time", "Time", "The game's time keys. The mod says the result.", KeyReads.WentDown,
            OfTheGame(GameKeyId.TimeTogglePause), OfTheGame(GameKeyId.TimeStop), OfTheGame(GameKeyId.TimeNormal),
            OfTheGame(GameKeyId.TimeFastForward));

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}

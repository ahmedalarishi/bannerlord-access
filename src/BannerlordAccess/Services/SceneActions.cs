using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using static BannerlordAccess.Services.KeyChord;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a player can do with a key in a scene: a town, a tavern, an arena, a battle. First
    /// the bracket list and the way to what it chose, then the things within reach, the
    /// view, the fight, and last the game's own keys where the mod says what came of them.
    ///
    /// The combat mode is declared here and nowhere else (round 148, the owner's word): the
    /// seven chords that name it are the mod's alone while it is on. Services/CombatMode says
    /// when that is.
    /// </summary>
    internal static class SceneActions
    {
        private static readonly KeyActionList Here = new KeyActionList(KeyPlace.Scene);

        internal static readonly KeyAction NextTarget = Here.Mod(
            "NextTarget", "Next target", "Chooses the next thing to walk to in the category, the nearest first.", Key.CloseBraces);

        internal static readonly KeyAction PreviousTarget = Here.Mod(
            "PreviousTarget", "Previous target", "Chooses the thing to walk to before.", Key.OpenBraces);

        internal static readonly KeyAction NextCategory = Here.Mod(
            "NextCategory", "Next category", "Goes to the next category of things to walk to.", Shift(Key.CloseBraces));

        internal static readonly KeyAction PreviousCategory = Here.Mod(
            "PreviousCategory", "Previous category", "Goes to the category before.", Shift(Key.OpenBraces));

        internal static readonly KeyAction TurnToPath = Here.Mod(
            "TurnToPath", "Turn to the path", "Turns you onto the path to the chosen target. On horseback it also turns the horse.", Key.M);

        /// <summary>
        /// Round 108. M is no key of the game's in a mission, with Ctrl or without. In a menu over
        /// the map the same key turns to the map (<see cref="MapActions.TurnToTheMap"/>, round 162):
        /// the keys of a scene and those of a menu never act in one place.
        /// </summary>
        internal static readonly KeyAction ToggleBeacon = Here.Mod(
            "ToggleBeacon", "Path beacon", "Switches the path beacon on and off.", Ctrl(Key.M));

        internal static readonly KeyAction TurnToTarget = Here.Mod(
            "TurnToTarget", "Face the target", "Turns you straight to the chosen target, up or down as well.", Key.Comma);

        internal static readonly KeyAction RepeatTarget = Here.Mod(
            "RepeatTarget", "Repeat the directions", "Reads the directions to the chosen target again, from where you stand now.", Key.Period);

        /// <summary>
        /// Round 109. The user asked for Backspace, which is the game's own "view orders" key in
        /// every mission with battle orders (MissionOrderHotkeyCategory, game key 68, read by
        /// GauntletOrderUIHandler): it would have opened the order menu at every press in a
        /// battle. Equals is the key beside it, and the game binds it nowhere (v1.5.7: every
        /// hotkey category and every raw key read in the decompiled assemblies).
        /// </summary>
        internal static readonly KeyAction Track = Here.Mod(
            "Track", "Track the target", "Tracks the chosen target for the path beacon, or stops tracking it.", Key.EqualsSign);

        internal static readonly KeyAction ChooseTracked = Here.Mod(
            "ChooseTracked", "Choose the tracked target", "Chooses the target you track again, and reads its line.", Shift(Key.EqualsSign));

        /// <summary>
        /// Round 111. The game binds Slash nowhere (v1.5.7, read as for Equals). On a screen it is
        /// the mod's key between panels, and there the scene's keys are not read.
        /// </summary>
        internal static readonly KeyAction Sweep = Here.Mod(
            "Sweep", "Sweep", "Plays a sound for each person and thing around you, and then says what they were.", Key.Slash);

        /// <summary>Enemies only: the owner's word in round 121, for now.</summary>
        internal static readonly KeyAction SweepEnemies = Here.Mod(
            "SweepEnemies", "Sweep of enemies", "The same for enemies only.", Shift(Key.Slash));

        internal static readonly KeyAction NextInteractable = Here.Mod(
            "NextInteractable", "Next thing in reach", "Chooses the next thing nearby that the game's action key can act on.", Key.Apostrophe);

        internal static readonly KeyAction PreviousInteractable = Here.Mod(
            "PreviousInteractable", "Previous thing in reach", "Chooses the thing nearby before.", Key.SemiColon);

        // P and B are the game's keys for the party and the banner too, in a campaign scene as
        // on the map. Outside the combat mode a press does both, as it always did.
        internal static readonly KeyAction PickUp = Here.Mod(
            "PickUp", "Pick up", "Picks up the nearest item within reach.", TakenIn(KeyMode.Combat, Key.P));

        internal static readonly KeyAction NextWeapon = Here.Mod(
            "NextWeapon", "Next weapon", "Takes the next weapon you carry into your hand.", TakenIn(KeyMode.Combat, Key.B));

        internal static readonly KeyAction ReadEquipment = Here.Mod(
            "ReadEquipment", "What you hold", "Reads what you hold and what you carry.", Key.Q);

        // The view. An arrow turns or tilts by a step as it goes down, and goes on while it is
        // held. Shift and Ctrl count with each of the four.
        internal static readonly KeyAction TurnLeft = Here.Fixed(
            "TurnLeft", "Turn left", "Turns your view to the left, a step at a press, and on while the key is held.", KeyReads.Held, Key.Left);

        internal static readonly KeyAction TurnRight = Here.Fixed(
            "TurnRight", "Turn right", "Turns your view to the right, a step at a press, and on while the key is held.", KeyReads.Held, Key.Right);

        internal static readonly KeyAction TiltUp = Here.Fixed(
            "TiltUp", "Tilt up", "Tilts your view up, a step at a press, and on while the key is held.", KeyReads.Held, Key.Up);

        internal static readonly KeyAction TiltDown = Here.Fixed(
            "TiltDown", "Tilt down", "Tilts your view down, a step at a press, and on while the key is held.", KeyReads.Held, Key.Down);

        internal static readonly KeyAction FinerView = Here.Fixed(
            "FinerView", "Finer steps of the view", "Turns and tilts in finer steps, for aiming.", KeyReads.Held,
            Shift(Key.Left), Shift(Key.Right), Shift(Key.Up), Shift(Key.Down));

        internal static readonly KeyAction LevelView = Here.Fixed(
            "LevelView", "Level the view", "Tilts your view back to level.", KeyReads.Held,
            Ctrl(Key.Left), Ctrl(Key.Right), Ctrl(Key.Up), Ctrl(Key.Down));

        // The fight, the user's layout: two clusters that do the same. The numpad's mirrors the
        // directions: the left key left of the overhead key, the right key right of it, the
        // thrust below the middle, the block under the thumb. Numpad1 to 4 stay the game's own
        // weapon keys and NumpadPlus and NumpadMinus its zoom (CombatHotKeyCategory, read from
        // the game's code), which is why the attacks sit on 7, 8 and 9: Numpad4 as "swing left"
        // would switch the weapon as well. With NumLock off, the screen reader takes these keys.
        //
        // The letters fight in the combat mode only (round 148): J, K, L and I are the game's
        // keys for its quests, kingdom, clan and inventory, and outside the mode they are that
        // alone. The numpad fights in both.
        private const string WhileHeld = " Held, the key winds it up, and letting go strikes. A ranged weapon is drawn and shot the same way.";

        /// <summary>Held in the fight. Their going down is asked after a fall, where the mod says that you are down.</summary>
        private const KeyReads InTheFight = KeyReads.Held | KeyReads.WentDown;

        internal static readonly KeyAction SwingLeft = Here.Mod(
            "SwingLeft", "Swing left", "Swings left." + WhileHeld, InTheFight, OnlyIn(KeyMode.Combat, Key.J), Key.Numpad7);

        internal static readonly KeyAction SwingRight = Here.Mod(
            "SwingRight", "Swing right", "Swings right." + WhileHeld, InTheFight, OnlyIn(KeyMode.Combat, Key.L), Key.Numpad9);

        internal static readonly KeyAction Overhead = Here.Mod(
            "Overhead", "Overhead strike", "Strikes from above." + WhileHeld, InTheFight, OnlyIn(KeyMode.Combat, Key.I), Key.Numpad8);

        internal static readonly KeyAction Thrust = Here.Mod(
            "Thrust", "Thrust", "Thrusts." + WhileHeld, InTheFight, OnlyIn(KeyMode.Combat, Key.K), Key.Numpad5);

        internal static readonly KeyAction Block = Here.Mod(
            "Block", "Block", "Blocks for as long as the key is held.", InTheFight, OnlyIn(KeyMode.Combat, Key.H), Key.Numpad0);

        /// <summary>
        /// The owner's key (round 146): the one above Tab, with Ctrl. The tilde alone stays the
        /// game's look at your own character (game key 25, read in five places), and a game key
        /// takes no notice of Ctrl: so the press is the mod's alone wherever a scene has the keys.
        ///
        /// It is read as a key that is held, and the table finds the press in that (round 149).
        /// The game's engine has a hotkey of its own on the left Ctrl with the tilde, and hides
        /// the whole keyboard in the frame the tilde goes down: nobody sees it go down, and in
        /// the next frame it is held (read from the engine, v1.5.7). docs/KEYS.md has the rest.
        /// </summary>
        internal static readonly KeyAction ToggleCombatMode = Here.Mod(
            "ToggleCombatMode", "Combat mode",
            "Switches the combat mode on and off, until a fight begins or ends. While it is on, the game does not hear the fight's keys.",
            KeyReads.Held, TakenIn(KeyMode.Always, Ctrl(Key.Tilde)));

        // The game's own keys. The game acts on each; the mod answers where the game says
        // nothing, and hands F what the player chose. Each is on the key the game binds to it
        // now (round 153): a player can move one in the game's options.
        internal static readonly KeyAction Interact = Here.Game(
            "Interact", "The game's action key", "Talks, sits, opens or mounts: the game's own key, on your latest choice.", KeyReads.WentDown,
            OfTheGame(GameKeyId.Interact));

        internal static readonly KeyAction WeaponMode = Here.Game(
            "WeaponMode", "The weapon's other mode", "The game's keys for the weapon's other mode. The mod says which one it is.", KeyReads.WentDown,
            OfTheGame(GameKeyId.ToggleWeaponMode), OfTheGame(GameKeyId.EquipmentSwitch));

        internal static readonly KeyAction Drop = Here.Game(
            "Drop", "Drop the weapon", "The game's key to drop what you hold. The mod says what happened.", KeyReads.WentDown,
            OfTheGame(GameKeyId.DropWeapon));

        internal static readonly KeyAction Stance = Here.Game(
            "Stance", "Crouch or walk", "The game's keys to crouch and to walk. The mod says what happened.", KeyReads.WentDown,
            OfTheGame(GameKeyId.Crouch), OfTheGame(GameKeyId.ToggleWalkMode));

        internal static readonly KeyAction View = Here.Game(
            "View", "First or third person", "The game's key for the view. The mod says which one you are in.", KeyReads.WentDown,
            OfTheGame(GameKeyId.CameraToggle));

        internal static readonly KeyAction Orders = Here.Game(
            "Orders", "Battle orders", "The game's keys for the orders of a battle. Where there are none, the mod says so.", KeyReads.WentDown,
            OfTheGame(GameKeyId.Orders[0]), OfTheGame(GameKeyId.Orders[1]), OfTheGame(GameKeyId.Orders[2]),
            OfTheGame(GameKeyId.Orders[3]), OfTheGame(GameKeyId.Orders[4]), OfTheGame(GameKeyId.Orders[5]),
            OfTheGame(GameKeyId.Orders[6]), OfTheGame(GameKeyId.Orders[7]), OfTheGame(GameKeyId.Orders[8]));

        internal static readonly KeyAction Walk = Here.Game(
            "Walk", "Walk", "The game's keys to walk. While you sit, the mod says how to stand up.", KeyReads.Held,
            OfTheGame(GameKeyId.Forward), OfTheGame(GameKeyId.StrafeLeft), OfTheGame(GameKeyId.Backward),
            OfTheGame(GameKeyId.StrafeRight));

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}

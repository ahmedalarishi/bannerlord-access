using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What the game reads in the places where a player can change the mod's keys (round 153),
    /// read from the game's code, v1.5.7. Each read stands in the place whose layer the game
    /// reads it on: the campaign map with its menus, a scene, the smithy, and the game's own
    /// screens, where a key that works anywhere works too. A key of a place meets the reads of
    /// every place that lies within it (<see cref="KeyPlace.LiesWithin"/>).
    ///
    /// How it was found: tools/dev/game-key-reads.py lists every read of a game key or a hot
    /// key in the decompiled libraries, and each reader was followed to the layer it reads on.
    /// What a layer registers and nothing reads is left out, and so is what a key of the mod can
    /// never meet: the mouse, the controller, Escape, and the raw reads of these places, which
    /// are Ctrl held in the order panel, a controller's rumble, and the encyclopedia's
    /// Backspace, a key the mod's screens keep. The skill game-update renews the table.
    ///
    /// A game key is read on the key the game binds at each question: a player can move it in
    /// the game's options. A hot key keeps the keys its code gives it.
    /// </summary>
    internal static class GameKeyReads
    {
        private const KeyModifiers ShiftOrCtrl = KeyModifiers.Shift | KeyModifiers.Ctrl;

        private static readonly GameKeyRead[] All = OnTheMap().Concat(InAScene()).Concat(InTheSmithy()).Concat(OnTheScreens()).ToArray();

        /// <summary>What the game reads where an action of this place works.</summary>
        internal static IReadOnlyList<GameKeyRead> Where(KeyPlace place) => All.Where(read => read.Place.LiesWithin(place)).ToArray();

        /// <summary>
        /// Whether the game acts on a press of this chord where an action of this place works, if it
        /// sees the press (round 162): one of its reads there is on the chord's key now, and acts
        /// with what the chord holds. It can be asked in every frame, so it makes nothing on the way.
        /// </summary>
        internal static bool ActOn(KeyChord chord, KeyPlace place, KeyBindings bindings)
        {
            foreach (GameKeyRead read in All)
            {
                if (read.Place.LiesWithin(place) && read.ActsWith(chord.Modifiers) && read.KeyNow(bindings) == chord.Key)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The map's scene layer, which keeps the keyboard under the settlement menus: the
        /// camera, the party, the time and the quick save in MapScreen's ticks; the panel keys,
        /// which MapScreen.TickNavigationInput leaves while Shift or Ctrl is down; Left Alt for
        /// the parties' full names; the event log's keys; and Tab, which leaves a menu.
        /// </summary>
        private static IEnumerable<GameKeyRead> OnTheMap()
        {
            KeyPlace map = KeyPlace.Map;
            foreach (GameKeyId gameKey in new[]
            {
                GameKeyId.MapMoveUp, GameKeyId.MapMoveDown, GameKeyId.MapMoveLeft, GameKeyId.MapMoveRight,
                GameKeyId.PartyMoveUp, GameKeyId.PartyMoveDown, GameKeyId.PartyMoveLeft, GameKeyId.PartyMoveRight,
                GameKeyId.MapFastMove, GameKeyId.MapRotateLeft, GameKeyId.MapRotateRight,
                GameKeyId.TimeStop, GameKeyId.TimeNormal, GameKeyId.TimeFastForward, GameKeyId.TimeTogglePause, GameKeyId.QuickSave,
                GameKeyId.ShowIndicators, GameKeyId.InitiateAllChat, GameKeyId.InitiateTeamChat, GameKeyId.FinalizeChat, GameKeyId.Leave,
            })
            {
                yield return GameKeyRead.Of(map, gameKey);
            }

            foreach (GameKeyId panel in new[]
            {
                GameKeyId.InventoryWindow, GameKeyId.PartyWindow, GameKeyId.EncyclopediaWindow, GameKeyId.BannerWindow, GameKeyId.KingdomWindow,
                GameKeyId.QuestsWindow, GameKeyId.ClanWindow, GameKeyId.CharacterWindow, GameKeyId.FacegenWindow,
            })
            {
                yield return GameKeyRead.Of(map, panel, restsUnder: ShiftOrCtrl);
            }
        }

        /// <summary>
        /// A scene's layer: walking, the fight and the camera in MissionMainAgentController and
        /// MissionScreen, Tab to leave, Left Alt for the names, the equipment views, the cheer,
        /// the event log, the order panel's keys, and the panel keys of a campaign scene, of
        /// which Ctrl plus P opens nothing.
        /// </summary>
        private static IEnumerable<GameKeyRead> InAScene()
        {
            KeyPlace scene = KeyPlace.Scene;
            IEnumerable<GameKeyId> read = new[]
            {
                GameKeyId.Forward, GameKeyId.Backward, GameKeyId.StrafeLeft, GameKeyId.StrafeRight, GameKeyId.Leave, GameKeyId.ShowIndicators,
                GameKeyId.InitiateAllChat, GameKeyId.InitiateTeamChat, GameKeyId.FinalizeChat,
                GameKeyId.Interact, GameKeyId.Jump, GameKeyId.Crouch, GameKeyId.Kick, GameKeyId.ToggleWeaponMode,
            }
                .Concat(GameKeyId.EquipWeapon)
                .Concat(new[]
                {
                    GameKeyId.DropWeapon, GameKeyId.SheathWeapon, GameKeyId.Zoom, GameKeyId.ViewCharacter, GameKeyId.CameraToggle,
                    GameKeyId.CameraZoomIn, GameKeyId.CameraZoomOut, GameKeyId.ToggleWalkMode, GameKeyId.Cheer, GameKeyId.EquipmentSwitch,
                    GameKeyId.ViewOrders,
                })
                .Concat(GameKeyId.Orders)
                .Concat(GameKeyId.Hearers)
                .Concat(new[]
                {
                    GameKeyId.InventoryWindow, GameKeyId.QuestsWindow, GameKeyId.EncyclopediaWindow, GameKeyId.KingdomWindow,
                    GameKeyId.ClanWindow, GameKeyId.ManageFleetWindow, GameKeyId.CharacterWindow, GameKeyId.BannerWindow,
                });
            foreach (GameKeyId gameKey in read)
            {
                yield return GameKeyRead.Of(scene, gameKey);
            }

            yield return GameKeyRead.Of(scene, GameKeyId.PartyWindow, restsUnder: KeyModifiers.Ctrl);
        }

        /// <summary>GauntletCraftingScreen.OnFrameTick: Ctrl with C and V copies and pastes, and the tabs and Enter of the screens.</summary>
        private static IEnumerable<GameKeyRead> InTheSmithy()
        {
            KeyPlace smithy = KeyPlace.Smithy;
            return GameKeyRead.Of(smithy, GameHotKey.Copy, needs: KeyModifiers.Ctrl)
                .Concat(GameKeyRead.Of(smithy, GameHotKey.Paste, needs: KeyModifiers.Ctrl))
                .Concat(GameKeyRead.Of(smithy, GameHotKey.Confirm))
                .Concat(GameKeyRead.Of(smithy, GameHotKey.SwitchToPreviousTab))
                .Concat(GameKeyRead.Of(smithy, GameHotKey.SwitchToNextTab));
        }

        /// <summary>
        /// The game's panels, the inventory, the party, the encyclopedia and the others: Enter,
        /// the tabs, taking and giving all, and the panel keys, which close a panel or switch to
        /// another. Ctrl plus P opens the party from every other panel, since the map's bar asks
        /// for the key alone; only the party screen itself looks at Ctrl, and stays open
        /// (GauntletMapBarGlobalLayer and GauntletPartyScreen, v1.5.7).
        /// </summary>
        private static IEnumerable<GameKeyRead> OnTheScreens()
        {
            KeyPlace screens = KeyPlace.Screen;
            IEnumerable<GameKeyRead> hotKeys = GameKeyRead.Of(screens, GameHotKey.Confirm)
                .Concat(GameKeyRead.Of(screens, GameHotKey.SwitchToPreviousTab))
                .Concat(GameKeyRead.Of(screens, GameHotKey.SwitchToNextTab))
                .Concat(GameKeyRead.Of(screens, GameHotKey.TakeAll))
                .Concat(GameKeyRead.Of(screens, GameHotKey.GiveAll));
            foreach (GameKeyRead hotKey in hotKeys)
            {
                yield return hotKey;
            }

            foreach (GameKeyId panel in new[]
            {
                GameKeyId.CharacterWindow, GameKeyId.InventoryWindow, GameKeyId.EncyclopediaWindow, GameKeyId.KingdomWindow,
                GameKeyId.ClanWindow, GameKeyId.QuestsWindow, GameKeyId.PartyWindow,
            })
            {
                yield return GameKeyRead.Of(screens, panel);
            }
        }
    }

    /// <summary>
    /// One read of the game's (<see cref="GameKeyReads"/>): a game key, or a hot key on one of
    /// its keys; the place where the game reads it; and what the read looks at of Shift and
    /// Ctrl. Most look at neither: the game's keys take no notice of them.
    /// </summary>
    internal sealed class GameKeyRead
    {
        private readonly Key? _hotKeysKey;

        private GameKeyRead(KeyPlace place, GameKeyId? gameKey, GameHotKey? hotKey, Key? hotKeysKey, KeyModifiers needs, KeyModifiers restsUnder)
        {
            Place = place;
            GameKey = gameKey;
            HotKey = hotKey;
            _hotKeysKey = hotKeysKey;
            Needs = needs;
            RestsUnder = restsUnder;
        }

        /// <summary>The place whose layer the game reads it on.</summary>
        internal KeyPlace Place { get; }

        /// <summary>The game key it reads; none for a hot key.</summary>
        internal GameKeyId? GameKey { get; }

        /// <summary>The hot key it reads; none for a game key.</summary>
        internal GameHotKey? HotKey { get; }

        /// <summary>The game's own name of what it reads, such as "DropWeapon".</summary>
        internal string Name => GameKey?.Name ?? HotKey?.Name ?? string.Empty;

        /// <summary>What has to be held for the game to act, as Ctrl for the smithy's copy.</summary>
        internal KeyModifiers Needs { get; }

        /// <summary>What keeps the game from acting while it is held, as Shift or Ctrl for the map's panel keys.</summary>
        internal KeyModifiers RestsUnder { get; }

        /// <summary>A game key's read, on any key it has.</summary>
        internal static GameKeyRead Of(KeyPlace place, GameKeyId gameKey, KeyModifiers restsUnder = KeyModifiers.None) =>
            new GameKeyRead(place, gameKey, null, null, KeyModifiers.None, restsUnder);

        /// <summary>A hot key's reads, one for each of its keys.</summary>
        internal static IEnumerable<GameKeyRead> Of(KeyPlace place, GameHotKey hotKey, KeyModifiers needs = KeyModifiers.None) =>
            hotKey.Keys.Select(key => new GameKeyRead(place, null, hotKey, key, needs, KeyModifiers.None));

        /// <summary>The key the game reads now: a game key's as the game binds it at this question, none where it binds none; a hot key's as its code has it.</summary>
        internal Key? KeyNow(KeyBindings bindings) => GameKey is GameKeyId gameKey ? bindings.KeyOfTheGames(gameKey) : _hotKeysKey;

        /// <summary>Whether the game acts on a press of its key with this held.</summary>
        internal bool ActsWith(KeyModifiers held) => (held & Needs) == Needs && (held & RestsUnder) == KeyModifiers.None;

        /// <summary>
        /// Whether a key the mod takes here takes the game's press with it: the claim is met by
        /// what the game wants held, as the filter judges a press (KeyClaims). Ctrl plus G
        /// leaves the game its G; a plain G takes it, whatever is held.
        /// </summary>
        internal bool IsTakenBy(KeyChord claimed, KeyBindings bindings) => KeyNow(bindings) == claimed.Key && claimed.IsMetBy(Needs);

        /// <summary>For the log: "CombatHotKeyCategory DropWeapon in Scene".</summary>
        public override string ToString() => (GameKey?.Category ?? HotKey?.Category) + " " + Name + " in " + Place.Id;
    }
}

using System;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// A key of the game's as the game numbers it (round 153): its category and its number
    /// there, such as Drop Weapon, 22 among the keys of a fight. A player can give it another
    /// key in the game's options, so the key it has is read from the game, through
    /// <see cref="IGameKeyBindings"/>. The names and numbers are the game's own constants,
    /// baked in at compile time as the key codes in <see cref="Key"/> are: an update that
    /// renames one stops the build. Two are the same key where category and number are.
    /// </summary>
    public readonly struct GameKeyId : IEquatable<GameKeyId>
    {
        public GameKeyId(string category, int number, string name = "", Key? atStart = null)
        {
            Category = category;
            Number = number;
            Name = name;
            AtStart = atStart;
        }

        /// <summary>The game's name of the category, such as "CombatHotKeyCategory".</summary>
        public string Category { get; }

        /// <summary>The key's number, the same in every category; the game lists a category's keys by it.</summary>
        public int Number { get; }

        /// <summary>The game's own name of the key, such as "DropWeapon": its texts name the key by it.</summary>
        public string Name { get; }

        /// <summary>
        /// The key the game gives it until a player moves it, as its code registers it; none
        /// where the mod has no name for that key, as for Backslash, the key of Sheath Weapon.
        /// </summary>
        public Key? AtStart { get; }

        // Each key's name is the game's own, by nameof: the game names its keys as its constants.
        // The keys of a fight, read in a scene.
        internal static GameKeyId Interact => Combat(CombatHotKeyCategory.Action, nameof(CombatHotKeyCategory.Action), Key.F);

        internal static GameKeyId Jump => Combat(CombatHotKeyCategory.Jump, nameof(CombatHotKeyCategory.Jump), Key.Space);

        internal static GameKeyId Crouch => Combat(CombatHotKeyCategory.Crouch, nameof(CombatHotKeyCategory.Crouch), Key.Z);

        internal static GameKeyId Kick => Combat(CombatHotKeyCategory.Kick, nameof(CombatHotKeyCategory.Kick), Key.E);

        internal static GameKeyId ToggleWeaponMode => Combat(CombatHotKeyCategory.ToggleWeaponMode, nameof(CombatHotKeyCategory.ToggleWeaponMode), Key.X);

        /// <summary>The weapon slots, the numpad's 1 to 4.</summary>
        internal static GameKeyId[] EquipWeapon => new[]
        {
            Combat(CombatHotKeyCategory.EquipWeapon1, nameof(CombatHotKeyCategory.EquipWeapon1), Key.Numpad1),
            Combat(CombatHotKeyCategory.EquipWeapon2, nameof(CombatHotKeyCategory.EquipWeapon2), Key.Numpad2),
            Combat(CombatHotKeyCategory.EquipWeapon3, nameof(CombatHotKeyCategory.EquipWeapon3), Key.Numpad3),
            Combat(CombatHotKeyCategory.EquipWeapon4, nameof(CombatHotKeyCategory.EquipWeapon4), Key.Numpad4),
        };

        internal static GameKeyId DropWeapon => Combat(CombatHotKeyCategory.DropWeapon, nameof(CombatHotKeyCategory.DropWeapon), Key.G);

        internal static GameKeyId Zoom => Combat(CombatHotKeyCategory.Zoom, nameof(CombatHotKeyCategory.Zoom), Key.LeftShift);

        internal static GameKeyId SheathWeapon => Combat(CombatHotKeyCategory.SheathWeapon, nameof(CombatHotKeyCategory.SheathWeapon), null);

        internal static GameKeyId ViewCharacter => Combat(CombatHotKeyCategory.ViewCharacter, nameof(CombatHotKeyCategory.ViewCharacter), Key.Tilde);

        internal static GameKeyId CameraToggle => Combat(CombatHotKeyCategory.CameraToggle, nameof(CombatHotKeyCategory.CameraToggle), Key.R);

        internal static GameKeyId CameraZoomIn =>
            Combat(CombatHotKeyCategory.MissionScreenHotkeyCameraZoomIn, nameof(CombatHotKeyCategory.MissionScreenHotkeyCameraZoomIn), Key.NumpadPlus);

        internal static GameKeyId CameraZoomOut =>
            Combat(CombatHotKeyCategory.MissionScreenHotkeyCameraZoomOut, nameof(CombatHotKeyCategory.MissionScreenHotkeyCameraZoomOut), Key.NumpadMinus);

        internal static GameKeyId ToggleWalkMode => Combat(CombatHotKeyCategory.ToggleWalkMode, nameof(CombatHotKeyCategory.ToggleWalkMode), Key.CapsLock);

        internal static GameKeyId Cheer => Combat(CombatHotKeyCategory.Cheer, nameof(CombatHotKeyCategory.Cheer), Key.O);

        internal static GameKeyId EquipmentSwitch => Combat(CombatHotKeyCategory.EquipmentSwitch, nameof(CombatHotKeyCategory.EquipmentSwitch), Key.U);

        // The keys of every place: walking, leaving, and the names shown while Left Alt is held.
        internal static GameKeyId Forward => Generic(GenericGameKeyContext.Up, nameof(GenericGameKeyContext.Up), Key.W);

        internal static GameKeyId Backward => Generic(GenericGameKeyContext.Down, nameof(GenericGameKeyContext.Down), Key.S);

        internal static GameKeyId StrafeLeft => Generic(GenericGameKeyContext.Left, nameof(GenericGameKeyContext.Left), Key.A);

        internal static GameKeyId StrafeRight => Generic(GenericGameKeyContext.Right, nameof(GenericGameKeyContext.Right), Key.D);

        internal static GameKeyId Leave => Generic(GenericGameKeyContext.Leave, nameof(GenericGameKeyContext.Leave), Key.Tab);

        internal static GameKeyId ShowIndicators => Generic(GenericGameKeyContext.ShowIndicators, nameof(GenericGameKeyContext.ShowIndicators), Key.LeftAlt);

        // The event log's keys, on the map and in a scene.
        internal static GameKeyId InitiateAllChat => Chat(ChatLogHotKeyCategory.InitiateAllChat, nameof(ChatLogHotKeyCategory.InitiateAllChat), Key.T);

        internal static GameKeyId InitiateTeamChat => Chat(ChatLogHotKeyCategory.InitiateTeamChat, nameof(ChatLogHotKeyCategory.InitiateTeamChat), Key.Y);

        internal static GameKeyId FinalizeChat => Chat(ChatLogHotKeyCategory.FinalizeChat, nameof(ChatLogHotKeyCategory.FinalizeChat), Key.Enter);

        // The panel keys, on the map and in a campaign scene.
        internal static GameKeyId BannerWindow => Panel(GenericCampaignPanelsGameKeyCategory.BannerWindow, nameof(GenericCampaignPanelsGameKeyCategory.BannerWindow), Key.B);

        internal static GameKeyId CharacterWindow =>
            Panel(GenericCampaignPanelsGameKeyCategory.CharacterWindow, nameof(GenericCampaignPanelsGameKeyCategory.CharacterWindow), Key.C);

        internal static GameKeyId InventoryWindow =>
            Panel(GenericCampaignPanelsGameKeyCategory.InventoryWindow, nameof(GenericCampaignPanelsGameKeyCategory.InventoryWindow), Key.I);

        internal static GameKeyId EncyclopediaWindow =>
            Panel(GenericCampaignPanelsGameKeyCategory.EncyclopediaWindow, nameof(GenericCampaignPanelsGameKeyCategory.EncyclopediaWindow), Key.N);

        internal static GameKeyId KingdomWindow => Panel(GenericCampaignPanelsGameKeyCategory.KingdomWindow, nameof(GenericCampaignPanelsGameKeyCategory.KingdomWindow), Key.K);

        internal static GameKeyId ClanWindow => Panel(GenericCampaignPanelsGameKeyCategory.ClanWindow, nameof(GenericCampaignPanelsGameKeyCategory.ClanWindow), Key.L);

        internal static GameKeyId QuestsWindow => Panel(GenericCampaignPanelsGameKeyCategory.QuestsWindow, nameof(GenericCampaignPanelsGameKeyCategory.QuestsWindow), Key.J);

        internal static GameKeyId PartyWindow => Panel(GenericCampaignPanelsGameKeyCategory.PartyWindow, nameof(GenericCampaignPanelsGameKeyCategory.PartyWindow), Key.P);

        internal static GameKeyId FacegenWindow => Panel(GenericCampaignPanelsGameKeyCategory.FacegenWindow, nameof(GenericCampaignPanelsGameKeyCategory.FacegenWindow), Key.V);

        internal static GameKeyId ManageFleetWindow =>
            Panel(GenericCampaignPanelsGameKeyCategory.ManageFleetWindow, nameof(GenericCampaignPanelsGameKeyCategory.ManageFleetWindow), Key.U);

        // The campaign map's keys.
        internal static GameKeyId MapMoveUp => Map(MapHotKeyCategory.MapMoveUp, nameof(MapHotKeyCategory.MapMoveUp), Key.W);

        internal static GameKeyId MapMoveDown => Map(MapHotKeyCategory.MapMoveDown, nameof(MapHotKeyCategory.MapMoveDown), Key.S);

        internal static GameKeyId MapMoveLeft => Map(MapHotKeyCategory.MapMoveLeft, nameof(MapHotKeyCategory.MapMoveLeft), Key.A);

        internal static GameKeyId MapMoveRight => Map(MapHotKeyCategory.MapMoveRight, nameof(MapHotKeyCategory.MapMoveRight), Key.D);

        internal static GameKeyId PartyMoveUp => Map(MapHotKeyCategory.PartyMoveUp, nameof(MapHotKeyCategory.PartyMoveUp), Key.Up);

        internal static GameKeyId PartyMoveDown => Map(MapHotKeyCategory.PartyMoveDown, nameof(MapHotKeyCategory.PartyMoveDown), Key.Down);

        internal static GameKeyId PartyMoveLeft => Map(MapHotKeyCategory.PartyMoveLeft, nameof(MapHotKeyCategory.PartyMoveLeft), Key.Left);

        internal static GameKeyId PartyMoveRight => Map(MapHotKeyCategory.PartyMoveRight, nameof(MapHotKeyCategory.PartyMoveRight), Key.Right);

        internal static GameKeyId MapFastMove => Map(MapHotKeyCategory.MapFastMove, nameof(MapHotKeyCategory.MapFastMove), Key.LeftShift);

        internal static GameKeyId QuickSave => Map(MapHotKeyCategory.QuickSave, nameof(MapHotKeyCategory.QuickSave), Key.F5);

        internal static GameKeyId MapRotateLeft => Map(MapHotKeyCategory.MapRotateLeft, nameof(MapHotKeyCategory.MapRotateLeft), Key.Q);

        internal static GameKeyId MapRotateRight => Map(MapHotKeyCategory.MapRotateRight, nameof(MapHotKeyCategory.MapRotateRight), Key.E);

        internal static GameKeyId TimeStop => Map(MapHotKeyCategory.MapTimeStop, nameof(MapHotKeyCategory.MapTimeStop), Key.D1);

        internal static GameKeyId TimeNormal => Map(MapHotKeyCategory.MapTimeNormal, nameof(MapHotKeyCategory.MapTimeNormal), Key.D2);

        internal static GameKeyId TimeFastForward => Map(MapHotKeyCategory.MapTimeFastForward, nameof(MapHotKeyCategory.MapTimeFastForward), Key.D3);

        internal static GameKeyId TimeTogglePause => Map(MapHotKeyCategory.MapTimeTogglePause, nameof(MapHotKeyCategory.MapTimeTogglePause), Key.Space);

        // The keys of a battle's orders.
        internal static GameKeyId ViewOrders => Order(MissionOrderHotkeyCategory.ViewOrders, nameof(MissionOrderHotkeyCategory.ViewOrders), Key.BackSpace);

        /// <summary>The order keys, F1 to F8 and F9 to go back, in the game's order.</summary>
        internal static GameKeyId[] Orders => new[]
        {
            Order(MissionOrderHotkeyCategory.SelectOrder1, nameof(MissionOrderHotkeyCategory.SelectOrder1), Key.F1),
            Order(MissionOrderHotkeyCategory.SelectOrder2, nameof(MissionOrderHotkeyCategory.SelectOrder2), Key.F2),
            Order(MissionOrderHotkeyCategory.SelectOrder3, nameof(MissionOrderHotkeyCategory.SelectOrder3), Key.F3),
            Order(MissionOrderHotkeyCategory.SelectOrder4, nameof(MissionOrderHotkeyCategory.SelectOrder4), Key.F4),
            Order(MissionOrderHotkeyCategory.SelectOrder5, nameof(MissionOrderHotkeyCategory.SelectOrder5), Key.F5),
            Order(MissionOrderHotkeyCategory.SelectOrder6, nameof(MissionOrderHotkeyCategory.SelectOrder6), Key.F6),
            Order(MissionOrderHotkeyCategory.SelectOrder7, nameof(MissionOrderHotkeyCategory.SelectOrder7), Key.F7),
            Order(MissionOrderHotkeyCategory.SelectOrder8, nameof(MissionOrderHotkeyCategory.SelectOrder8), Key.F8),
            Order(MissionOrderHotkeyCategory.SelectOrderReturn, nameof(MissionOrderHotkeyCategory.SelectOrderReturn), Key.F9),
        };

        /// <summary>The keys that choose who hears an order: everyone on 0, then the groups on 1 to 8.</summary>
        internal static GameKeyId[] Hearers => new[]
        {
            Order(MissionOrderHotkeyCategory.EveryoneHear, nameof(MissionOrderHotkeyCategory.EveryoneHear), Key.D0),
            Order(MissionOrderHotkeyCategory.Group0Hear, nameof(MissionOrderHotkeyCategory.Group0Hear), Key.D1),
            Order(MissionOrderHotkeyCategory.Group1Hear, nameof(MissionOrderHotkeyCategory.Group1Hear), Key.D2),
            Order(MissionOrderHotkeyCategory.Group2Hear, nameof(MissionOrderHotkeyCategory.Group2Hear), Key.D3),
            Order(MissionOrderHotkeyCategory.Group3Hear, nameof(MissionOrderHotkeyCategory.Group3Hear), Key.D4),
            Order(MissionOrderHotkeyCategory.Group4Hear, nameof(MissionOrderHotkeyCategory.Group4Hear), Key.D5),
            Order(MissionOrderHotkeyCategory.Group5Hear, nameof(MissionOrderHotkeyCategory.Group5Hear), Key.D6),
            Order(MissionOrderHotkeyCategory.Group6Hear, nameof(MissionOrderHotkeyCategory.Group6Hear), Key.D7),
            Order(MissionOrderHotkeyCategory.Group7Hear, nameof(MissionOrderHotkeyCategory.Group7Hear), Key.D8),
        };

        public static bool operator ==(GameKeyId left, GameKeyId right) => left.Equals(right);

        public static bool operator !=(GameKeyId left, GameKeyId right) => !left.Equals(right);

        public bool Equals(GameKeyId other) => Number == other.Number && string.Equals(Category, other.Category, StringComparison.Ordinal);

        public override bool Equals(object? obj) => obj is GameKeyId other && Equals(other);

        public override int GetHashCode() => unchecked((StringComparer.Ordinal.GetHashCode(Category ?? string.Empty) * 397) ^ Number);

        /// <summary>For the log: "CombatHotKeyCategory 22".</summary>
        public override string ToString() => Category + " " + Number;

        private static GameKeyId Combat(int number, string name, Key? atStart) => new GameKeyId(CombatHotKeyCategory.CategoryId, number, name, atStart);

        private static GameKeyId Generic(int number, string name, Key? atStart) => new GameKeyId(GenericGameKeyContext.CategoryId, number, name, atStart);

        private static GameKeyId Chat(int number, string name, Key? atStart) => new GameKeyId(ChatLogHotKeyCategory.CategoryId, number, name, atStart);

        private static GameKeyId Panel(int number, string name, Key? atStart) => new GameKeyId(GenericCampaignPanelsGameKeyCategory.CategoryId, number, name, atStart);

        private static GameKeyId Order(int number, string name, Key? atStart) => new GameKeyId(MissionOrderHotkeyCategory.CategoryId, number, name, atStart);

        private static GameKeyId Map(int number, string name, Key? atStart) => new GameKeyId(MapHotKeyCategory.CategoryId, number, name, atStart);
    }
}

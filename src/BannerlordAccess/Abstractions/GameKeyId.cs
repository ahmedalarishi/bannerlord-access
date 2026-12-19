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
    /// renames one stops the build.
    /// </summary>
    public readonly struct GameKeyId : IEquatable<GameKeyId>
    {
        public GameKeyId(string category, int number)
        {
            Category = category;
            Number = number;
        }

        /// <summary>The game's name of the category, such as "CombatHotKeyCategory".</summary>
        public string Category { get; }

        /// <summary>The key's number, the same in every category; the game lists a category's keys by it.</summary>
        public int Number { get; }

        // The keys of the game's that the mod reads to say what came of them.
        internal static GameKeyId Interact => Combat(CombatHotKeyCategory.Action);

        internal static GameKeyId Crouch => Combat(CombatHotKeyCategory.Crouch);

        internal static GameKeyId ToggleWeaponMode => Combat(CombatHotKeyCategory.ToggleWeaponMode);

        internal static GameKeyId DropWeapon => Combat(CombatHotKeyCategory.DropWeapon);

        internal static GameKeyId CameraToggle => Combat(CombatHotKeyCategory.CameraToggle);

        internal static GameKeyId ToggleWalkMode => Combat(CombatHotKeyCategory.ToggleWalkMode);

        internal static GameKeyId EquipmentSwitch => Combat(CombatHotKeyCategory.EquipmentSwitch);

        internal static GameKeyId Forward => new GameKeyId(GenericGameKeyContext.CategoryId, GenericGameKeyContext.Up);

        internal static GameKeyId Backward => new GameKeyId(GenericGameKeyContext.CategoryId, GenericGameKeyContext.Down);

        internal static GameKeyId StrafeLeft => new GameKeyId(GenericGameKeyContext.CategoryId, GenericGameKeyContext.Left);

        internal static GameKeyId StrafeRight => new GameKeyId(GenericGameKeyContext.CategoryId, GenericGameKeyContext.Right);

        internal static GameKeyId ViewOrders => Order(MissionOrderHotkeyCategory.ViewOrders);

        internal static GameKeyId TimeStop => Map(MapHotKeyCategory.MapTimeStop);

        internal static GameKeyId TimeNormal => Map(MapHotKeyCategory.MapTimeNormal);

        internal static GameKeyId TimeFastForward => Map(MapHotKeyCategory.MapTimeFastForward);

        internal static GameKeyId TimeTogglePause => Map(MapHotKeyCategory.MapTimeTogglePause);

        /// <summary>The order keys, F1 to F8 and F9 to go back, in the game's order.</summary>
        internal static GameKeyId[] Orders => new[]
        {
            Order(MissionOrderHotkeyCategory.SelectOrder1), Order(MissionOrderHotkeyCategory.SelectOrder2),
            Order(MissionOrderHotkeyCategory.SelectOrder3), Order(MissionOrderHotkeyCategory.SelectOrder4),
            Order(MissionOrderHotkeyCategory.SelectOrder5), Order(MissionOrderHotkeyCategory.SelectOrder6),
            Order(MissionOrderHotkeyCategory.SelectOrder7), Order(MissionOrderHotkeyCategory.SelectOrder8),
            Order(MissionOrderHotkeyCategory.SelectOrderReturn),
        };

        public static bool operator ==(GameKeyId left, GameKeyId right) => left.Equals(right);

        public static bool operator !=(GameKeyId left, GameKeyId right) => !left.Equals(right);

        public bool Equals(GameKeyId other) => Number == other.Number && string.Equals(Category, other.Category, StringComparison.Ordinal);

        public override bool Equals(object? obj) => obj is GameKeyId other && Equals(other);

        public override int GetHashCode() => unchecked((StringComparer.Ordinal.GetHashCode(Category ?? string.Empty) * 397) ^ Number);

        /// <summary>For the log: "CombatHotKeyCategory 22".</summary>
        public override string ToString() => Category + " " + Number;

        private static GameKeyId Combat(int number) => new GameKeyId(CombatHotKeyCategory.CategoryId, number);

        private static GameKeyId Order(int number) => new GameKeyId(MissionOrderHotkeyCategory.CategoryId, number);

        private static GameKeyId Map(int number) => new GameKeyId(MapHotKeyCategory.CategoryId, number);
    }
}

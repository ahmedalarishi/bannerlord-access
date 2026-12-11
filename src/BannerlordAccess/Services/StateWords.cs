namespace BannerlordAccess.Services
{
    /// <summary>
    /// Words of the mod's own for a state that a screen shows by its look alone (round 139,
    /// the translation's fifth family). A perk's state on the character sheet, beside
    /// "locked" from ShortWords: "ready to choose", "active", "not chosen" and "choose the
    /// earlier perk first". What Space did to a share's lock in the order of battle, with
    /// what the lock means: "Locked. It keeps its value while other shares move." and
    /// "Unlocked.". And why a troop of a crew cannot be changed, such as the player at a
    /// hideout: "locked, cannot be changed". Each is a text of the mod's own, said in the
    /// language of the game's texts where a translation has it, and in English everywhere
    /// else.
    /// </summary>
    internal static class StateWords
    {
        internal static readonly ModText PerkReadyToChooseText = new ModText("BannerlordAccess.Perk.ReadyToChoose", "ready to choose");

        internal static readonly ModText PerkActiveText = new ModText("BannerlordAccess.Perk.Active", "active");

        internal static readonly ModText PerkNotChosenText = new ModText("BannerlordAccess.Perk.NotChosen", "not chosen");

        internal static readonly ModText PerkEarlierPerkFirstText = new ModText("BannerlordAccess.Perk.EarlierPerkFirst", "choose the earlier perk first");

        internal static readonly ModText ShareLockedText = new ModText("BannerlordAccess.Share.Locked", "Locked. It keeps its value while other shares move.");

        internal static readonly ModText ShareUnlockedText = new ModText("BannerlordAccess.Share.Unlocked", "Unlocked.");

        internal static readonly ModText TroopLockedText = new ModText("BannerlordAccess.Troop.Locked", "locked, cannot be changed");

        /// <summary>A perk the hero has earned and can choose now.</summary>
        public static string PerkReadyToChoose() => Words.Say(PerkReadyToChooseText);

        /// <summary>A perk the hero has chosen.</summary>
        public static string PerkActive() => Words.Say(PerkActiveText);

        /// <summary>A perk whose other choice of the same level the hero took.</summary>
        public static string PerkNotChosen() => Words.Say(PerkNotChosenText);

        /// <summary>A perk the hero has earned, behind a choice of an earlier level not made yet.</summary>
        public static string PerkEarlierPerkFirst() => Words.Say(PerkEarlierPerkFirstText);

        /// <summary>What Space did to a share's lock: locked, with what that means, or unlocked.</summary>
        public static string ShareLockedOrUnlocked(bool locked) => Words.Say(locked ? ShareLockedText : ShareUnlockedText);

        /// <summary>Why a troop of a crew cannot be changed: the game locks it there.</summary>
        public static string TroopLocked() => Words.Say(TroopLockedText);
    }
}

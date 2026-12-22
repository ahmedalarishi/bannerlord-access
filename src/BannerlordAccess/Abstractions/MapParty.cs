namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The types of parties a player tells apart on the campaign map (round 158). Each has a row of
    /// its own on the options screen, for whether the mod says that one comes into sight.
    /// </summary>
    public enum PartyType
    {
        /// <summary>At war with the player, bandits included. An enemy is of no other type, so an enemy's caravan is an enemy.</summary>
        Enemy,

        /// <summary>A lord's party. The one that leads an army stands for the army.</summary>
        LordOrArmy,

        Caravan,

        /// <summary>Villagers on their way to a town or back.</summary>
        Villagers,

        /// <summary>Whatever is left, such as a town's patrol or a quest's party.</summary>
        Other,
    }

    /// <summary>A party on the campaign map, as the lines about parties in sight need it (round 158).</summary>
    public readonly struct MapParty
    {
        public MapParty(string name, PartyType type, bool isInAnArmy)
        {
            Name = name;
            Type = type;
            IsInAnArmy = isInAnArmy;
        }

        /// <summary>The name on its plate, as the brackets say it: an army's for the party that leads one.</summary>
        public string Name { get; }

        public PartyType Type { get; }

        /// <summary>It has joined an army and has no plate of its own: the party that leads the army stands for it.</summary>
        public bool IsInAnArmy { get; }

        /// <summary>A party is of one type only, and an enemy is an enemy before all else.</summary>
        public static PartyType TypeOf(bool isEnemy, bool isLords, bool isCaravan, bool isVillagers) =>
            isEnemy ? PartyType.Enemy
            : isLords ? PartyType.LordOrArmy
            : isCaravan ? PartyType.Caravan
            : isVillagers ? PartyType.Villagers
            : PartyType.Other;
    }
}

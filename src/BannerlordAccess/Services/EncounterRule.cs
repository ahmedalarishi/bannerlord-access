namespace BannerlordAccess.Services
{
    /// <summary>
    /// When an order on the campaign map ends the moment it is given (round 121, from the
    /// field: at a town's gate with time paused, G opened the town's menu by itself).
    ///
    /// What the game does (v1.5.7, decompiled): every move order raises
    /// MobilePartyAi.DefaultBehaviorNeedsUpdate, and the map's next frame answers it for the
    /// player's party (Campaign.RealTick, MobilePartyAi.CheckPartyNeedsUpdate), whether time
    /// runs or not. EncounterManager.HandleEncounterForMobileParty then starts the encounter
    /// when IInteractablePoint.CanPartyInteract says that the target is in reach. A settlement
    /// asks nothing more. A party is left alone in three cases: the player does not see it
    /// (MobilePartyAi.TickInternal drops the order), it is inside a settlement, or it is
    /// itself engaging the player (MobileParty.OnPartyInteraction). That last one comes to the
    /// player by itself, as soon as time runs.
    /// </summary>
    public static class EncounterRule
    {
        /// <summary>The last three are about a party; for a settlement none of them holds.</summary>
        public static bool StartsAtOnce(bool inReach, bool hidden, bool insideSettlement, bool engagesPlayer)
        {
            return inReach && !hidden && !insideSettlement && !engagesPlayer;
        }

        /// <summary>
        /// Whether the player's party is at a settlement, without an order (round 160): inside it, in
        /// the siege camp before it, or within the reach that <see cref="StartsAtOnce"/> is about. The
        /// game keeps no name for the last: a party that has left a town is inside none
        /// (LeaveSettlementAction), and yet it stands at the gate until it moves. Where the travel
        /// key says "Already there.", this is true.
        /// </summary>
        /// <param name="distanceToTheWayIn">From the party to the gate, or to the port for a party at sea. Null where it cannot go in from where it is.</param>
        /// <param name="reach">The distance under which the game starts this settlement's encounter.</param>
        public static bool IsAtSettlement(bool inside, bool besieging, float? distanceToTheWayIn, float reach)
        {
            return inside || besieging || distanceToTheWayIn < reach;
        }
    }
}

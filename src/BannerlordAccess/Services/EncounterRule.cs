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
    }
}

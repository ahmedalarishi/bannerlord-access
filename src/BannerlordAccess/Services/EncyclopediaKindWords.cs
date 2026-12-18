namespace BannerlordAccess.Services
{
    /// <summary>
    /// What an encyclopedia search result is, in the words the mod names the encyclopedia's pages
    /// by: "Encyclopedia, troop" (round 150). The game gives each result the prefix its object
    /// manager registers for the result's kind (EncyclopediaPage.GetIdentifier, decompile-verified
    /// v1.5.7): "Hero", "Faction" for a clan, "Kingdom", "Settlement", "NPCCharacter" for a troop,
    /// "Concept" for an article, "ShipHull". Those are names in its code, never shown on its
    /// screen, and the owner's log had "NPCCharacter" 12 times. A kind without a word says nothing.
    /// </summary>
    internal static class EncyclopediaKindWords
    {
        internal static string? Of(string typeName)
        {
            switch (typeName)
            {
                case "Hero": return "hero";
                case "Faction": return "clan";
                case "Kingdom": return "kingdom";
                case "Settlement": return "settlement";
                case "NPCCharacter": return "troop";
                case "Concept": return "article";
                case "ShipHull": return "ship";
                default: return null;
            }
        }
    }
}

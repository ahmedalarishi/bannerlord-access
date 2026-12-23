using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a portrait of the panels beside a menu shows by a color or a picture alone, besides a
    /// quest's (GameMenuPartyItem.xml, v1.5.7). The name is red where the faction is at war with the
    /// player's, and that is said with the map's word (round 165, the owner's choice). It is green
    /// for the player's own faction, which is not said. The bars of a dungeon stand in the upper
    /// corner of somebody who is held there, and below is a feud between their clan and the player's
    /// (round 164). There is no word beside the two, so the game's own from elsewhere are said: its
    /// state of a prisoner (CampaignUIHelper.GetHeroBehaviorText), and the encyclopedia's filter for
    /// the clans with such a feud (DefaultEncyclopediaClanPage, both read from the game's code,
    /// v1.5.7). Pure.
    /// </summary>
    internal static class PortraitWords
    {
        private static readonly GameText Prisoner = new GameText("tYz4D8Or", "Prisoner");
        private static readonly GameText BloodFeud = new GameText("b8TV0bRy", "Has Blood Feud");

        internal static IEnumerable<string> Marks(bool isHostile, bool isPrisoner, bool hasBloodFeud)
        {
            if (isHostile)
            {
                yield return MapPlateComposer.AtWarWithYou;
            }

            if (isPrisoner)
            {
                yield return Words.Say(Prisoner);
            }

            if (hasBloodFeud)
            {
                yield return Words.Say(BloodFeud);
            }
        }
    }
}

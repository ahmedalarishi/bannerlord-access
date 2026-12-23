using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a portrait of the panels beside a menu shows by a picture alone, besides a quest's
    /// (GameMenuPartyItem.xml, v1.5.7): the bars of a dungeon in its upper corner on somebody who
    /// is held there, and below a feud between their clan and the player's (round 164). There is no
    /// word beside them, so the game's own from elsewhere are said: its state of a prisoner
    /// (CampaignUIHelper.GetHeroBehaviorText), and the encyclopedia's filter for the clans with such
    /// a feud (DefaultEncyclopediaClanPage, both read from the game's code, v1.5.7). Pure.
    /// </summary>
    internal static class PortraitWords
    {
        private static readonly GameText Prisoner = new GameText("tYz4D8Or", "Prisoner");
        private static readonly GameText BloodFeud = new GameText("b8TV0bRy", "Has Blood Feud");

        internal static IEnumerable<string> Marks(bool isPrisoner, bool hasBloodFeud)
        {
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

using System;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The game's text dialog that asks for a name (round 150): a finished weapon's in the
    /// smithy (round 139), and the hero's and the clan's in character creation. The game's side
    /// shows it with the game's own rule for that kind of name, which keeps Done grey and gives
    /// the reason; the tests answer it.
    /// </summary>
    public interface INameDialog
    {
        /// <summary>
        /// Asks for a name in the game's text dialog, under a title, with a text already in the
        /// box, and hands the answer on. The title is a text of the game's, with or without its
        /// id. Escape hands nothing on.
        /// </summary>
        void Ask(NameKind kind, string title, string startsWith, Action<string> named);
    }

    /// <summary>Which of the game's rules a name is held to, read from the game's code, v1.5.7.</summary>
    public enum NameKind
    {
        /// <summary>A weapon's (CampaignUIHelper.IsStringApplicableForItemName).</summary>
        Item,

        /// <summary>A hero's (CampaignUIHelper.IsStringApplicableForHeroName).</summary>
        Hero,

        /// <summary>A clan's (FactionHelper.IsClanNameApplicable).</summary>
        Clan,
    }
}

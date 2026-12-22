using System;

namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The game's text dialog that asks for a name (round 150): a finished weapon's in the
    /// smithy (round 139), and the hero's and the clan's in character creation. It asks for an
    /// amount too: a barter's gold (round 158). The game's side shows it with the game's own
    /// rule for that kind of name, or the mod's for an amount, which keeps Done grey and gives
    /// the reason; the tests answer it.
    /// </summary>
    public interface INameDialog
    {
        /// <summary>
        /// Asks for a name or an amount in the game's text dialog, under a title, with a text
        /// already in the box, and hands the answer on. The title is a text of the game's, with
        /// or without its id, or a row of the mod's. Escape hands nothing on.
        /// </summary>
        void Ask(NameKind kind, string title, string startsWith, Action<string> named);
    }

    /// <summary>Which rule the answer is held to: for a name one of the game's, read from its code, v1.5.7.</summary>
    public enum NameKind
    {
        /// <summary>A weapon's (CampaignUIHelper.IsStringApplicableForItemName).</summary>
        Item,

        /// <summary>A hero's (CampaignUIHelper.IsStringApplicableForHeroName).</summary>
        Hero,

        /// <summary>A clan's (FactionHelper.IsClanNameApplicable).</summary>
        Clan,

        /// <summary>An amount: digits alone, which is the mod's own rule (<see cref="Services.TypedAmount"/>).</summary>
        Amount,
    }
}

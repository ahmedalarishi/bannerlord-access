namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// Where the player is, as the key tables need it: the campaign map (travel and
    /// status keys) and character creation (status keys only, the hero exists there).
    /// The game adapter reads the screen and state managers; tests set the flags.
    /// </summary>
    public interface IGameLocation
    {
        bool IsOnCampaignMap { get; }

        bool IsInCharacterCreation { get; }

        /// <summary>The game's main menu: the one place where the keyboard belongs to nobody else (the hearing quiz, round 106).</summary>
        bool IsAtMainMenu { get; }
    }
}

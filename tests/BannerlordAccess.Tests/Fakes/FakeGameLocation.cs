using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>Where the player is, set by the test.</summary>
    public sealed class FakeGameLocation : IGameLocation
    {
        public bool IsOnCampaignMap { get; set; }

        public bool IsInCharacterCreation { get; set; }

        public bool IsAtMainMenu { get; set; }

        public bool IsInScene { get; set; }
    }
}

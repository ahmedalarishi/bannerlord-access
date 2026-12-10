using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>The campaign's status lines as the tests set them: the date, the resources, the place and the character.</summary>
    public sealed class FakeCampaignStatus : ICampaignStatusProvider
    {
        public string? Resources { get; set; } = "Gold 1200. Influence 15. Party 34 of 40. Morale 67";

        public bool IsCampaignActive => true;

        public string? ReadDateAndTime() => "Day 12 of Summer, year 1084. Paused.";

        public string? ReadResources() => Resources;

        public string? ReadLocation() => "At Pravend.";

        public string? ReadCharacterStats() => "Aldric, level 5.";
    }
}

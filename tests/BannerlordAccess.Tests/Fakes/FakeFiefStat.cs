namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A fief's stat with its daily change, as the fief panels of the clan screen and the kingdom
    /// screen show it through one template: "Loyalty: 54 (-1)". Shared by both screens' tests.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.SelectableFiefItemPropertyVM")]
    internal sealed class FakeFiefStat
    {
        public string Name { get; set; } = string.Empty;

        public string Value { get; set; } = string.Empty;

        public int ChangeAmount { get; set; }

        /// <summary>The game's: a town's loyalty below the line where rebellion starts.</summary>
        public bool IsWarning { get; set; }

        /// <summary>What the mouse shows over the number: what makes it up.</summary>
        public FakeBasicTooltip Hint { get; set; } = new FakeBasicTooltip();
    }
}

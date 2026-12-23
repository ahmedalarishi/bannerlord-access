namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A town, a castle or a village as the game keeps it behind a picture on a screen: what its
    /// tooltip is about, and the link to its page. Shared by the kingdom screen's tests and the
    /// election's.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.Settlements.Settlement")]
    internal sealed class FakePlace
    {
        private readonly string _name;

        public FakePlace(string name)
        {
            _name = "The settlement " + name;
            EncyclopediaLink = "Page of " + name;
        }

        public string EncyclopediaLink { get; }

        public override string ToString() => _name;
    }

    /// <summary>A village's own record, with the settlement inside that the game's tooltip is about.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Settlements.Village")]
    internal sealed class FakeVillage
    {
        public FakeVillage(string name)
        {
            Settlement = new FakePlace(name);
        }

        public FakePlace Settlement { get; }
    }
}

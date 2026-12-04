namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A hero as a screen shows one: a portrait with the hero's name. Shared by the clan and
    /// kingdom screens' tests.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.HeroVM")]
    public sealed class FakeHeroVM
    {
        public FakeHeroVM()
        {
        }

        public FakeHeroVM(string name)
        {
            NameText = name;
        }

        public string NameText { get; set; } = string.Empty;
    }
}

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
            Hero = new FakeHeroOfAClan(name, clan: string.Empty);
        }

        /// <summary>A new portrait of the person on another, as the game makes one when it fills a list again.</summary>
        public FakeHeroVM(FakeHeroVM before)
        {
            NameText = before.NameText;
            Hero = before.Hero;
        }

        /// <summary>The person behind the portrait: whose tooltip the game shows over it, and whose page a click opens. None for an empty portrait.</summary>
        internal FakeHeroOfAClan? Hero { get; }

        public string NameText { get; set; } = string.Empty;
    }
}

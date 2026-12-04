namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>A person in a scene, as the game's Agent: the name it goes by. The board game reads its opponent's.</summary>
    [StandsFor("TaleWorlds.MountAndBlade.Agent")]
    public sealed class FakeAgent
    {
        public FakeAgent(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }
}

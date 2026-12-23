using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The tests that put another keyboard in use run alone, after all the others (round 164). The
    /// keyboard's layout is one for the whole mod, and every other test hears the names of a US
    /// keyboard: a class that set a German one beside them would change what they hear.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class PlayersKeyboardCollection
    {
        public const string Name = "the player's keyboard";
    }
}

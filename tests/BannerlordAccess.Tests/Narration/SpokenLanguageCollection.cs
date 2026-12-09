using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The tests that set the language the mod speaks in run alone, after all the others
    /// (round 129). The language is one for the whole mod, as in the game, and every other
    /// test hears the mod's English: a class that set German beside them would change what
    /// they hear.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class SpokenLanguageCollection
    {
        public const string Name = "spoken language";
    }
}

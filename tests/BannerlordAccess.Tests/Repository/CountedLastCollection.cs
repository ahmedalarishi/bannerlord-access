using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The tests that look at what the whole run has done run after the classes that run side by
    /// side, and beside no other (round 171). ToolsFirst puts them behind the others that run alone.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class CountedLastCollection
    {
        public const string Name = "counted last";
    }
}

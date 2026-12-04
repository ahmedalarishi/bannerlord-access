using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The tests that time something by the clock run alone, after all the others (round 116).
    /// The suite runs its classes side by side, and the clock counts the time a test waits
    /// for the processor as well: a cost measured among the others read up to four times what
    /// it reads alone, and failed a bound that leaves room for two and a half.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class TimedAloneCollection
    {
        public const string Name = "timed alone";
    }
}

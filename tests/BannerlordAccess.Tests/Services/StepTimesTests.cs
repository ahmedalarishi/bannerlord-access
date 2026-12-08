using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What each step of a piece of work took (round 124): the time since the step before,
    /// from the readings of one stopwatch, in the words the log gets.
    /// </summary>
    public class StepTimesTests
    {
        [Fact]
        public void Each_step_is_the_time_since_the_step_before()
        {
            var steps = new StepTimes();

            steps.Done("finding it", 5);
            steps.Done("loading it", 12);
            steps.Done("opening it", 4212);

            Assert.Equal("5 ms finding it, 7 ms loading it, 4200 ms opening it", steps.Describe());
        }

        [Fact]
        public void A_step_that_took_no_time_is_named_with_its_zero()
        {
            var steps = new StepTimes();

            steps.Done("waiting", 0);
            steps.Done("writing", 3);
            steps.Done("closing", 3);

            Assert.Equal("0 ms waiting, 3 ms writing, 0 ms closing", steps.Describe());
        }

        [Fact]
        public void No_step_gives_no_words()
        {
            Assert.Equal("", new StepTimes().Describe());
        }
    }
}

using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Round 87, log-proven: the F press that stood the player up was seen a few
    /// milliseconds later by the mod's own sit path and put them straight back on the
    /// chair. The grace notes the game's release moment and blocks the mod's F paths
    /// for a short while after it.
    /// </summary>
    public class StandUpGraceTests
    {
        [Fact]
        public void NothingNotedBlocksNothing()
        {
            Assert.False(new StandUpGrace().Blocks(10f));
        }

        [Fact]
        public void BlocksRightAfterARelease_AndFreesOnceTheGraceHasPassed()
        {
            var grace = new StandUpGrace();
            grace.Note(10f);

            Assert.True(grace.Blocks(10f));
            Assert.True(grace.Blocks(10.003f));
            Assert.True(grace.Blocks(10f + StandUpGrace.Seconds - 0.01f));
            Assert.False(grace.Blocks(10f + StandUpGrace.Seconds));
        }

        [Fact]
        public void AClockBelowTheNoteIsNotBlocked_AndResetForgets()
        {
            var grace = new StandUpGrace();
            grace.Note(10f);
            Assert.False(grace.Blocks(3f));

            grace.Note(20f);
            grace.Reset();
            Assert.False(grace.Blocks(20f));
        }
    }
}

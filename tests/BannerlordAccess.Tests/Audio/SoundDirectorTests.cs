using System;
using BannerlordAccess.Audio;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The director (round 111, step 3 of the sound engine): who is heard when more than
    /// one of the mod's sound systems has something to say. Its rules, as the plan asks
    /// for them written down:
    ///  1. One stage. A system sounds only while nothing of a higher rank holds it.
    ///  2. The ranks: a warning, before what the player has just asked for, before
    ///     standing guidance.
    ///  3. A system takes the stage for a stated time, and the hold ends by itself when
    ///     that time is over: a system that fails or forgets cannot silence the rest for
    ///     good.
    ///  4. A lower rank never takes the stage from a higher one.
    ///  5. Whoever is silenced comes back by itself the moment the stage is free.
    ///  6. A system that shares the stage by the player's choice takes no hold: it only
    ///     asks whether it may sound (the sweep's tests have that).
    /// </summary>
    public class SoundDirectorTests
    {
        private readonly FakeClock _clock = new FakeClock();
        private readonly SoundDirector _director;

        public SoundDirectorTests()
        {
            _director = new SoundDirector(_clock);
        }

        private static TimeSpan Seconds(double seconds) => TimeSpan.FromSeconds(seconds);

        [Fact]
        public void WithNobodyOnTheStage_EveryRankMaySound()
        {
            Assert.True(_director.MaySound(SoundRank.Guidance));
            Assert.True(_director.MaySound(SoundRank.Asked));
            Assert.True(_director.MaySound(SoundRank.Warning));
        }

        [Fact]
        public void WhatThePlayerAskedFor_SilencesStandingGuidance_AndNothingElse()
        {
            Assert.True(_director.Take(SoundRank.Asked, Seconds(2)));

            Assert.False(_director.MaySound(SoundRank.Guidance));
            Assert.True(_director.MaySound(SoundRank.Asked));
            Assert.True(_director.MaySound(SoundRank.Warning));
        }

        [Fact]
        public void AWarning_SilencesEverythingBelowIt()
        {
            Assert.True(_director.Take(SoundRank.Warning, Seconds(1)));

            Assert.False(_director.MaySound(SoundRank.Guidance));
            Assert.False(_director.MaySound(SoundRank.Asked));
            Assert.True(_director.MaySound(SoundRank.Warning));
        }

        [Fact]
        public void AHoldEndsByItself_WhenItsTimeIsOver()
        {
            _director.Take(SoundRank.Asked, Seconds(2));

            _clock.Advance(Seconds(1.9));
            Assert.False(_director.MaySound(SoundRank.Guidance));

            _clock.Advance(Seconds(0.2));
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void GivenBackEarly_TheStageIsFreeAtOnce()
        {
            _director.Take(SoundRank.Asked, Seconds(5));

            _director.Release(SoundRank.Asked);

            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void ALowerRankDoesNotGetTheStage_WhileAHigherOneHoldsIt()
        {
            _director.Take(SoundRank.Warning, Seconds(1));

            Assert.False(_director.Take(SoundRank.Asked, Seconds(10)));

            // Nothing was taken: once the warning is over, guidance is free as well.
            _clock.Advance(Seconds(1.1));
            Assert.True(_director.MaySound(SoundRank.Asked));
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void AHigherRankTakesTheStageFromALowerOne_AndTheLowerOnesHoldCountsAgainAfterwards()
        {
            _director.Take(SoundRank.Asked, Seconds(3));

            Assert.True(_director.Take(SoundRank.Warning, Seconds(1)));
            Assert.False(_director.MaySound(SoundRank.Asked));

            _clock.Advance(Seconds(1.1));
            Assert.True(_director.MaySound(SoundRank.Asked));        // the warning is over
            Assert.False(_director.MaySound(SoundRank.Guidance));    // what was asked for still has two seconds
        }

        [Fact]
        public void TakingAgain_SetsTheHoldToTheNewTime_LongerOrShorter()
        {
            _director.Take(SoundRank.Asked, Seconds(1));
            _director.Take(SoundRank.Asked, Seconds(3));
            _clock.Advance(Seconds(2));
            Assert.False(_director.MaySound(SoundRank.Guidance));

            _director.Take(SoundRank.Asked, Seconds(0.5));
            _clock.Advance(Seconds(0.6));
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void AHoldOfNoTime_IsNoHold(double seconds)
        {
            Assert.True(_director.Take(SoundRank.Asked, Seconds(seconds)));

            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void GivingBackWhatWasNotTaken_ChangesNothing()
        {
            _director.Take(SoundRank.Warning, Seconds(1));

            _director.Release(SoundRank.Asked);

            Assert.False(_director.MaySound(SoundRank.Asked));
        }

        [Fact]
        public void TheHolderIsTheHighestRankWithALiveHold()
        {
            Assert.Null(_director.Holder);

            _director.Take(SoundRank.Asked, Seconds(3));
            Assert.Equal(SoundRank.Asked, _director.Holder);

            _director.Take(SoundRank.Warning, Seconds(1));
            Assert.Equal(SoundRank.Warning, _director.Holder);

            _clock.Advance(Seconds(1.5));
            Assert.Equal(SoundRank.Asked, _director.Holder);

            _clock.Advance(Seconds(2));
            Assert.Null(_director.Holder);
        }
    }
}

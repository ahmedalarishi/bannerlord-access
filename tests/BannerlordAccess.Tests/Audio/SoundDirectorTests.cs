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
    ///  6. A system that shares the stage with guidance, by the player's choice, says so
    ///     with its hold: guidance goes on, and whatever else is below it rests.
    ///  7. A budget of voices: a system that plays more than one sound at a time asks
    ///     for a voice for each sound, and is refused while the budget is full.
    ///  8. A hold silences what is to come, never a sound that has begun. So a system
    ///     that takes the stage may ask when the last voice of what it silences ends.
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
            Assert.True(_director.MaySound(SoundRank.Surroundings));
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

        [Fact]
        public void WhatSoundsAroundThePlayerByItself_IsTheLowestRank_AndRestsUnderEveryHold()
        {
            foreach (SoundRank holder in new[] { SoundRank.Guidance, SoundRank.Asked, SoundRank.Warning })
            {
                Assert.True(_director.Take(holder, Seconds(1)));
                Assert.False(_director.MaySound(SoundRank.Surroundings), $"it sounded under a hold of {holder}");
                _director.Release(holder);
                Assert.True(_director.MaySound(SoundRank.Surroundings));
            }
        }

        [Fact]
        public void AHoldThatLeavesGuidanceOn_SilencesWhateverElseIsBelowIt()
        {
            // Rule 6: a sweep with the path beacon left on.
            Assert.True(_director.Take(SoundRank.Asked, Seconds(2), leavesOn: SoundRank.Guidance));

            Assert.True(_director.MaySound(SoundRank.Guidance));
            Assert.False(_director.MaySound(SoundRank.Surroundings));
            Assert.Equal(SoundRank.Asked, _director.Holder);

            _clock.Advance(Seconds(2));
            Assert.True(_director.MaySound(SoundRank.Surroundings));
        }

        [Fact]
        public void WhatAHoldLeavesOn_IsStillSilencedByAHigherHold()
        {
            _director.Take(SoundRank.Asked, Seconds(2), leavesOn: SoundRank.Guidance);
            _director.Take(SoundRank.Warning, Seconds(1));

            Assert.False(_director.MaySound(SoundRank.Guidance));

            _clock.Advance(Seconds(1));
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void TakingAgain_AlsoSaysAgainWhatIsLeftOn()
        {
            _director.Take(SoundRank.Asked, Seconds(2), leavesOn: SoundRank.Guidance);

            _director.Take(SoundRank.Asked, Seconds(2));
            Assert.False(_director.MaySound(SoundRank.Guidance));

            _director.Take(SoundRank.Asked, Seconds(2), leavesOn: SoundRank.Guidance);
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void AHoldThatLeavesGuidanceOn_LeavesNothingOnOnceItIsGivenBack()
        {
            _director.Take(SoundRank.Asked, Seconds(2), leavesOn: SoundRank.Guidance);
            _director.Release(SoundRank.Asked);

            // The next hold of that rank is a plain one.
            _director.Take(SoundRank.Asked, Seconds(2));
            Assert.False(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void AVoiceIsGiven_UnderAHoldThatLeavesItsRankOn()
        {
            _director.Take(SoundRank.Asked, Seconds(2), leavesOn: SoundRank.Guidance);

            Assert.True(_director.TakeVoice(SoundRank.Guidance, Seconds(0.1)));
            Assert.False(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.1)));
        }

        [Fact]
        public void AVoiceIsGiven_UntilAsManySoundAsTheBudgetHas()
        {
            for (int voice = 0; voice < SoundDirector.MostVoices; voice++)
            {
                Assert.True(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.2)), $"voice {voice + 1} was refused");
            }

            Assert.False(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.2)));
            Assert.Equal(SoundDirector.MostVoices, _director.VoicesSounding);
            Assert.Equal(8, SoundDirector.MostVoices);
        }

        [Fact]
        public void AVoiceEndsByItself_WhenItsSoundIsOver()
        {
            Assert.True(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.1)));
            for (int voice = 1; voice < SoundDirector.MostVoices; voice++)
            {
                Assert.True(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.5)));
            }

            _clock.Advance(Seconds(0.099));
            Assert.False(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.5)));

            _clock.Advance(Seconds(0.001)); // the first sound is over: its voice is free
            Assert.True(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.5)));
            Assert.False(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.5)));

            _clock.Advance(Seconds(0.5));
            Assert.Equal(0, _director.VoicesSounding);
        }

        [Fact]
        public void NoVoice_WhileAHigherRankHoldsTheStage()
        {
            _director.Take(SoundRank.Asked, Seconds(1));

            Assert.False(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.2)));
            Assert.Equal(0, _director.VoicesSounding);

            _director.Release(SoundRank.Asked);
            Assert.True(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.2)));
        }

        [Fact]
        public void TheVoicesOfALowerRank_DoNotRefuseAHigherOne()
        {
            for (int voice = 0; voice < SoundDirector.MostVoices; voice++)
            {
                _director.TakeVoice(SoundRank.Surroundings, Seconds(1));
            }

            Assert.True(_director.TakeVoice(SoundRank.Warning, Seconds(0.2)));
            Assert.False(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.2)));
        }

        [Fact]
        public void TheVoicesOfAHigherRank_CountAgainstALowerOne()
        {
            for (int voice = 0; voice < SoundDirector.MostVoices; voice++)
            {
                Assert.True(_director.TakeVoice(SoundRank.Warning, Seconds(1)));
            }

            Assert.False(_director.TakeVoice(SoundRank.Warning, Seconds(0.2)));
            Assert.False(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.2)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ASoundOfNoLength_TakesNoVoice(double seconds)
        {
            Assert.True(_director.TakeVoice(SoundRank.Surroundings, Seconds(seconds)));

            Assert.Equal(0, _director.VoicesSounding);
        }

        // ---- rule 8: when the last voice below a rank ends --------------------------------------------

        [Fact]
        public void BeforeAnyVoice_NothingBelowARankHasSounded()
        {
            Assert.Null(_director.LastVoiceEndBelow(SoundRank.Asked));
            Assert.Null(_director.LastVoiceEndBelow(SoundRank.Warning));
        }

        [Fact]
        public void TheLastVoiceBelowARank_EndsWhenTheLongestOfThemIsOver()
        {
            DateTime start = _clock.UtcNow;
            Assert.True(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.16)));
            _clock.Advance(Seconds(0.05));
            Assert.True(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.13))); // over at 0.18
            _clock.Advance(Seconds(0.01));
            Assert.True(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.06))); // over at 0.12: it moves nothing back

            Assert.Equal(start + Seconds(0.18), _director.LastVoiceEndBelow(SoundRank.Asked));
        }

        [Fact]
        public void WhenTheLastVoiceEnded_IsKeptAfterItIsOver()
        {
            // The asker wants to know for how long it has been quiet, also when it is quiet already.
            DateTime start = _clock.UtcNow;
            _director.TakeVoice(SoundRank.Surroundings, Seconds(0.16));

            _clock.Advance(Seconds(5));

            Assert.Equal(0, _director.VoicesSounding);
            Assert.Equal(start + Seconds(0.16), _director.LastVoiceEndBelow(SoundRank.Asked));
        }

        [Fact]
        public void OnlyTheRanksBelowCount_AndNotTheOneAHoldLeavesOn()
        {
            DateTime start = _clock.UtcNow;
            _director.TakeVoice(SoundRank.Surroundings, Seconds(0.1));
            _director.TakeVoice(SoundRank.Guidance, Seconds(1));
            _director.TakeVoice(SoundRank.Asked, Seconds(2));
            _director.TakeVoice(SoundRank.Warning, Seconds(3));

            Assert.Null(_director.LastVoiceEndBelow(SoundRank.Surroundings));
            Assert.Equal(start + Seconds(0.1), _director.LastVoiceEndBelow(SoundRank.Guidance));
            Assert.Equal(start + Seconds(1), _director.LastVoiceEndBelow(SoundRank.Asked));
            Assert.Equal(start + Seconds(2), _director.LastVoiceEndBelow(SoundRank.Warning));

            // What a hold leaves on goes on sounding under it: nobody waits for that to end.
            Assert.Equal(start + Seconds(0.1), _director.LastVoiceEndBelow(SoundRank.Asked, leftOn: SoundRank.Guidance));
            Assert.Null(_director.LastVoiceEndBelow(SoundRank.Guidance, leftOn: SoundRank.Surroundings));
        }

        [Fact]
        public void AVoiceThatWasRefused_EndsNothing()
        {
            _director.Take(SoundRank.Asked, Seconds(1));

            Assert.False(_director.TakeVoice(SoundRank.Surroundings, Seconds(0.2)));

            Assert.Null(_director.LastVoiceEndBelow(SoundRank.Asked));
        }
    }
}

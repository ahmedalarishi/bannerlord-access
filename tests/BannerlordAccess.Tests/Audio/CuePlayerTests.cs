using System;
using System.Linq;
using BannerlordAccess.Audio;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The mod's cue sounds on a device (round 108): one bank for every system that plays
    /// cues, so that the hearing quiz and the path beacon play the very same sounds and
    /// none of them is made twice.
    /// </summary>
    public class CuePlayerTests
    {
        private readonly FakeAudioDevice _device = new FakeAudioDevice();

        [Fact]
        public void TwoPlayersOnOneBankPlayTheSameSounds_EachStoringItsOwnCopyOnItsDevice()
        {
            var other = new FakeAudioDevice();
            var first = new CuePlayer(_device, SharedCues.Bank);
            var second = new CuePlayer(other, SharedCues.Bank);
            PlacedCue ahead = Placement.Place(0f, 0f, 5f, SharedCues.Bank.Coding);

            first.Play(CueSounds.PingName, ahead);
            second.Play(CueSounds.PingName, ahead);

            Assert.Same(_device.Buffers.Single(), other.Buffers.Single());
            Assert.Same(first.Cue(CueSounds.PingName), second.Cue(CueSounds.PingName));
        }

        [Fact]
        public void ABankMakesACueOnce_FromWhicheverThreadAsksFirst()
        {
            // The cue is made in all its versions here: the other threads have to come while it is made.
            var bank = new CueBank();
            var made = new CueVersions[4];
            var threads = new System.Threading.Thread[made.Length];
            for (int i = 0; i < threads.Length; i++)
            {
                int index = i;
                threads[i] = new System.Threading.Thread(() => made[index] = bank.Cue(CueSounds.TickName));
                threads[i].Start();
            }

            // A bound for "never", as the suite's waits for another process have (round 131).
            foreach (System.Threading.Thread thread in threads)
            {
                Assert.True(thread.Join(TimeSpan.FromSeconds(120)));
            }

            Assert.All(made, cue => Assert.Same(made[0], cue));
            Assert.True(bank.IsPrepared(CueSounds.TickName));
        }

        [Fact]
        public void ACueIsPlayedInTheVersionItsPlaceAsksFor()
        {
            var cues = new CuePlayer(_device, SharedCues.Bank);
            PlacedCue behindAndFar = Placement.Place(0f, 0f, -40f, cues.Coding);

            int voice = cues.Play(CueSounds.PingName, behindAndFar);

            Assert.NotEqual(0, voice);
            short[] expected = cues.Cue(CueSounds.PingName).Samples(behindAndFar.Glide, behindAndFar.Darkness, behindAndFar.Lowering);
            Assert.Same(expected, _device.Buffers.Single());
            Assert.Equal(behindAndFar.Sound.Ahead, _device.Played.Single().Ahead);
            Assert.Equal(behindAndFar.Sound.Gain, _device.Played.Single().Gain);
        }

        [Fact]
        public void AVersionIsStoredOnTheDeviceOnce()
        {
            var cues = new CuePlayer(_device, SharedCues.Bank);
            PlacedCue ahead = Placement.Place(0f, 0f, 5f, cues.Coding);

            cues.Play(CueSounds.TickName, ahead);
            cues.Play(CueSounds.TickName, ahead);
            cues.Play(CueSounds.TickName, ahead);

            Assert.Single(_device.Buffers);
            Assert.Equal(3, _device.Played.Count);
            Assert.All(_device.Played, played => Assert.Equal(_device.Played[0].Buffer, played.Buffer));
        }

        [Fact]
        public void EveryCueOfTheModCanBePlayedByItsName()
        {
            var cues = new CuePlayer(_device, SharedCues.Bank);
            PlacedCue ahead = Placement.Place(0f, 0f, 5f, cues.Coding);

            foreach (string name in CueSounds.All.Select(cue => cue.Key))
            {
                Assert.NotEqual(0, cues.Play(name, ahead));
            }

            Assert.Equal(
                new[] { CueSounds.PingName, CueSounds.TockName, CueSounds.TickName, CueSounds.CooName, CueSounds.ChimeName, CueSounds.GrowlName },
                CueSounds.All.Select(cue => cue.Key));
            Assert.Equal(6, _device.Buffers.Distinct().Count());
        }

        [Fact]
        public void APlaceThatIsNoPlaceIsNotPlayed()
        {
            var cues = new CuePlayer(_device);

            int voice = cues.Play(CueSounds.PingName, Placement.Place(float.NaN, 0f, 1f, cues.Coding));

            Assert.Equal(0, voice);
            Assert.Empty(_device.Played);
        }

        [Fact]
        public void AnUnknownCueIsRefusedByName()
        {
            var cues = new CuePlayer(_device);

            ArgumentException refused = Assert.Throws<ArgumentException>(
                () => cues.Play("Gong", Placement.Place(0f, 0f, 5f, cues.Coding)));

            Assert.Contains("Gong", refused.Message);
        }

        [Fact]
        public void PreparingACueMakesItBeforeItsFirstSound()
        {
            var cues = new CuePlayer(_device, SharedCues.NothingMadeYet());
            Assert.False(cues.Bank.IsPrepared(CueSounds.TockName));

            cues.Bank.Prepare(CueSounds.TockName);

            // Made, and nothing played or stored yet: the device gets a version when it is first played.
            Assert.True(cues.Bank.IsPrepared(CueSounds.TockName));
            Assert.False(cues.Bank.IsPrepared(CueSounds.PingName));
            Assert.Same(cues.Cue(CueSounds.TockName), cues.Cue(CueSounds.TockName));
            Assert.Empty(_device.Buffers);
            Assert.Empty(_device.Played);
        }
    }
}

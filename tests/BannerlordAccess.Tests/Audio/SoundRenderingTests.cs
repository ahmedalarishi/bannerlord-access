using System.Linq;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// Which rendering the mod's sounds get (round 111, the user's yes to headphone
    /// rendering in the settings). Three were built and measured in round 102: the sound
    /// library's own ear data, the mod's own head model, and plain stereo for speakers.
    /// The game has played the first since round 100. The second doubles the difference
    /// between the ears at small angles in the measurements (round 109), which is the
    /// pair of directions that is hard to tell apart; the option lets a player try it in play.
    /// </summary>
    public class SoundRenderingTests
    {
        [Theory]
        [InlineData(SoundRendering.Library, nameof(RenderLayout.Binaural))]
        [InlineData(SoundRendering.HeadModel, nameof(RenderLayout.BinauralHeadModel))]
        [InlineData(SoundRendering.Stereo, nameof(RenderLayout.Stereo))]
        [InlineData("headmodel", nameof(RenderLayout.BinauralHeadModel))]
        [InlineData("STEREO", nameof(RenderLayout.Stereo))]
        public void EachChoiceIsOneOfTheDevicesLayouts_WhateverItsCase(string value, string expectedLayout)
        {
            Assert.Equal(expectedLayout, SoundRendering.Layout(value).ToString());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Surround")]
        [InlineData("AllDirections")] // the tests' own layout, not one to listen to
        public void AnythingElseIsTheLibrarysEarData_WhichTheGameHasPlayedSoFar(string? value)
        {
            Assert.Equal(RenderLayout.Binaural, SoundRendering.Layout(value));
        }

        [Fact]
        public void TheOptionOffersTheThree_StartsWithTheLibrarys_AndSaysThatItTakesARestart()
        {
            ModOption option = ModOptions.SoundRendering;

            Assert.Equal(ModSettings.SoundRenderingKey, option.Key);
            Assert.Equal(ModOptions.Sound, option.Section);
            Assert.Equal(
                new[] { SoundRendering.Library, SoundRendering.HeadModel, SoundRendering.Stereo },
                option.Choices.Select(choice => choice.Value));
            Assert.Equal(SoundRendering.Library, option.DefaultValue);
            Assert.Equal(ModOptions.AtTheNextStart, option.TakesEffect);
            Assert.False(option.PreviewsSound); // nothing to hear until the output has been opened anew
            Assert.Contains("headphones", option.WordsFor(SoundRendering.Library));
            Assert.Contains("head model", option.WordsFor(SoundRendering.HeadModel));
            Assert.Contains("speakers", option.WordsFor(SoundRendering.Stereo));
        }

        [Fact]
        public void ADeviceForListeningRefusesTheTestsOwnLayout()
        {
            // Four channels that keep every direction apart are for the tests to read, not for ears.
            Assert.Throws<System.ArgumentException>(() => new OpenAlDevice(
                "nowhere", new LogService(new FakeLogSink()), stateDirectory: null, layout: RenderLayout.AllDirections));
        }
    }
}

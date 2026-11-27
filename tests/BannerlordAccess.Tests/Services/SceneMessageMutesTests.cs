using System;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Round 98 (the user's word): in a scene U is the weapon mode key and also the game's
    /// fleet panel key, which answers every press with a refusal. The mod answers the
    /// weapon key itself, so the game's line is left unspoken there, unless the setting
    /// asks for it.
    /// </summary>
    public class SceneMessageMutesTests
    {
        private const string Refusal = "Can't access fleet menu right now!";

        private static string? Resolve(string id) => id == SceneMessageMutes.FleetRefusalTextId ? Refusal : null;

        [Fact]
        public void TheFleetRefusalIsLeftUnspokenInAScene()
        {
            Assert.True(SceneMessageMutes.IsMuted(Refusal, inScene: true, speakFleetRefusal: false, Resolve));
        }

        [Fact]
        public void OnTheMapItIsSpoken_ThereTheFleetPanelIsARealAnswer()
        {
            Assert.False(SceneMessageMutes.IsMuted(Refusal, inScene: false, speakFleetRefusal: false, Resolve));
        }

        [Fact]
        public void TheSettingBringsItBack()
        {
            Assert.False(SceneMessageMutes.IsMuted(Refusal, inScene: true, speakFleetRefusal: true, Resolve));
        }

        [Fact]
        public void EveryOtherLineIsSpoken()
        {
            Assert.False(SceneMessageMutes.IsMuted("You cannot open the clan screen at the moment.", inScene: true, speakFleetRefusal: false, Resolve));
            Assert.False(SceneMessageMutes.IsMuted("", inScene: true, speakFleetRefusal: false, Resolve));
        }

        [Fact]
        public void AGameThatNoLongerHasTheTextMutesNothing()
        {
            Func<string, string?> none = id => null;

            Assert.False(SceneMessageMutes.IsMuted(Refusal, inScene: true, speakFleetRefusal: false, none));
        }

        [Fact]
        public void TheGamesTextIsComparedAsTheGameWritesIt_SpacesAside()
        {
            Assert.True(SceneMessageMutes.IsMuted("  " + Refusal + " ", inScene: true, speakFleetRefusal: false, Resolve));
        }
    }
}

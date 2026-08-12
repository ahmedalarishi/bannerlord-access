using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Some game labels are ALWAYS set and only hidden visually by a separate bool
    /// (the hero page's "Deceased" text with IsDead) — announcing the label
    /// unconditionally told the user every hero was dead. An announce property may
    /// therefore be gated: "IsDead?DeceasedText" speaks only while the gate is true.
    /// </summary>
    public class NarrationCoordinatorGatedAnnounceTests
    {
        private sealed class FakeHeroPage
        {
            public string NameText { get; set; } = "Caladog";

            public string DeceasedText { get; set; } = "Deceased";

            public bool IsDead { get; set; }
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            _registry.Register(typeof(FakeHeroPage).FullName!, new ScreenDescriptor("Hero")
            {
                AnnounceProperties = new[] { "NameText", "IsDead?DeceasedText" },
            });
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        [Fact]
        public void GatedProperty_IsSilentWhileTheGateIsFalse()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("HeroPage", new FakeHeroPage { IsDead = false });

            Assert.Equal("Hero. Caladog", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void GatedProperty_SpeaksWhileTheGateIsTrue()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("HeroPage", new FakeHeroPage { IsDead = true });

            Assert.Equal("Hero. Caladog. Deceased", _screenReader.Announced.Last().Text);
        }
    }
}

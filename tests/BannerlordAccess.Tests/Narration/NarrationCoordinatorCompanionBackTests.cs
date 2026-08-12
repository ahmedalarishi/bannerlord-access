using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Some screens keep their page history in a separate bar ViewModel (the
    /// encyclopedia's navigator with ExecuteBack). The bar registers as a silent named
    /// COMPANION — no context, no speech — and page descriptors declare that Left
    /// invokes the companion's back method. Success is silent (the restored page
    /// announces itself through the movie swap); a disabled or missing back says so.
    /// </summary>
    public class NarrationCoordinatorCompanionBackTests
    {
        private sealed class FakeEncyclopediaBar
        {
            public bool IsBackEnabled { get; set; } = true;

            public int BackCalls { get; private set; }

            public void ExecuteBack() => BackCalls++;
        }

        private sealed class FakeArticlePage
        {
            public string TitleText { get; set; } = "Aserai";
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private void RegisterBarAndPage()
        {
            _registry.Register(typeof(FakeEncyclopediaBar).FullName!, new ScreenDescriptor("Encyclopedia bar")
            {
                CompanionName = "EncyclopediaBar",
            });
            _registry.Register(typeof(FakeArticlePage).FullName!, new ScreenDescriptor("Encyclopedia article")
            {
                AnnounceProperties = new[] { "TitleText" },
                BackCompanionName = "EncyclopediaBar",
                BackMethod = "ExecuteBack",
                BackEnabledProperty = "IsBackEnabled",
            });
        }

        [Fact]
        public void CompanionMovie_AttachesSilently_WithoutAContext()
        {
            RegisterBarAndPage();
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("EncyclopediaBar", new FakeEncyclopediaBar());

            Assert.False(coordinator.HasActiveNavigation);
            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void LeftArrow_InvokesTheCompanionBack_Silently()
        {
            RegisterBarAndPage();
            var bar = new FakeEncyclopediaBar();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", bar);
            coordinator.OnMovieLoaded("EncyclopediaConceptPage", new FakeArticlePage());
            int announcedBefore = _screenReader.Announced.Count;

            coordinator.AdjustCurrent(-1);

            Assert.Equal(1, bar.BackCalls);
            // Silent on success: the incoming page announces itself via the movie swap.
            Assert.Equal(announcedBefore, _screenReader.Announced.Count);
        }

        [Fact]
        public void RightArrow_DoesNotTriggerBack()
        {
            RegisterBarAndPage();
            var bar = new FakeEncyclopediaBar();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", bar);
            coordinator.OnMovieLoaded("EncyclopediaConceptPage", new FakeArticlePage());

            coordinator.AdjustCurrent(+1);

            Assert.Equal(0, bar.BackCalls);
        }

        [Fact]
        public void DisabledBack_AnnouncesNothingToGoBackTo()
        {
            RegisterBarAndPage();
            var bar = new FakeEncyclopediaBar { IsBackEnabled = false };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", bar);
            coordinator.OnMovieLoaded("EncyclopediaConceptPage", new FakeArticlePage());

            coordinator.AdjustCurrent(-1);

            Assert.Equal(0, bar.BackCalls);
            Assert.Equal("Nothing to go back to.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void MissingCompanion_AnnouncesNothingToGoBackTo()
        {
            RegisterBarAndPage();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaConceptPage", new FakeArticlePage());

            coordinator.AdjustCurrent(-1);

            Assert.Equal("Nothing to go back to.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ReleasedCompanion_NoLongerHandlesBack()
        {
            RegisterBarAndPage();
            var bar = new FakeEncyclopediaBar();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", bar);
            coordinator.OnMovieLoaded("EncyclopediaConceptPage", new FakeArticlePage());
            coordinator.OnMovieReleased(bar);

            coordinator.AdjustCurrent(-1);

            Assert.Equal(0, bar.BackCalls);
            Assert.Equal("Nothing to go back to.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ContextsWithoutBackDeclared_KeepPlainLeftBehavior()
        {
            _registry.Register(typeof(FakeArticlePage).FullName!, new ScreenDescriptor("Plain popup")
            {
                AnnounceProperties = new[] { "TitleText" },
            });
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Popup", new FakeArticlePage());
            int before = _screenReader.Announced.Count;

            coordinator.AdjustCurrent(-1);

            Assert.Equal(before, _screenReader.Announced.Count); // silent no-op, as today
        }
    }
}

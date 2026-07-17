using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Overlays (tutorial hints, objectives, toasts) float over gameplay: they never own the
    /// navigation stack, announce only when their declared properties change, and speak the
    /// text their composer builds from live state.
    /// </summary>
    public class NarrationCoordinatorOverlayTests
    {
        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private void RegisterObjectiveOverlay()
        {
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Objective")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "NoticeContentText" },
                OverlayComposer = (vm, log) =>
                {
                    string? text = (vm as FakeNoticeViewModel)?.NoticeContentText;
                    return string.IsNullOrEmpty(text) ? null : $"Objective. {text}";
                },
            });
        }

        [Fact]
        public void OverlayLoad_TakesNoContext_AnnouncesNothing()
        {
            RegisterObjectiveOverlay();
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("TrainingFieldObjectives", new FakeNoticeViewModel());

            Assert.False(coordinator.HasActiveNavigation);
            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void OverlayPropertyChange_AnnouncesComposedText_NonInterrupting()
        {
            RegisterObjectiveOverlay();
            var overlay = new FakeNoticeViewModel { NoticeContentText = "Go to the sword rack." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TrainingFieldObjectives", overlay);

            coordinator.OnViewModelPropertyChanged(overlay, "NoticeContentText");

            var last = _screenReader.Announced.Last();
            Assert.Equal("Objective. Go to the sword rack.", last.Text);
            Assert.Equal(AnnouncementPriority.Normal, last.Priority);
        }

        [Fact]
        public void OverlayComposerReturningNull_StaysSilent()
        {
            RegisterObjectiveOverlay();
            var overlay = new FakeNoticeViewModel { NoticeContentText = string.Empty };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TrainingFieldObjectives", overlay);

            coordinator.OnViewModelPropertyChanged(overlay, "NoticeContentText");

            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void Overlay_DoesNotDisturbActiveNavigation()
        {
            RegisterObjectiveOverlay();
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Main menu")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
            });
            var menu = new FakeMenuViewModel();
            menu.MenuOptions.Add(new FakeMenuOption("Campaign"));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", menu);
            coordinator.OnMovieLoaded("TrainingFieldObjectives", new FakeNoticeViewModel());

            coordinator.MoveNext();

            Assert.Equal("Campaign, 1 of 1", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ReleasedOverlay_StopsAnnouncing()
        {
            RegisterObjectiveOverlay();
            var overlay = new FakeNoticeViewModel { NoticeContentText = "Old objective." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TrainingFieldObjectives", overlay);
            coordinator.OnMovieReleased(overlay);

            coordinator.OnViewModelPropertyChanged(overlay, "NoticeContentText");

            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void UndeclaredOverlayProperty_StaysSilent()
        {
            RegisterObjectiveOverlay();
            var overlay = new FakeNoticeViewModel { NoticeContentText = "Text." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TrainingFieldObjectives", overlay);

            coordinator.OnViewModelPropertyChanged(overlay, "SomethingElse");

            Assert.Empty(_screenReader.Announced);
        }
    }
}

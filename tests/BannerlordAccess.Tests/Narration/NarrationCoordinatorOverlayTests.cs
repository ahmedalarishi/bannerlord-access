using System.Linq;
using BannerlordAccess.Abstractions;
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
        public void OverlayLoad_TakesNoContext_ButAnnouncesInitialContent()
        {
            // The training objectives panel arrives with content already set (the leave
            // instruction, the first objective) — attach must describe that initial state.
            RegisterObjectiveOverlay();
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded(
                "TrainingFieldObjectives",
                new FakeNoticeViewModel { NoticeContentText = "Choose a weapon." });

            Assert.False(coordinator.HasActiveNavigation);
            Assert.Equal("Objective. Choose a weapon.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ALiveOverlaysViewModelCanBeAskedForByItsName_TheNewestOne_AndNoneOnceItIsGone()
        {
            // The battle order panel's reader needs the panel's own state (round 111).
            RegisterObjectiveOverlay();
            var coordinator = CreateCoordinator();
            Assert.Null(coordinator.TryGetOverlayViewModel("Objective"));

            var first = new FakeNoticeViewModel();
            var second = new FakeNoticeViewModel();
            bool secondAlive = true;
            coordinator.OnMovieLoaded("TrainingFieldObjectives", first);
            coordinator.OnMovieLoaded("TrainingFieldObjectives", second, () => true, () => secondAlive);

            Assert.Same(second, coordinator.TryGetOverlayViewModel("Objective"));
            Assert.Null(coordinator.TryGetOverlayViewModel("Orders"));

            secondAlive = false;
            Assert.Same(first, coordinator.TryGetOverlayViewModel("Objective"));

            coordinator.OnMovieReleased(first);
            Assert.Null(coordinator.TryGetOverlayViewModel("Objective"));
        }

        [Fact]
        public void OverlayLoad_WithEmptyContent_StaysSilent()
        {
            // The tutorial hint host loads at boot with nothing to show.
            RegisterObjectiveOverlay();
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded(
                "TrainingFieldObjectives",
                new FakeNoticeViewModel { NoticeContentText = string.Empty });

            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void OverlayAttachComposer_TakesPrecedenceAtAttach_ChangesUseTheRegularComposer()
        {
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Objective")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "NoticeContentText" },
                OverlayAttachComposer = (vm, log) =>
                    $"Training field. Hold Tab to leave. {(vm as FakeNoticeViewModel)?.NoticeContentText}",
                OverlayComposer = (vm, log) => $"Objective. {(vm as FakeNoticeViewModel)?.NoticeContentText}",
            });
            var overlay = new FakeNoticeViewModel { NoticeContentText = "Choose a weapon." };
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("TrainingFieldObjectives", overlay);
            Assert.Equal(
                "Training field. Hold Tab to leave. Choose a weapon.",
                _screenReader.Announced.Last().Text);

            overlay.NoticeContentText = "Go to the archery range.";
            coordinator.OnViewModelPropertyChanged(overlay, "NoticeContentText");
            Assert.Equal("Objective. Go to the archery range.", _screenReader.Announced.Last().Text);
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

        /// <summary>
        /// Round 89, from the field log: the tutorial's "Overburdened" hint spoke seven
        /// times in four minutes and the encyclopedia's search hint eight times — the game
        /// hides each hint on every screen change and shows it again on return. A hint
        /// overlay stays quiet when it shows the same text it last spoke; a different hint
        /// speaks, after which the first one counts as new again; Ctrl+O still reads it.
        /// </summary>
        [Fact]
        public void AQuietOnRepeatOverlay_DoesNotRepeatItsLastText_ButCtrlOStillReadsIt()
        {
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Hint")
            {
                IsOverlay = true,
                OverlayQuietOnRepeat = true,
                ReannounceOnPropertyChange = new[] { "NoticeContentText" },
                OverlayComposer = (vm, log) =>
                {
                    string? text = (vm as FakeNoticeViewModel)?.NoticeContentText;
                    return string.IsNullOrEmpty(text) ? null : $"Hint. {text}";
                },
            });
            var hint = new FakeNoticeViewModel { NoticeContentText = "Overburdened." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TutorialScreen", hint);
            Assert.Single(_screenReader.Announced);

            hint.NoticeContentText = string.Empty; // a menu opened: the hint hides
            coordinator.OnViewModelPropertyChanged(hint, "NoticeContentText");
            hint.NoticeContentText = "Overburdened."; // back on the map: the same hint again
            coordinator.OnViewModelPropertyChanged(hint, "NoticeContentText");
            Assert.Single(_screenReader.Announced);

            hint.NoticeContentText = "Search."; // a different hint speaks
            coordinator.OnViewModelPropertyChanged(hint, "NoticeContentText");
            hint.NoticeContentText = "Overburdened."; // and the first counts as new again
            coordinator.OnViewModelPropertyChanged(hint, "NoticeContentText");
            Assert.Equal(
                new[] { "Hint. Overburdened.", "Hint. Search.", "Hint. Overburdened." },
                _screenReader.Announced.Select(a => a.Text).ToArray());

            coordinator.AnnounceOverlays();
            Assert.Equal(("Hint. Overburdened.", AnnouncementPriority.Interrupt), _screenReader.Announced.Last());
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
            int afterRelease = _screenReader.Announced.Count;

            coordinator.OnViewModelPropertyChanged(overlay, "NoticeContentText");

            Assert.Equal(afterRelease, _screenReader.Announced.Count);
        }

        [Fact]
        public void AnnounceOverlays_ReadsLiveOverlayState_OnDemand()
        {
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Objective")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "NoticeContentText" },
                OverlayAttachComposer = (vm, log) =>
                    $"Training field. Hold Tab to leave. {(vm as FakeNoticeViewModel)?.NoticeContentText}",
                OverlayComposer = (vm, log) => $"Objective. {(vm as FakeNoticeViewModel)?.NoticeContentText}",
            });
            var overlay = new FakeNoticeViewModel { NoticeContentText = "Choose a weapon." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TrainingFieldObjectives", overlay);
            overlay.NoticeContentText = "Go to the archery range."; // read live, never cached

            coordinator.AnnounceOverlays();

            var last = _screenReader.Announced.Last();
            Assert.Equal("Training field. Hold Tab to leave. Go to the archery range.", last.Text);
            Assert.Equal(AnnouncementPriority.Interrupt, last.Priority);
        }

        /// <summary>
        /// Round 149, from a log: each was an answer by itself, so the second cut off the first,
        /// eight times in one session. What spoke last is what the key is mostly pressed for.
        /// </summary>
        [Fact]
        public void AnnounceOverlays_SaysAllInOneLine_TheOneThatSpokeLastFirst()
        {
            RegisterObjectiveOverlay();
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Hint")
            {
                IsOverlay = true,
                OverlayComposer = (vm, log) => "Hint. Movement.",
            });
            var objective = new FakeNoticeViewModel { NoticeContentText = "Go to trainer." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TrainingFieldObjectives", objective);
            coordinator.OnMovieLoaded("TutorialScreen", new FakeMenuViewModel());
            _screenReader.Announced.Clear();

            coordinator.AnnounceOverlays();
            Assert.Equal(new[] { ("Hint. Movement. Objective. Go to trainer.", AnnouncementPriority.Interrupt) }, _screenReader.Announced);

            objective.NoticeContentText = "Defend from left.";
            coordinator.OnViewModelPropertyChanged(objective, "NoticeContentText");
            _screenReader.Announced.Clear();
            coordinator.AnnounceOverlays();
            Assert.Equal(new[] { ("Objective. Defend from left. Hint. Movement.", AnnouncementPriority.Interrupt) }, _screenReader.Announced);
        }

        [Fact]
        public void AnnounceOverlays_WithNothingToReport_SaysSo()
        {
            var coordinator = CreateCoordinator();

            coordinator.AnnounceOverlays();

            Assert.Equal("No objectives.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void UndeclaredOverlayProperty_StaysSilent()
        {
            RegisterObjectiveOverlay();
            var overlay = new FakeNoticeViewModel { NoticeContentText = "Text." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TrainingFieldObjectives", overlay);
            int afterAttach = _screenReader.Announced.Count;

            coordinator.OnViewModelPropertyChanged(overlay, "SomethingElse");

            Assert.Equal(afterAttach, _screenReader.Announced.Count);
        }

        private sealed class FakeModalOverlayViewModel
        {
            public bool IsShown { get; set; }

            public string TitleText { get; set; } = string.Empty;

            public int AffirmativeCalls { get; private set; }

            public void ExecuteAffirmativeProcess() => AffirmativeCalls++;
        }

        private void RegisterModalOverlay()
        {
            _registry.Register(
                typeof(FakeModalOverlayViewModel).FullName!,
                new ScreenDescriptor("Story")
                {
                    IsOverlay = true,
                    ReannounceOnPropertyChange = new[] { "IsShown", "TitleText" },
                    OverlayModalProperty = "IsShown",
                    OverlayActivateMethod = "ExecuteAffirmativeProcess",
                    OverlayComposer = (vm, log) =>
                    {
                        var modal = (FakeModalOverlayViewModel)vm;
                        return modal.IsShown ? $"Story. {modal.TitleText}" : null;
                    },
                });
        }

        [Fact]
        public void ModalOverlay_EnterDismissesWhileShown()
        {
            RegisterModalOverlay();
            var modal = new FakeModalOverlayViewModel { IsShown = true, TitleText = "You found the artifact." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SceneNotification", modal);

            Assert.True(coordinator.TryActivateModalOverlay());
            Assert.Equal(1, modal.AffirmativeCalls);
        }

        [Fact]
        public void ModalOverlay_IgnoredWhileHidden()
        {
            RegisterModalOverlay();
            var modal = new FakeModalOverlayViewModel { IsShown = false };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SceneNotification", modal);

            Assert.False(coordinator.TryActivateModalOverlay());
            Assert.Equal(0, modal.AffirmativeCalls);
        }

        [Fact]
        public void ModalOverlay_ReportsWhetherItIsShowing()
        {
            // Round 85: the map's Enter (travel to the point under the camera) yields
            // while a story notice waits for its Enter.
            RegisterModalOverlay();
            var modal = new FakeModalOverlayViewModel { IsShown = true, TitleText = "You found the artifact." };
            var coordinator = CreateCoordinator();
            Assert.False(coordinator.IsModalOverlayShowing);

            coordinator.OnMovieLoaded("SceneNotification", modal);
            Assert.True(coordinator.IsModalOverlayShowing);

            modal.IsShown = false;
            Assert.False(coordinator.IsModalOverlayShowing);
        }

        [Fact]
        public void NonModalOverlays_NeverActivate()
        {
            RegisterObjectiveOverlay();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded(
                "TrainingFieldObjectives", new FakeNoticeViewModel { NoticeContentText = "Objective." });

            Assert.False(coordinator.TryActivateModalOverlay());
        }

        /// <summary>
        /// Round 129, the arena's practice fight: the game sets a panel's lines one after
        /// another inside one update, each with its own change event. An overlay that
        /// declares it speaks once a frame, at the upkeep, when all of them are set.
        /// </summary>
        private (FakeNoticeViewModel Panel, NarrationCoordinator Coordinator, System.Collections.Generic.List<string> Seen)
            APanelThatSpeaksOncePerFrame(System.Func<bool>? isAlive = null)
        {
            var seen = new System.Collections.Generic.List<string>();
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Panel")
            {
                IsOverlay = true,
                OverlaySpeaksOncePerFrame = true,
                ReannounceOnPropertyChange = new[] { "NoticeContentText", "CloseCalls" },
                OverlayComposer = (vm, log) =>
                {
                    string text = (vm as FakeNoticeViewModel)!.NoticeContentText;
                    seen.Add(text);
                    return string.IsNullOrEmpty(text) ? null : $"Panel. {text}";
                },
            });
            var panel = new FakeNoticeViewModel { NoticeContentText = string.Empty };
            NarrationCoordinator coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Panel", panel, isAlive: isAlive);
            seen.Clear();
            return (panel, coordinator, seen);
        }

        [Fact]
        public void AnOverlayThatSpeaksOncePerFrame_IsNotComposedAtTheChange_ButAtTheUpkeep()
        {
            var (panel, coordinator, seen) = APanelThatSpeaksOncePerFrame();

            panel.NoticeContentText = "Half set.";
            coordinator.OnViewModelPropertyChanged(panel, "NoticeContentText");
            Assert.Empty(seen);
            Assert.Empty(_screenReader.Announced);

            panel.NoticeContentText = "All set.";
            coordinator.SpeakOverlaysThatChanged();

            Assert.Equal(new[] { "All set." }, seen.ToArray());
            Assert.Equal(("Panel. All set.", AnnouncementPriority.Normal), _screenReader.Announced.Single());
        }

        [Fact]
        public void AnOverlayThatSpeaksOncePerFrame_IsComposedOnce_HoweverManyOfItsPropertiesChanged()
        {
            var (panel, coordinator, seen) = APanelThatSpeaksOncePerFrame();

            panel.NoticeContentText = "One.";
            coordinator.OnViewModelPropertyChanged(panel, "NoticeContentText");
            coordinator.OnViewModelPropertyChanged(panel, "CloseCalls");
            panel.NoticeContentText = "Two.";
            coordinator.OnViewModelPropertyChanged(panel, "NoticeContentText");
            coordinator.SpeakOverlaysThatChanged();

            Assert.Single(seen);
            Assert.Equal("Panel. Two.", _screenReader.Announced.Single().Text);
        }

        [Fact]
        public void TheUpkeep_SaysNothing_WhenNothingChanged_AndSaysAChangeOnce()
        {
            var (panel, coordinator, seen) = APanelThatSpeaksOncePerFrame();

            coordinator.SpeakOverlaysThatChanged();
            Assert.Empty(seen);

            panel.NoticeContentText = "One.";
            coordinator.OnViewModelPropertyChanged(panel, "NoticeContentText");
            coordinator.SpeakOverlaysThatChanged();
            coordinator.SpeakOverlaysThatChanged();

            Assert.Single(seen);
            Assert.Single(_screenReader.Announced);
        }

        [Fact]
        public void AChangeThatIsNotDeclared_DoesNotMakeTheOverlaySpeakAtTheUpkeep()
        {
            var (panel, coordinator, seen) = APanelThatSpeaksOncePerFrame();

            panel.NoticeContentText = "One.";
            coordinator.OnViewModelPropertyChanged(panel, "SomethingElse");
            coordinator.SpeakOverlaysThatChanged();

            Assert.Empty(seen);
            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void AnOverlayWhoseLayerDiedBeforeTheUpkeep_SaysNothing()
        {
            bool alive = true;
            var (panel, coordinator, seen) = APanelThatSpeaksOncePerFrame(isAlive: () => alive);

            panel.NoticeContentText = "One.";
            coordinator.OnViewModelPropertyChanged(panel, "NoticeContentText");
            alive = false;
            coordinator.SpeakOverlaysThatChanged();

            Assert.Empty(seen);
            Assert.Empty(_screenReader.Announced);
        }

        [Fact]
        public void AnOverlayThatDoesNotDeclareIt_StillSpeaksAtTheChange()
        {
            RegisterObjectiveOverlay();
            var overlay = new FakeNoticeViewModel { NoticeContentText = string.Empty };
            NarrationCoordinator coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TrainingFieldObjectives", overlay);

            overlay.NoticeContentText = "Choose a weapon.";
            coordinator.OnViewModelPropertyChanged(overlay, "NoticeContentText");
            Assert.Equal("Objective. Choose a weapon.", _screenReader.Announced.Single().Text);

            coordinator.SpeakOverlaysThatChanged();
            Assert.Single(_screenReader.Announced);
        }
    }
}

using System;
using System.Collections.Generic;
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

        /// <summary>What only Ctrl plus O reads is never said by the overlay itself, not as it comes up and not at a change.</summary>
        [Fact]
        public void OverlayReview_IsReadOnDemand_AndNeverSaidByItself()
        {
            RegisterPanelWithAReview();
            var overlay = new FakeNoticeViewModel { NoticeContentText = "" };
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("OrderBar", overlay);
            coordinator.OnViewModelPropertyChanged(overlay, "NoticeContentText");
            Assert.Empty(_screenReader.Announced);

            coordinator.AnnounceOverlays();
            Assert.Equal("Orders. No troops.", _screenReader.Announced.Last().Text);

            overlay.NoticeContentText = "Infantry 11.";
            coordinator.OnViewModelPropertyChanged(overlay, "NoticeContentText");
            Assert.Equal("Orders. Infantry 11.", _screenReader.Announced.Last().Text);
        }

        private void RegisterPanelWithAReview()
        {
            string Troops(object viewModel) => ((FakeNoticeViewModel)viewModel).NoticeContentText;
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Orders")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "NoticeContentText" },
                OverlayComposer = (vm, log) => Troops(vm).Length == 0 ? null : "Orders. " + Troops(vm),
                OverlayReview = (vm, log) => "Orders. " + (Troops(vm).Length == 0 ? "No troops." : Troops(vm)),
            });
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
            RegisterObjectiveOverlay();
            var overlay = new FakeNoticeViewModel { NoticeContentText = "Choose a weapon." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("TrainingFieldObjectives", overlay);
            overlay.NoticeContentText = "Go to the archery range."; // read live, never cached

            coordinator.AnnounceOverlays();

            var last = _screenReader.Announced.Last();
            Assert.Equal("Objective. Go to the archery range.", last.Text);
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

        /// <summary>Whether Enter, pressed and let go, was something to a story notice.</summary>
        private static bool EnterActsOnANotice(NarrationCoordinator coordinator)
        {
            coordinator.NoteEnterPressed();
            return coordinator.NoteEnterReleased();
        }

        [Fact]
        public void ModalOverlay_EnterDismissesWhileShown()
        {
            RegisterModalOverlay();
            var modal = new FakeModalOverlayViewModel { IsShown = true, TitleText = "You found the artifact." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SceneNotification", modal);

            Assert.True(EnterActsOnANotice(coordinator));
            Assert.Equal(1, modal.AffirmativeCalls);
        }

        [Fact]
        public void ModalOverlay_IgnoredWhileHidden()
        {
            RegisterModalOverlay();
            var modal = new FakeModalOverlayViewModel { IsShown = false };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SceneNotification", modal);

            Assert.False(EnterActsOnANotice(coordinator));
            Assert.Equal(0, modal.AffirmativeCalls);
        }

        /// <summary>
        /// While a story notice waits for its Enter it has the keyboard (round 158): the map's
        /// keys, the time keys and the keys of a scene are told that a screen has it, though a
        /// notice is none.
        /// </summary>
        [Fact]
        public void ModalOverlay_HasTheKeyboardWhileItIsShowing()
        {
            RegisterModalOverlay();
            var modal = new FakeModalOverlayViewModel { IsShown = true, TitleText = "You found the artifact." };
            var coordinator = CreateCoordinator();
            void AssertItHasTheKeyboard(bool expected)
            {
                Assert.Equal(expected, coordinator.IsModalOverlayShowing);
                Assert.Equal(expected, coordinator.HasFocusedNavigation);
                Assert.Equal(expected ? MapKeysReach.Nothing : MapKeysReach.Everything, coordinator.MapKeysReach);
                Assert.Equal(expected ? TimeKeysReach.Nothing : TimeKeysReach.Alone, coordinator.TimeKeysReach);
                Assert.False(coordinator.HasActiveNavigation);
            }

            AssertItHasTheKeyboard(false);

            coordinator.OnMovieLoaded("SceneNotification", modal);
            AssertItHasTheKeyboard(true);

            modal.IsShown = false;
            AssertItHasTheKeyboard(false);
        }

        /// <summary>
        /// A layer that the game tore down without a word can leave its notice's flag up. Nothing
        /// is on the screen then, and Enter would close nothing: whoever asks first, the notice
        /// has the keyboard no longer, or every key would stay at rest.
        /// </summary>
        [Fact]
        public void ModalOverlay_WhoseLayerIsGone_HasTheKeyboardNoLonger()
        {
            RegisterModalOverlay();
            var asks = new Dictionary<string, Func<NarrationCoordinator, bool>>
            {
                { "the screens' keys", coordinator => coordinator.IsModalOverlayShowing },
                { "a scene's keys", coordinator => coordinator.HasFocusedNavigation },
                { "the map's keys", coordinator => coordinator.MapKeysReach == MapKeysReach.Nothing },
                { "the time keys", coordinator => coordinator.TimeKeysReach == TimeKeysReach.Nothing },
                { "Enter", EnterActsOnANotice },
                { "why a key rests", coordinator => coordinator.StoryNoticeRefusal != null },
            };

            foreach (KeyValuePair<string, Func<NarrationCoordinator, bool>> asked in asks)
            {
                bool isAlive = true;
                var coordinator = CreateCoordinator();
                coordinator.OnMovieLoaded("SceneNotification", new FakeModalOverlayViewModel { IsShown = true }, () => true, () => isAlive);
                Assert.True(asked.Value(coordinator), asked.Key);

                isAlive = false;

                Assert.False(asked.Value(coordinator), asked.Key);
            }
        }

        [Fact]
        public void NonModalOverlays_NeverActivate()
        {
            RegisterObjectiveOverlay();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded(
                "TrainingFieldObjectives", new FakeNoticeViewModel { NoticeContentText = "Objective." });

            Assert.False(EnterActsOnANotice(coordinator));
        }

        /// <summary>
        /// Round 129, the arena's practice fight: the game sets a panel's lines one after
        /// another inside one update, each with its own change event. An overlay that
        /// declares it speaks once a frame, at the upkeep, when all of them are set.
        /// </summary>
        private (FakeNoticeViewModel Panel, NarrationCoordinator Coordinator, List<string> Seen)
            APanelThatSpeaksOncePerFrame(Func<bool>? isAlive = null)
        {
            var seen = new List<string>();
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Panel")
            {
                IsOverlay = true,
                SpeaksOncePerFrame = true,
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

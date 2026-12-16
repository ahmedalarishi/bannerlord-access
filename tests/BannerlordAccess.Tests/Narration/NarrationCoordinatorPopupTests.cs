using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Popup-style screens (e.g. the one-time War Sails/IAP notice): no item list, body text
    /// announced on attach, Enter invokes a VM-level method, and closing restores the screen
    /// underneath — whose movie is never formally released (GlobalLayer teardown skips
    /// ReleaseMovie), hence the context stack.
    /// </summary>
    public class NarrationCoordinatorPopupTests
    {
        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly FakeLogSink _log = new FakeLogSink();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(_log));
        }

        private void RegisterMenuAndNotice()
        {
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Main menu")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemDisabledProperty = "IsDisabled",
                ItemHiddenProperty = "IsHidden",
                ItemActivateMethod = "ExecuteAction",
            });
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Notice")
            {
                AnnounceProperties = new[] { "NoticeContentText" },
                AttachHint = "Press Enter to confirm.",
                ActivateMethod = "ExecuteCloseNotice",
                PopContextOnActivate = true,
            });
        }

        private static FakeMenuViewModel Menu()
        {
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("Campaign"));
            vm.MenuOptions.Add(new FakeMenuOption("Exit"));
            return vm;
        }

        [Fact]
        public void PopupAttach_AnnouncesScreenNameBodyAndHint()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("FullScreenNotice", new FakeNoticeViewModel());

            var last = _screenReader.Announced.Last();
            Assert.Equal(
                "Notice. We have released the War Sails Expansion Pack. Press Enter to confirm.",
                last.Text);
            Assert.Equal(AnnouncementPriority.High, last.Priority);
        }

        [Fact]
        public void PopupOverMenu_TakesNavigationContext_ActivateClosesIt()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();
            var notice = new FakeNoticeViewModel();
            coordinator.OnMovieLoaded("InitialScreen", Menu());
            coordinator.OnMovieLoaded("FullScreenNotice", notice);

            coordinator.Activate();

            Assert.Equal(1, notice.CloseCalls);
        }

        [Fact]
        public void PopupActivate_PopsContext_AndReannouncesRestoredScreen()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", Menu());
            coordinator.OnMovieLoaded("FullScreenNotice", new FakeNoticeViewModel());

            coordinator.Activate();

            Assert.Equal("Main menu", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void AfterPopupCloses_ArrowsDriveTheMenuAgain()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", Menu());
            coordinator.OnMovieLoaded("FullScreenNotice", new FakeNoticeViewModel());
            coordinator.Activate();

            coordinator.MoveNext();

            Assert.Equal("Campaign, 1 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void PopupWithoutList_MoveNext_RereadsTheNotice()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();
            var notice = new FakeNoticeViewModel();
            coordinator.OnMovieLoaded("FullScreenNotice", notice);

            notice.NoticeContentText = "Updated content."; // live re-read, never cached
            coordinator.MoveNext();

            Assert.Equal(
                "Notice. Updated content. Press Enter to confirm.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ReleaseOfTopContext_RestoresPrevious_AndAnnouncesIt()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();
            var notice = new FakeNoticeViewModel();
            coordinator.OnMovieLoaded("InitialScreen", Menu());
            coordinator.OnMovieLoaded("FullScreenNotice", notice);

            coordinator.OnMovieReleased(notice);
            coordinator.Tick();

            Assert.Equal("Main menu", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Campaign, 1 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ReleaseOfBuriedContext_RemovesItSilently_KeepsTop()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();
            var menu = Menu();
            var notice = new FakeNoticeViewModel();
            coordinator.OnMovieLoaded("InitialScreen", menu);
            coordinator.OnMovieLoaded("FullScreenNotice", notice);
            int announcedBefore = _screenReader.Announced.Count;

            coordinator.OnMovieReleased(menu);
            coordinator.Tick();

            Assert.Equal(announcedBefore, _screenReader.Announced.Count);
            coordinator.Activate();
            Assert.Equal(1, notice.CloseCalls);
            Assert.False(coordinator.HasActiveNavigation); // nothing left under the popup
        }

        [Fact]
        public void ReloadingSameViewModel_ReplacesItsStackEntry_NotDuplicates()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();
            var menu = Menu();
            coordinator.OnMovieLoaded("InitialScreen", menu);
            coordinator.OnMovieLoaded("InitialScreen", menu);

            coordinator.MoveNext();
            Assert.Equal("Campaign, 1 of 2", _screenReader.Announced.Last().Text);

            // Releasing once must fully remove it — no ghost duplicate underneath.
            coordinator.OnMovieReleased(menu);
            Assert.False(coordinator.HasActiveNavigation);
        }

        [Fact]
        public void AnnounceOnlyPopup_ActivateIsSafeNoOp_ContextStays()
        {
            // Brightness/exposure calibration popups: the game's own hotkeys handle
            // Enter/Escape and ReleaseMovie pops the context — our Enter must do nothing.
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Calibration")
            {
                AnnounceProperties = new[] { "NoticeContentText" },
                AttachHint = "Press Enter to accept, or Escape to cancel.",
            });
            var coordinator = CreateCoordinator();
            var popup = new FakeNoticeViewModel();
            coordinator.OnMovieLoaded("BrightnessOption", popup);
            int announcedBefore = _screenReader.Announced.Count;

            coordinator.Activate();

            Assert.Equal(0, popup.CloseCalls);
            Assert.Equal(announcedBefore, _screenReader.Announced.Count);
            Assert.True(coordinator.HasActiveNavigation);

            // The game's close path fires ReleaseMovie; that is what frees the context.
            coordinator.OnMovieReleased(popup);
            Assert.False(coordinator.HasActiveNavigation);
        }

        [Fact]
        public void DeadContext_IsPurgedOnNextAction_AndActionDrivesRestoredContext()
        {
            // The Options screen (and others) tear down their layer without firing
            // ReleaseMovie; the dead context must not gate the live screen underneath.
            RegisterMenuAndNotice();
            _registry.Register(typeof(object).FullName!, new ScreenDescriptor("Options stub"), overwrite: false);
            var coordinator = CreateCoordinator();
            bool optionsAlive = true;
            coordinator.OnMovieLoaded("InitialScreen", Menu());
            coordinator.OnMovieLoaded("Options", new object(), isNavigationAvailable: () => optionsAlive, isAlive: () => optionsAlive);

            optionsAlive = false; // screen finalized without ReleaseMovie
            coordinator.MoveNext();

            Assert.Equal("Campaign, 1 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void OnScreenPopped_PurgesDeadTop_AndAnnouncesRestoredScreen()
        {
            RegisterMenuAndNotice();
            _registry.Register(typeof(object).FullName!, new ScreenDescriptor("Options stub"), overwrite: false);
            var coordinator = CreateCoordinator();
            bool optionsAlive = true;
            coordinator.OnMovieLoaded("InitialScreen", Menu());
            coordinator.OnMovieLoaded("Options", new object(), isNavigationAvailable: () => optionsAlive, isAlive: () => optionsAlive);

            optionsAlive = false;
            coordinator.OnScreenPopped();

            Assert.Equal("Main menu", _screenReader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Campaign, 1 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void OnScreenPopped_WithLiveTop_AnnouncesNothing()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("InitialScreen", Menu());
            int before = _screenReader.Announced.Count;

            coordinator.OnScreenPopped();

            Assert.Equal(before, _screenReader.Announced.Count);
        }

        // A static AttachHint beside a DynamicAttachHint is refused at registration now
        // (the dynamic one always won, leaving the static text dead — see
        // ScreenDescriptorValidationTests); the live hint alone is the contract.
        [Fact]
        public void DynamicAttachHint_ReadsLiveState()
        {
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Dialog")
            {
                AnnounceProperties = new[] { "NoticeContentText" },
                DynamicAttachHint = (vm, log) => "Press Enter for Yes, or Escape for No.",
            });
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("SingleQueryPopup", new FakeNoticeViewModel());

            Assert.Equal(
                "Dialog. We have released the War Sails Expansion Pack. Press Enter for Yes, or Escape for No.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void DynamicAttachHint_ReturningNull_OmitsTheHint()
        {
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Dialog")
            {
                AnnounceProperties = new[] { "NoticeContentText" },
                DynamicAttachHint = (vm, log) => null,
            });
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("SingleQueryPopup", new FakeNoticeViewModel());

            Assert.Equal(
                "Dialog. We have released the War Sails Expansion Pack.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void MenuActivate_StillUsesItemAction_NotVmLevelActivate()
        {
            RegisterMenuAndNotice();
            var coordinator = CreateCoordinator();
            var menu = Menu();
            coordinator.OnMovieLoaded("InitialScreen", menu);
            coordinator.MoveNext();

            coordinator.Activate();

            Assert.Equal(1, menu.MenuOptions[0].Activations);
        }
    }
}

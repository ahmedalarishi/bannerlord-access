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
    /// Embedded popups (the clan screen's card selection for leaders, governors,
    /// workshops) never load their own movie, so the universal hook cannot see them.
    /// Instead: when an item activation makes the declared popup visible, a synthetic
    /// context opens over it — browsable like any screen — and a live visibility
    /// probe pops it the moment the game closes it (native Done or Escape).
    /// </summary>
    public class NarrationCoordinatorActivationPopupTests
    {
        private sealed class FakeCard
        {
            public FakeCard(string title)
            {
                Title = title;
            }

            public string Title { get; }

            public bool IsDisabled { get; set; }

            public bool IsSelected { get; private set; }

            public void ExecuteSelect() => IsSelected = true;
        }

        private sealed class FakeCardPopup
        {
            public string Title { get; set; } = "Choose the new leader";

            public string ActionResult { get; set; } = string.Empty;

            public bool IsVisible { get; set; }

            public List<FakeCard> Items { get; } = new List<FakeCard>();
        }

        private sealed class FakeParty
        {
            public FakeParty(FakeCardPopup popup, string name)
            {
                Popup = popup;
                Name = name;
            }

            private FakeCardPopup Popup { get; }

            public string Name { get; }

            public void ExecuteChangeLeader() => Popup.IsVisible = true;
        }

        private sealed class FakeClanScreen
        {
            public FakeCardPopup CardSelectionPopup { get; } = new FakeCardPopup();

            public List<FakeParty> Parties { get; } = new List<FakeParty>();
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private static ScreenDescriptor CardPopupDescriptor()
        {
            return new ScreenDescriptor("Selection")
            {
                AnnounceProperties = new[] { "Title" },
                AttachHint = "Space selects, Enter confirms.",
                ListPropertyName = "Items",
                ItemTextProperty = "Title",
                ItemDisabledProperty = "IsDisabled",
                ItemSelectedProperty = "IsSelected",
                ItemActivateMethod = "ExecuteSelect",
                AnnounceCurrentAfterActivate = true,
                ActivateAnnounceScreenProperties = new[] { "ActionResult" },
                SuppressEnterActivation = true,
            };
        }

        private NarrationCoordinator CreateCoordinator()
        {
            _registry.Register(typeof(FakeClanScreen).FullName!, new ScreenDescriptor("Clan")
            {
                ListPropertyName = "Parties",
                ItemTextProperty = "Name",
                ItemActivateMethod = "ExecuteChangeLeader",
                ActivationPopupProperty = "CardSelectionPopup",
                ActivationPopupDescriptor = CardPopupDescriptor(),
            });
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private (NarrationCoordinator Coordinator, FakeClanScreen Screen) LoadClanScreen()
        {
            var coordinator = CreateCoordinator();
            var screen = new FakeClanScreen();
            screen.Parties.Add(new FakeParty(screen.CardSelectionPopup, "Garrison of Seonon"));
            screen.CardSelectionPopup.Items.Add(new FakeCard("Aldric"));
            screen.CardSelectionPopup.Items.Add(new FakeCard("Mared"));
            coordinator.OnMovieLoaded("ClanScreen", screen);
            return (coordinator, screen);
        }

        [Fact]
        public void ActivationThatOpensThePopup_PushesItsContextAndAnnouncesIt()
        {
            var (coordinator, _) = LoadClanScreen();
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();

            Assert.Equal(
                "Selection. Choose the new leader. Space selects, Enter confirms.",
                _screenReader.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("Aldric, 1 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ActivationWithoutAPopup_DoesNotPushAnything()
        {
            var (coordinator, screen) = LoadClanScreen();
            // This activation opens the popup only through the fake; simulate an action
            // that does nothing popup-related by keeping visibility false.
            screen.Parties.Clear();
            var inertPopup = new FakeCardPopup();
            screen.Parties.Add(new FakeParty(inertPopup, "Caravan of Marunath")); // flips a DIFFERENT popup
            coordinator.MoveNext();
            int contextsBefore = _screenReader.Announced.Count;

            coordinator.ActivateCurrentItem();

            // The declared popup stayed invisible: no push, no announcement.
            Assert.Equal(contextsBefore, _screenReader.Announced.Count);
        }

        [Fact]
        public void SelectingACard_AnnouncesItAndTheLiveActionResult()
        {
            var (coordinator, screen) = LoadClanScreen();
            coordinator.MoveNext();
            coordinator.ActivateCurrentItem(); // popup open
            coordinator.MoveNext(); // Aldric

            screen.CardSelectionPopup.ActionResult = "Aldric will lead the garrison.";
            coordinator.ActivateCurrentItem();

            Assert.Equal(
                "Aldric, selected, 1 of 2. Aldric will lead the garrison.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void GameClosingThePopup_PurgesItsContext_AndKeysReturnToTheScreen()
        {
            var (coordinator, screen) = LoadClanScreen();
            coordinator.MoveNext();
            coordinator.ActivateCurrentItem(); // popup open

            screen.CardSelectionPopup.IsVisible = false; // native Done or Escape closed it

            coordinator.MoveNext();
            Assert.Equal("Garrison of Seonon, 1 of 1", _screenReader.Announced.Last().Text);
        }

        private sealed class FakeActiveFlagPopup
        {
            public string Title { get; set; } = "Choose a perk";

            public bool IsActive { get; set; }

            public List<FakeCard> Items { get; } = new List<FakeCard>();
        }

        private sealed class FakePerkRow
        {
            private readonly FakeActiveFlagPopup _popup;

            public FakePerkRow(FakeActiveFlagPopup popup, string name)
            {
                _popup = popup;
                Name = name;
            }

            public string Name { get; }

            public void ExecuteStartSelection() => _popup.IsActive = true;
        }

        private sealed class FakeSheet
        {
            public FakeActiveFlagPopup PerkSelection { get; } = new FakeActiveFlagPopup();

            public List<FakePerkRow> Rows { get; } = new List<FakePerkRow>();
        }

        [Fact]
        public void PopupVisibilityProperty_IsConfigurable()
        {
            // The perk chooser signals with IsActive, not IsVisible.
            _registry.Register(typeof(FakeSheet).FullName!, new ScreenDescriptor("Character sheet")
            {
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
                ItemActivateMethod = "ExecuteStartSelection",
                ActivationPopupProperty = "PerkSelection",
                ActivationPopupVisibleProperty = "IsActive",
                ActivationPopupDescriptor = CardPopupDescriptor(),
            });
            var sheet = new FakeSheet();
            sheet.Rows.Add(new FakePerkRow(sheet.PerkSelection, "One Handed"));
            sheet.PerkSelection.Items.Add(new FakeCard("Basher"));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("CharacterDeveloper", sheet);
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();
            Assert.StartsWith("Selection. Choose a perk.", _screenReader.Announced.Last().Text);

            sheet.PerkSelection.IsActive = false; // the game closed it
            coordinator.MoveNext();
            Assert.Equal("One Handed, 1 of 1", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void EnterOnThePopup_IsLeftToTheGame()
        {
            var (coordinator, screen) = LoadClanScreen();
            coordinator.MoveNext();
            coordinator.ActivateCurrentItem();
            coordinator.MoveNext(); // Aldric focused

            coordinator.Activate(); // Enter: native Done handles confirmation

            Assert.False(screen.CardSelectionPopup.Items[0].IsSelected);
        }

        /// <summary>
        /// Round 91, the user's ask: closing the role popup said nothing, so the player
        /// could not tell whether Enter assigned the hero or Escape canceled. The game
        /// closes the popup on the key's release (GauntletClanScreen: IsHotKeyReleased);
        /// the press arms what to say, and the close speaks it.
        /// </summary>
        private (NarrationCoordinator Coordinator, FakeClanScreen Screen) LoadClanScreenWithCloseWords(
            System.Func<int, string?>? rowOutcome)
        {
            ScreenDescriptor popup = CardPopupDescriptor();
            popup.PopupConfirmedAnnouncement = "Done.";
            popup.PopupCanceledAnnouncement = "Canceled.";
            _registry.Register(typeof(FakeClanScreen).FullName!, new ScreenDescriptor("Clan")
            {
                CustomListSource = (viewModel, log) =>
                {
                    var screen = (FakeClanScreen)viewModel;
                    return new ListSource(
                        count: () => screen.Parties.Count,
                        textAt: index => screen.Parties[index].Name,
                        isDisabledAt: _ => false,
                        isHiddenAt: _ => false,
                        activateAt: index => screen.Parties[index].ExecuteChangeLeader(),
                        popupOutcomeAt: rowOutcome);
                },
                ActivationPopupProperty = "CardSelectionPopup",
                ActivationPopupDescriptor = popup,
            });
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            var clan = new FakeClanScreen();
            clan.Parties.Add(new FakeParty(clan.CardSelectionPopup, "Garrison of Seonon"));
            clan.CardSelectionPopup.Items.Add(new FakeCard("Aldric"));
            clan.CardSelectionPopup.Items.Add(new FakeCard("Mared"));
            coordinator.OnMovieLoaded("ClanScreen", clan);
            coordinator.MoveNext();
            coordinator.ActivateCurrentItem(); // the popup opens
            return (coordinator, clan);
        }

        [Fact]
        public void EscapeThatClosesThePopup_SaysCanceled()
        {
            var (coordinator, clan) = LoadClanScreenWithCloseWords(rowOutcome: null);

            coordinator.NoteEscapePressed();
            clan.CardSelectionPopup.IsVisible = false; // the game cancels on release
            coordinator.Tick();

            Assert.Equal(("Canceled.", AnnouncementPriority.Interrupt), _screenReader.Announced.Last());
        }

        /// <summary>
        /// Round 162: what the game says as it takes the choice is heard before the popup's own
        /// word. What it said before the key does not hold that word up.
        /// </summary>
        [Theory]
        [InlineData(true, true)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public void ThePopupsWord_WaitsBehindWhatTheGameSaysOfTheKey(bool isEnter, bool atTheKey)
        {
            var (coordinator, clan) = LoadClanScreenWithCloseWords(rowOutcome: null);
            coordinator.SayMessage("Something from before.");

            if (isEnter)
            {
                coordinator.Activate();
            }
            else
            {
                coordinator.NoteEscapePressed();
            }

            if (atTheKey)
            {
                coordinator.SayMessage("Aldric joined the party.");
            }

            clan.CardSelectionPopup.IsVisible = false;
            coordinator.Tick();

            Assert.Equal(
                (isEnter ? "Done." : "Canceled.", atTheKey ? AnnouncementPriority.High : AnnouncementPriority.Interrupt),
                _screenReader.Announced.Last());
        }

        [Fact]
        public void EnterThatClosesThePopup_SpeaksWhatTheRowItOpenedFromSaysNow()
        {
            var (coordinator, clan) = LoadClanScreenWithCloseWords(
                rowOutcome: index => index == 0 ? "Aldric assigned as Scout." : null);
            coordinator.MoveNext();
            coordinator.ActivateCurrentItem(); // Aldric selected

            coordinator.Activate(); // Enter: the game's Done
            clan.CardSelectionPopup.IsVisible = false;
            coordinator.Tick();

            Assert.Equal(("Aldric assigned as Scout.", AnnouncementPriority.Interrupt), _screenReader.Announced.Last());
        }

        [Fact]
        public void EnterThatClosesThePopup_FallsBackToThePopupsOwnWord()
        {
            var (coordinator, clan) = LoadClanScreenWithCloseWords(rowOutcome: null);

            coordinator.Activate();
            clan.CardSelectionPopup.IsVisible = false;
            coordinator.Tick();

            Assert.Equal("Done.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void APopupStillOpenAfterEnter_SaysNothing_AndALaterEscapeIsWhatClosesIt()
        {
            // Done can be refused (nothing chosen) or interrupted by the game's own
            // question (the "Maximum Roles Reached" Yes/No); the popup then stays up.
            var (coordinator, clan) = LoadClanScreenWithCloseWords(rowOutcome: null);
            coordinator.Activate();
            int spoken = _screenReader.Announced.Count;
            coordinator.Tick();
            Assert.Equal(spoken, _screenReader.Announced.Count);

            coordinator.NoteEscapePressed();
            clan.CardSelectionPopup.IsVisible = false;
            coordinator.Tick();

            Assert.Equal("Canceled.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void BrowsingAfterEnter_ForgetsIt_SoAnUnrelatedCloseStaysQuiet()
        {
            var (coordinator, clan) = LoadClanScreenWithCloseWords(rowOutcome: null);
            coordinator.Activate(); // refused by the game: the popup stays
            coordinator.MoveNext(); // the player browses on
            int spoken = _screenReader.Announced.Count;

            clan.CardSelectionPopup.IsVisible = false; // closed some other way (a mouse click)
            coordinator.Tick();

            Assert.Equal(spoken, _screenReader.Announced.Count);
        }

        [Fact]
        public void APopupWithoutCloseWords_ClosesSilentlyAsBefore()
        {
            var (coordinator, screen) = LoadClanScreen();
            coordinator.MoveNext();
            coordinator.ActivateCurrentItem(); // popup open
            coordinator.NoteEscapePressed();
            int spoken = _screenReader.Announced.Count;

            screen.CardSelectionPopup.IsVisible = false;
            coordinator.Tick();

            Assert.Equal(spoken, _screenReader.Announced.Count);
        }
    }
}

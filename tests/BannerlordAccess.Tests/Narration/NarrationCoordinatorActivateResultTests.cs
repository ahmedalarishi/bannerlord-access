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
    /// Round 68 mechanics: a source's ActivateForResultAt speaks the activation's own
    /// outcome (a bookmark toggled, a board move made) instead of the row text; a
    /// descriptor's AnnounceBody joins the attach announcement; a companion's live
    /// ViewModel is reachable by name for game-side readers.
    /// </summary>
    public class NarrationCoordinatorActivateResultTests
    {
        private sealed class FakeScreen
        {
        }

        private sealed class FakeTurnScreen
        {
            public string TurnOwnerText { get; set; } = "Your Turn";
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private int _plainActivations;

        private NarrationCoordinator LoadList(string? outcome)
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Screen")
            {
                CustomListSource = (vm, log) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Row",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => _plainActivations++,
                    itemAt: _ => vm,
                    activateForResultAt: _ => outcome),
                AnnounceCurrentAfterActivate = true,
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(_sink));
            coordinator.OnMovieLoaded("Movie", new FakeScreen());
            coordinator.MoveNext();
            return coordinator;
        }

        [Fact]
        public void AReportedOutcomeIsSpokenInsteadOfTheRow()
        {
            LoadList("Bookmarked.").ActivateCurrentItem();

            Assert.Equal("Bookmarked.", _reader.Announced.Last().Text);
            Assert.Equal(0, _plainActivations);
        }

        /// <summary>A perk's two effects have a blank line between them. A log is read line by line, so what they say stands in one, as the spoken line does.</summary>
        [Fact]
        public void TheLogHasWhatARowSaysOnOneLine()
        {
            LoadList("Quick Draw. Faster aim.\n \nMore damage.").ActivateCurrentItem();

            Assert.Contains((LogLevel.Debug, "Activated 'Screen' row: Quick Draw. Faster aim. More damage."), _sink.Entries);
        }

        [Fact]
        public void ANullOutcomeFallsThroughToThePlainActivation()
        {
            LoadList(null).ActivateCurrentItem();

            Assert.Equal(1, _plainActivations);
            Assert.DoesNotContain(_reader.Announced, a => a.Text == "Bookmarked.");
        }

        private sealed class FakeOffer
        {
        }

        /// <summary>
        /// Accepts an offer whose screen the game takes away while the press runs, as it does with
        /// an offer of marriage (round 160).
        /// </summary>
        /// <param name="beneath">The screen under it; null on the bare map.</param>
        /// <param name="whatTheGameDoes">Within the press, before the screen goes.</param>
        private List<(string Text, AnnouncementPriority Priority)> SaidAfterAccepting(object? beneath, Action<NarrationCoordinator> whatTheGameDoes)
        {
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            var offer = new FakeOffer();
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("The game's dialog"));
            _registry.Register(typeof(FakeTurnScreen).FullName!, new ScreenDescriptor("The town"));
            _registry.Register(typeof(FakeOffer).FullName!, new ScreenDescriptor("Offer")
            {
                CustomListSource = (_, __) => PanelRow.ToSource(() => new List<PanelRow>
                {
                    new PanelRow(() => "Accept", activateForResult: () =>
                    {
                        whatTheGameDoes(coordinator);
                        coordinator.OnMovieReleased(offer);
                        return "Offer accepted.";
                    }),
                }),
            });
            if (beneath != null)
            {
                coordinator.OnMovieLoaded("Beneath", beneath);
            }

            coordinator.OnMovieLoaded("Offer", offer);
            coordinator.MoveNext();
            _reader.Announced.Clear();

            coordinator.ActivateCurrentItem();
            coordinator.Tick();
            return _reader.Announced;
        }

        /// <summary>A line of the game's own message log, such as a relation that has changed, comes in the same press, and is not cut off.</summary>
        [Fact]
        public void WhereThePressTookItsScreenAway_TheOutcomeIsHeardOnTheBareMap_BehindWhatTheGameSaid()
        {
            List<(string, AnnouncementPriority)> said = SaidAfterAccepting(null, _ => _reader.Announce("Your relation is increased."));

            Assert.Equal(
                new[] { ("Your relation is increased.", AnnouncementPriority.Normal), ("Offer accepted.", AnnouncementPriority.High) }, said);
        }

        [Fact]
        public void WhereThePressTookItsScreenAway_TheOutcomeIsHeardBeforeTheScreenThatIsBack()
        {
            List<(string Text, AnnouncementPriority)> said = SaidAfterAccepting(new FakeTurnScreen(), _ => { });

            Assert.Equal(new[] { "Offer accepted.", "The town" }, said.Select(line => line.Text));
        }

        /// <summary>The game answers the press with a dialog of its own. That says what came of it.</summary>
        [Fact]
        public void WhereThePressOpenedSomethingElse_ThatSpeaksAlone()
        {
            List<(string Text, AnnouncementPriority)> said = SaidAfterAccepting(
                new FakeTurnScreen(), coordinator => coordinator.OnMovieLoaded("Dialog", new FakeScreen()));

            Assert.Equal(new[] { "The game's dialog" }, said.Select(line => line.Text));
        }

        [Fact]
        public void TheAnnounceBodyJoinsTheAttachAnnouncement()
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Board game")
            {
                AnnounceBody = (vm, log) => "Opponent moved from B2 to B3.",
                AttachHint = "Arrows browse.",
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));

            coordinator.OnMovieLoaded("Movie", new FakeScreen());

            Assert.Equal("Board game. Opponent moved from B2 to B3. Arrows browse.", _reader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 95 (the user's ask, from their own board game: "Your Turn. Opponent moved
        /// from A2 to A1." should say the move first): an announce lead is what just
        /// happened, spoken before the screen's own text; the announce body stays after it.
        /// </summary>
        [Fact]
        public void TheAnnounceLeadIsSpokenBeforeTheScreensOwnText()
        {
            string? lead = null;
            _registry.Register(typeof(FakeTurnScreen).FullName!, new ScreenDescriptor("Board game")
            {
                AnnounceProperties = new[] { "TurnOwnerText" },
                AnnounceLead = (vm, log) => lead,
                AnnounceBody = (vm, log) => "Dice 3.",
                ReannounceOnPropertyChange = new[] { "TurnOwnerText" },
                ScreenNameSpeech = ScreenNameSpeech.NotOnChanges,
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            var screen = new FakeTurnScreen();
            coordinator.OnMovieLoaded("Movie", screen);
            Assert.Equal("Board game. Your Turn. Dice 3.", _reader.Announced.Last().Text);

            lead = "Opponent moved from A2 to A1.";
            coordinator.OnViewModelPropertyChanged(screen, "TurnOwnerText");

            Assert.Equal("Opponent moved from A2 to A1. Your Turn. Dice 3.", _reader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 89: a row the source refuses ("No action here.", or the game's own
        /// disabled reason) speaks the refusal at once and plays no activation click —
        /// the click means something happened.
        /// </summary>
        [Fact]
        public void ARefusedRowSpeaksItsReason_WithoutTheActivationClick()
        {
            int clicks = 0;
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Screen")
            {
                CustomListSource = (vm, log) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Polmarc's Party",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => _plainActivations++,
                    activationRefusalAt: _ => "No action here."),
            });
            var coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()), playActivationSound: () => clicks++);
            coordinator.OnMovieLoaded("Movie", new FakeScreen());
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();

            Assert.Equal(("No action here.", AnnouncementPriority.Interrupt), _reader.Announced.Last());
            Assert.Equal(0, _plainActivations);
            Assert.Equal(0, clicks);
        }

        /// <summary>
        /// Round 89, from the field log: a map event arrived just as the player pressed
        /// Space, and "Nothing focused" cut the event's description off. With nothing
        /// focused, the answer waits its turn instead of interrupting, and nothing else cuts
        /// that off either. A second press soon after is answered too: the key itself has
        /// silenced the first answer.
        /// </summary>
        [Fact]
        public void SpaceWithNothingFocused_DoesNotInterruptTheScreen()
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Event")
            {
                CustomListSource = (vm, log) => new ListSource(
                    count: () => 1,
                    textAt: _ => "Sound the hunting horn",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => _plainActivations++),
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("Movie", new FakeScreen());

            coordinator.ActivateCurrentItem();

            Assert.Equal(("Nothing focused", AnnouncementPriority.Again), _reader.Announced.Last());
            Assert.Equal(0, _reader.StopCalls);
            Assert.Equal(0, _plainActivations);
        }

        [Fact]
        public void ACompanionViewModelIsReachableByNameWhileLive()
        {
            _registry.Register(typeof(FakeScreen).FullName!, new ScreenDescriptor("Markers")
            {
                CompanionName = "NameMarker",
            });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
            var markers = new FakeScreen();

            coordinator.OnMovieLoaded("NameMarker", markers);

            Assert.Same(markers, coordinator.TryGetCompanionViewModel("NameMarker"));
            Assert.Null(coordinator.TryGetCompanionViewModel("Nothing"));

            coordinator.OnMovieReleased(markers);
            Assert.Null(coordinator.TryGetCompanionViewModel("NameMarker"));
        }
    }
}

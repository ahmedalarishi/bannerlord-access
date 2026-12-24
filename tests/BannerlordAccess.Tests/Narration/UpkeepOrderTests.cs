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
    /// The order of the engine's upkeep (round 169). In every frame NarrationCoordinator.Tick runs
    /// twelve steps. Several of them speak, so their order is the order of speech:
    /// 1. PurgeDeadContexts: what the game took away goes, and what its close came to is said.
    /// 2. LetGoOfEscape: the screen on which the mod's Escape acted is forgotten.
    /// 3. LookAtTheTurn: a turn to the map that is over ends, and later its screen says its name.
    /// 4. LetGoOfTheListLeft: a list that the focus has left closes what it held open in the game.
    /// 5. SayTheWayBack: the screen under one that the game released says its name.
    /// 6. AnnounceScreenBackInCharge: so does a screen that is in charge again without a release.
    /// 7. SayWhatTheClosedLeft: what the close of a popup left.
    /// 8. SayWhatChanged: what changed on a screen that speaks once a frame.
    /// 9. SayTurnedTab: a tab that turned.
    /// 10. SayWhatHappened: what came of a press that the game answered with a question.
    /// 11. GoOnFromARowThatWent: the row that took the place of one that went.
    /// 12. FinishTextEcho: what a text field leaves for the frame after.
    ///
    /// Each two that follow each other have a test here in which both act in the same upkeep. It
    /// holds all that is said in that frame, in its order and with its priority. Where a step says
    /// nothing itself, it holds what another step makes of it.
    ///
    /// One pair has none. LetGoOfEscape, LookAtTheTurn: the first only clears _escapeRanOn. That is
    /// read in SayWhatEscapeCameTo alone, for a screen that a purge or a release has just taken off
    /// the stack. The second gets there only through the purge in IsTurnedToTheMap, while _turned is
    /// set, and that purge finds nothing: the upkeep's own ran right before it. A screen is gone once
    /// its layer has no UIContext, which the game takes from it as it finalizes the layer
    /// (GauntletLayer.ClearContext, read from the game's code, v1.5.7), and nothing between the two
    /// does that. In place of this pair the purge and the look at the turn have a test. So
    /// LetGoOfEscape alone could stand somewhere else, further back, with every test here passing.
    /// </summary>
    public class UpkeepOrderTests
    {
        private const AnnouncementPriority High = AnnouncementPriority.High;
        private const AnnouncementPriority Interrupt = AnnouncementPriority.Interrupt;

        /// <summary>The screen the player is on. Each test declares what it has.</summary>
        private sealed class AScreen
        {
            public string Text { get; set; } = "The gate is shut.";

            public string Tab { get; set; } = "Smelting";

            public bool IsChoosing { get; set; }

            public object Choice { get; } = new object();

            public string Typed { get; set; } = string.Empty;

            public string WhyRefused { get; set; } = string.Empty;

            public List<string> Rows { get; } = new List<string> { "Ada", "Berta", "Cora" };
        }

        /// <summary>Another one, which comes up over it.</summary>
        private sealed class AScreenOver
        {
            public bool Stands { get; set; } = true;

            /// <summary>What Escape runs on it: the game takes the screen away.</summary>
            public void ExecuteLater() => Stands = false;
        }

        /// <summary>A panel beside the screen.</summary>
        private sealed class APanel
        {
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly NarrationCoordinator _engine;
        private readonly AScreen _screen = new AScreen();
        private readonly AScreenOver _over = new AScreenOver();
        private readonly APanel _panel = new APanel();

        /// <summary>What came of a press, until the screen's list is asked for it.</summary>
        private string? _outcome;

        public UpkeepOrderTests()
        {
            _engine = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
        }

        // ---- the game's side ----

        private void Declare<T>(ScreenDescriptor screen) => _registry.Register(typeof(T).FullName!, screen);

        /// <summary>The screen comes up, and the frame it came in is over.</summary>
        private void TheScreenComesUp()
        {
            _engine.OnMovieLoaded("the screen", _screen);
            _engine.Tick();
        }

        private void TheOtherComesUpOverIt() => _engine.OnMovieLoaded("the other", _over, () => _over.Stands, () => _over.Stands);

        /// <summary>The panel comes up beside the screen, and the player goes into it.</summary>
        private void IntoThePanel()
        {
            _engine.OnMovieLoaded("the panel", _panel);
            _engine.CyclePanelFocus(+1);
            _engine.Tick();
        }

        private void Tell(string property) => _engine.OnViewModelPropertyChanged(_screen, property);

        private void TheTextBecomes(string text)
        {
            _screen.Text = text;
            Tell(nameof(AScreen.Text));
        }

        private void TheTabBecomes(string tab)
        {
            _screen.Tab = tab;
            Tell(nameof(AScreen.Tab));
        }

        /// <summary>The screen's rows, each with its name for its identity, and with the outcome of a press.</summary>
        private ListSource Rows() => PanelRow.ToSource(
            () => _screen.Rows.Select(name => new PanelRow(() => name, identity: name)).ToList(),
            whatHappened: () =>
            {
                string? outcome = _outcome;
                _outcome = null;
                return outcome;
            });

        /// <summary>All that is said in one frame: in what the game and the player do, and in the upkeep behind it.</summary>
        private (string, AnnouncementPriority)[] Frame(Action? happens = null)
        {
            _reader.Announced.Clear();
            happens?.Invoke();
            _engine.Tick();
            return _reader.Announced.ToArray();
        }

        // ---- the pairs ----

        /// <summary>
        /// PurgeDeadContexts, LetGoOfEscape. The mod's Escape closed the screen in front. The purge
        /// finds it gone, and can say what the key came to only while the engine knows where it acted.
        /// </summary>
        [Fact]
        public void A_screen_that_Escape_closed_is_found_gone_before_the_key_is_forgotten()
        {
            Declare<AScreen>(new ScreenDescriptor("Map"));
            Declare<AScreenOver>(new ScreenDescriptor("Notice")
            {
                Escape = new ScreenEscape(nameof(AScreenOver.ExecuteLater)) { HeardIn = new[] { ("AView", "OnFrameTick") }, WhenGone = "Left for later." },
            });
            TheScreenComesUp();
            TheOtherComesUpOverIt();
            _engine.Tick();

            Assert.Equal(new[] { ("Left for later.", High), ("Map", High) }, Frame(() =>
            {
                _engine.NoteEscapeWentDown();
                _engine.NoteEscapeReleasedOn(_over);
            }));
        }

        /// <summary>
        /// PurgeDeadContexts, LookAtTheTurn, for the step between them is nothing to either. A turn
        /// to the map ended by itself. In the frame in which its menu says its name, the game opens a
        /// popup and shuts it at once. That cuts off what is being said, and the name waits behind it.
        /// </summary>
        [Fact]
        public void A_popup_that_the_game_shut_is_said_before_the_menu_that_a_turn_ended_in()
        {
            DeclareAMenuWithATurnToTheMap();
            TheScreenComesUp();
            Assert.Equal(new[] { ("On the map.", Interrupt) }, Frame(_engine.TurnToTheMapOrBack));
            Assert.Empty(Frame(() => _screen.Text = "The gate is open."));
            Assert.Empty(Frame());

            Assert.Equal(new[] { ("Choice", High), ("Choice closed.", Interrupt), ("Menu", High) }, Frame(() =>
            {
                _screen.IsChoosing = true;
                Tell(nameof(AScreen.IsChoosing));
                _screen.IsChoosing = false;
            }));
        }

        /// <summary>A menu over the map, with a turn to it that lasts while the menu shows the same text.</summary>
        private void DeclareAMenuWithATurnToTheMap() => Declare<AScreen>(new ScreenDescriptor("Menu")
        {
            Shows = (menu, _) => ((AScreen)menu).Text,
            GameTimeKeys = (_, _) => false,
            MapTurn = new MapTurn(whyNot: (_, _) => null, onTheMap: _ => "On the map.", atRest: () => "At rest.", noTurn: (_, _) => null),
            AutoPopups = AChoice(),
        });

        /// <summary>
        /// LookAtTheTurn, LetGoOfTheListLeft. The player turns to the map from a panel that holds
        /// something open. The turn still stands as the upkeep looks at it. Then the panel lets go,
        /// and the menu shows something else by that. This ends the turn in the next frame, and the
        /// menu says its name in the third upkeep, counted from that one.
        /// </summary>
        [Fact]
        public void The_turn_to_the_map_is_looked_at_before_the_list_that_was_left_lets_go()
        {
            DeclareAMenuWithATurnToTheMap();
            DeclareAPanelThatOpensTheGate();
            TheScreenComesUp();
            IntoThePanel();

            Assert.Equal(new[] { ("On the map.", Interrupt) }, Frame(_engine.TurnToTheMapOrBack));
            Assert.Equal("The gate is open.", _screen.Text);
            Assert.Empty(Frame());
            Assert.Empty(Frame());
            Assert.Equal(new[] { ("Menu", High) }, Frame());
        }

        /// <summary>
        /// LetGoOfTheListLeft, SayTheWayBack. A screen came up over the panel and went in the same
        /// frame, and the player is back at the menu, which goes by its text. The panel lets go
        /// first, so that text is the one that stands there from now on.
        /// </summary>
        [Fact]
        public void A_list_that_was_left_lets_go_before_the_way_back_is_said()
        {
            Declare<AScreen>(new ScreenDescriptor("Menu") { ScreenNameSpeech = ScreenNameSpeech.Never, AnnounceProperties = new[] { nameof(AScreen.Text) } });
            DeclareAPanelThatOpensTheGate();
            Declare<AScreenOver>(new ScreenDescriptor("Question"));
            TheScreenComesUp();
            IntoThePanel();

            Assert.Equal(new[] { ("Question", High), ("The gate is open.", High) }, Frame(() =>
            {
                TheOtherComesUpOverIt();
                _engine.OnMovieReleased(_over);
            }));
        }

        /// <summary>A panel beside the menu. What it holds open in the game keeps the gate shut.</summary>
        private void DeclareAPanelThatOpensTheGate() => Declare<APanel>(new ScreenDescriptor("Panel")
        {
            SidePanelOf = "Menu",
            CustomListSource = (_, _) => PanelRow.ToSource(
                () => new List<PanelRow> { new PanelRow(() => "A party") }, leave: () => _screen.Text = "The gate is open."),
        });

        /// <summary>
        /// SayTheWayBack, AnnounceScreenBackInCharge. Both would say the name of a screen that is in
        /// front again. The first one puts it in charge, and so the second is silent.
        /// </summary>
        [Fact]
        public void The_screen_under_one_that_was_released_says_its_name_once()
        {
            Declare<AScreen>(new ScreenDescriptor("Map"));
            Declare<AScreenOver>(new ScreenDescriptor("Question"));
            TheScreenComesUp();
            TheOtherComesUpOverIt();
            _engine.Tick();

            Assert.Equal(new[] { ("Map", High) }, Frame(() => _engine.OnMovieReleased(_over)));
        }

        /// <summary>
        /// AnnounceScreenBackInCharge, SayWhatTheClosedLeft. The pause menu stood over a popup, and
        /// both went in one frame, the menu with its layer and without a release. The screen says its
        /// name, and then what the close left.
        /// </summary>
        [Fact]
        public void A_screen_back_in_charge_says_its_name_before_what_a_close_left()
        {
            Declare<AScreen>(new ScreenDescriptor("Party") { AutoPopups = AChoice("Two chosen.") });
            Declare<AScreenOver>(new ScreenDescriptor("Pause menu"));
            TheScreenComesUp();
            TheChoiceOpens();
            TheOtherComesUpOverIt();
            _engine.Tick();

            Assert.Equal(new[] { ("Party", High), ("Two chosen.", High) }, Frame(() =>
            {
                _screen.IsChoosing = false;
                _over.Stands = false;
            }));
        }

        /// <summary>SayWhatTheClosedLeft, SayWhatChanged. A popup closes, and the screen under it changes with that.</summary>
        [Fact]
        public void What_a_close_left_is_said_before_what_changed_on_the_screen()
        {
            Declare<AScreen>(new ScreenDescriptor("Party")
            {
                AutoPopups = AChoice("Two chosen."),
                ReannounceOnPropertyChange = new[] { nameof(AScreen.Text) },
                SpeaksOncePerFrame = true,
                ScreenNameSpeech = ScreenNameSpeech.OnOpenOnly,
                AnnounceProperties = new[] { nameof(AScreen.Text) },
            });
            TheScreenComesUp();
            TheChoiceOpens();
            _engine.Tick();

            Assert.Equal(new[] { ("Two chosen.", High), ("The gate is open.", High) }, Frame(() =>
            {
                _screen.IsChoosing = false;
                Tell(nameof(AScreen.IsChoosing));
                TheTextBecomes("The gate is open.");
            }));
        }

        /// <summary>A popup of the screen's own, up while the screen's flag is, and what its close leaves to say.</summary>
        private static (string, string, ScreenDescriptor)[] AChoice(string? left = null) => new[]
        {
            (nameof(AScreen.Choice), nameof(AScreen.IsChoosing), new ScreenDescriptor("Choice")
            {
                PopupFlagOnHost = true,
                PopupClosedText = (_, _) => left,
            }),
        };

        /// <summary>The popup opens, and a key of the player's reaches it: one that closed before any would say so.</summary>
        private void TheChoiceOpens()
        {
            _screen.IsChoosing = true;
            Tell(nameof(AScreen.IsChoosing));
            _engine.ReadCurrent();
        }

        /// <summary>
        /// SayWhatChanged, SayTurnedTab. The screen's text changes in the frame in which its tab
        /// turns. The tab comes last, and cuts off the text that was said just before it.
        /// </summary>
        [Fact]
        public void What_changed_on_a_screen_is_said_before_the_tab_that_turned()
        {
            Declare<AScreen>(WithTabs(new ScreenDescriptor("Smithy")
            {
                ReannounceOnPropertyChange = new[] { nameof(AScreen.Text) },
                SpeaksOncePerFrame = true,
                ScreenNameSpeech = ScreenNameSpeech.OnOpenOnly,
                AnnounceProperties = new[] { nameof(AScreen.Text) },
            }));
            TheScreenComesUp();

            Assert.Equal(new[] { ("The gate is open.", High), ("Forging", Interrupt) }, Frame(() =>
            {
                TheTabBecomes("Forging");
                TheTextBecomes("The gate is open.");
            }));
        }

        /// <summary>The screen has tabs, which the game's own keys turn as well.</summary>
        private static ScreenDescriptor WithTabs(ScreenDescriptor screen)
        {
            screen.TabSwitch = (_, _, _) => false;
            screen.TabChangeProperty = nameof(AScreen.Tab);
            screen.TabAnnounce = (shown, _) => ((AScreen)shown).Tab;
            return screen;
        }

        /// <summary>SayTurnedTab, SayWhatHappened. The tab cuts off what is being said, so an outcome waits behind it.</summary>
        [Fact]
        public void A_tab_that_turned_is_said_before_what_came_of_a_press()
        {
            Declare<AScreen>(WithTabs(new ScreenDescriptor("Smithy") { CustomListSource = (_, _) => Rows() }));
            TheScreenComesUp();

            Assert.Equal(new[] { ("Forging", Interrupt), ("Smelted.", High) }, Frame(() =>
            {
                TheTabBecomes("Forging");
                _outcome = "Smelted.";
            }));
        }

        /// <summary>SayWhatHappened, GoOnFromARowThatWent. What came of a press took the row under the cursor away.</summary>
        [Fact]
        public void What_came_of_a_press_is_said_before_the_row_that_took_the_place_of_one_that_went()
        {
            Declare<AScreen>(new ScreenDescriptor("Notices") { CustomListSource = (_, _) => Rows(), GoesOnWhenItsRowGoes = true });
            TheScreenComesUp();
            _engine.MoveNext();

            Assert.Equal(new[] { ("Put away.", High), ("Berta, 1 of 2", High) }, Frame(() =>
            {
                _screen.Rows.Remove("Ada");
                _outcome = "Put away.";
            }));
        }

        /// <summary>GoOnFromARowThatWent, FinishTextEcho. A letter leaves other rows, and the game has a reason against the text.</summary>
        [Fact]
        public void The_row_that_took_the_place_of_one_that_went_is_said_before_the_reason_against_a_text()
        {
            Declare<AScreen>(new ScreenDescriptor("Search")
            {
                CustomListSource = (_, _) => Rows(),
                GoesOnWhenItsRowGoes = true,
                TextEchoProperty = nameof(AScreen.Typed),
                TextEchoValidationProperty = nameof(AScreen.WhyRefused),
            });
            TheScreenComesUp();
            _engine.MoveNext();

            Assert.Equal(new[] { ("b", Interrupt), ("Berta, 1 of 1", High), ("Too short.", High) }, Frame(() =>
            {
                _screen.Typed = "b";
                Tell(nameof(AScreen.Typed));
                _screen.Rows.RemoveAll(name => name != "Berta");
                _screen.WhyRefused = "Too short.";
            }));
        }
    }
}

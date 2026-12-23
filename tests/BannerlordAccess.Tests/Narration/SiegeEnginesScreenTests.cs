using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The engines and the walls of the player's siege (round 163, the owner's choice): the places
    /// that the map shows as circles over the town, and the choice that a click on one opens. It is a
    /// screen of the mod's own, opened from a row of the siege's menu. These tests run it through the
    /// mod's own key tables, over a stand-in for the game's view with a siege behind it.
    /// </summary>
    public class SiegeEnginesScreenTests : ScreenBuilderTests
    {
        private const string TheHint =
            "Up and Down browse. Space on a place of yours chooses what is built there. Period reads more. Left goes back, Escape closes.";

        private const string AskedFirst = "This throws away the Battering Ram, 40% built. Enter does it, Escape keeps it.";

        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeModalHost _host = new FakeModalHost();
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly FakePlayerSiege _state = new FakePlayerSiege();
        private readonly KeyModes _modes = new KeyModes();
        private readonly List<string> _sounds = new List<string>();
        private readonly NarrationCoordinator _coordinator;
        private readonly NavigationHotkeys _keys;
        private readonly OwnScreenHotkeys _ownKeys;
        private readonly SiegeEnginesScreen _screen;
        private FakeSiegeInTheCampaign _siege = null!;
        private FakeMapSiege? _view;
        private string? _inTheWay;

        public SiegeEnginesScreenTests()
        {
            _state.CampIsAt(1f);
            TheSiegeIs(playerDefends: false);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(SiegeEnginesScreen).FullName!, SiegeEnginesScreen.CreateDescriptor());
            _coordinator = new NarrationCoordinator(_speech, registry, Log, playGameSound: _sounds.Add);
            _keys = KeyTables.Navigation(_coordinator, _input, new KeyBindings(KeyActions.All), _modes);
            _screen = new SiegeEnginesScreen(
                _state,
                () => _view,
                _ => typeof(FakeSiegeTooltipHelper),
                new KeyQuestion(_input, _modes),
                _speech,
                Log,
                _host,
                shown => _coordinator.OnMovieLoaded("SiegeEngines", shown, () => true, () => shown.IsOpen),
                hidden => _coordinator.OnMovieReleased(hidden),
                () => _inTheWay,
                () => _coordinator.IsOnTop(_screen!));
            _ownKeys = KeyTables.FromAMenu(_input, _screen, modes: _modes);
        }

        private void TheSiegeIs(bool playerDefends)
        {
            _siege = new FakeSiegeInTheCampaign(playerDefends);
            _view = new FakeMapSiege(_siege);
            Commands(true);
        }

        private void Commands(bool playerCommands)
        {
            _siege.PlayerCommands = playerCommands;
            _state.PlayerCommands = playerCommands;
        }

        /// <summary>One frame of the game: the screens' keys, then the list's own, then the narration's upkeep.</summary>
        private void Frame()
        {
            _keys.Tick(1f / 60f);
            _ownKeys.Tick();
            _screen.Tick();
            _coordinator.Tick();
        }

        /// <summary>A key goes down in one frame and comes up in the next.</summary>
        private void Press(Key key)
        {
            _input.Press(key);
            Frame();
            _input.Press();
            Frame();
        }

        /// <summary>What a press says, from the key's own frame to the one after it is up.</summary>
        private string[] SaidBy(Key key)
        {
            int before = _speech.Announced.Count;
            Press(key);
            Frame();
            return _speech.Announced.Skip(before).Select(line => line.Text).ToArray();
        }

        /// <summary>The menu's row was pressed: the list opens with the key still down, and the key comes up.</summary>
        private void Open()
        {
            _input.Hold(Key.Space);
            _screen.Toggle();
            Frame();
            _input.LetGo(Key.Space);
            _input.Press();
            Frame();
        }

        /// <summary>The cursor stands on the first row that begins so. The list is opened first where it is not up.</summary>
        private void StandOn(string row)
        {
            if (!_screen.IsOpen)
            {
                Open();
            }

            Press(Key.Home);
            for (int step = 0; step < 40; step++)
            {
                Press(Key.Down);
                if (LastSpoken.StartsWith(row, StringComparison.Ordinal))
                {
                    return;
                }
            }

            Assert.Fail($"No row begins with '{row}'.");
        }

        private string LastSpoken => _speech.Announced.Last().Text;

        private FakeSiegeEngine PutTheRam(float progress)
        {
            var ram = new FakeSiegeEngine(FakeSiegeEngineType.Ram, progress);
            _siege.Put(FakeSiegePlaceType.AttackerRamSiegeMachine, 0, ram);
            return ram;
        }

        private bool TheGamesChoiceIsOpen => _view!.ProductionController.IsEnabled;

        // ---- opening and closing ----

        [Fact]
        public void ItOpensWithTheKeyboardToItself_AndNamesItselfAndItsKeys()
        {
            Open();

            Assert.True(_screen.IsOpen);
            Assert.True(_host.IsHeld);
            Assert.Equal("The siege engines", _host.AskedFor);
            Assert.Equal(new[] { "Siege engines. " + TheHint }, _speech.Announced.Select(line => line.Text));
        }

        /// <summary>Another lord commands: what the hint names works for the player too.</summary>
        [Fact]
        public void WhoDoesNotCommand_HearsOfNoSpace()
        {
            Commands(false);

            Open();

            Assert.Equal(
                new[] { "Siege engines. Up and Down browse. Period reads more. Left or Escape closes." },
                _speech.Announced.Select(line => line.Text));
        }

        /// <summary>
        /// The row that opens it is in the siege's menu only while there is something to read, and
        /// not once the fight has gone into the lord's hall: the game takes no choice there.
        /// </summary>
        [Theory]
        [InlineData("no view")]
        [InlineData("no siege")]
        [InlineData("in the lord's hall")]
        public void WhereThereIsNothingToChoose_ItHasNoRowInTheMenu_AndDoesNotOpen(string why)
        {
            Assert.Equal("Siege engines", _screen.NameNow());
            _view = why == "no view" ? null : _view;
            _state.IsInTheLordsHall = why == "in the lord's hall";
            _state.Now = why == "no siege" ? null : _state.Now;

            Assert.Null(_screen.NameNow());
            Open();

            Assert.False(_screen.IsOpen);
            Assert.Equal(0, _host.Taken);
            Assert.Equal(new[] { "The siege engines cannot open right now." }, _speech.Announced.Select(line => line.Text));
        }

        [Fact]
        public void SomethingElseOfTheModsMayRefuseIt()
        {
            _inTheWay = "Close the options first.";

            Open();

            Assert.False(_screen.IsOpen);
            Assert.Equal("Close the options first.", LastSpoken);
        }

        /// <summary>Left goes back to the menu from every row of the list, as from the choice to the list, and Escape does everywhere.</summary>
        [Theory]
        [InlineData(Key.Escape, null)]
        [InlineData(Key.Left, null)]
        [InlineData(Key.Left, "Your siege engines")]
        [InlineData(Key.Left, "Ram's place")]
        [InlineData(Key.Left, "Wall 1")]
        [InlineData(Key.Left, "Place 1")]
        public void LeftAndEscapeCloseIt_AndTheKeyboardIsTheGamesAgain(Key key, string? from)
        {
            Open();
            if (from != null)
            {
                StandOn(from);
            }

            Assert.Equal(new[] { "Siege engines closed." }, SaidBy(key));

            Assert.False(_screen.IsOpen);
            Assert.False(_host.IsHeld);
        }

        /// <summary>The key that closes it is up before the game has its keyboard back, also where Shift or Ctrl is held with it.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData(Key.LeftShift)]
        [InlineData(Key.LeftControl)]
        public void LeftClosesIt_OnlyAsItComesUp(Key? held)
        {
            StandOn("Ram's place");
            if (held != null)
            {
                _input.Hold(held.Value);
            }

            _input.Press(Key.Left);
            Frame();
            Assert.True(_screen.IsOpen);

            _input.Press();
            _input.Hold(Key.Left);
            Frame();
            Assert.True(_screen.IsOpen);

            _input.LetGo(Key.Left);
            _input.Press();
            Frame();
            Assert.False(_screen.IsOpen);
        }

        [Fact]
        public void RightDoesNothing()
        {
            StandOn("Ram's place");

            Assert.Empty(SaidBy(Key.Right));
            Assert.True(_screen.IsOpen);
        }

        /// <summary>The siege ended, or another one's view took the place of this one's.</summary>
        [Fact]
        public void AsTheGamesViewGoes_ItGoesToo_AndCutsNothingOff()
        {
            Open();

            _view = new FakeMapSiege(_siege);
            Frame();

            Assert.False(_screen.IsOpen);
            Assert.Equal("Siege engines closed.", LastSpoken);
            Assert.Equal(AnnouncementPriority.Normal, _speech.Announced.Last().Priority);
        }

        // ---- the rows ----

        /// <summary>Their own side first, then the walls, then the other side. The game's order follows the camera and says nothing.</summary>
        [Fact]
        public void TheBesiegers_ReadTheirPlaces_ThenTheWalls_ThenTheDefenders()
        {
            Open();

            var rows = new List<string>();
            for (int row = 0; row < 16; row++)
            {
                rows.Add(Assert.Single(SaidBy(Key.Down)));
            }

            Assert.Equal(
                new[]
                {
                    "Your siege engines, heading, 1 of 16",
                    "Ram's place: Empty, 2 of 16",
                    "Tower's place 1: Empty, 3 of 16",
                    "Tower's place 2: Empty, 4 of 16",
                    "Ranged place 1: Empty, 5 of 16",
                    "Ranged place 2: Empty, 6 of 16",
                    "Ranged place 3: Empty, 7 of 16",
                    "Ranged place 4: Empty, 8 of 16",
                    "Walls, heading, 9 of 16",
                    "Wall 1, Hit Points: 85% (425 / 500), 10 of 16",
                    "Wall 2, Breached, 11 of 16",
                    "Enemy siege engines, heading, 12 of 16",
                    "Place 1: Empty, 13 of 16",
                    "Place 2: Empty, 14 of 16",
                    "Place 3: Empty, 15 of 16",
                    "Place 4: Empty, 16 of 16",
                },
                rows);
        }

        /// <summary>A heading over nothing would send H to a place where there is nothing.</summary>
        [Fact]
        public void APartWithNothingInIt_HasNoHeading()
        {
            _view!.PointsOfInterest.RemoveAll(place => place.Type == FakeSiegePlaceType.WallSection);
            StandOn("Ranged place 4");

            Assert.Equal(new[] { "Enemy siege engines, heading, 9 of 13" }, SaidBy(Key.Down));
        }

        [Fact]
        public void TheBesieged_ReadTheirOwnPlacesFirst()
        {
            TheSiegeIs(playerDefends: true);
            _siege.Put(FakeSiegePlaceType.AttackerTowerSiegeMachine, 2, new FakeSiegeEngine(FakeSiegeEngineType.Tower, progress: 0.4f));
            Open();

            Assert.Equal(new[] { "Your siege engines, heading, 1 of 16" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Place 1: Empty, 2 of 16" }, SaidBy(Key.Down));
            StandOn("Walls");
            Assert.EndsWith("6 of 16", LastSpoken);
            StandOn("Enemy siege engines");
            Assert.EndsWith("9 of 16", LastSpoken);
            StandOn("Tower's place 2");
            Assert.Equal("Tower's place 2: Siege Tower, In Progress: 40%, 12 of 16", LastSpoken);
        }

        /// <summary>Each engine says how it stands, in the game's words, and leaves what is true of its kind to Period.</summary>
        [Fact]
        public void AnEngine_SaysHowItStands()
        {
            PutTheRam(progress: 0.4f);
            _siege.Put(FakeSiegePlaceType.AttackerTowerSiegeMachine, 1, new FakeSiegeEngine(FakeSiegeEngineType.Tower));
            _siege.Put(FakeSiegePlaceType.AttackerRangedSiegeMachine, 0, new FakeSiegeEngine(FakeSiegeEngineType.Trebuchet, progress: 1f));

            StandOn("Ram's place");
            Assert.Equal("Ram's place: Battering Ram, In Progress: 40%, Currently Building, 2 of 16", LastSpoken);
            Assert.Equal(new[] { "Tower's place 1: Siege Tower, In Progress: 0%, In Queue: 1, 3 of 16" }, SaidBy(Key.Down));
            StandOn("Ranged place 1");
            Assert.Equal("Ranged place 1: Trebuchet, Hit Points: 100% (3200 / 3200), 5 of 16", LastSpoken);
        }

        /// <summary>The view looks at the siege once a frame. A row asks for that look itself, so it is never a frame behind.</summary>
        [Fact]
        public void TheRowsAreReadAgainAtEachKey()
        {
            FakeSiegeEngine ram = PutTheRam(progress: 0.4f);
            StandOn("Ram's place");

            ram.Progress = 1f;
            _siege.Count();
            Press(Key.Up);

            Assert.Equal(new[] { "Ram's place: Battering Ram, Hit Points: 100% (4000 / 4000), 2 of 16" }, SaidBy(Key.Down));
        }

        [Fact]
        public void Period_ReadsWhatTheMouseShows()
        {
            PutTheRam(progress: 0.4f);

            StandOn("Ram's place");
            Assert.Equal(
                new[]
                {
                    "Battering Ram. A heavy log on wheels, for breaking a gate. Build Cost: 12.0. Hit Points: 4000. "
                    + "In Progress: 40%. Currently Building",
                },
                SaidBy(Key.Period));
            StandOn("Wall 2");
            Assert.Equal(new[] { "Wall. Breached" }, SaidBy(Key.Period));
            StandOn("Tower's place 1");
            Assert.Equal(new[] { "No details." }, SaidBy(Key.Period));
        }

        /// <summary>A kind of place that an update of the game may bring is not guessed at: the others are read, and the log names it once.</summary>
        [Fact]
        public void APlaceOfAKindTheModDoesNotKnow_IsLeftOut_AndTheLogSaysSo()
        {
            _view!.PointsOfInterest.Add(new FakeSiegePlace((FakeSiegePlaceType)99, 0, _siege, _ => { }));

            Open();
            Assert.Equal(new[] { "Your siege engines, heading, 1 of 16" }, SaidBy(Key.Down));

            Assert.Contains("'99'", Assert.Single(TakeWarnings()));
        }

        /// <summary>The heading key goes from part to part.</summary>
        [Fact]
        public void TheHeadingKey_GoesFromPartToPart()
        {
            Open();

            Assert.Equal(new[] { "Your siege engines, heading, 1 of 16" }, SaidBy(Key.H));
            Assert.Equal(new[] { "Walls, heading, 9 of 16" }, SaidBy(Key.H));
            Assert.Equal(new[] { "Enemy siege engines, heading, 12 of 16" }, SaidBy(Key.H));
        }

        // ---- choosing ----

        /// <summary>The example the owner chose by: the place, Space, the engine, Space, and the place again.</summary>
        [Fact]
        public void SpaceOnAnEmptyPlace_OpensItsChoice_AndSpaceOnAnEngine_PutsItThere()
        {
            StandOn("Ram's place");

            Assert.Equal(new[] { "Battering Ram, 2 of 2" }, SaidBy(Key.Space));
            Assert.True(TheGamesChoiceIsOpen);
            Assert.Equal(new[] { "Ram's place, heading, 1 of 2" }, SaidBy(Key.Up));
            Press(Key.Down);

            Assert.Equal(new[] { "Ram's place: Battering Ram, In Progress: 0%, Currently Building, 2 of 16" }, SaidBy(Key.Space));
            Assert.False(TheGamesChoiceIsOpen);
            Assert.Same(FakeSiegeEngineType.Ram, _siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0)!.SiegeEngine);
        }

        /// <summary>The buttons have a picture each, and a number for those in reserve. Choosing one of these brings it, and it needs its time to stand.</summary>
        [Fact]
        public void TheChoice_SaysWhatIsInReserve_AndTakesItFromThere()
        {
            var kept = new FakeSiegeEngine(FakeSiegeEngineType.Onager, progress: 1f);
            _siege.Reserve.Add(kept);
            StandOn("Ranged place 3");

            Assert.Equal(new[] { "Ballista, 2 of 4" }, SaidBy(Key.Space));
            Assert.Equal(new[] { "Onager, 1 in reserve, 3 of 4" }, SaidBy(Key.Down));
            Assert.Equal(new[] { "Trebuchet, 4 of 4" }, SaidBy(Key.Down));
            Press(Key.Up);

            Assert.Equal(new[] { "Ranged place 3: Onager, Redeploying: 0%, Currently Building, 7 of 16" }, SaidBy(Key.Space));
            Assert.Same(kept, _siege.On(FakeSiegePlaceType.AttackerRangedSiegeMachine, 2));
            Assert.Empty(_siege.Reserve);
        }

        [Fact]
        public void Period_ReadsAKindBeforeItIsChosen_AndTheOneButtonHasNothingMore()
        {
            StandOn("Ram's place");
            Press(Key.Space);
            Assert.Equal(
                new[] { "Battering Ram. A heavy log on wheels, for breaking a gate. Build Cost: 12.0. Hit Points: 4000" }, SaidBy(Key.Period));
            Press(Key.Left);

            PutTheRam(progress: 1f);
            Press(Key.Space);
            Assert.Equal("Move to Reserve, 2 of 2", LastSpoken);
            Assert.Equal(new[] { "No details." }, SaidBy(Key.Period));
        }

        /// <summary>Left goes back from the choice without one, from its heading, from an engine and from above both.</summary>
        [Theory]
        [InlineData("the engine")]
        [InlineData("the heading")]
        [InlineData("above both")]
        public void Left_ClosesTheChoice_AndTheCursorIsBackOnThePlace(string from)
        {
            StandOn("Tower's place 2");
            Press(Key.Space);
            if (from != "the engine")
            {
                Press(from == "the heading" ? Key.Up : Key.Home);
            }

            Assert.Equal(new[] { "Tower's place 2: Empty, 4 of 16" }, SaidBy(Key.Left));

            Assert.False(TheGamesChoiceIsOpen);
            Assert.True(_screen.IsOpen);
            Assert.Null(_siege.On(FakeSiegePlaceType.AttackerTowerSiegeMachine, 2));
        }

        /// <summary>Escape closes the whole list, from the choice too, and leaves nothing of it open in the game.</summary>
        [Fact]
        public void Escape_ClosesTheList_AndTheChoiceWithIt()
        {
            StandOn("Ram's place");
            Press(Key.Space);

            Assert.Equal(new[] { "Siege engines closed." }, SaidBy(Key.Escape));

            Assert.False(TheGamesChoiceIsOpen);
            Open();
            Assert.Equal(new[] { "Your siege engines, heading, 1 of 16" }, SaidBy(Key.Down));
        }

        /// <summary>The game's own sounds, as the mouse has them: its click on a place, and the button's.</summary>
        [Fact]
        public void APressSoundsAsTheGamesClickDoes()
        {
            StandOn("Ram's place");
            Press(Key.Space);
            Press(Key.Space);

            Assert.Equal(new[] { "event:/ui/panels/siege/engine_click", "event:/ui/panels/siege/engine_build" }, _sounds);
        }

        // ---- taking away ----

        /// <summary>An engine that is not finished is lost with all the work in it. The game does not ask, and the mod does.</summary>
        [Fact]
        public void Cancel_AsksFirst_AndEnterThrowsTheEngineAway()
        {
            PutTheRam(progress: 0.4f);
            StandOn("Ram's place");
            Assert.Equal(new[] { "Cancel, 2 of 2" }, SaidBy(Key.Space));

            Assert.Equal(new[] { AskedFirst }, SaidBy(Key.Space));
            Assert.NotNull(_siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0));

            int stops = _speech.StopCalls;
            Assert.Equal(new[] { "Ram's place: Empty, 2 of 16" }, SaidBy(Key.Enter));
            Assert.Equal(stops + 1, _speech.StopCalls); // the question is said no further once it is answered
            Assert.Null(_siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0));
            Assert.Empty(_siege.Reserve);
            Assert.False(TheGamesChoiceIsOpen);
            Assert.True(_screen.IsOpen);
        }

        [Fact]
        public void EscapeKeepsTheEngine_AndTheCursorStaysOnCancel()
        {
            FakeSiegeEngine ram = PutTheRam(progress: 0.4f);
            StandOn("Ram's place");
            Press(Key.Space);
            Press(Key.Space);

            Assert.Equal(new[] { "Kept." }, SaidBy(Key.Escape));

            Assert.Same(ram, _siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0));
            Assert.True(_screen.IsOpen);
            Assert.Equal(new[] { "Ram's place, heading, 1 of 2" }, SaidBy(Key.Up));
            Assert.Equal(new[] { "Cancel, 2 of 2" }, SaidBy(Key.Down));
        }

        /// <summary>The list closes with the question unanswered, as when the siege ends: every key of the mod works again, and nothing is thrown away.</summary>
        [Fact]
        public void WhereTheListClosesWhileAsked_TheQuestionIsGone()
        {
            FakeSiegeEngine ram = PutTheRam(progress: 0.4f);
            StandOn("Ram's place");
            Press(Key.Space);
            Press(Key.Space);
            Assert.True(_modes.IsChoosingAKey);

            _view = new FakeMapSiege(_siege);
            Frame();

            Assert.False(_screen.IsOpen);
            Assert.False(_modes.IsChoosingAKey);
            Assert.Empty(SaidBy(Key.Enter));
            Assert.Same(ram, _siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0));
        }

        /// <summary>A finished engine goes to the reserve whole, so nothing is asked. One on its way there is the same.</summary>
        [Theory]
        [InlineData(1f)]
        [InlineData(0.5f)]
        public void MoveToReserve_KeepsTheEngine_AndAsksNothing(float redeployed)
        {
            FakeSiegeEngine ram = PutTheRam(progress: 1f);
            ram.RedeploymentProgress = redeployed;
            StandOn("Ram's place");
            Assert.Equal(new[] { "Move to Reserve, 2 of 2" }, SaidBy(Key.Space));

            Assert.Equal(new[] { "Ram's place: Empty, 2 of 16" }, SaidBy(Key.Space));

            Assert.Same(ram, Assert.Single(_siege.Reserve));
        }

        /// <summary>
        /// The engine went while the question was asked. The game's button would then go on with no
        /// engine at all, and fail: it is not pressed.
        /// </summary>
        [Fact]
        public void AnEngineThatIsGoneByThen_IsNotThrownAwayAgain()
        {
            PutTheRam(progress: 0.4f);
            StandOn("Ram's place");
            Press(Key.Space);
            Press(Key.Space);

            _siege.TakeAway(FakeSiegePlaceType.AttackerRamSiegeMachine, 0, keep: false);
            string[] said = SaidBy(Key.Enter);

            Assert.Equal("That did not work.", said[0]);
            Assert.Contains("is not pressed", Assert.Single(TakeWarnings()));
            Assert.Null(_siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0));
        }

        /// <summary>Another engine stands there by the time of the answer. The question named the first, and nobody was asked about this one.</summary>
        [Fact]
        public void AnEngineThatTookItsPlace_IsNotThrownAwayUnasked()
        {
            PutTheRam(progress: 0.4f);
            StandOn("Ram's place");
            Press(Key.Space);
            Press(Key.Space);

            _siege.TakeAway(FakeSiegePlaceType.AttackerRamSiegeMachine, 0, keep: false);
            FakeSiegeEngine another = PutTheRam(progress: 0.9f);
            string[] said = SaidBy(Key.Enter);

            Assert.Equal("That did not work.", said[0]);
            Assert.Contains("is not pressed", Assert.Single(TakeWarnings()));
            Assert.Same(another, _siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0));
            Assert.Equal(new[] { "Ram's place: Battering Ram, In Progress: 90%, Currently Building, 2 of 16" }, said.Skip(1));
            Assert.False(TheGamesChoiceIsOpen);
        }

        /// <summary>
        /// What stands on the place turned between the choice and the press, before the game has looked:
        /// the button that takes an engine away finds none, or one that builds finds an engine there.
        /// Neither is pressed. The game would fail at the first, and at the second it would change
        /// what nobody has heard of.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WhereThePlaceHasTurned_ItsButtonIsNotPressed(bool anEngineWasThere)
        {
            FakeSiegeEngine onager = new FakeSiegeEngine(FakeSiegeEngineType.Onager, progress: 1f);
            if (anEngineWasThere)
            {
                _siege.Put(FakeSiegePlaceType.AttackerRangedSiegeMachine, 0, onager);
            }

            StandOn("Ranged place 1");
            Press(Key.Space);
            Assert.Equal(anEngineWasThere ? "Move to Reserve, 2 of 2" : "Ballista, 2 of 4", LastSpoken);

            if (anEngineWasThere)
            {
                _siege.TakeAway(FakeSiegePlaceType.AttackerRangedSiegeMachine, 0, keep: false);
            }
            else
            {
                _siege.Put(FakeSiegePlaceType.AttackerRangedSiegeMachine, 0, onager);
            }

            string there = anEngineWasThere ? "Empty" : "Onager, Hit Points: 100% (1000 / 1000)";
            Assert.Equal(new[] { $"That did not work. Ranged place 1: {there}, 5 of 16" }, SaidBy(Key.Space));

            Assert.Contains("is not pressed", Assert.Single(TakeWarnings()));
            Assert.Same(anEngineWasThere ? null : onager, _siege.On(FakeSiegePlaceType.AttackerRangedSiegeMachine, 0));
        }

        /// <summary>
        /// The game has one choice for all places. Where it is for another one by now, the list's is
        /// over: its buttons would act on that place. The mod's screen stops the mouse, so no click
        /// does this while the list is open.
        /// </summary>
        [Fact]
        public void WhereTheGamesChoiceIsForAnotherPlace_TheListGoesBack()
        {
            StandOn("Ram's place");
            Press(Key.Space);

            _view!.Place(FakeSiegePlaceType.AttackerRangedSiegeMachine, 1).ExecuteSelection();
            int before = _speech.Announced.Count;
            Frame();

            Assert.Equal(new[] { "Ram's place: Empty, 2 of 16" }, _speech.Announced.Skip(before).Select(line => line.Text));
            Assert.True(TheGamesChoiceIsOpen);
        }

        /// <summary>The same while the question is asked: the button that waits for the answer would act on the other place's engine.</summary>
        [Fact]
        public void WhereItIsForAnotherPlaceWhileAsked_EnterThrowsNothingAway()
        {
            FakeSiegeEngine ram = PutTheRam(progress: 0.4f);
            var tower = new FakeSiegeEngine(FakeSiegeEngineType.Tower, progress: 0.2f);
            _siege.Put(FakeSiegePlaceType.AttackerTowerSiegeMachine, 1, tower);
            StandOn("Ram's place");
            Press(Key.Space);
            Press(Key.Space);

            FakeSiegePlace another = _view!.Place(FakeSiegePlaceType.AttackerTowerSiegeMachine, 1);
            another.UpdateProperties();
            another.ExecuteSelection();
            Frame();

            Assert.Equal(new[] { "That did not work." }, SaidBy(Key.Enter));
            Assert.Contains("is not pressed", Assert.Single(TakeWarnings()));
            Assert.Same(ram, _siege.On(FakeSiegePlaceType.AttackerRamSiegeMachine, 0));
            Assert.Same(tower, _siege.On(FakeSiegePlaceType.AttackerTowerSiegeMachine, 1));
        }

        /// <summary>The game closes its choice by itself once the engine it is about is gone: the list goes back with it.</summary>
        [Fact]
        public void WhereTheGameClosesItsChoice_TheListGoesBack_AndTheRowIsRead()
        {
            PutTheRam(progress: 0.4f);
            StandOn("Ram's place");
            Press(Key.Space);

            _siege.TakeAway(FakeSiegePlaceType.AttackerRamSiegeMachine, 0, keep: false);
            _view!.Place(FakeSiegePlaceType.AttackerRamSiegeMachine).UpdateProperties();
            _view.ProductionController.Update();
            int before = _speech.Announced.Count;
            Frame();

            Assert.Equal(new[] { "Ram's place: Empty, 2 of 16" }, _speech.Announced.Skip(before).Select(line => line.Text));
            Assert.Equal(new[] { "Tower's place 1: Empty, 3 of 16" }, SaidBy(Key.Down));
        }

        // ---- what is not the player's ----

        [Fact]
        public void WhoDoesNotCommand_IsToldSo_AndNothingOpens()
        {
            Commands(false);
            StandOn("Ram's place");

            Assert.Equal(new[] { "You are not in command of this siege." }, SaidBy(Key.Space));

            Assert.False(TheGamesChoiceIsOpen);
            Assert.False(_view!.Place(FakeSiegePlaceType.AttackerRamSiegeMachine).IsSelected);
        }

        /// <summary>
        /// On the other side's place the game's own choice would act on the player's engine with the
        /// same number. The mod never opens it there, nor on a wall.
        /// </summary>
        [Theory]
        [InlineData("Place 1")]
        [InlineData("Wall 1")]
        [InlineData("Walls")]
        public void TheEnemysPlaces_AndTheWalls_HaveNothingToPress(string row)
        {
            StandOn(row);

            Assert.Equal(new[] { "No action here." }, SaidBy(Key.Space));

            Assert.False(TheGamesChoiceIsOpen);
            Assert.Empty(_sounds);
        }

        // ---- where the game does nothing ----

        [Fact]
        public void AChoiceThatDoesNotOpen_IsNotSilent()
        {
            StandOn("Ram's place");
            _siege.TakesNothing = true;

            Assert.Equal(new[] { "That did not work." }, SaidBy(Key.Space));

            Assert.Contains("did not open", Assert.Single(TakeWarnings()));
            Assert.Equal(new[] { "Tower's place 1: Empty, 3 of 16" }, SaidBy(Key.Down));
        }

        [Fact]
        public void AnEngineThatDoesNotComeToItsPlace_IsNotSilent_AndTheCursorIsBack()
        {
            StandOn("Ram's place");
            Press(Key.Space);
            _siege.TakesNothing = true;

            Assert.Equal(new[] { "That did not work. Ram's place: Empty, 2 of 16" }, SaidBy(Key.Space));

            Assert.Contains("did not change", Assert.Single(TakeWarnings()));
            Assert.False(TheGamesChoiceIsOpen);
        }

        /// <summary>The cursor follows its row by who it is. So every row says who it is, in the list and in the choice.</summary>
        [Fact]
        public void EveryRowHasAnIdentityOfItsOwn()
        {
            Open();
            ListSource list = SiegeEnginesScreen.CreateDescriptor().CustomListSource!(_screen, Log)!;
            AssertEveryRowHasAnIdentityOfItsOwn(list);

            StandOn("Ranged place 1");
            Press(Key.Space);

            AssertEveryRowHasAnIdentityOfItsOwn(SiegeEnginesScreen.CreateDescriptor().CustomListSource!(_screen, Log)!);
        }
    }
}

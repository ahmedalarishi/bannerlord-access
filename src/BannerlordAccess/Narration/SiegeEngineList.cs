using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The places for engines and the walls of the player's siege, as rows (round 163), over the view
    /// that the map draws of them (MapSiegeVM, read from the game's code, v1.5.7). The player's own
    /// side stands first, then the walls, then the other side. The game sorts its places by how far the
    /// camera is, so the rows go by what a place is for and by the game's number for it.
    ///
    /// Space on a place of the player's is the game's click on it. What the game then shows beside the
    /// place, its choice, opens in the list's place (<see cref="ListInAListsPlace"/>): the kinds of
    /// engines for an empty place, and for an engine the one button that takes it away. Space presses a
    /// button, and the cursor is back on the place, whose row says what is there now.
    ///
    /// Two things are asked here before the click. Whether the player commands: the game answers
    /// anybody else with nothing (MapSiegeVM.OnPOISelection), and the list says why. And whether the
    /// place is on their side: the game does not look, and on the other side's place its choice would
    /// act on the player's engine with the same number.
    /// </summary>
    internal sealed class SiegeEngineList : ScreenRows
    {
        /// <summary>The game's sound for a click on a place (GauntletMapSiegeOverlayView.OnSiegeEngineClick, v1.5.7).</summary>
        private const string ClickOnAPlace = "event:/ui/panels/siege/engine_click";

        /// <summary>The sound of the choice's buttons (the brush MapSiege.Construction.Button, v1.5.7).</summary>
        private const string ClickOnAButton = "event:/ui/panels/siege/engine_build";

        /// <summary>The choice for one place, on the game's view of the siege.</summary>
        private const string GamesChoice = "ProductionController";

        private readonly object _view;
        private readonly IPlayerSiege _siege;
        private readonly SiegeTooltips _tooltips;
        private readonly KeyQuestion _question;
        private readonly Action _stopWhatIsSaid;
        private readonly Action _closeTheScreen;

        /// <summary>The game's choice, in the place of the list while it is open.</summary>
        private readonly ListInAListsPlace _choice;

        /// <param name="view">The game's view of the siege on the map.</param>
        /// <param name="question">Asks before an engine that is not finished is thrown away.</param>
        /// <param name="stopWhatIsSaid">Cuts off what is being said, as an answer to the question does.</param>
        /// <param name="closeTheScreen">What Left asks for on the list itself.</param>
        internal SiegeEngineList(
            object view, IPlayerSiege siege, SiegeTooltips tooltips, KeyQuestion question, Action stopWhatIsSaid, Action closeTheScreen,
            LogService log)
            : base(log)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _siege = siege ?? throw new ArgumentNullException(nameof(siege));
            _tooltips = tooltips ?? throw new ArgumentNullException(nameof(tooltips));
            _question = question ?? throw new ArgumentNullException(nameof(question));
            _stopWhatIsSaid = stopWhatIsSaid ?? throw new ArgumentNullException(nameof(stopWhatIsSaid));
            _closeTheScreen = closeTheScreen ?? throw new ArgumentNullException(nameof(closeTheScreen));
            _choice = new ListInAListsPlace(CloseInTheGame);
        }

        internal ListSource ToSource() => _choice.ToSource(
            Rows, ButtonRows, _ => Buttons().Count > 0 ? 1 : 0, row => row.Identity, headerAdjust: CloseOnLeft, whatHappened: WhatHappened);

        /// <summary>The list closes: the game's choice does not stay open behind it.</summary>
        internal void LetGo() => _choice.LetGo();

        // ---- the places and the walls ----

        /// <summary>One place for an engine, by the name that the list has for it.</summary>
        private sealed class Place
        {
            internal Place(object game, string name, bool isThePlayers)
            {
                Game = game;
                Name = name;
                IsThePlayers = isThePlayers;
            }

            /// <summary>The place on the game's view.</summary>
            internal object Game { get; }

            internal string Name { get; }

            internal bool IsThePlayers { get; }
        }

        private List<PanelRow> Rows()
        {
            ILookup<string, object> byKind = PlacesByKind();
            foreach (string unknown in byKind.Select(places => places.Key).Except(SiegeEngineWords.KindsOfPlaces).Where(kind => kind != SiegeEngineWords.WallKind))
            {
                Log.WarnOnce($"The map has a place of the kind '{unknown}' over the siege, which the mod does not know: the list leaves it out.");
            }

            List<Place> places = Places(byKind);
            var rows = new List<PanelRow>();
            AddPart(rows, SiegeEngineWords.Own, places.Where(place => place.IsThePlayers).Select(OwnRow));
            AddPart(rows, SiegeEngineWords.Walls, byKind[SiegeEngineWords.WallKind].Select((wall, index) => WallRow(wall, index + 1)));
            AddPart(rows, SiegeEngineWords.Enemy, places.Where(place => !place.IsThePlayers).Select(EnemysRow));
            return rows;
        }

        private void AddPart(List<PanelRow> rows, string heading, IEnumerable<PanelRow> part)
        {
            int before = rows.Count;
            rows.AddRange(part);
            if (rows.Count > before)
            {
                rows.Insert(before, HeadingRow(() => heading, CloseOnLeft));
            }
        }

        private static PanelRow HeadingRow(Func<string> text, Func<int, string?> adjust) =>
            new PanelRow(text, adjust: adjust, refusal: () => NoActionHere, marks: RowMarks.Heading, identity: text());

        /// <summary>The places on the game's view, the walls with them, each kind by the game's numbers.</summary>
        private ILookup<string, object> PlacesByKind() => List(_view, "PointsOfInterest")
            .OrderBy(place => Number(place, "MachineIndex"))
            .ToLookup(place => Text(place, "Type"));

        /// <summary>The places for engines, by name.</summary>
        private List<Place> Places(ILookup<string, object> byKind) => SiegeEngineWords.KindsOfPlaces.SelectMany(kind =>
        {
            int ofItsKind = byKind[kind].Count();
            return byKind[kind].Select((place, index) => new Place(
                place, SiegeEngineWords.PlaceName(kind, index + 1, ofItsKind), Is(place, "IsPlayerSidePOI")));
        }).ToList();

        private PanelRow OwnRow(Place place) => new PanelRow(
            () => WordsOf(place),
            adjust: CloseOnLeft,
            activateForResult: () => OpenTheChoice(place),
            refusal: () => _siege.Read()?.PlayerCommands == true ? null : Words.Say(SiegeEngineWords.NotInCommand),
            item: TooltipOf(place),
            identity: place.Game,
            sound: ClickOnAPlace);

        private PanelRow EnemysRow(Place place) => new PanelRow(
            () => WordsOf(place), adjust: CloseOnLeft, refusal: () => NoActionHere, item: TooltipOf(place), identity: place.Game);

        private PanelRow WallRow(object wall, int number)
        {
            int gamesNumber = Number(wall, "MachineIndex");
            object? settlement = _siege.Read()?.Settlement;
            return new PanelRow(
                () => SiegeEngineWords.WallSection(
                    number, settlement == null ? Enumerable.Empty<string>() : _tooltips.HowAWallStands(settlement, gamesNumber)),
                adjust: CloseOnLeft,
                refusal: () => NoActionHere,
                item: Details(() => settlement == null ? null : _tooltips.OfAWall(settlement, gamesNumber)),
                identity: wall);
        }

        private string WordsOf(Place place)
        {
            object? engine = EngineOn(place.Game);
            return SiegeEngineWords.Place(place.Name, engine == null ? null : Text(engine, "SiegeEngine.Name"), _tooltips.HowItStands(engine));
        }

        private Func<object?> TooltipOf(Place place) => Details(() => _tooltips.OfAnEngine(EngineOn(place.Game)));

        /// <summary>
        /// The engine on a place now, or null. The game's view looks at the siege once a frame, and
        /// its choice goes by that look too. So it is asked to look first.
        /// </summary>
        private object? EngineOn(object place)
        {
            Run(place, "UpdateProperties");
            return Read(place, "Machine");
        }

        /// <summary>Left on the list itself goes back to the menu. The screen says that it closes; Right does nothing.</summary>
        private string? CloseOnLeft(int direction)
        {
            if (direction < 0)
            {
                _closeTheScreen();
            }

            return null;
        }

        // ---- the game's choice for one place ----

        /// <summary>
        /// Whether the game shows its choice, and for this place. It has one for all of them, and its
        /// buttons act on whichever place that is for. No click can turn it while the list is open,
        /// since the mod's screen stops the mouse; an engine is worth the second look.
        /// </summary>
        private bool IsOpenInTheGame(object place) =>
            Is(_view, GamesChoice + ".IsEnabled") && ReferenceEquals(Read(_view, GamesChoice + ".LatestSelectedPOI"), place);

        private List<object> Buttons() => List(_view, GamesChoice + ".PossibleProductionMachines");

        private void CloseInTheGame() => Run(Read(_view, GamesChoice), "ExecuteDisable");

        /// <summary>
        /// Space on a place of the player's. The row landed on says the first button; there is nothing
        /// to add to it. The game's click goes by its last look at the place, and the row's own words
        /// have just made it look (<see cref="EngineOn"/>): a list reads a row before it presses it.
        /// </summary>
        private string OpenTheChoice(Place place)
        {
            Run(place.Game, "ExecuteSelection");
            if (!IsOpenInTheGame(place.Game))
            {
                Log.Warn($"The choice for '{place.Name}' did not open in the game.");
                return QuestionWords.DidNotWork;
            }

            _choice.Open(place.Game);
            return string.Empty;
        }

        private List<PanelRow> ButtonRows(object place)
        {
            string name = Places(PlacesByKind()).Find(candidate => ReferenceEquals(candidate.Game, place))?.Name ?? SiegeEngineWords.List;
            var rows = new List<PanelRow> { HeadingRow(() => name, _choice.CloseOnLeft) };
            rows.AddRange(Buttons().Select(button => new PanelRow(
                () => WordsOnTheButton(button),
                adjust: _choice.CloseOnLeft,
                activateForResult: () => Press(place, button),
                item: Details(() => _tooltips.OfAKind(Read(button, "Engine"))),
                identity: button,
                sound: ClickOnAButton)));
            return rows;
        }

        private string WordsOnTheButton(object button) => TakesTheEngineAway(button)
            ? Text(button, "ActionText")
            : SiegeEngineWords.ToChoose(Text(button, "Engine.Name"), Number(button, "NumberOfMachines"));

        private bool TakesTheEngineAway(object button) => Is(button, "IsReserveOption");

        /// <summary>Space on a button, and what to say: nothing where the game did it, for the place's row says what is there now.</summary>
        private string Press(object place, object button)
        {
            object? engine = EngineOn(place);
            bool isThrownAway = TakesTheEngineAway(button) && engine != null && !Is(engine, "IsActive") && !Is(engine, "IsBeingRedeployed");
            if (isThrownAway)
            {
                return _question.Ask(
                    "throwing a siege engine away",
                    SiegeEngineWords.AskFirst(Text(engine, "SiegeEngine.Name"), Decimal(engine, "Progress")),
                    () =>
                    {
                        _stopWhatIsSaid();
                        string said = Take(place, button, engine);
                        CloseInTheGame(); // and the list goes back behind it (WhatHappened)
                        return said;
                    },
                    () => QuestionWords.Kept);
            }

            string outcome = Take(place, button, engine);
            _choice.Close();
            return outcome;
        }

        /// <summary>
        /// Presses the game's button, where the place is still what the player heard, and looks whether
        /// it is by then as the button says: with an engine, or without one. The game asks nothing
        /// of the kind. Its button acts on the place that its choice is for, and one that takes
        /// away an engine that is gone goes on to put no engine at all there, which fails.
        /// </summary>
        /// <param name="engine">The engine that stood there as the player chose; null for none.</param>
        private string Take(object place, object button, object? engine)
        {
            string words = WordsOnTheButton(button);
            bool takesAway = TakesTheEngineAway(button);
            if (!IsOpenInTheGame(place) || !ReferenceEquals(EngineOn(place), engine) || engine == null == takesAway)
            {
                Log.Warn($"'{words}' is not pressed: the game's choice is for another place by now, or its place has changed.");
                return QuestionWords.DidNotWork;
            }

            Run(button, "OnSelection");
            if (EngineOn(place) == null == takesAway)
            {
                return string.Empty;
            }

            Log.Warn($"'{words}' was pressed, and the place did not change.");
            return QuestionWords.DidNotWork;
        }

        /// <summary>
        /// The game's choice closed without a key of the list's: an answer to the question pressed its
        /// button, or the game closed it, as it does once the engine it is about is gone. The list goes
        /// back, and the row it comes to reads itself. Null while there is nothing to tell.
        /// </summary>
        private string? WhatHappened()
        {
            if (_choice.Opener is not object place || IsOpenInTheGame(place))
            {
                return null;
            }

            _choice.GoBack();
            return string.Empty;
        }
    }
}

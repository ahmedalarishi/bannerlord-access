using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The panel of the player's army on the campaign map (round 160, the owner's choice): the
    /// army's numbers, its parties with their popup, and for its leader the way to its management.
    /// The game shows it for as long as the player's party belongs to an army, beside the open map
    /// and under a menu (ArmyMenuOverlayVM, read from the game's code, v1.5.7). It is a panel for
    /// the mouse, so the mod reads it on a screen of its own (<see cref="OwnScreen"/>): the
    /// keyboard is its alone, and the time stands still while it is open.
    ///
    /// The rows stand in the screen's order (ArmyOverlay.xml, v1.5.7), but for the button in front
    /// of the numbers, which is the last row here. What a talk, a gift of troops, the encyclopedia
    /// or the army's management opens lies over the map. So the panel closes first, as the list of
    /// the notices does. A dismissal opens nothing: the panel stays, and the game's own line says it.
    ///
    /// The numbers are the panel's own, which the game sets anew every hour of the map.
    /// </summary>
    internal sealed class ArmyPanelScreen : OwnScreen
    {
        private readonly IArmyPanel _army;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;

        /// <summary>The game's panel that this one reads while it is open.</summary>
        private object? _panel;

        private PortraitPopup? _popup;

        /// <summary>What a row chose, for the moment after the panel has closed; false where the game did not do it.</summary>
        private Func<bool>? _later;

        /// <param name="show">Puts the screen on the mod's screen stack, as a screen of the game is put there.</param>
        /// <param name="hide">Takes it off again.</param>
        /// <param name="refuseToOpen">A sentence when something else of the mod's is in the way, else null.</param>
        /// <param name="isOnTop">Whether the screen is still the last one on the mod's screen stack: false once the game has brought up a screen of its own over it.</param>
        public ArmyPanelScreen(
            IArmyPanel army, IScreenReaderService speech, LogService log, IModalHost host,
            Action<OwnScreen> show, Action<OwnScreen> hide, Func<string?>? refuseToOpen = null, Func<bool>? isOnTop = null)
            : base(speech, log, host, show, hide, refuseToOpen, isOnTop)
        {
            _army = army ?? throw new ArgumentNullException(nameof(army));
            _speech = speech;
            _log = log;
        }

        protected override string NameInTheLog => "army panel";

        protected override string NameInARefusal => "The army panel";

        protected override string SaidAsItCloses => ArmyPanelWords.Closed;

        /// <param name="tooltips">What the mouse shows over a party's portrait, for Period.</param>
        public static ScreenDescriptor CreateDescriptor(IGameTooltips tooltips) => new ScreenDescriptor(ArmyPanelWords.Panel)
        {
            AttachHint = ArmyPanelWords.Hint,
            CustomListSource = (screen, log) => ((ArmyPanelScreen)screen).List(),
            ItemInspect = KnownScreens.PanelInspect(tooltips),
            AdjustRebuildsList = true,
            ActivateRebuildsList = true,
        };

        protected override string? WhyItStaysShut() => base.WhyItStaysShut() ?? (_army.Shown() == null ? ArmyPanelWords.NoArmy : null);

        protected override void OnOpening()
        {
            _panel = _army.Shown();
            _popup = new PortraitPopup(_panel!, _log, later: CloseAndThen);
        }

        /// <summary>The army ended, or the player's party left it: the game's panel is gone, and this one goes with it.</summary>
        protected override void WhileOpen()
        {
            if (!ReferenceEquals(_army.Shown(), _panel))
            {
                _log.Info("The game took the army's panel off the map: the mod's closes too.");
                Close(AnnouncementPriority.Normal);
            }
        }

        /// <summary>The game holds its time still while a party's popup is open, so none is left open, whatever closes the panel.</summary>
        protected override void OnClosing() => _popup?.LetGo();

        protected override void AfterItsRowClosedIt()
        {
            if (_later?.Invoke() == false)
            {
                _speech.Announce(QuestionWords.DidNotWork, AnnouncementPriority.High);
            }
        }

        private void CloseAndThen(Func<bool> action)
        {
            _later = action;
            AskToClose();
        }

        private ListSource List()
        {
            object panel = _panel!;
            PortraitPopup popup = _popup!;
            return popup.InThePlaceOf(() => Rows(panel, popup));
        }

        private List<PanelRow> Rows(object panel, PortraitPopup popup)
        {
            bool Is(string property) => ReflectionAccess.ReadProperty<bool>(panel, property, _log);

            PanelRow Number(GameText name, string hintProperty, Func<string> value, Func<string, string, string>? inWords = null) =>
                KnownScreens.NumberRow(
                    panel, hintProperty, _log, () => LabelValue.Join(Words.Say(name), value()), inWords: inWords);

            string Text(string property) => ReflectionAccess.ReadPropertyAsText(panel, property, _log) ?? string.Empty;

            var troops = new TroopNumbers();
            var rows = new List<PanelRow>
            {
                // A bar without a number, which changes its color when the cohesion is low.
                Number(ArmyPanelWords.Cohesion, "CohesionHint", () => Text("Cohesion") + KnownScreens.WarningWord(Is("IsCohesionWarningEnabled"))),
                Number(ArmyPanelWords.Food, "FoodHint", () => Text("Food")),
                Number(ArmyPanelWords.Men, "ManCountHint", () => troops.InWords(string.Empty, Text("ManCountText")), troops.InWords),
            };
            foreach (object party in ReflectionAccess.ReadList(panel, "PartyList", _log))
            {
                rows.Add(popup.RowOf(party, () => KnownScreens.PartyText(party, _log, ArmyPanelWords.Marks(
                    ReflectionAccess.ReadProperty<bool>(party, "IsLeader", _log),
                    ReflectionAccess.ReadProperty<bool>(party, "IsMergedWithArmy", _log)))));
            }

            if (Is("IsPlayerArmyLeader"))
            {
                rows.Add(new PanelRow(
                    () => Words.Say(ArmyPanelWords.Management),
                    activate: () => CloseAndThen(() => ReflectionAccess.InvokeParameterlessMethod(panel, "ExecuteOpenArmyManagement", _log)),
                    disabled: () => !Is("CanManageArmy"),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(panel, "ManageArmyHint.HintText", _log),
                    identity: "ManageArmyHint"));
            }

            return rows;
        }
    }
}

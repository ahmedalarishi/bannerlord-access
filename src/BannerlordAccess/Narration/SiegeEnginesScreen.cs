using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The engines and the walls of the player's siege on the campaign map (round 163, the owner's
    /// choice), opened from a row of the siege's menu. The map shows them as circles over the town, for
    /// the mouse alone, beside a menu that keeps the keyboard. So the mod reads them on a screen of its
    /// own (<see cref="OwnScreen"/>): the keyboard is its alone, and the time stands still while it is
    /// open. Its rows are <see cref="SiegeEngineList"/>.
    /// </summary>
    internal sealed class SiegeEnginesScreen : OwnScreen
    {
        private readonly IPlayerSiege _siege;
        private readonly Func<object?> _viewNow;
        private readonly Func<object, Type?> _helperBeside;
        private readonly KeyQuestion _question;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;

        /// <summary>The game's view that the list was opened over.</summary>
        private object? _view;

        private SiegeEngineList? _list;

        /// <param name="viewNow">The game's view of the player's siege on the map; null while there is none.</param>
        /// <param name="helperBeside">The game's helper for what the mouse shows there, by that view: <see cref="SiegeTooltips.HelperBeside"/>.</param>
        /// <param name="question">Asks before an engine that is not finished is thrown away.</param>
        /// <param name="show">Puts the screen on the mod's screen stack, as a screen of the game is put there.</param>
        /// <param name="hide">Takes it off again.</param>
        /// <param name="refuseToOpen">A sentence when something else of the mod's is in the way, else null.</param>
        /// <param name="isOnTop">Whether the screen is still the last one on the mod's screen stack: false once the game has brought up a screen of its own over it.</param>
        public SiegeEnginesScreen(
            IPlayerSiege siege, Func<object?> viewNow, Func<object, Type?> helperBeside, KeyQuestion question,
            IScreenReaderService speech, LogService log, IModalHost host,
            Action<OwnScreen> show, Action<OwnScreen> hide, Func<string?>? refuseToOpen = null, Func<bool>? isOnTop = null)
            : base(speech, log, host, show, hide, refuseToOpen, isOnTop)
        {
            _siege = siege ?? throw new ArgumentNullException(nameof(siege));
            _viewNow = viewNow ?? throw new ArgumentNullException(nameof(viewNow));
            _helperBeside = helperBeside ?? throw new ArgumentNullException(nameof(helperBeside));
            _question = question ?? throw new ArgumentNullException(nameof(question));
            _speech = speech;
            _log = log;
        }

        protected override string NameInTheLog => "list of siege engines";

        protected override string NameInARefusal => "The siege engines";

        protected override string SaidAsItCloses => SiegeEngineWords.Closed;

        public static ScreenDescriptor CreateDescriptor() => new ScreenDescriptor(SiegeEngineWords.List)
        {
            DynamicAttachHint = (screen, log) => SiegeEngineWords.Hint(((SiegeEnginesScreen)screen)._siege.Read()?.PlayerCommands == true),
            CustomListSource = (screen, log) => ((SiegeEnginesScreen)screen)._list!.ToSource(),
            ItemInspect = ScreenRows.ReadDetails,
            AdjustRebuildsList = true,
            ActivateRebuildsList = true,
        };

        /// <summary>
        /// The words of the menu's row that opens the list; null where the menu has no such row: with
        /// no view of a siege to read, and once the fight has gone into the lord's hall, where the game
        /// takes no choice of an engine any more (MapSiegeVM.OnSelectionFromScene, v1.5.7).
        /// </summary>
        internal string? NameNow() =>
            _viewNow() != null && _siege.Read() is PlayerSiegeState siege && !siege.IsInTheLordsHall ? SiegeEngineWords.List : null;

        protected override string? WhyItStaysShut() =>
            base.WhyItStaysShut() ?? (NameNow() == null ? ScreenRefusals.CannotOpenNow(NameInARefusal) : null);

        protected override void OnOpening()
        {
            object view = _viewNow()!;
            _view = view;
            _list = new SiegeEngineList(view, _siege, new SiegeTooltips(_helperBeside(view), _log), _question, _speech.Stop, AskToClose, _log);
        }

        protected override void WhileOpen()
        {
            if (!ReferenceEquals(_viewNow(), _view))
            {
                _log.Info("The game took its view of the siege off the map: the list of its engines closes too.");
                Close(AnnouncementPriority.Normal);
            }
            else if (_question.Tick() is string said && said.Length > 0)
            {
                _speech.Announce(said, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>A question that nobody answered is asked no longer, and the game's choice does not stay open.</summary>
        protected override void OnClosing()
        {
            _question.Stop();
            _list?.LetGo();
        }
    }
}

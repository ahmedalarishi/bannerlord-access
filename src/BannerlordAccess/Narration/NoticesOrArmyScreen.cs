using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What Slash opens on the campaign map while the player is in an army (round 160, the owner's
    /// choice): a short list of the two, the map's notices and the army's panel. Both rows stand
    /// there always, so that the way to each is the same every time. Out of an army Slash opens the
    /// notices at once.
    ///
    /// It is a screen of the mod's own (<see cref="OwnScreen"/>), as the two are that it leads to,
    /// and one at a time has the keyboard: it closes first, and says nothing as it goes on.
    /// </summary>
    internal sealed class NoticesOrArmyScreen : OwnScreen
    {
        private readonly IMapNotices _notices;
        private readonly Action _openNotices;
        private readonly Action _openArmy;

        /// <summary>What the row opens that asked for the close.</summary>
        private Action? _next;

        /// <param name="openNotices">Opens the list of the notices, once this one has closed.</param>
        /// <param name="openArmy">Opens the army's panel, once this one has closed.</param>
        /// <param name="show">Puts the screen on the mod's screen stack, as a screen of the game is put there.</param>
        /// <param name="hide">Takes it off again.</param>
        /// <param name="refuseToOpen">A sentence when something else of the mod's is in the way, else null.</param>
        /// <param name="isOnTop">Whether the screen is still the last one on the mod's screen stack: false once the game has brought up a screen of its own over it.</param>
        public NoticesOrArmyScreen(
            IMapNotices notices, Action openNotices, Action openArmy, IScreenReaderService speech, LogService log, IModalHost host,
            Action<OwnScreen> show, Action<OwnScreen> hide, Func<string?>? refuseToOpen = null, Func<bool>? isOnTop = null)
            : base(speech, log, host, show, hide, refuseToOpen, isOnTop)
        {
            _notices = notices ?? throw new ArgumentNullException(nameof(notices));
            _openNotices = openNotices ?? throw new ArgumentNullException(nameof(openNotices));
            _openArmy = openArmy ?? throw new ArgumentNullException(nameof(openArmy));
        }

        protected override string NameInTheLog => "choice of notices or army";

        protected override string NameInARefusal => "The notices and the army";

        protected override string SaidAsItCloses => NoticesOrArmyWords.Closed;

        protected override string? SaidAsItsRowClosesIt => null;

        public static ScreenDescriptor CreateDescriptor() => new ScreenDescriptor(NoticesOrArmyWords.List)
        {
            AttachHint = NoticesOrArmyWords.Hint,
            CustomListSource = (list, log) => PanelRow.ToSource(((NoticesOrArmyScreen)list).Rows),
        };

        protected override void AfterItsRowClosedIt() => _next?.Invoke();

        private List<PanelRow> Rows() => new List<PanelRow>
        {
            new PanelRow(
                () => NoticesOrArmyWords.Notices(HowManyNotices),
                activate: () => GoOnTo(_openNotices),
                refusal: () => HowManyNotices > 0 ? null : MapNoticeWords.InTheList(HowManyNotices)),
            new PanelRow(() => NoticesOrArmyWords.Army, activate: () => GoOnTo(_openArmy)),
        };

        /// <summary>Null where the game's notices could not be read.</summary>
        private int? HowManyNotices => _notices.Standing()?.Count;

        private void GoOnTo(Action open)
        {
            _next = open;
            AskToClose();
        }
    }
}

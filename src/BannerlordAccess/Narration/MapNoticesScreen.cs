using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The list of the campaign map's notices (round 158, the owner's choice): the pictures at
    /// the screen's edge as rows, the newest first, each by its title and its text. Space is the
    /// game's click on one, and U its right click, which puts one away. Where the right click
    /// refuses an offer, U asks first.
    ///
    /// It is a screen of the mod's own (<see cref="OwnScreen"/>): the keyboard is its alone and
    /// the time stands still while it is open. A click can open a screen of the game, or a
    /// dialog. So the list closes first, and the click comes once the game has its keyboard and
    /// its time back.
    ///
    /// The rows are the game's notices at each key, so one that comes is there, and one that ends
    /// by itself is gone.
    /// </summary>
    internal sealed class MapNoticesScreen : OwnScreen
    {
        private readonly IMapNotices _notices;
        private readonly KeyQuestion _question;
        private readonly Action<string?> _theCameraTurnsTo;
        private readonly Action<string> _theScreenBeginsAt;
        private readonly IScreenReaderService _speech;

        /// <summary>The notice that Space was pressed on, for the moment after the list has closed.</summary>
        private MapNotice? _toOpen;

        /// <param name="question">Asks before U puts an offer away.</param>
        /// <param name="theCameraTurnsTo">Hears that the game's click on a notice has turned the map's camera, and to which place, by its id; null for none.</param>
        /// <param name="theScreenBeginsAt">Hears the heading of what a notice is about, on the screen that the game's click has just opened.</param>
        /// <param name="show">Puts the screen on the mod's screen stack, as a screen of the game is put there.</param>
        /// <param name="hide">Takes it off again.</param>
        /// <param name="refuseToOpen">A sentence when something else of the mod's is in the way, else null.</param>
        /// <param name="isOnTop">Whether the screen is still the last one on the mod's screen stack: false once the game has brought up a screen of its own over it.</param>
        public MapNoticesScreen(
            IMapNotices notices, KeyQuestion question, Action<string?> theCameraTurnsTo, Action<string> theScreenBeginsAt,
            IScreenReaderService speech, LogService log, IModalHost host,
            Action<OwnScreen> show, Action<OwnScreen> hide, Func<string?>? refuseToOpen = null, Func<bool>? isOnTop = null)
            : base(speech, log, host, show, hide, refuseToOpen, isOnTop)
        {
            _notices = notices ?? throw new ArgumentNullException(nameof(notices));
            _question = question ?? throw new ArgumentNullException(nameof(question));
            _theCameraTurnsTo = theCameraTurnsTo ?? throw new ArgumentNullException(nameof(theCameraTurnsTo));
            _theScreenBeginsAt = theScreenBeginsAt ?? throw new ArgumentNullException(nameof(theScreenBeginsAt));
            _speech = speech;
        }

        protected override string NameInTheLog => "list of notices";

        protected override string NameInARefusal => "The notices";

        protected override string SaidAsItCloses => MapNoticeWords.Closed;

        public static ScreenDescriptor CreateDescriptor() => new ScreenDescriptor(MapNoticeWords.List)
        {
            // Its name opens it. After that Home, and the list once it is empty, say what is in it.
            ScreenNameSpeech = ScreenNameSpeech.OnOpenOnly,
            AnnounceBody = (list, log) => ((MapNoticesScreen)list).WhatIsInIt,
            DynamicAttachHint = (list, log) => MapNoticeWords.Hint(((MapNoticesScreen)list).Standing.Count),
            CustomListSource = (list, log) => PanelRow.ToSource(((MapNoticesScreen)list).Rows),
            GoesOnWhenItsRowGoes = true,
        };

        private IReadOnlyList<MapNotice> Standing => _notices.Standing() ?? Array.Empty<MapNotice>();

        private string WhatIsInIt => MapNoticeWords.InTheList(_notices.Standing()?.Count);

        /// <summary>An empty list does not open: the player hears that there is none, and stays where they are.</summary>
        protected override string? WhyItStaysShut() => base.WhyItStaysShut() ?? (Standing.Count == 0 ? WhatIsInIt : null);

        protected override void WhileOpen()
        {
            if (_question.Tick() is string said)
            {
                _speech.Announce(said, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>A question that nobody answered is asked no longer: the mod's keys act again.</summary>
        protected override void OnClosing() => _question.Stop();

        protected override void AfterItsRowClosedIt()
        {
            if (!(_toOpen is MapNotice notice))
            {
                return;
            }

            if (!_notices.Open(notice))
            {
                _speech.Announce(MapNoticeWords.NotOpened, AnnouncementPriority.High);
            }
            else if (MapNoticeKinds.Of(notice.Kind).BeginsAt is string heading)
            {
                // The game opens the screen inside its click: it is up by now, and has said its name.
                _theScreenBeginsAt(heading);
            }
            else if (MapNoticeKinds.TurnsTheCamera(notice))
            {
                _theCameraTurnsTo(notice.PlaceId);
            }
        }

        private List<PanelRow> Rows() => Standing.Select(RowOf).ToList();

        private PanelRow RowOf(MapNotice notice) => new PanelRow(
            () => MapNoticeWords.Line(notice),
            activate: () =>
            {
                _toOpen = notice;
                AskToClose();
            },
            refusal: () => MapNoticeKinds.HasAnAction(notice) ? null : ListNavigator.NoActionHere,
            alternate: () => PutAway(notice),
            identity: notice.Item);

        /// <summary>U on a notice, and what to say: that it is away, or why it is not, or the question.</summary>
        private string PutAway(MapNotice notice)
        {
            if (notice.HasToBeOpened)
            {
                return MapNoticeWords.HasToBeOpened;
            }

            string PutItAway() => _notices.PutAway(notice) ? MapNoticeWords.PutAway : MapNoticeWords.NotPutAway;
            return MapNoticeKinds.Of(notice.Kind).PuttingItAway is string whatIsLost
                ? _question.Ask("putting a notice away", MapNoticeWords.AskFirst(whatIsLost), PutItAway, () => QuestionWords.Kept)
                : PutItAway();
        }
    }
}

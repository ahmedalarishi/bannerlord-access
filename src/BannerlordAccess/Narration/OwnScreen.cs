using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// A screen of the mod's own that has the keyboard to itself while it is open: how it opens,
    /// stays open and closes. What it says, and what its rows do, is each screen's own. The
    /// options screen was the first (round 110); since round 158 it shares this with others.
    ///
    /// It has the keyboard through <see cref="IModalHost"/>. It never opens without it, closes
    /// if it is ever lost, and gives it back whatever way it closes: the three rules that keep a
    /// screen of the mod from sitting over a game that still listens, and the game from staying
    /// deaf or paused after it. Its keys are a table of their own (Input/OwnScreenHotkeys).
    /// </summary>
    internal abstract class OwnScreen
    {
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;
        private readonly IModalHost _host;
        private readonly Action<OwnScreen> _show;
        private readonly Action<OwnScreen> _hide;
        private readonly Func<string?>? _refuseToOpen;
        private readonly Func<bool>? _isOnTop;

        /// <param name="show">Puts the screen on the mod's screen stack, as a screen of the game is put there.</param>
        /// <param name="hide">Takes it off again.</param>
        /// <param name="refuseToOpen">A sentence when something else of the mod's is in the way, else null.</param>
        /// <param name="isOnTop">Whether the screen is still the last one on the mod's screen stack: false once the game has brought up a screen of its own over it.</param>
        protected OwnScreen(
            IScreenReaderService speech, LogService log, IModalHost host, Action<OwnScreen> show, Action<OwnScreen> hide,
            Func<string?>? refuseToOpen, Func<bool>? isOnTop)
        {
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _show = show ?? throw new ArgumentNullException(nameof(show));
            _hide = hide ?? throw new ArgumentNullException(nameof(hide));
            _refuseToOpen = refuseToOpen;
            _isOnTop = isOnTop;
        }

        public bool IsOpen { get; private set; }

        /// <summary>
        /// True once a row of its own asked for the close: the screen closes as soon as the key
        /// that chose the row is up (the key table sees to it), so that the key does not come up,
        /// or stay down, in a game that has the keyboard back.
        /// </summary>
        public bool CloseAsked { get; private set; }

        /// <summary>True while it is open and the keyboard is with it: false under a dialog of the game.</summary>
        public bool HasKeyboard => IsOpen && _host.HasKeyboard;

        /// <summary>The screen as the log names it: "options screen".</summary>
        protected abstract string NameInTheLog { get; }

        /// <summary>The screen as a refusal names it, with its article: "The options".</summary>
        protected abstract string NameInARefusal { get; }

        /// <summary>What is said as it closes: "Options closed.".</summary>
        protected abstract string SaidAsItCloses { get; }

        /// <summary>
        /// What is said as a row of its own closes it. Null for nothing, where the row goes on to
        /// another screen of the mod's own, which says its name at once (round 160).
        /// </summary>
        protected virtual string? SaidAsItsRowClosesIt => SaidAsItCloses;

        /// <summary>The screen's own key: opens it, or closes it.</summary>
        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
                return;
            }

            string? inTheWay = WhyItStaysShut();
            if (inTheWay != null)
            {
                _speech.Announce(inTheWay, AnnouncementPriority.Interrupt);
                return;
            }

            // The keyboard first: without it there is no screen.
            if (!_host.TryTake(NameInARefusal, out string? refusal))
            {
                _log.Info($"The {NameInTheLog} did not open: " + (refusal ?? "the keyboard could not be taken") + ".");
                _speech.Announce(refusal ?? ScreenRefusals.CannotOpenNow(NameInARefusal), AnnouncementPriority.Interrupt);
                return;
            }

            IsOpen = true;
            try
            {
                OnOpening();
                _log.Info(KeyChoiceWords.Capitalized(NameInTheLog) + " opened.");
                _show(this);
            }
            catch (Exception exception)
            {
                // From here on the keyboard is taken: whatever fails on the way onto the
                // screen stack, a screen that could not be shown must not keep it.
                _log.Error($"The {NameInTheLog} could not be shown; the keyboard is given back.", exception);
                IsOpen = false;
                _host.Release();
            }
        }

        public void Close() => Close(AnnouncementPriority.Interrupt);

        /// <summary>
        /// The key that chose the row which asked for the close is up: the screen closes, and what
        /// the row closed it for is done after that.
        /// </summary>
        public void CloseAsAsked()
        {
            if (IsOpen && CloseAsked)
            {
                Close(AnnouncementPriority.Interrupt, SaidAsItsRowClosesIt);
                AfterItsRowClosedIt();
            }
        }

        /// <summary>One frame of the game. While open, the keyboard is kept; a keyboard lost for good closes the screen.</summary>
        public void Tick()
        {
            if (!IsOpen)
            {
                return;
            }

            if (!_host.Keep())
            {
                _log.Warn($"The {NameInTheLog} lost the keyboard and closes, so that it does not sit over a game that listens.");
                Close();
                return;
            }

            // The game brought up a screen of its own (on the campaign map its pause menu
            // opens by itself when the game's window loses focus). The mod's screen goes,
            // so that there is one screen and the keys are that screen's. Said without
            // cutting off what the game's screen says about itself.
            if (_isOnTop != null && !_isOnTop())
            {
                _log.Info($"Something of the game's came up over the {NameInTheLog}: it closes and leaves the keys to the game.");
                Close(AnnouncementPriority.Normal);
                return;
            }

            WhileOpen();
        }

        /// <summary>A row of the screen's own asks for the close: it closes once the key that chose the row is up.</summary>
        protected void AskToClose() => CloseAsked = true;

        /// <summary>A sentence when the screen is not to open now, said in its place; null when nothing is against it.</summary>
        protected virtual string? WhyItStaysShut() => _refuseToOpen?.Invoke();

        /// <summary>What a screen does once it has the keyboard, before it is shown.</summary>
        protected virtual void OnOpening()
        {
        }

        /// <summary>What a screen does in each frame in which it stays open.</summary>
        protected virtual void WhileOpen()
        {
        }

        /// <summary>What a screen lets go of as it closes, before it says so.</summary>
        protected virtual void OnClosing()
        {
        }

        /// <summary>
        /// What a screen does once a row of its own has closed it (round 158): the game has the
        /// keyboard and its time back by then, so this can open something of the game's. A screen
        /// that closed for another reason does not do it.
        /// </summary>
        protected virtual void AfterItsRowClosedIt()
        {
        }

        /// <param name="priority">Interrupt where the player closes it. Lower where something else does, so that what is being said is heard to its end.</param>
        protected void Close(AnnouncementPriority priority) => Close(priority, SaidAsItCloses);

        private void Close(AnnouncementPriority priority, string? said)
        {
            if (!IsOpen)
            {
                return;
            }

            CloseAsked = false;
            try
            {
                OnClosing();
                if (said != null)
                {
                    _speech.Announce(said, priority);
                }

                // Taken off the stack while it still counts as open, so that the screen
                // underneath says its name again (the hearing quiz's lesson, round 106).
                _hide(this);
            }
            catch (Exception exception)
            {
                _log.Error($"Taking the {NameInTheLog} off the screen stack failed.", exception);
            }
            finally
            {
                // Whatever happened above: the keyboard goes back to the game.
                IsOpen = false;
                _host.Release();
                _log.Info(KeyChoiceWords.Capitalized(NameInTheLog) + " closed.");
            }
        }
    }
}

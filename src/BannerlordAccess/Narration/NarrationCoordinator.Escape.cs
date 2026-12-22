using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Escape on a screen of the game's that has one of the mod's (round 160, ScreenEscape): the question before it, and what is said once the screen has gone with it.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        /// <summary>
        /// The screen on which Escape last went down, where that screen has an Escape of the
        /// mod's; null once the key came up. The key acts as it comes up, as the game's own does,
        /// and one that went down on another screen is nothing to this one.
        /// </summary>
        private NarrationContext? _escapeDownOn;

        /// <summary>The screen on which the mod asks before Escape does what it does there; null while it asks nothing.</summary>
        private NarrationContext? _asksOnEscape;

        /// <summary>
        /// The screen on which Escape's method has just run. The game takes a screen away while
        /// the method runs, and the mod finds it gone in the next frame at the latest: one that is
        /// still there then has stayed, and what closes it later is something else.
        /// </summary>
        private NarrationContext? _escapeRanOn;

        /// <summary>
        /// Whether the mod asks something on the screen in front. Enter and Escape answer, and
        /// every other key of the screen rests. A <see cref="KeyQuestion"/> is no way to ask here:
        /// it rests every key table, and with them the claims that keep Enter from the game, whose
        /// own Enter accepts the offer that the question is about.
        /// </summary>
        public bool IsEscapeAsked =>
            _asksOnEscape != null && !IsModalOverlayShowing && ReferenceEquals(PeekAvailableTop(), _asksOnEscape);

        /// <summary>
        /// Escape came up, and the game is about to act on it on this screen. True where the key
        /// is the mod's there, which has acted then. The game asks more than once in a frame, and
        /// the first time counts. Under another screen the key is the game's: it closes what lies
        /// over this one.
        /// </summary>
        public bool NoteEscapeReleasedOn(object viewModel)
        {
            PurgeDeadContexts();
            NarrationContext? context = PeekAvailableTop();
            if (context?.Descriptor.Escape == null || !ReferenceEquals(context.ViewModel, viewModel))
            {
                return false;
            }

            bool wentDownHere = ReferenceEquals(_escapeDownOn, context);
            _escapeDownOn = null;
            return !wentDownHere || ActOnEscape(context, context.Descriptor.Escape);
        }

        /// <summary>False where the mod could not do it: the player is then left the game's own way.</summary>
        private bool ActOnEscape(NarrationContext context, ScreenEscape escape)
        {
            if (_asksOnEscape != null)
            {
                _asksOnEscape = null;
                _screenReader.Announce(QuestionWords.Kept, AnnouncementPriority.Interrupt);
                return true;
            }

            if (escape.Question == null)
            {
                return Run(context, escape);
            }

            _asksOnEscape = context;
            SayTheQuestionAgain();
            return true;
        }

        /// <summary>Enter, as it comes up on the screen that it went down on while the mod asked there: it does what was asked about. False where the question is up no longer.</summary>
        private bool DoWhatWasAsked(NarrationContext context)
        {
            PurgeDeadContexts();
            if (!IsEscapeAsked || !ReferenceEquals(_asksOnEscape, context))
            {
                return false;
            }

            _asksOnEscape = null;
            if (!Run(context, context.Descriptor.Escape!))
            {
                _screenReader.Announce(QuestionWords.DidNotWork, AnnouncementPriority.Interrupt);
            }

            return true;
        }

        /// <summary>Runs the method. As with a screen's main row, what was being read is cut off before it, and what it came to waits behind what the game says of it.</summary>
        private bool Run(NarrationContext context, ScreenEscape escape)
        {
            _screenReader.Stop();
            _escapeRanOn = context;
            if (!ReflectionAccess.InvokeParameterlessMethod(context.ViewModel, escape.Method, _log))
            {
                return false;
            }

            _log.Info($"Escape on '{context.Descriptor.ScreenName}': {escape.Method}.");
            PlayPressSound(null);
            return true;
        }

        /// <summary>A key was pressed that rests while the mod asks something: the player may have missed the question.</summary>
        public void SayTheQuestionAgain()
        {
            if (_asksOnEscape?.Descriptor.Escape?.Question is { } question)
            {
                _screenReader.Announce(question, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// Every frame, once the screens that have gone are found: what Escape did is over, and a
        /// question that another screen or a story notice came over is dropped. Back on its screen
        /// the player hears no question, so there is none.
        /// </summary>
        private void LetGoOfEscape()
        {
            _escapeRanOn = null;
            if (!IsEscapeAsked)
            {
                _asksOnEscape = null;
            }
        }

        /// <summary>A screen has gone. Where Escape's method has just run on it, it went with that.</summary>
        private void SayWhatEscapeCameTo(NarrationContext gone)
        {
            if (ReferenceEquals(gone, _escapeRanOn) && gone.Descriptor.Escape?.WhenGone is { } said)
            {
                _screenReader.Announce(said, AnnouncementPriority.High);
            }
        }
    }
}

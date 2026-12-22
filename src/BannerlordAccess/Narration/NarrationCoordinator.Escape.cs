using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Escape on a screen of the game's that has one of the mod's (round 160, ScreenEscape), and what is said once the screen has gone with it.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
        /// <summary>
        /// The screen on which Escape last went down, where that screen has an Escape of the
        /// mod's; null once the key came up there. The key acts as it comes up, as the game's own
        /// does, and one that went down elsewhere is nothing to this screen.
        /// </summary>
        private NarrationContext? _escapeDownOn;

        /// <summary>
        /// The view model for which the release of the last press was kept from the game, until the
        /// next press. Over a menu of the map the game asks its view twice in one frame
        /// (MapState.OnTick, read from the game's code, v1.5.7), and what the first time brought,
        /// such as the game's menu over the screen, changes no answer to the second.
        /// </summary>
        private object? _escapeKeptFor;

        /// <summary>
        /// The screen on which Escape's method has just run. The game takes a screen away while
        /// the method runs, and the mod finds it gone in the next frame at the latest: one that is
        /// still there then has stayed, and what closes it later is something else.
        /// </summary>
        private NarrationContext? _escapeRanOn;

        /// <summary>
        /// Escape went down. The key table asks this apart from its lines, of which one acts in a
        /// frame: a press that nobody noted would do nothing at all as it comes up. Under a story
        /// notice the key is the notice's.
        /// </summary>
        public void NoteEscapeWentDown()
        {
            PurgeDeadContexts();
            _escapeKeptFor = null;
            NarrationContext? inFront = PeekAvailableTop();
            _escapeDownOn = inFront?.Descriptor.Escape == null || IsModalOverlayShowing ? null : inFront;
        }

        /// <summary>
        /// Escape came up, and the game is about to act on it on this screen. True where the key
        /// is the mod's there: it has acted then, or lets a key pass that went down elsewhere or
        /// belongs to a story notice. Under another screen the key is the game's: it closes what
        /// lies over this one.
        /// </summary>
        public bool NoteEscapeReleasedOn(object viewModel)
        {
            if (ReferenceEquals(viewModel, _escapeKeptFor))
            {
                return true;
            }

            PurgeDeadContexts();
            NarrationContext? context = PeekAvailableTop();
            if (context?.Descriptor.Escape == null || !ReferenceEquals(context.ViewModel, viewModel))
            {
                return false;
            }

            bool isItsOwn = ReferenceEquals(_escapeDownOn, context) && !IsModalOverlayShowing;
            _escapeDownOn = null;
            if (!isItsOwn)
            {
                _log.Debug($"Escape came up on '{context.Descriptor.ScreenName}' and did nothing: no press on it was noted, or a story notice is up.");
            }
            else if (!DoWhatEscapeDoes(context, context.Descriptor.Escape))
            {
                return false;
            }

            _escapeKeptFor = viewModel;
            return true;
        }

        /// <summary>
        /// As with a screen's main row, what was being read is cut off first, and what the key came
        /// to waits behind what the game says of it. False where the mod could not do it, and the
        /// player is left the game's own way. The game's menu stands in for that way, so a menu that
        /// does not open leaves nothing to the game.
        /// </summary>
        private bool DoWhatEscapeDoes(NarrationContext context, ScreenEscape escape)
        {
            _screenReader.Stop();
            _log.Info($"Escape on '{context.Descriptor.ScreenName}': {escape.Method ?? "the game's menu"}.");
            if (escape.Method == null)
            {
                if (_openTheGamesMenu?.Invoke() != true)
                {
                    _screenReader.Announce(QuestionWords.DidNotWork, AnnouncementPriority.Interrupt);
                }

                return true;
            }

            _escapeRanOn = context;
            if (!ReflectionAccess.InvokeParameterlessMethod(context.ViewModel, escape.Method, _log))
            {
                return false;
            }

            PlayPressSound(null);
            return true;
        }

        /// <summary>Every frame, once the screens that have gone are found: what Escape's method did is over.</summary>
        private void LetGoOfEscape() => _escapeRanOn = null;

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

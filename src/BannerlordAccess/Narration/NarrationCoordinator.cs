using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Bridges "a ViewModel was bound to a screen" events into narration: resolves the
    /// descriptor, announces the screen, and owns the active list navigation context.
    /// Works on plain objects so the whole flow is testable without the game.
    /// </summary>
    public sealed class NarrationCoordinator
    {
        private readonly IScreenReaderService _screenReader;
        private readonly ScreenDescriptorRegistry _registry;
        private readonly LogService _log;

        private object? _activeViewModel;
        private ListNavigator? _navigator;

        public NarrationCoordinator(
            IScreenReaderService screenReader,
            ScreenDescriptorRegistry registry,
            LogService log)
        {
            _screenReader = screenReader;
            _registry = registry;
            _log = log;
        }

        public bool HasActiveNavigation => _navigator != null;

        public void OnMovieLoaded(string movieName, object? dataSource)
        {
            if (dataSource == null)
            {
                return;
            }

            ScreenDescriptor? descriptor = _registry.Resolve(dataSource.GetType());
            if (descriptor == null)
            {
                _log.Debug($"No descriptor for {dataSource.GetType().FullName} (movie '{movieName}').");
                return;
            }

            _activeViewModel = dataSource;
            ListSource? source = ViewModelListSourceFactory.TryCreate(dataSource, descriptor, _log);
            _navigator = source == null ? null : new ListNavigator(source);

            _log.Info($"Screen narration attached: '{descriptor.ScreenName}' ({dataSource.GetType().Name}, movie '{movieName}').");
            _screenReader.Announce(descriptor.ScreenName, AnnouncementPriority.High);
        }

        public void OnMovieReleased(object? dataSource)
        {
            if (dataSource != null && ReferenceEquals(dataSource, _activeViewModel))
            {
                _log.Info($"Screen narration detached ({dataSource.GetType().Name}).");
                _activeViewModel = null;
                _navigator = null;
            }
        }

        public void MoveNext()
        {
            if (_navigator != null)
            {
                _screenReader.Announce(_navigator.MoveNext(), AnnouncementPriority.Interrupt);
            }
        }

        public void MovePrevious()
        {
            if (_navigator != null)
            {
                _screenReader.Announce(_navigator.MovePrevious(), AnnouncementPriority.Interrupt);
            }
        }

        public void ReadCurrent()
        {
            if (_navigator != null)
            {
                _screenReader.Announce(_navigator.ReadCurrent(), AnnouncementPriority.Interrupt);
            }
        }

        public void Activate()
        {
            if (_navigator == null)
            {
                return;
            }

            ActivationResult result = _navigator.Activate();
            if (!result.Activated)
            {
                _screenReader.Announce(result.Announcement, AnnouncementPriority.Interrupt);
            }
            // On success the incoming screen announces itself; echoing the click adds noise.
        }
    }
}

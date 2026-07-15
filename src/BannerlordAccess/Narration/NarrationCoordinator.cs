using System;
using System.Collections.Generic;
using System.Text;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Bridges "a ViewModel was bound to a screen" events into narration: resolves descriptors,
    /// announces screens, and owns a stack of navigation contexts. A stack because Gauntlet
    /// layers stack (popup over menu), and because some layers (GlobalLayer popups) tear down
    /// without ever firing ReleaseMovie — those pop their context on activation instead.
    /// Works on plain objects so the whole flow is testable without the game.
    /// </summary>
    public sealed class NarrationCoordinator
    {
        private sealed class NarrationContext
        {
            public NarrationContext(object viewModel, ScreenDescriptor descriptor, ListNavigator? navigator, Func<bool> isAvailable)
            {
                ViewModel = viewModel;
                Descriptor = descriptor;
                Navigator = navigator;
                IsAvailable = isAvailable;
            }

            public object ViewModel { get; }

            public ScreenDescriptor Descriptor { get; }

            public ListNavigator? Navigator { get; }

            public Func<bool> IsAvailable { get; }
        }

        private readonly IScreenReaderService _screenReader;
        private readonly ScreenDescriptorRegistry _registry;
        private readonly LogService _log;

        /// <summary>Bottom-to-top; the last entry is the screen the user is interacting with.</summary>
        private readonly List<NarrationContext> _contexts = new List<NarrationContext>();

        public NarrationCoordinator(
            IScreenReaderService screenReader,
            ScreenDescriptorRegistry registry,
            LogService log)
        {
            _screenReader = screenReader;
            _registry = registry;
            _log = log;
        }

        public bool HasActiveNavigation => _contexts.Count > 0;

        private NarrationContext? Top => _contexts.Count > 0 ? _contexts[_contexts.Count - 1] : null;

        /// <param name="isNavigationAvailable">
        /// Live gate polled before every navigation action — in game, the owning layer's
        /// IsActive flag, so a covering screen silences us and popping it restores us.
        /// </param>
        public void OnMovieLoaded(string movieName, object? dataSource, Func<bool>? isNavigationAvailable = null)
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

            _contexts.RemoveAll(c => ReferenceEquals(c.ViewModel, dataSource)); // reload replaces, never duplicates
            ListSource? source = ViewModelListSourceFactory.TryCreate(dataSource, descriptor, _log);
            var context = new NarrationContext(
                dataSource,
                descriptor,
                source == null ? null : new ListNavigator(source),
                isNavigationAvailable ?? AlwaysAvailable);
            _contexts.Add(context);

            _log.Info($"Screen narration attached: '{descriptor.ScreenName}' ({dataSource.GetType().Name}, movie '{movieName}', depth {_contexts.Count}).");
            _screenReader.Announce(ComposeAttachAnnouncement(context), AnnouncementPriority.High);
        }

        public void OnMovieReleased(object? dataSource)
        {
            if (dataSource == null)
            {
                return;
            }

            NarrationContext? top = Top;
            int removed = _contexts.RemoveAll(c => ReferenceEquals(c.ViewModel, dataSource));
            if (removed == 0)
            {
                return;
            }

            _log.Info($"Screen narration detached ({dataSource.GetType().Name}, depth {_contexts.Count}).");
            if (top != null && ReferenceEquals(top.ViewModel, dataSource))
            {
                AnnounceRestoredTop();
            }
        }

        public void MoveNext() => MoveOrReread(navigator => navigator.MoveNext());

        public void MovePrevious() => MoveOrReread(navigator => navigator.MovePrevious());

        public void ReadCurrent() => MoveOrReread(navigator => navigator.ReadCurrent());

        public void Activate()
        {
            NarrationContext? context = Top;
            if (context == null || !context.IsAvailable())
            {
                return;
            }

            if (context.Navigator != null)
            {
                ActivationResult result = context.Navigator.Activate();
                if (!result.Activated)
                {
                    _screenReader.Announce(result.Announcement, AnnouncementPriority.Interrupt);
                }

                // On success the incoming screen announces itself; echoing the click adds noise.
                return;
            }

            if (context.Descriptor.ActivateMethod == null)
            {
                return;
            }

            bool invoked = ReflectionAccess.InvokeParameterlessMethod(
                context.ViewModel, context.Descriptor.ActivateMethod, _log);
            if (invoked && context.Descriptor.PopContextOnActivate)
            {
                _contexts.Remove(context);
                _log.Info($"Context popped after activation ('{context.Descriptor.ScreenName}', depth {_contexts.Count}).");
                AnnounceRestoredTop();
            }
        }

        private void MoveOrReread(Func<ListNavigator, string> navigatorAction)
        {
            NarrationContext? context = Top;
            if (context == null || !context.IsAvailable())
            {
                return;
            }

            string announcement = context.Navigator != null
                ? navigatorAction(context.Navigator)
                : ComposeAttachAnnouncement(context); // list-less popup: arrows re-read it, live
            _screenReader.Announce(announcement, AnnouncementPriority.Interrupt);
        }

        private void AnnounceRestoredTop()
        {
            NarrationContext? restored = Top;
            if (restored != null)
            {
                _screenReader.Announce(restored.Descriptor.ScreenName, AnnouncementPriority.High);
            }
        }

        /// <summary>Screen name, body properties (read live), then the usage hint, as one utterance.</summary>
        private string ComposeAttachAnnouncement(NarrationContext context)
        {
            var parts = new List<string> { context.Descriptor.ScreenName };
            foreach (string propertyName in context.Descriptor.AnnounceProperties)
            {
                string? value = ReflectionAccess.ReadProperty<string>(context.ViewModel, propertyName, _log);
                if (!string.IsNullOrEmpty(value))
                {
                    parts.Add(value!);
                }
            }

            if (context.Descriptor.AttachHint != null)
            {
                parts.Add(context.Descriptor.AttachHint);
            }

            var builder = new StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                string part = i < parts.Count - 1 ? parts[i].TrimEnd('.', ' ') : parts[i];
                if (i > 0)
                {
                    builder.Append(". ");
                }

                builder.Append(part);
            }

            return builder.ToString();
        }

        private static bool AlwaysAvailable() => true;
    }
}

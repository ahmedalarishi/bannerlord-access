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
    /// Tabbed options hosts rebuild their navigable list per tab switch.
    /// Works on plain objects so the whole flow is testable without the game.
    /// </summary>
    public sealed class NarrationCoordinator
    {
        private sealed class NarrationContext
        {
            public NarrationContext(object viewModel, ScreenDescriptor descriptor, Func<bool> isAvailable, Func<bool> isAlive)
            {
                ViewModel = viewModel;
                Descriptor = descriptor;
                IsAvailable = isAvailable;
                IsAlive = isAlive;
            }

            public object ViewModel { get; }

            public ScreenDescriptor Descriptor { get; }

            public Func<bool> IsAvailable { get; }

            /// <summary>
            /// False once the owning layer was finalized. Screens that tear down without
            /// ReleaseMovie (Options, GlobalLayers) are detected and purged through this.
            /// </summary>
            public Func<bool> IsAlive { get; }

            /// <summary>
            /// True once the screen has introduced itself. A context that slotted
            /// beneath a higher-priority surface attaches silently; when input later
            /// falls through to it, it introduces itself once (round 61).
            /// </summary>
            public bool Announced { get; set; }

            /// <summary>Rebuilt on tab switches for tabbed hosts; fixed otherwise.</summary>
            public ListNavigator? Navigator { get; set; }

            /// <summary>The source behind Navigator, for item-level reads (activation announcements).</summary>
            public ListSource? Source { get; set; }

            /// <summary>(index, direction) → new value text; present only for adjustable option lists.</summary>
            public Func<int, int, string?>? AdjustAt { get; set; }

            /// <summary>Extra announce parts describing the active tab, refreshed on switches.</summary>
            public List<string> TabParts { get; } = new List<string>();

            /// <summary>Last seen text of the echo property — the diff base for typed-input echo.</summary>
            public string? LastEchoText { get; set; }

            /// <summary>Last seen validation reason, so it speaks once instead of per keystroke.</summary>
            public string? LastEchoReason { get; set; }

            /// <summary>A synthetic search session (typed characters edit the query).</summary>
            public bool IsSearch { get; set; }

            /// <summary>
            /// The real search widget holds keyboard focus: the game consumes typing
            /// itself (layout-aware) and its own hotkeys are muted by that focus —
            /// the echo comes from polling the query property instead of key capture.
            /// </summary>
            public bool SearchNativeTyping { get; set; }
        }

        private sealed class OverlayEntry
        {
            public OverlayEntry(object viewModel, ScreenDescriptor descriptor, Func<bool> isAlive)
            {
                ViewModel = viewModel;
                Descriptor = descriptor;
                IsAlive = isAlive;
            }

            public object ViewModel { get; }

            public ScreenDescriptor Descriptor { get; }

            public Func<bool> IsAlive { get; }
        }

        private sealed class CompanionEntry
        {
            public CompanionEntry(object viewModel, Func<bool> isAlive)
            {
                ViewModel = viewModel;
                IsAlive = isAlive;
            }

            public object ViewModel { get; }

            public Func<bool> IsAlive { get; }
        }

        private readonly IScreenReaderService _screenReader;
        private readonly ScreenDescriptorRegistry _registry;
        private readonly LogService _log;

        /// <summary>Bottom-to-top; the last entry is the screen the user is interacting with.</summary>
        private readonly List<NarrationContext> _contexts = new List<NarrationContext>();

        /// <summary>Live overlays (hints, objectives) — announce-on-change, never navigable.</summary>
        private readonly List<OverlayEntry> _overlays = new List<OverlayEntry>();

        /// <summary>Silent named companions (the encyclopedia's navigator bar), reachable by name.</summary>
        private readonly Dictionary<string, CompanionEntry> _companions = new Dictionary<string, CompanionEntry>();

        private readonly Action? _playActivationSound;
        private readonly Func<bool>? _tryFocusSearchField;
        private readonly Action? _releaseSearchField;

        public NarrationCoordinator(
            IScreenReaderService screenReader,
            ScreenDescriptorRegistry registry,
            LogService log,
            Action? playActivationSound = null,
            Func<bool>? tryFocusSearchField = null,
            Action? releaseSearchField = null,
            Action<string>? openEncyclopediaLink = null)
        {
            _screenReader = screenReader;
            _registry = registry;
            _log = log;
            _playActivationSound = playActivationSound;
            _tryFocusSearchField = tryFocusSearchField;
            _releaseSearchField = releaseSearchField;
            _openEncyclopediaLink = openEncyclopediaLink;
        }

        private readonly Action<string>? _openEncyclopediaLink;

        /// <summary>
        /// Ctrl+Period: open the encyclopedia page of the focused person or troop
        /// (round 63, user design — the sighted click-the-name affordance). A declared
        /// ItemEncyclopediaMethod is invoked on the item; otherwise the unambiguous
        /// ExecuteOpenEncyclopedia is tried tolerantly (the people panel has it), then
        /// a declared link property opens through the game's own GoToLink. The opened
        /// page announces itself; an item with no entry refuses audibly.
        /// </summary>
        public void OpenEncyclopediaForCurrentItem()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context?.Source?.ItemAt == null || context.Navigator == null
                || context.Navigator.CurrentIndex < 0)
            {
                return;
            }

            object? item = ReflectionAccess.Guard<object?>(
                _log, "encyclopedia item read", null,
                () => context.Source.ItemAt(context.Navigator.CurrentIndex));
            if (item == null)
            {
                return;
            }

            // Declared hooks first (computed link, then static path), then the
            // tolerant default method — so a screen's own wiring always wins.
            if (_openEncyclopediaLink != null)
            {
                string? link = null;
                if (context.Descriptor.ItemEncyclopediaLink != null)
                {
                    link = ReflectionAccess.Guard<string?>(_log, "encyclopedia link delegate", null,
                        () => context.Descriptor.ItemEncyclopediaLink(item, _log));
                }
                else if (context.Descriptor.ItemEncyclopediaLinkProperty != null)
                {
                    link = ReflectionAccess.ReadProperty<string>(
                        item, context.Descriptor.ItemEncyclopediaLinkProperty, _log);
                }

                if (!string.IsNullOrEmpty(link))
                {
                    _openEncyclopediaLink(link!);
                    _playActivationSound?.Invoke();
                    _log.Debug($"Encyclopedia opened via link on {item.GetType().Name}.");
                    return;
                }
            }

            string method = context.Descriptor.ItemEncyclopediaMethod ?? "ExecuteOpenEncyclopedia";
            if (ReflectionAccess.TryInvokeParameterlessMethod(item, method, _log))
            {
                _playActivationSound?.Invoke();
                _log.Debug($"Encyclopedia opened via {method} on {item.GetType().Name}.");
                return;
            }

            _screenReader.Announce("No encyclopedia entry here.", AnnouncementPriority.Interrupt);
        }

        public bool HasActiveNavigation => _contexts.Count > 0;

        /// <summary>
        /// True when some context's owning layer is actually receiving input. Alive-but-buried
        /// contexts (a town menu underneath a location scene) don't count — mission and map
        /// keys stay live over those while regular navigation still refuses them.
        /// </summary>
        public bool HasFocusedNavigation
        {
            get
            {
                PurgeDeadContexts();
                foreach (NarrationContext context in _contexts)
                {
                    if (context.IsAvailable())
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Is an overlay with this screen name currently live? (e.g. "Orders".)</summary>
        public bool HasLiveOverlayNamed(string screenName)
        {
            PurgeDeadContexts();
            foreach (OverlayEntry overlay in _overlays)
            {
                if (overlay.Descriptor.ScreenName == screenName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Enter pressed with no navigable context: a modal overlay (a full-screen story
        /// notification demanding a click) that declares a modal flag and a dismiss method
        /// gets activated. Returns true when one was.
        /// </summary>
        public bool TryActivateModalOverlay()
        {
            PurgeDeadContexts();
            foreach (OverlayEntry overlay in _overlays)
            {
                ScreenDescriptor descriptor = overlay.Descriptor;
                if (descriptor.OverlayModalProperty == null || descriptor.OverlayActivateMethod == null)
                {
                    continue;
                }

                if (!ReflectionAccess.ReadProperty<bool>(overlay.ViewModel, descriptor.OverlayModalProperty, _log))
                {
                    continue;
                }

                if (ReflectionAccess.InvokeParameterlessMethod(
                        overlay.ViewModel, descriptor.OverlayActivateMethod, _log))
                {
                    _log.Info($"Modal overlay '{descriptor.ScreenName}' dismissed via Enter.");
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Cycled by Tab when stacked contexts coexist (settlement menu + people panel);
        /// any stack mutation resets focus to the true top.
        /// </summary>
        private int _focusOffset;

        private NarrationContext? Top
        {
            get
            {
                if (_contexts.Count == 0)
                {
                    return null;
                }

                int offset = ((_focusOffset % _contexts.Count) + _contexts.Count) % _contexts.Count;
                return _contexts[_contexts.Count - 1 - offset];
            }
        }

        /// <summary>
        /// The context a user gesture addresses. Normally the focused top; when that
        /// context's layer gate fails, input falls through to the TOPMOST AVAILABLE
        /// context instead of refusing — a higher-priority surface (a conversation)
        /// can sit suspended above the screen that is really live (round 61: the
        /// weaponsmith's trade screen loading over a scene conversation left every
        /// arrow silent). When nothing is available (a menu buried under a running
        /// mission), null — gestures refuse and the mission owns the keys, as before.
        /// </summary>
        private NarrationContext? AvailableTop()
        {
            NarrationContext? focused = Top;
            if (focused == null || focused.IsAvailable())
            {
                return focused;
            }

            for (int i = _contexts.Count - 1; i >= 0; i--)
            {
                if (_contexts[i].IsAvailable())
                {
                    NarrationContext context = _contexts[i];
                    if (!context.Announced)
                    {
                        // It attached silently beneath a surface that has since been
                        // suspended — introduce it once before the gesture acts.
                        context.Announced = true;
                        _screenReader.Announce(
                            ComposeParts(BuildAttachParts(context)), AnnouncementPriority.High);
                    }

                    return context;
                }
            }

            return null;
        }

        /// <param name="isNavigationAvailable">
        /// Live gate polled before every navigation action — in game, the owning layer's
        /// IsActive flag, so a covering screen silences us and popping it restores us.
        /// </param>
        /// <param name="isAlive">
        /// Live probe for whether the owning layer still exists — in game, its UIContext
        /// staying non-null. A context whose layer died without ReleaseMovie gets purged.
        /// </param>
        public void OnMovieLoaded(
            string movieName,
            object? dataSource,
            Func<bool>? isNavigationAvailable = null,
            Func<bool>? isAlive = null)
        {
            PurgeDeadContexts();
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

            if (descriptor.CompanionName != null)
            {
                // Silent by design: the companion never speaks or navigates; other
                // descriptors reach it by name (Left-goes-back on encyclopedia pages).
                _companions[descriptor.CompanionName] =
                    new CompanionEntry(dataSource, isAlive ?? AlwaysAvailable);
                _log.Info($"Companion registered: '{descriptor.CompanionName}' ({dataSource.GetType().Name}, movie '{movieName}').");
                return;
            }

            if (descriptor.IsOverlay)
            {
                _overlays.RemoveAll(o => ReferenceEquals(o.ViewModel, dataSource));
                var entry = new OverlayEntry(dataSource, descriptor, isAlive ?? AlwaysAvailable);
                _overlays.Add(entry);
                _log.Info($"Overlay narration attached: '{descriptor.ScreenName}' ({dataSource.GetType().Name}, movie '{movieName}').");
                // Describe the initial state when the panel arrives with content (empty
                // composers keep boot-time hosts silent).
                AnnounceOverlay(entry, "attach", entry.Descriptor.OverlayAttachComposer);
                return; // Overlays never own the stack; afterwards they speak only on changes.
            }

            // A page opened while a search session was up (a chosen result, or any other
            // navigation) — the session is over; the incoming page owns the keys.
            if (_contexts.RemoveAll(c => c.IsSearch) > 0)
            {
                ReleaseSearchFieldFocus();
                _log.Info("Search session ended by a page change.");
            }

            _contexts.RemoveAll(c => ReferenceEquals(c.ViewModel, dataSource)); // reload replaces, never duplicates
            var context = new NarrationContext(
                dataSource, descriptor, isNavigationAvailable ?? AlwaysAvailable, isAlive ?? AlwaysAvailable);
            SeedTextEchoState(context);
            if (descriptor.TabbedOptions != null)
            {
                RefreshTabView(context);
            }
            else
            {
                // Custom sources cover shapes the reflection factory can't (nested lists
                // like recruitment's notables-with-troops); the factory handles the rest.
                ListSource? source;
                if (descriptor.CustomListSource != null)
                {
                    try
                    {
                        source = descriptor.CustomListSource(dataSource, _log);
                    }
                    catch (Exception exception)
                    {
                        _log.Error($"Custom list source for '{descriptor.ScreenName}' failed.", exception);
                        source = null;
                    }
                }
                else
                {
                    source = ViewModelListSourceFactory.TryCreate(dataSource, descriptor, _log);
                }

                if (descriptor.CompanionListEntries != null && descriptor.CompanionListEntries.Length > 0)
                {
                    // Control entries (Forward) sit on top of the page's own list; a page
                    // without a list still gets a browsable list of just the controls.
                    source = WrapWithCompanionEntries(descriptor.CompanionListEntries, source);
                }

                context.Source = source;
                context.Navigator = source == null ? null : new ListNavigator(source);
                if (source?.AdjustAt != null)
                {
                    context.AdjustAt = source.AdjustAt; // custom Left/Right semantics (drilling)
                }
            }

            _focusOffset = 0;
            if (descriptor.IsAuxiliary && _contexts.Count > 0)
            {
                // Side panels attach BELOW the primary surface and stay quiet: the menu
                // keeps the arrows, Tab reaches the panel.
                _contexts.Insert(_contexts.Count - 1, context);
                _log.Info($"Auxiliary narration attached below top: '{descriptor.ScreenName}' "
                    + $"({dataSource.GetType().Name}, movie '{movieName}', depth {_contexts.Count}).");
                return;
            }

            // A lower-priority surface loading later slots BENEATH any live
            // higher-priority one (the encounter menu loads over the conversation
            // while the conversation stays the game's interactive surface) — but only
            // while that surface is genuinely still interactive: a screen that COVERS
            // the conversation deactivates its layer (round 61's trade-from-
            // conversation), and the newcomer then belongs on top.
            int insertAt = _contexts.Count;
            while (insertAt > 0
                && _contexts[insertAt - 1].Descriptor.StackPriority > descriptor.StackPriority
                && _contexts[insertAt - 1].IsAvailable())
            {
                insertAt--;
            }

            bool onTop = insertAt == _contexts.Count;
            _contexts.Insert(insertAt, context);
            if (!onTop)
            {
                // Not the interactive surface: attach silently (announcing here spoke
                // over the surface that actually owns the keys — round 61).
                _log.Info($"Screen narration slotted beneath a higher-priority surface: "
                    + $"'{descriptor.ScreenName}' ({dataSource.GetType().Name}, movie '{movieName}', "
                    + $"position {insertAt + 1} of {_contexts.Count}).");
                return;
            }

            _log.Info($"Screen narration attached: '{descriptor.ScreenName}' ({dataSource.GetType().Name}, movie '{movieName}', depth {_contexts.Count}).");
            context.Announced = true;
            _screenReader.Announce(ComposeParts(BuildAttachParts(context)), AnnouncementPriority.High);

            // An auto popup may already be showing when the screen opens (a map
            // notification opens the kingdom screen straight onto a decision).
            CheckAutoPopups(context);
        }

        public void OnMovieReleased(object? dataSource)
        {
            PurgeDeadContexts();
            if (dataSource == null)
            {
                return;
            }

            if (_overlays.RemoveAll(o => ReferenceEquals(o.ViewModel, dataSource)) > 0)
            {
                _log.Info($"Overlay narration detached ({dataSource.GetType().Name}).");
                return;
            }

            foreach (string companionName in new List<string>(_companions.Keys))
            {
                if (ReferenceEquals(_companions[companionName].ViewModel, dataSource))
                {
                    _companions.Remove(companionName);
                    _log.Info($"Companion detached: '{companionName}'.");
                    return;
                }
            }

            NarrationContext? top = Top;
            int removed = _contexts.RemoveAll(c => ReferenceEquals(c.ViewModel, dataSource));
            if (removed == 0)
            {
                return;
            }

            _focusOffset = 0;

            _log.Info($"Screen narration detached ({dataSource.GetType().Name}, depth {_contexts.Count}).");
            if (top != null && ReferenceEquals(top.ViewModel, dataSource))
            {
                AnnounceRestoredTop();
            }
        }

        public void MoveNext() => MoveOrReread(navigator => navigator.MoveNext());

        public void MovePrevious()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            // The screen's own text is a real position ABOVE the first item (user
            // design): Up from the first item — or from nowhere — lands on it and reads
            // it; Down re-enters the list at item one. List-less screens keep their
            // full re-read (hint included) on every arrow.
            if (IsListUsable(context)
                && (context.Navigator!.CurrentIndex < 0 || context.Navigator.IsAtStart))
            {
                context.Navigator.MoveToHeader();
                _screenReader.Announce(
                    ComposeParts(BuildAttachParts(context, includeHint: false)), AnnouncementPriority.Interrupt);
                return;
            }

            AnnounceMoveResult(context, navigator => navigator.MovePrevious());
        }

        /// <summary>
        /// Home: jump to the header position and read the screen's text; on list-less
        /// screens, the usual full re-read.
        /// </summary>
        public void FocusHeader()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (IsListUsable(context))
            {
                context.Navigator!.MoveToHeader();
                _screenReader.Announce(
                    ComposeParts(BuildAttachParts(context, includeHint: false)), AnnouncementPriority.Interrupt);
                return;
            }

            _screenReader.Announce(ComposeParts(BuildAttachParts(context)), AnnouncementPriority.Interrupt);
        }

        /// <summary>End: jump to the last item; on list-less screens, the usual full re-read.</summary>
        public void FocusLast()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            AnnounceMoveResult(context, navigator => navigator.MoveToLast());
        }

        private bool IsListUsable(NarrationContext context)
        {
            return context.Navigator != null
                && ReflectionAccess.Guard(_log, "list emptiness check", 0, () => context.Source?.Count() ?? 0) > 0;
        }

        public void ReadCurrent() => MoveOrReread(navigator => navigator.ReadCurrent());

        /// <summary>True when this ViewModel's screen wants live property-change events routed in.</summary>
        public bool WantsPropertyChanges(object? dataSource)
        {
            if (dataSource == null)
            {
                return false;
            }

            ScreenDescriptor? descriptor = _registry.Resolve(dataSource.GetType());
            return descriptor != null
                && (descriptor.ReannounceOnPropertyChange.Count > 0
                    || descriptor.TextEchoProperty != null
                    || descriptor.AutoPopups != null);
        }

        /// <summary>
        /// Properties holding child ViewModels whose change events should route to this
        /// ViewModel as well (children created once and mutated in place fire no events on
        /// their host).
        /// </summary>
        public IReadOnlyList<string> GetChildSubscriptionProperties(object? dataSource)
        {
            if (dataSource == null)
            {
                return Array.Empty<string>();
            }

            ScreenDescriptor? descriptor = _registry.Resolve(dataSource.GetType());
            return descriptor?.ChildViewModelProperties ?? (IReadOnlyList<string>)Array.Empty<string>();
        }

        /// <summary>
        /// A property changed on a live ViewModel (routed from the typed
        /// PropertyChangedWithValue events by the game-facing layer). If it belongs to the
        /// top context and is declared in ReannounceOnPropertyChange, the screen re-announces
        /// with live content; the dedup window absorbs multi-property refresh storms.
        /// </summary>
        public void OnViewModelPropertyChanged(object? viewModel, string? propertyName)
        {
            if (viewModel == null || propertyName == null)
            {
                return;
            }

            PurgeDeadContexts();
            foreach (OverlayEntry overlay in _overlays)
            {
                if (!ReferenceEquals(overlay.ViewModel, viewModel))
                {
                    continue;
                }

                if (IsDeclaredChange(overlay.Descriptor, propertyName))
                {
                    AnnounceOverlay(overlay, propertyName);
                }

                return;
            }

            // Auto popups open on the game's own schedule: any routed change on a host
            // that declares them — top or buried — re-checks visibility. A popup already
            // on top re-announces on the changes its own descriptor declares (a follow-up
            // decision swaps content on the same popup ViewModel; child routing reports
            // those events as the host's).
            NarrationContext? autoPopupHost = null;
            foreach (NarrationContext candidate in _contexts)
            {
                if (ReferenceEquals(candidate.ViewModel, viewModel) && candidate.Descriptor.AutoPopups != null)
                {
                    autoPopupHost = candidate;
                    break;
                }
            }

            if (autoPopupHost != null)
            {
                if (CheckAutoPopups(autoPopupHost))
                {
                    return; // the popup announced itself
                }

                NarrationContext? currentTop = Top;
                if (currentTop != null
                    && !ReferenceEquals(currentTop, autoPopupHost)
                    && IsAutoPopupOf(autoPopupHost, currentTop)
                    && IsDeclaredChange(currentTop.Descriptor, propertyName))
                {
                    _screenReader.Announce(
                        ComposeParts(BuildAttachParts(currentTop, includeHint: false)), AnnouncementPriority.High);
                    return;
                }
            }

            NarrationContext? context = Top;
            if (context == null
                || !ReferenceEquals(context.ViewModel, viewModel)
                || !context.IsAvailable())
            {
                return; // Buried or unknown screens stay silent; the top context owns speech.
            }

            if (context.Descriptor.TextEchoProperty != null
                && string.Equals(context.Descriptor.TextEchoProperty, propertyName, StringComparison.Ordinal))
            {
                AnnounceTextEcho(context);
                return;
            }

            if (IsDeclaredChange(context.Descriptor, propertyName))
            {
                // Live content re-read; the usage hint spoke at attach and would be noise here.
                _screenReader.Announce(
                    ComposeParts(BuildAttachParts(context, includeHint: false)), AnnouncementPriority.High);
            }
        }

        /// <summary>Seed the echo diff base so pre-filled default text is not replayed as typing.</summary>
        private void SeedTextEchoState(NarrationContext context)
        {
            ScreenDescriptor descriptor = context.Descriptor;
            if (descriptor.TextEchoProperty == null)
            {
                return;
            }

            context.LastEchoText = ReflectionAccess.ReadProperty<string>(
                context.ViewModel, descriptor.TextEchoProperty, _log);
            context.LastEchoReason = descriptor.TextEchoValidationProperty == null
                ? null
                : ReflectionAccess.ReadPropertyAsText(
                    context.ViewModel, descriptor.TextEchoValidationProperty, _log);
        }

        /// <summary>
        /// The echo property changed on the focused text field: speak the diff (the typed
        /// or deleted characters) at Interrupt priority — fast typing preempts itself and
        /// repeated characters bypass the dedup window. The validator's failure reason
        /// rides along the first time it appears.
        /// </summary>
        private void AnnounceTextEcho(NarrationContext context)
        {
            ScreenDescriptor descriptor = context.Descriptor;
            string? newText = ReflectionAccess.ReadProperty<string>(
                context.ViewModel, descriptor.TextEchoProperty, _log);
            bool obfuscated = descriptor.TextEchoObfuscatedProperty != null
                && ReflectionAccess.ReadProperty<bool>(
                    context.ViewModel, descriptor.TextEchoObfuscatedProperty, _log);
            string? echo = TextEchoComposer.ComposeChange(context.LastEchoText, newText, obfuscated);
            context.LastEchoText = newText;

            string? reasonNow = descriptor.TextEchoValidationProperty == null
                ? null
                : ReflectionAccess.ReadPropertyAsText(
                    context.ViewModel, descriptor.TextEchoValidationProperty, _log);
            string? reasonAnnouncement = TextEchoComposer.ComposeValidationChange(
                context.LastEchoReason, reasonNow);
            context.LastEchoReason = reasonNow;

            if (echo == null && reasonAnnouncement == null)
            {
                return;
            }

            var parts = new List<string>();
            if (echo != null)
            {
                parts.Add(echo);
            }

            if (reasonAnnouncement != null)
            {
                parts.Add(reasonAnnouncement);
            }

            _screenReader.Announce(ComposeParts(parts), AnnouncementPriority.Interrupt);
        }

        /// <summary>Is this context one of the host's declared auto popups? (Descriptors are registered instances.)</summary>
        private static bool IsAutoPopupOf(NarrationContext host, NarrationContext candidate)
        {
            var entries = host.Descriptor.AutoPopups;
            if (entries == null)
            {
                return false;
            }

            foreach ((_, _, ScreenDescriptor popupDescriptor) in entries)
            {
                if (ReferenceEquals(popupDescriptor, candidate.Descriptor))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsDeclaredChange(ScreenDescriptor descriptor, string propertyName)
        {
            foreach (string declaredName in descriptor.ReannounceOnPropertyChange)
            {
                if (string.Equals(declaredName, propertyName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private void AnnounceOverlay(
            OverlayEntry overlay, string changedProperty, Func<object, LogService, string?>? preferredComposer = null)
        {
            Func<object, LogService, string?>? composer = preferredComposer ?? overlay.Descriptor.OverlayComposer;
            string? text = composer != null
                ? ReflectionAccess.Guard<string?>(_log, "overlay composition", null,
                    () => composer(overlay.ViewModel, _log))
                : null;
            if (!string.IsNullOrEmpty(text))
            {
                // Normal priority: overlays inform without cutting off active navigation speech.
                _screenReader.Announce(text!, AnnouncementPriority.Normal);
            }
            else
            {
                _log.Debug($"Overlay '{overlay.Descriptor.ScreenName}' stayed silent on '{changedProperty}' (composer returned empty).");
            }
        }

        /// <summary>
        /// On-demand review of every live overlay's full state (objectives, hints) — bound
        /// to a hotkey. Speaks "No objectives." when nothing composes, so the key always
        /// gives feedback.
        /// </summary>
        public void AnnounceOverlays()
        {
            PurgeDeadContexts();
            bool announcedAny = false;
            foreach (OverlayEntry overlay in _overlays)
            {
                Func<object, LogService, string?>? composer =
                    overlay.Descriptor.OverlayAttachComposer ?? overlay.Descriptor.OverlayComposer;
                string? text = composer == null
                    ? null
                    : ReflectionAccess.Guard<string?>(_log, "overlay review composition", null,
                        () => composer(overlay.ViewModel, _log));
                if (!string.IsNullOrEmpty(text))
                {
                    _screenReader.Announce(text!, AnnouncementPriority.Interrupt);
                    announcedAny = true;
                }
            }

            if (!announcedAny)
            {
                _screenReader.Announce("No objectives.", AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// A screen was popped. Screens closing without ReleaseMovie leave a dead top
        /// context; purge those and re-announce whatever screen is now in charge so the
        /// user immediately knows where they are.
        /// </summary>
        public void OnScreenPopped()
        {
            NarrationContext? topBefore = Top;
            PurgeDeadContexts();
            if (Top != null && !ReferenceEquals(Top, topBefore))
            {
                AnnounceRestoredTop();
            }
        }

        /// <summary>
        /// Enter. On tabbed options hosts this does nothing: the screen's own tick already
        /// maps Enter to save-and-close and Escape to discard-and-close, and double-acting
        /// would toggle an item in the same instant the screen closes.
        /// </summary>
        public void Activate()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null
                || context.Descriptor.TabbedOptions != null || context.Descriptor.SuppressEnterActivation)
            {
                return;
            }

            if (context.Navigator != null)
            {
                ActivateItemOn(context);
                return;
            }

            if (context.Descriptor.ActivateMethod == null)
            {
                return;
            }

            bool invoked = ReflectionAccess.InvokeParameterlessMethod(
                context.ViewModel, context.Descriptor.ActivateMethod, _log);
            if (invoked)
            {
                _playActivationSound?.Invoke();
            }

            if (invoked && context.Descriptor.PopContextOnActivate)
            {
                _contexts.Remove(context);
                _focusOffset = 0;
                _log.Info($"Context popped after activation ('{context.Descriptor.ScreenName}', depth {_contexts.Count}).");
                AnnounceRestoredTop();
            }
        }

        /// <summary>
        /// Space: activate the focused list item on any screen — the only activation path on
        /// tabbed screens (where Enter belongs to the game), a secondary one elsewhere.
        /// </summary>
        public void ActivateCurrentItem()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null || context.Navigator == null)
            {
                return;
            }

            ActivateItemOn(context);
        }

        /// <summary>True while the top screen reserves bare Space for the game (conversations).</summary>
        public bool BareSpaceActivationSuppressed
        {
            get
            {
                PurgeDeadContexts();
                return Top?.Descriptor.SuppressBareSpaceActivation == true;
            }
        }

        /// <summary>
        /// True while the screen that owns the keys reserves bare U for the game (the
        /// deployment screen, where U is the campaign fleet key); Ctrl+Space still works.
        /// </summary>
        public bool BareAlternateActionSuppressed
        {
            get
            {
                PurgeDeadContexts();
                return AvailableTop()?.Descriptor.SuppressBareAlternateAction == true;
            }
        }

        /// <summary>
        /// The live ViewModel behind a named companion, or null when none is registered
        /// or its layer has finalized — for game-side readers that need a movie-bound
        /// VM the mod never navigates (the mission name markers behind quest targets).
        /// </summary>
        public object? TryGetCompanionViewModel(string companionName)
        {
            PurgeDeadContexts();
            return _companions.TryGetValue(companionName, out CompanionEntry companion)
                ? companion.ViewModel
                : null;
        }

        /// <summary>
        /// Number key: activate the item at a one-based visible position — how conversation
        /// answers are chosen, since Space and Enter are the game's continue keys there.
        /// Only descriptors that opt in respond.
        /// </summary>
        public void ActivateItemAtPosition(int oneBasedPosition)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null || context.Navigator == null
                || !context.Descriptor.DigitItemActivation)
            {
                return;
            }

            if (context.Navigator.TryFocusVisiblePosition(oneBasedPosition - 1))
            {
                ActivateItemOn(context);
            }
        }

        private void ActivateItemOn(NarrationContext context)
        {
            ActivationResult result = context.Navigator!.Activate();
            if (!result.Activated)
            {
                _screenReader.Announce(result.Announcement, AnnouncementPriority.Interrupt);
                return;
            }

            // Field diagnosability for EVERY source (factory, custom, delegate rows): an
            // activation that visibly "does nothing" is attributable from the log alone.
            // Round 69: the delegate-row screens (deployment, barter, kingdom...) had been
            // invisible to the factory-level line this replaces.
            _log.Debug($"Activated '{context.Descriptor.ScreenName}' row: {result.Announcement}");

            // The mouse path plays button audio at the widget layer we bypass;
            // this is the same call the game's views make (experimental).
            _playActivationSound?.Invoke();

            if (TryOpenActivationPopup(context))
            {
                return; // the popup announced itself; it owns the keys now
            }

            if (!ReferenceEquals(Top, context))
            {
                // The activation itself opened a new surface (a movie load, or an auto
                // popup pushed by the change events it raised) — that surface announced
                // itself and owns speech; re-reading the old row would talk over it.
                return;
            }

            if (result.Speak)
            {
                // The row reported its own outcome (a bookmark toggled, a board move
                // committed) — that IS the feedback; the row text would be stale.
                _screenReader.Announce(result.Announcement, AnnouncementPriority.Interrupt);
                return;
            }

            if (context.Descriptor.AnnounceCurrentAfterActivate)
            {
                // The item changed state in place — speak the new state (selected-item
                // details included), plus any activate-only detail texts and the
                // screen-level result of the action.
                var parts = new List<string> { ComposeCurrentItemAnnouncement(context, context.Navigator.ReadCurrent()) };
                AppendItemProperties(parts, context, context.Descriptor.ItemActivateAnnounceProperties);
                AppendScreenProperties(parts, context);
                _screenReader.Announce(ComposeParts(parts), AnnouncementPriority.Interrupt);
            }

            // Otherwise stay silent on success: the incoming screen announces itself.
        }

        private void AppendScreenProperties(List<string> parts, NarrationContext context)
        {
            foreach (string propertyName in context.Descriptor.ActivateAnnounceScreenProperties)
            {
                string? value = ReflectionAccess.ReadProperty<string>(context.ViewModel, propertyName, _log);
                if (!string.IsNullOrEmpty(value))
                {
                    parts.Add(value!);
                }
            }
        }

        /// <summary>
        /// An activation may open an embedded popup (the clan card selection) — one that
        /// never loads a movie of its own. If the declared popup is now visible, push a
        /// synthetic context over it whose liveness IS the popup's visibility: the game
        /// closing it (native Done or Escape) purges the context on the next action.
        /// </summary>
        private bool TryOpenActivationPopup(NarrationContext context)
        {
            ScreenDescriptor descriptor = context.Descriptor;
            if (descriptor.ActivationPopupProperty == null || descriptor.ActivationPopupDescriptor == null)
            {
                return false;
            }

            return TryPushPopupContext(
                context,
                descriptor.ActivationPopupProperty,
                descriptor.ActivationPopupVisibleProperty,
                descriptor.ActivationPopupDescriptor);
        }

        /// <summary>
        /// Auto popups declared by this context: embedded popups the game opens on its own
        /// (the kingdom election, the gift-fief chooser). Checked at attach and on every
        /// routed host change; a popup that turned visible pushes over the host.
        /// </summary>
        private bool CheckAutoPopups(NarrationContext hostContext)
        {
            var entries = hostContext.Descriptor.AutoPopups;
            if (entries == null)
            {
                return false;
            }

            bool pushedAny = false;
            foreach ((string popupProperty, string visibleProperty, ScreenDescriptor popupDescriptor) in entries)
            {
                if (TryPushPopupContext(hostContext, popupProperty, visibleProperty, popupDescriptor))
                {
                    pushedAny = true;
                }
            }

            return pushedAny;
        }

        private bool TryPushPopupContext(
            NarrationContext context, string popupProperty, string visibleProperty, ScreenDescriptor popupDescriptor)
        {
            object? popup = ReflectionAccess.ReadProperty<object>(context.ViewModel, popupProperty, _log);
            if (popup == null || !ReflectionAccess.ReadProperty<bool>(popup, visibleProperty, _log))
            {
                return false;
            }

            foreach (NarrationContext existing in _contexts)
            {
                if (ReferenceEquals(existing.ViewModel, popup))
                {
                    return false; // already open
                }
            }

            Func<bool> parentAlive = context.IsAlive;
            bool PopupLive() =>
                ReflectionAccess.Guard(_log, "popup parent liveness probe", false, parentAlive)
                && ReflectionAccess.ReadProperty<bool>(popup, visibleProperty, _log);

            var popupContext = new NarrationContext(popup, popupDescriptor, PopupLive, PopupLive);
            ListSource? source;
            if (popupDescriptor.CustomListSource != null)
            {
                source = ReflectionAccess.Guard<ListSource?>(_log, "popup list source", null,
                    () => popupDescriptor.CustomListSource(popup, _log));
            }
            else
            {
                source = ViewModelListSourceFactory.TryCreate(popup, popupDescriptor, _log);
            }

            popupContext.Source = source;
            popupContext.Navigator = source == null ? null : new ListNavigator(source);
            SeedTextEchoState(popupContext);
            _contexts.Add(popupContext);
            _focusOffset = 0;
            _log.Info($"Embedded popup opened: '{popupDescriptor.ScreenName}' ({popup.GetType().Name}).");
            _screenReader.Announce(ComposeParts(BuildAttachParts(popupContext)), AnnouncementPriority.High);
            return true;
        }

        /// <summary>
        /// Left/Right: adjust the focused option's value and announce the new value.
        /// On screens whose history lives in a companion bar (encyclopedia pages),
        /// Left goes back a page instead.
        /// </summary>
        public void AdjustCurrent(int direction, int magnitude = 1)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            if (direction < 0 && TryCompanionBack(context))
            {
                return;
            }

            if (direction > 0 && context.Descriptor.RightActivatesItem && context.Navigator != null)
            {
                ActivateItemOn(context);
                return;
            }

            if (context.AdjustAt == null || context.Navigator == null)
            {
                return;
            }

            // Drilling out of a group needs no focused item; value adjustment does.
            if (context.Navigator.CurrentIndex < 0 && !context.Descriptor.AdjustRebuildsList)
            {
                return;
            }

            // Only screens that OPT IN see magnified steps (round 66: barter gold in
            // hundreds and thousands) — everywhere else Shift/Ctrl leave Left/Right
            // exactly as they were.
            int step = context.Descriptor.AdjustMagnitudes ? direction * magnitude : direction;
            string? newValueText = context.AdjustAt(context.Navigator.CurrentIndex, step);
            if (newValueText != null)
            {
                if (context.Descriptor.AdjustRebuildsList && context.Source != null)
                {
                    // The list now shows a different level; browsing restarts fresh.
                    context.Navigator = new ListNavigator(context.Source);
                }

                _screenReader.Announce(newValueText, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// Left on a screen that declares a back companion: invoke its back method.
        /// True when this press was handled (even as an honest refusal).
        /// </summary>
        private bool TryCompanionBack(NarrationContext context)
        {
            ScreenDescriptor descriptor = context.Descriptor;
            if (descriptor.BackCompanionName == null || descriptor.BackMethod == null)
            {
                return false;
            }

            if (_companions.TryGetValue(descriptor.BackCompanionName, out CompanionEntry companion)
                && ReflectionAccess.Guard(_log, "companion liveness probe", false, companion.IsAlive))
            {
                if (descriptor.BackEnabledProperty != null
                    && !ReflectionAccess.ReadProperty<bool>(
                        companion.ViewModel, descriptor.BackEnabledProperty, _log))
                {
                    _screenReader.Announce("Nothing to go back to.", AnnouncementPriority.Interrupt);
                    return true;
                }

                if (ReflectionAccess.InvokeParameterlessMethod(
                        companion.ViewModel, descriptor.BackMethod, _log))
                {
                    // Silent on success: the restored page announces itself via the
                    // movie swap; the click confirms the press.
                    _playActivationSound?.Invoke();
                    return true;
                }
            }
            else
            {
                _log.Warn($"Back requested but companion '{descriptor.BackCompanionName}' is not available.");
            }

            _screenReader.Announce("Nothing to go back to.", AnnouncementPriority.Interrupt);
            return true;
        }

        /// <summary>
        /// Prepends companion control entries to a page's list source. Entry state is
        /// read live per call: a dead or missing companion, or a false enabled flag,
        /// reads as disabled and refuses activation.
        /// </summary>
        private ListSource WrapWithCompanionEntries(
            (string Label, string Companion, string Method, string? EnabledProperty)[] entries,
            ListSource? inner)
        {
            int prefix = entries.Length;

            bool TryGetCompanion(string name, out object viewModel)
            {
                viewModel = null!;
                if (_companions.TryGetValue(name, out CompanionEntry companion)
                    && ReflectionAccess.Guard(_log, "companion liveness probe", false, companion.IsAlive))
                {
                    viewModel = companion.ViewModel;
                    return true;
                }

                return false;
            }

            bool IsEntryDisabled(int index)
            {
                var entry = entries[index];
                if (!TryGetCompanion(entry.Companion, out object companionVm))
                {
                    return true;
                }

                return entry.EnabledProperty != null
                    && !ReflectionAccess.ReadProperty<bool>(companionVm, entry.EnabledProperty, _log);
            }

            return new ListSource(
                count: () => prefix + (inner == null
                    ? 0
                    : ReflectionAccess.Guard(_log, "inner list count", 0, () => inner.Count())),
                textAt: index => index < prefix ? entries[index].Label : inner!.TextAt(index - prefix),
                isDisabledAt: index => index < prefix
                    ? ReflectionAccess.Guard(_log, "companion entry state", true, () => IsEntryDisabled(index))
                    : inner!.IsDisabledAt(index - prefix),
                isHiddenAt: index => index >= prefix && inner!.IsHiddenAt(index - prefix),
                activateAt: index =>
                {
                    if (index >= prefix)
                    {
                        inner!.ActivateAt(index - prefix);
                        return;
                    }

                    var entry = entries[index];
                    if (TryGetCompanion(entry.Companion, out object companionVm))
                    {
                        ReflectionAccess.InvokeParameterlessMethod(companionVm, entry.Method, _log);
                    }
                },
                itemAt: index => index < prefix ? null : inner?.ItemAt?.Invoke(index - prefix),
                adjustAt: null,
                disabledReasonAt: index => index < prefix ? null : inner?.DisabledReasonAt?.Invoke(index - prefix),
                alternateAt: index => index < prefix ? null : inner?.AlternateAt?.Invoke(index - prefix),
                activateForResultAt: index => index < prefix ? null : inner?.ActivateForResultAt?.Invoke(index - prefix));
        }

        /// <summary>Top context is a live search session (typed characters edit the query).</summary>
        public bool IsSearchOpen
        {
            get
            {
                PurgeDeadContexts();
                return Top?.IsSearch == true;
            }
        }

        /// <summary>
        /// The open search session runs on REAL widget focus: the game consumes typing
        /// natively and mutes its own hotkeys (the Q/E page keys that killed sessions
        /// in the field); our key capture must stay out of the way.
        /// </summary>
        public bool IsSearchNativeTyping
        {
            get
            {
                PurgeDeadContexts();
                NarrationContext? top = Top;
                return top?.IsSearch == true && top.SearchNativeTyping;
            }
        }

        /// <summary>
        /// Announces what widget-driven typing changed in the query since the last poll
        /// (native mode has no key capture to echo from). Safe to call every tick; does
        /// nothing when the query is unchanged or no search is open.
        /// </summary>
        public void PollSearchEcho()
        {
            PurgeDeadContexts();
            NarrationContext? context = Top;
            if (context == null || !context.IsSearch || context.Descriptor.TextEchoProperty == null)
            {
                return;
            }

            string current = ReflectionAccess.ReadProperty<string>(
                context.ViewModel, context.Descriptor.TextEchoProperty, _log) ?? string.Empty;
            if (string.Equals(current, context.LastEchoText ?? string.Empty, StringComparison.Ordinal))
            {
                return;
            }

            string? echo = TextEchoComposer.ComposeChange(context.LastEchoText, current, isObfuscated: false);
            context.LastEchoText = current;
            if (echo != null)
            {
                _screenReader.Announce(echo, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// Opens a search session over a named companion — the encyclopedia's navigator,
        /// whose SearchText SETTER performs the whole search (decompile-verified), so no
        /// widget focus is needed. Allowed only while the focused screen declares that
        /// companion as its back target (an encyclopedia page); the query starts cleared.
        /// </summary>
        public bool TryOpenCompanionSearch(string companionName, ScreenDescriptor searchDescriptor)
        {
            PurgeDeadContexts();
            NarrationContext? top = Top;
            if (top == null || top.IsSearch || !top.IsAvailable()
                || !string.Equals(top.Descriptor.BackCompanionName, companionName, StringComparison.Ordinal))
            {
                return false;
            }

            if (!_companions.TryGetValue(companionName, out CompanionEntry companion)
                || !ReflectionAccess.Guard(_log, "companion liveness probe", false, companion.IsAlive))
            {
                return false;
            }

            if (searchDescriptor.TextEchoProperty != null)
            {
                // A fresh session must not resume last time's query.
                ReflectionAccess.WriteProperty(
                    companion.ViewModel, searchDescriptor.TextEchoProperty, string.Empty, _log);
            }

            var context = new NarrationContext(
                companion.ViewModel, searchDescriptor, companion.IsAlive, companion.IsAlive)
            {
                IsSearch = true,
            };
            ListSource? source = ViewModelListSourceFactory.TryCreate(
                companion.ViewModel, searchDescriptor, _log);
            context.Source = source;
            context.Navigator = source == null ? null : new ListNavigator(source);
            SeedTextEchoState(context);

            _contexts.Add(context);
            _focusOffset = 0;
            _log.Info($"Search session opened over companion '{companionName}'.");
            _screenReader.Announce(ComposeParts(BuildAttachParts(context)), AnnouncementPriority.High);
            return true;
        }

        /// <summary>
        /// Gives the real search widget keyboard focus for the open session — called one
        /// tick AFTER opening, so the character event of the very keypress that opened
        /// search dies while the field is still unfocused (the field-found stray "/").
        /// Native mode: the game consumes typing itself and mutes its own hotkeys.
        /// Falls back to key capture (with the game's page keys live) when unavailable.
        /// </summary>
        public void TryEnableNativeSearchTyping()
        {
            PurgeDeadContexts();
            NarrationContext? context = Top;
            if (context == null || !context.IsSearch || context.SearchNativeTyping
                || _tryFocusSearchField == null)
            {
                return;
            }

            context.SearchNativeTyping = ReflectionAccess.Guard(
                _log, "search field focus", false, () => _tryFocusSearchField());
            if (!context.SearchNativeTyping)
            {
                _log.Warn("Search field focus unavailable; using key-capture typing "
                    + "(the game's own panel keys stay live).");
            }
        }

        /// <summary>Ends the search session and re-announces the page below.</summary>
        public void CloseSearch()
        {
            PurgeDeadContexts();
            if (_contexts.RemoveAll(c => c.IsSearch) > 0)
            {
                _focusOffset = 0;
                ReleaseSearchFieldFocus();
                _log.Info("Search session closed.");
                AnnounceRestoredTop();
            }
        }

        private void ReleaseSearchFieldFocus()
        {
            if (_releaseSearchField != null)
            {
                ReflectionAccess.Guard<object?>(_log, "search field focus release", null, () =>
                {
                    _releaseSearchField();
                    return null;
                });
            }
        }

        public void AppendSearchCharacter(char character) => EditSearchQuery(old => old + character);

        public void RemoveLastSearchCharacter() =>
            EditSearchQuery(old => old.Length == 0 ? old : old.Substring(0, old.Length - 1));

        /// <summary>
        /// Edits the live query through the game's own property (whose setter re-runs the
        /// search) and echoes the change like a text field.
        /// </summary>
        private void EditSearchQuery(Func<string, string> edit)
        {
            PurgeDeadContexts();
            NarrationContext? context = Top;
            if (context == null || !context.IsSearch || context.Descriptor.TextEchoProperty == null)
            {
                return;
            }

            string oldText = ReflectionAccess.ReadProperty<string>(
                context.ViewModel, context.Descriptor.TextEchoProperty, _log) ?? string.Empty;
            string newText = edit(oldText);
            if (string.Equals(oldText, newText, StringComparison.Ordinal))
            {
                return;
            }

            ReflectionAccess.WriteProperty(context.ViewModel, context.Descriptor.TextEchoProperty, newText, _log);
            context.LastEchoText = newText;
            string? echo = TextEchoComposer.ComposeChange(oldText, newText, isObfuscated: false);
            if (echo != null)
            {
                _screenReader.Announce(echo, AnnouncementPriority.Interrupt);
            }
        }

        public void NextTab() => SwitchTab(tabs => tabs.NextTabMethod, +1);

        public void PreviousTab() => SwitchTab(tabs => tabs.PreviousTabMethod, -1);

        private void SwitchTab(Func<TabbedOptionsDescriptor, string> methodSelector, int focusDirection)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            TabbedOptionsDescriptor? tabs = context?.Descriptor.TabbedOptions;
            if (context == null)
            {
                return;
            }

            if (tabs == null)
            {
                // Non-Options tabbed screens (the appearance screen) declare the game's
                // own tab methods directly; the live source shows the new tab's rows.
                if (context.Descriptor.TabNextMethod != null && context.Descriptor.TabPreviousMethod != null)
                {
                    string method = focusDirection > 0
                        ? context.Descriptor.TabNextMethod
                        : context.Descriptor.TabPreviousMethod;
                    if (ReflectionAccess.InvokeParameterlessMethod(context.ViewModel, method, _log))
                    {
                        _playActivationSound?.Invoke();
                        string? announcement = context.Descriptor.TabAnnounce == null
                            ? null
                            : ReflectionAccess.Guard<string?>(_log, "tab announce", null,
                                () => context.Descriptor.TabAnnounce(context.ViewModel, _log));
                        if (!string.IsNullOrEmpty(announcement))
                        {
                            _screenReader.Announce(announcement!, AnnouncementPriority.Interrupt);
                        }
                    }

                    return;
                }

                // Game menus bind Tab as the universal LEAVE key (pressing it departs
                // the settlement) — such screens yield Tab to the game entirely and
                // panel focus rides its own key via CyclePanelFocus.
                if (context.Descriptor.SuppressTabFocusCycle)
                {
                    return;
                }

                // No tab host focused: Tab cycles focus across stacked contexts instead
                // (settlement menu and its people panel coexist on the same screen).
                CycleContextFocus(focusDirection);
                return;
            }

            ReflectionAccess.InvokeParameterlessMethod(context.ViewModel, methodSelector(tabs), _log);
            RefreshTabView(context);
            _screenReader.Announce(ComposeParts(context.TabParts), AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// Period: read the focused item's full inspection — the hover tooltip a
        /// sighted player gets (item stats on the trade screen). Screens without an
        /// inspector ignore the key.
        /// </summary>
        public void InspectCurrentItem()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null
                || context.Descriptor.ItemInspect == null
                || context.Source?.ItemAt == null || context.Navigator == null
                || context.Navigator.CurrentIndex < 0)
            {
                return;
            }

            object? item = ReflectionAccess.Guard<object?>(
                _log, "inspect item read", null, () => context.Source.ItemAt(context.Navigator.CurrentIndex));
            if (item == null)
            {
                return;
            }

            string? inspection = ReflectionAccess.Guard<string?>(_log, "item inspection", null,
                () => context.Descriptor.ItemInspect(item, _log));
            _screenReader.Announce(inspection ?? "No details.", AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// U: the screen's alternate per-item action beyond Space (equip/unequip on
        /// the trade screen). Screens without one ignore the key.
        /// </summary>
        public void AlternateActivateCurrentItem()
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null || context.Source == null || context.Navigator == null
                || context.Navigator.CurrentIndex < 0)
            {
                return;
            }

            // The source's own per-row handler wins — rows built in a source closure
            // can consult the HOST (the trade screen's equipment-set mode, round 66);
            // a null result falls through to the descriptor's per-item action.
            if (context.Source.AlternateAt != null)
            {
                string? handled = ReflectionAccess.Guard<string?>(_log, "row alternate action", null,
                    () => context.Source.AlternateAt(context.Navigator.CurrentIndex));
                if (handled != null)
                {
                    _playActivationSound?.Invoke();
                    _screenReader.Announce(handled, AnnouncementPriority.Interrupt);
                    return;
                }
            }

            if (context.Descriptor.ItemAlternateAction == null || context.Source.ItemAt == null)
            {
                return;
            }

            object? item = ReflectionAccess.Guard<object?>(
                _log, "alternate action item read", null,
                () => context.Source.ItemAt(context.Navigator.CurrentIndex));
            if (item == null)
            {
                return;
            }

            string? announcement = ReflectionAccess.Guard<string?>(_log, "alternate item action", null,
                () => context.Descriptor.ItemAlternateAction(item, _log));
            if (announcement != null)
            {
                _playActivationSound?.Invoke();
                _screenReader.Announce(announcement, AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>
        /// The dedicated panel-focus gesture (Slash): cycles focus across stacked
        /// contexts even on screens that yield Tab to the game (settlement menus,
        /// where Tab is the game's leave key).
        /// </summary>
        public void CyclePanelFocus(int direction)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            CycleContextFocus(direction);
        }

        private void CycleContextFocus(int direction)
        {
            if (_contexts.Count < 2)
            {
                return;
            }

            for (int step = 1; step <= _contexts.Count; step++)
            {
                int candidate = (((_focusOffset + (direction * step)) % _contexts.Count) + _contexts.Count)
                    % _contexts.Count;
                if (candidate == _focusOffset)
                {
                    continue; // full circle: nothing else focusable, stay put silently
                }

                NarrationContext context = _contexts[_contexts.Count - 1 - candidate];
                // Skip panels with nothing to browse (the people panel after everyone
                // leaves) — focusing them would strand the user on an empty list.
                bool hasItems = context.Source != null
                    && ReflectionAccess.Guard(_log, "focus item count", 0, () => context.Source.Count()) > 0;
                if (context.IsAvailable() && hasItems)
                {
                    _focusOffset = candidate;
                    // Entering a list always starts at the top (user rule): a panel
                    // revisited via Tab must not resume at a stale position.
                    context.Navigator?.MoveToHeader();
                    // Auxiliary panels attach silently, so their hint speaks here instead.
                    string announcement =
                        context.Descriptor.IsAuxiliary && !string.IsNullOrEmpty(context.Descriptor.AttachHint)
                            ? $"{context.Descriptor.ScreenName}. {context.Descriptor.AttachHint}"
                            : $"{context.Descriptor.ScreenName}.";
                    _screenReader.Announce(announcement, AnnouncementPriority.Interrupt);
                    return;
                }
            }
        }

        /// <summary>Reads the host's active category and rebuilds navigator/adjuster/announcement parts.</summary>
        private void RefreshTabView(NarrationContext context)
        {
            TabbedOptionsDescriptor tabs = context.Descriptor.TabbedOptions!;
            object? activeCategory = ReflectionAccess.InvokeParameterlessFunction(
                context.ViewModel, tabs.ActiveCategoryMethod, _log);
            string tabName = activeCategory == null
                ? "Unknown"
                : ReflectionAccess.ReadProperty<string>(activeCategory, tabs.CategoryNameProperty, _log) ?? "Unnamed";

            OptionListSource? source = activeCategory == null
                ? null
                : OptionCategorySourceFactory.TryCreate(activeCategory, _log);

            context.TabParts.Clear();
            context.TabParts.Add($"{tabName} tab");
            if (source == null)
            {
                context.TabParts.Add("Not narrated yet");
                context.Navigator = null;
                context.Source = null;
                context.AdjustAt = null;
                _log.Info($"Tab '{tabName}' has no narratable option shape.");
            }
            else
            {
                context.Navigator = new ListNavigator(source.List);
                context.Source = source.List;
                context.AdjustAt = source.AdjustAt;
                _log.Info($"Tab '{tabName}' attached with adjustable option list.");
            }
        }

        private void MoveOrReread(Func<ListNavigator, string> navigatorAction)
        {
            PurgeDeadContexts();
            NarrationContext? context = AvailableTop();
            if (context == null)
            {
                return;
            }

            AnnounceMoveResult(context, navigatorAction);
        }

        private void AnnounceMoveResult(NarrationContext context, Func<ListNavigator, string> navigatorAction)
        {
            // A list-less screen, or one whose list is currently empty (a conversation line
            // with no choices), re-reads its live content instead of saying "Menu is empty".
            // The hint stays included here: arrows are a deliberate review gesture and the
            // hint says how to proceed.
            bool listUsable = IsListUsable(context);
            string announcement;
            if (listUsable)
            {
                string moveText = navigatorAction(context.Navigator!);
                InvokeItemFocusMethod(context);
                announcement = ComposeCurrentItemAnnouncement(context, moveText);
            }
            else
            {
                announcement = ComposeParts(BuildAttachParts(context));
            }

            _screenReader.Announce(announcement, AnnouncementPriority.Interrupt);
        }

        /// <summary>
        /// Descriptors can bind a per-item method to focus (a save's ExecuteSelection), so
        /// the game's own selection follows our browsing and its native keys act on the
        /// focused row. Items without the method are skipped quietly (group headers).
        /// </summary>
        private void InvokeItemFocusMethod(NarrationContext context)
        {
            string? method = context.Descriptor.ItemFocusMethod;
            if (method == null || context.Source?.ItemAt == null || context.Navigator == null
                || context.Navigator.CurrentIndex < 0)
            {
                return;
            }

            object? item = ReflectionAccess.Guard<object?>(
                _log, "focus item read", null, () => context.Source.ItemAt(context.Navigator.CurrentIndex));
            if (item != null)
            {
                ReflectionAccess.TryInvokeParameterlessMethod(item, method, _log);
            }
        }

        /// <summary>
        /// Appends the focused item's detail properties when it is the current selection —
        /// the spoken equivalent of detail text that stays visible for a selected option.
        /// </summary>
        private string ComposeCurrentItemAnnouncement(NarrationContext context, string baseText)
        {
            if (context.Descriptor.ItemDetailProperties.Count == 0
                || context.Descriptor.ItemSelectedProperty == null
                || context.Source?.ItemAt == null
                || context.Navigator == null
                || context.Navigator.CurrentIndex < 0)
            {
                return baseText;
            }

            object? item = context.Source.ItemAt(context.Navigator.CurrentIndex);
            if (item == null
                || !ReflectionAccess.ReadProperty<bool>(item, context.Descriptor.ItemSelectedProperty, _log))
            {
                return baseText;
            }

            var parts = new List<string> { baseText };
            AppendItemProperties(parts, context, context.Descriptor.ItemDetailProperties);
            return ComposeParts(parts);
        }

        private void AppendItemProperties(List<string> parts, NarrationContext context, IReadOnlyList<string> propertyNames)
        {
            if (propertyNames.Count == 0 || context.Source?.ItemAt == null || context.Navigator == null)
            {
                return;
            }

            object? item = context.Source.ItemAt(context.Navigator.CurrentIndex);
            foreach (string propertyName in propertyNames)
            {
                string? detail = ReflectionAccess.ReadProperty<string>(item, propertyName, _log);
                if (!string.IsNullOrEmpty(detail))
                {
                    parts.Add(detail!);
                }
            }
        }

        private void AnnounceRestoredTop()
        {
            // A side panel is never "where you are": when a primary surface closes
            // (Tab-leave tears the menu down before its panel), announce the first
            // non-auxiliary context — or nothing while only dying panels remain.
            for (int i = _contexts.Count - 1; i >= 0; i--)
            {
                NarrationContext restored = _contexts[i];
                if (restored.Descriptor.IsAuxiliary)
                {
                    continue;
                }

                if (restored.IsAvailable())
                {
                    _screenReader.Announce(restored.Descriptor.ScreenName, AnnouncementPriority.High);
                }

                return;
            }
        }

        /// <summary>Screen name, body properties (read live), tab state, then the usage hint.</summary>
        private List<string> BuildAttachParts(NarrationContext context, bool includeHint = true)
        {
            var parts = new List<string> { context.Descriptor.ScreenName };
            foreach (string propertyName in context.Descriptor.AnnounceProperties)
            {
                string name = propertyName;
                int gateSplit = name.IndexOf('?');
                if (gateSplit > 0)
                {
                    // "IsDead?DeceasedText": the game keeps such labels permanently set
                    // and hides them visually via the bool — speak only while it's true.
                    string gateProperty = name.Substring(0, gateSplit);
                    name = name.Substring(gateSplit + 1);
                    if (!ReflectionAccess.ReadProperty<bool>(context.ViewModel, gateProperty, _log))
                    {
                        continue;
                    }
                }

                string? value = ReflectionAccess.ReadProperty<string>(context.ViewModel, name, _log);
                if (!string.IsNullOrEmpty(value))
                {
                    parts.Add(value!);
                }
            }

            if (context.Descriptor.AnnounceBody != null)
            {
                string? body = ReflectionAccess.Guard<string?>(_log, "announce body", null,
                    () => context.Descriptor.AnnounceBody(context.ViewModel, _log));
                if (!string.IsNullOrEmpty(body))
                {
                    parts.Add(body!);
                }
            }

            parts.AddRange(context.TabParts);
            if (includeHint)
            {
                string? hint = context.Descriptor.DynamicAttachHint != null
                    ? ReflectionAccess.Guard<string?>(_log, "dynamic hint", null,
                        () => context.Descriptor.DynamicAttachHint(context.ViewModel, _log))
                    : context.Descriptor.AttachHint;
                if (!string.IsNullOrEmpty(hint))
                {
                    parts.Add(hint!);
                }
            }

            return parts;
        }

        private void PurgeDeadContexts()
        {
            for (int i = _contexts.Count - 1; i >= 0; i--)
            {
                if (!ReflectionAccess.Guard(_log, "context liveness probe", true, _contexts[i].IsAlive))
                {
                    _log.Info($"Context purged (owning layer finalized without release): '{_contexts[i].Descriptor.ScreenName}'.");
                    _contexts.RemoveAt(i);
                    _focusOffset = 0;
                }
            }

            for (int i = _overlays.Count - 1; i >= 0; i--)
            {
                if (!ReflectionAccess.Guard(_log, "overlay liveness probe", true, _overlays[i].IsAlive))
                {
                    _log.Info($"Overlay purged (owning layer finalized without release): '{_overlays[i].Descriptor.ScreenName}'.");
                    _overlays.RemoveAt(i);
                }
            }

            foreach (string companionName in new List<string>(_companions.Keys))
            {
                if (!ReflectionAccess.Guard(_log, "companion liveness probe", true, _companions[companionName].IsAlive))
                {
                    _log.Info($"Companion purged (owning layer finalized without release): '{companionName}'.");
                    _companions.Remove(companionName);
                }
            }
        }

        /// <summary>
        /// Joins parts with ". ", trimming trailing periods off all but the last part, and
        /// adding no period after parts that already end in other terminal punctuation
        /// (game strings often end in ':' or '?').
        /// </summary>
        private static string ComposeParts(IReadOnlyList<string> parts)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                string part = i < parts.Count - 1 ? parts[i].TrimEnd('.', ' ') : parts[i];
                if (builder.Length > 0)
                {
                    char last = builder[builder.Length - 1];
                    bool alreadyTerminated = last == ':' || last == ';' || last == ',' || last == '!' || last == '?';
                    builder.Append(alreadyTerminated ? " " : ". ");
                }

                builder.Append(part);
            }

            return builder.ToString();
        }

        private static bool AlwaysAvailable() => true;
    }
}

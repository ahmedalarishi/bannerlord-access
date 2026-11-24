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
    public sealed partial class NarrationCoordinator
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

            /// <summary>The cell cursor of a screen with a grid (round 78, the board games).</summary>
            public GridNavigator? Grid { get; set; }

            /// <summary>
            /// True while the grid, not the control list, owns the arrows; Slash toggles
            /// it on screens that have both.
            /// </summary>
            public bool GridActive { get; set; }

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

            /// <summary>The text this overlay last spoke on its own (OverlayQuietOnRepeat).</summary>
            public string? LastSpokenText { get; set; }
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

        /// <summary>
        /// The game's encyclopedia jump for a link: returns the refusal to speak, or
        /// null once the game has taken the link (round 87 — the gates checked first).
        /// </summary>
        private readonly Func<string, string?>? _openEncyclopediaLink;

        public NarrationCoordinator(
            IScreenReaderService screenReader,
            ScreenDescriptorRegistry registry,
            LogService log,
            Action? playActivationSound = null,
            Func<bool>? tryFocusSearchField = null,
            Action? releaseSearchField = null,
            Func<string, string?>? openEncyclopediaLink = null)
        {
            _screenReader = screenReader;
            _registry = registry;
            _log = log;
            _playActivationSound = playActivationSound;
            _tryFocusSearchField = tryFocusSearchField;
            _releaseSearchField = releaseSearchField;
            _openEncyclopediaLink = openEncyclopediaLink;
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

                if (descriptor.CustomGridSource != null)
                {
                    // A board (round 78): the grid takes the arrows first; the control
                    // list, when there is one, is a Slash away.
                    GridSource? grid = ReflectionAccess.Guard<GridSource?>(
                        _log, $"grid source for '{descriptor.ScreenName}'", null,
                        () => descriptor.CustomGridSource(dataSource, _log));
                    if (grid != null)
                    {
                        context.Grid = new GridNavigator(grid);
                        context.GridActive = true;
                    }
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

        /// <summary>
        /// Screen name, body properties (read live), tab state, then the usage hint. A
        /// re-announcement of changed content may leave the name out (ReannounceOmitsScreenName).
        /// </summary>
        private List<string> BuildAttachParts(NarrationContext context, bool includeHint = true, bool includeScreenName = true)
        {
            var parts = new List<string>();
            if (includeScreenName)
            {
                parts.Add(context.Descriptor.ScreenName);
            }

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

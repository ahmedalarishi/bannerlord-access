using System;
using System.Collections.Generic;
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
    public sealed partial class NarrationCoordinator : ITourNarration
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

            /// <summary>(index, direction) → new value text: what Left and Right do on a row of the list.</summary>
            public Func<int, int, string?>? AdjustAt { get; set; }

            /// <summary>
            /// The list the player browses here, with what Left and Right do on its rows. Every
            /// kind of context gets its list through this (round 122): an embedded popup used to
            /// get its rows without their Left and Right, and an election's strength of support
            /// could not be changed.
            /// </summary>
            public void UseList(ListSource? source)
            {
                Source = source;
                Navigator = source == null ? null : new ListNavigator(source);
                AdjustAt = source?.AdjustAt;
            }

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

            /// <summary>The game's reason against the last text that was typed, so it speaks once instead of per keystroke.</summary>
            public string? LastEchoReason { get; set; }

            /// <summary>Until the first upkeep after a text field came up: what it gets is the letter of the key that opened it.</summary>
            public bool OpeningKeyTypes { get; set; }

            /// <summary>The text has changed, and what the game says against it was not looked at yet.</summary>
            public bool EchoReasonDue { get; set; }

            /// <summary>A synthetic search session (typed characters edit the query).</summary>
            public bool IsSearch { get; set; }

            /// <summary>
            /// The screen an overlay became while its flag is up (ScreenDescriptor
            /// .OverlaySession): it lives as long as the flag and says so when it ends.
            /// </summary>
            public bool IsOverlaySession { get; set; }

            /// <summary>
            /// The real search widget holds keyboard focus: the game consumes typing
            /// itself (layout-aware) and its own hotkeys are muted by that focus —
            /// the echo comes from polling the query property instead of key capture.
            /// </summary>
            public bool SearchNativeTyping { get; set; }

            /// <summary>The search's field is to get the keyboard in the next frame: once, a frame after the key or the row that opened it (round 150).</summary>
            public bool SearchFocusPending { get; set; }

            /// <summary>
            /// The attach found no content yet and spoke only the name; the first declared
            /// change that brings content completes the introduction (IntroductionWaitsForContent).
            /// </summary>
            public bool IntroductionPending { get; set; }

            /// <summary>A declared change that waits for the frame's upkeep (SpeaksOncePerFrame).</summary>
            public bool ChangeIsDue { get; set; }

            /// <summary>What the properties with a declared change held as the screen was said last (SpeaksOncePerFrame). It is only held against what they hold now, and never spoken.</summary>
            public IReadOnlyList<object?> HeldAsSaid { get; set; } = Array.Empty<object?>();

            /// <summary>The parts of the hint as the player last heard the screen: only others are news after a change (ScreenDescriptor.AttachHintParts).</summary>
            public IReadOnlyList<string> HintHeard { get; set; } = Array.Empty<string>();

            /// <summary>
            /// The player has been told this screen is in charge, and it has not been
            /// covered or buried since (round 94): a screen back in charge without this
            /// flag announces itself on the next frame.
            /// </summary>
            public bool InCharge { get; set; }

            /// <summary>
            /// The per-frame upkeep has seen this screen available at least once: only then
            /// does an unavailable frame mean it was buried (a screen may load a frame
            /// before its layer turns active).
            /// </summary>
            public bool SeenAvailable { get; set; }

            /// <summary>
            /// Set while a turned tab (TurnedTabProperty) has not been said yet: the game was
            /// still switching, or something lies over the screen. At once as the answer to a
            /// key, and behind what the close says when it turned under something.
            /// </summary>
            public AnnouncementPriority? TurnedTab { get; set; }

            /// <summary>For an embedded popup: the screen it opened over (its liveness and its rows).</summary>
            public NarrationContext? Opener { get; set; }

            /// <summary>For an activation popup: the row it was opened from; -1 for auto popups.</summary>
            public int OpenerIndex { get; set; } = -1;

            /// <summary>What the popup's close will mean, armed by the key the game closes it on.</summary>
            public PopupClose PendingClose { get; set; }

            /// <summary>
            /// The buttons of this screen's movie, found by their Ids (round 154,
            /// ScreenDescriptor.PopupButton). A popup has its screen's, as its widgets are in the
            /// same movie; null where the screen came without them.
            /// </summary>
            public IMovieButtons? MovieButtons { get; set; }

            /// <summary>For a popup: the count of the player's gestures as it opened. With none since, no key of the player's has reached it (round 154).</summary>
            public int OpenedAtGesture { get; set; }
        }

        /// <summary>The key a popup's close is waiting on (the game acts on the release).</summary>
        private enum PopupClose
        {
            None,
            Confirmed,
            Canceled,
        }

        private sealed class OverlayEntry
        {
            public OverlayEntry(object viewModel, ScreenDescriptor descriptor, Func<bool> isAlive, IMovieButtons? movieButtons = null)
            {
                ViewModel = viewModel;
                Descriptor = descriptor;
                IsAlive = isAlive;
                MovieButtons = movieButtons;
                Panel = descriptor.OverlayLines == null ? null : new PanelLinesWatch(descriptor.OverlayLinesSaidAtFirst);
            }

            public object ViewModel { get; }

            public ScreenDescriptor Descriptor { get; }

            public Func<bool> IsAlive { get; }

            /// <summary>The way to the buttons of its movie; null where it came without one.</summary>
            public IMovieButtons? MovieButtons { get; }

            /// <summary>The buttons of the story notice that is up now (OverlayQuestion); null for any other overlay.</summary>
            public StoryNoticeButtons? Buttons { get; set; }

            /// <summary>The watch over a panel of lines (OverlayLines); null for an overlay with composers.</summary>
            public PanelLinesWatch? Panel { get; }

            /// <summary>The text this overlay last spoke on its own (OverlayQuietOnRepeat).</summary>
            public string? LastSpokenText { get; set; }

            /// <summary>Which of all the lines that overlays spoke on their own that was, counted up; 0 before the first.</summary>
            public int SpokeAs { get; set; }

            /// <summary>Whether a held key cut that text off.</summary>
            public LineUnderAKey Line { get; } = new LineUnderAKey();

            /// <summary>
            /// A declared property that changed since the overlay was last composed, for an
            /// overlay that speaks once a frame (SpeaksOncePerFrame, OverlayLines); null when none did.
            /// </summary>
            public string? ChangedSinceComposed { get; set; }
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

            /// <summary>A page of it has introduced itself, and with it what it belongs to: the next one says only its kind (ScreenNameInside).</summary>
            public bool HasSaidItsName { get; set; }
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

        /// <summary>Plays one of the game's interface sounds by its name, where a screen names the sound a button of the game has.</summary>
        private readonly Action<string>? _playGameSound;

        /// <summary>Opens the game's menu over the screen in front; false where it did not (ScreenEscape).</summary>
        private readonly Func<bool>? _openTheGamesMenu;

        /// <summary>Whether a key the mod takes is kept from the game now: the filter in front of its keys is in place, and the player did not switch it off.</summary>
        private readonly Func<bool>? _keepsKeysFromTheGame;

        public NarrationCoordinator(
            IScreenReaderService screenReader,
            ScreenDescriptorRegistry registry,
            LogService log,
            Action? playActivationSound = null,
            Func<bool>? tryFocusSearchField = null,
            Action? releaseSearchField = null,
            Func<string, string?>? openEncyclopediaLink = null,
            Action<string>? playGameSound = null,
            Func<bool>? openTheGamesMenu = null,
            Func<bool>? keepsKeysFromTheGame = null)
        {
            _screenReader = screenReader;
            _registry = registry;
            _log = log;
            _playActivationSound = playActivationSound;
            _tryFocusSearchField = tryFocusSearchField;
            _releaseSearchField = releaseSearchField;
            _openEncyclopediaLink = openEncyclopediaLink;
            _playGameSound = playGameSound;
            _openTheGamesMenu = openTheGamesMenu;
            _keepsKeysFromTheGame = keepsKeysFromTheGame;
        }

        /// <summary>A press was taken: the game's own sound for it where the screen names one, else the click.</summary>
        private void PlayPressSound(string? gameSound)
        {
            if (gameSound != null && _playGameSound != null)
            {
                _playGameSound(gameSound);
            }
            else
            {
                _playActivationSound?.Invoke();
            }
        }

        public bool HasActiveNavigation => _contexts.Count > 0;

        /// <summary>
        /// How far the map's own keys reach under the screens on top (round 152). With no screen
        /// up, all of them. Where every screen that has the keyboard is a wait the game runs time
        /// in, with no row to choose (captivity's), the time keys and the keys that only read.
        /// Where the player turned to the map from a menu with rows (rounds 158 and 159), the keys
        /// that only read; what the time keys do there, <see cref="TimeKeysReach"/> has.
        /// Otherwise none: a screen owns the keyboard, or a story notice over all of it
        /// (<see cref="IsModalOverlayShowing"/>).
        /// </summary>
        public MapKeysReach MapKeysReach
        {
            get
            {
                PurgeDeadContexts();
                if (FindShowingModalOverlay() != null)
                {
                    return MapKeysReach.Nothing;
                }

                if (IsTurnedToTheMap)
                {
                    return MapKeysReach.TurnedTo;
                }

                bool anyScreen = false;
                foreach (NarrationContext context in _contexts)
                {
                    if (!context.IsAvailable())
                    {
                        continue;
                    }

                    if (!LeavesTheMapToTheGame(context))
                    {
                        return MapKeysReach.Nothing;
                    }

                    anyScreen = true;
                }

                return anyScreen ? MapKeysReach.TimeAndLook : MapKeysReach.Everything;
            }
        }

        /// <summary>
        /// Whether the game takes its time keys under the screens on top (round 158): on the open
        /// map, and in a wait, with or without something to choose, and in the panel beside it.
        /// A row in focus there takes Space as well. On the map that the player turned to from a
        /// menu without a wait it takes none, and there that is said (round 159). Under a story
        /// notice it takes none either.
        /// </summary>
        public TimeKeysReach TimeKeysReach
        {
            get
            {
                MapKeysReach reach = MapKeysReach;
                if (reach == MapKeysReach.TurnedTo && !RunsTheGamesTime(_turned!.Screen))
                {
                    return TimeKeysReach.TimeStands;
                }

                if (reach != MapKeysReach.Nothing)
                {
                    return TimeKeysReach.Alone;
                }

                NarrationContext? front = PeekAvailableTop();
                if (front == null || FindShowingModalOverlay() != null || !IsInAWait(front))
                {
                    return TimeKeysReach.Nothing;
                }

                return front.Navigator != null && front.Navigator.CurrentIndex >= 0 ? TimeKeysReach.BesideARow : TimeKeysReach.Alone;
            }
        }

        /// <summary>
        /// Whether a screen is a wait the game runs time in, with no row to choose: the map's
        /// keys that only read reach under it.
        /// </summary>
        private bool LeavesTheMapToTheGame(NarrationContext context) =>
            (context.Navigator == null || context.Navigator.VisibleCount == 0) && RunsTheGamesTime(context);

        /// <summary>Whether the screen in charge is a wait the game runs time in, and this one is that screen or a panel beside it.</summary>
        private bool IsInAWait(NarrationContext context)
        {
            NarrationContext? screen = ScreenInCharge();
            return screen != null && IsSideBySide(context) && RunsTheGamesTime(screen);
        }

        /// <summary>Whether the game runs time in this screen and takes its own time keys there now (ScreenDescriptor.GameTimeKeys).</summary>
        private bool RunsTheGamesTime(NarrationContext context)
        {
            Func<object, LogService, bool>? timeRuns = context.Descriptor.GameTimeKeys;
            return timeRuns != null
                && ReflectionAccess.Guard(_log, $"'{context.Descriptor.ScreenName}' game time keys", false, () => timeRuns(context.ViewModel, _log));
        }

        /// <summary>
        /// True when some context's owning layer is actually receiving input. Alive-but-buried
        /// contexts (a town menu underneath a location scene) don't count — mission and map
        /// keys stay live over those while regular navigation still refuses them. A story notice
        /// counts (round 158): the one of a new kingdom lets the scene behind it run on
        /// (KingdomCreatedSceneNotificationItem.PauseActiveState, read from the game's code,
        /// v1.5.7), and the scene's keys would act there.
        /// </summary>
        public bool HasFocusedNavigation
        {
            get
            {
                PurgeDeadContexts();
                if (FindShowingModalOverlay() != null)
                {
                    return true;
                }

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
        /// True while this view model's screen is the last one on the stack: nothing has
        /// come up over it. Asked by a screen of the mod's own that holds the keyboard
        /// (the options screen, round 110), which closes when something of the game's does.
        /// </summary>
        public bool IsOnTop(object viewModel)
        {
            PurgeDeadContexts();
            return _contexts.Count > 0 && ReferenceEquals(_contexts[_contexts.Count - 1].ViewModel, viewModel);
        }

        /// <summary>The view model of the screen in front, where that screen goes by this declaration; null where it does not.</summary>
        internal object? InFront(ScreenDescriptor declaration)
        {
            NarrationContext? context = PeekAvailableTop();
            return context != null && ReferenceEquals(context.Descriptor, declaration) ? context.ViewModel : null;
        }

        /// <summary>Whether the screen in front has a key table of its own (ScreenDescriptor.HasItsOwnKeys).</summary>
        public bool HasItsOwnKeys => PeekAvailableTop()?.Descriptor.HasItsOwnKeys == true;

        /// <summary>Whether the screen in front, as the game shows it, has a main row for the smithy's key (ScreenDescriptor.HasMainRow).</summary>
        public bool HasMainRow => PeekAvailableTop()?.Descriptor.HasMainRow == true;

        /// <summary>Whether the screen in front, as the game shows it, takes the keys of every screen from the game (ScreenDescriptor.TakesScreenKeys).</summary>
        public bool TakesScreenKeys => PeekAvailableTop()?.Descriptor.TakesScreenKeys == true;

        /// <summary>
        /// Whether a screen is open that keeps Escape from the scene underneath
        /// (ScreenDescriptor.KeepsEscapeFromTheScene). What lies over it changes nothing: that
        /// closes on an Escape of its own, and the press must not reach the scene as well.
        /// </summary>
        public bool KeepsEscapeFromTheScene =>
            _contexts.Exists(context => context.Descriptor.KeepsEscapeFromTheScene && context.IsAvailable());

        /// <summary>
        /// Moved by Slash and Tab between a screen and its side panels (CycleContextFocus), and by
        /// the turn to the map; any stack mutation resets focus to the true top.
        /// </summary>
        private int _focusOffset;

        private void FocusOn(NarrationContext context) => _focusOffset = _contexts.Count - 1 - _contexts.IndexOf(context);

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
            _gestures++;
            NarrationContext? context = FindAvailableTop();
            if (context != null)
            {
                // Every gesture comes through here: a popup's armed close is forgotten once
                // the player does anything else on it (Enter and Escape re-arm right after).
                context.PendingClose = PopupClose.None;
            }

            return context;
        }

        /// <summary>
        /// The player's gestures so far (round 154): every one that comes through AvailableTop,
        /// and Enter and Escape, which the game answers itself. A popup that the game shuts
        /// with no gesture since it opened was shut before any key of the player's reached it.
        /// </summary>
        private int _gestures;

        /// <summary>
        /// One look at the screen the Down arrow would address, for the unattended tour
        /// (round 131): its rows as the list shows them now, and the cursor's place, read
        /// live. A look is no gesture: it speaks nothing, and it introduces no screen that
        /// attached in silence beneath another.
        /// </summary>
        public TopScreenProbe? ProbeTop()
        {
            NarrationContext? context = PeekAvailableTop();
            if (context == null)
            {
                return null;
            }

            return ReflectionAccess.Guard<TopScreenProbe?>(_log, "look at the top screen", null, () =>
            {
                ListNavigator? navigator = context.Navigator;
                int position = navigator?.VisiblePosition ?? -1;
                string? text = position >= 0 && context.Source != null ? context.Source.TextAt(navigator!.CurrentIndex) : null;
                return new TopScreenProbe(context.Descriptor.ScreenName, context.ViewModel, navigator?.VisibleCount ?? 0, position, text);
            });
        }

        private NarrationContext? FindAvailableTop()
        {
            NarrationContext? context = PeekAvailableTop();
            if (context != null && !ReferenceEquals(context, Top) && !context.Announced)
            {
                // It attached silently beneath a surface that has since been
                // suspended: introduce it once before the gesture acts.
                Introduce(context);
            }

            return context;
        }

        /// <summary>The context a gesture addresses (AvailableTop), found without a word and without a change.</summary>
        private NarrationContext? PeekAvailableTop()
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
                    return _contexts[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Per-frame upkeep (NavigationHotkeys calls it every tick while a screen is up):
        /// contexts whose layer died are purged, which is when a closed popup's outcome
        /// is spoken — the game closes popups on the key's release, a few frames after
        /// the press we saw.
        /// </summary>
        public void Tick()
        {
            PurgeDeadContexts();
            LetGoOfEscape();
            LookAtTheTurn();
            LetGoOfTheListLeft();
            SayTheWayBack();
            AnnounceScreenBackInCharge();
            SayWhatChanged();
            SayTurnedTab();
            SayWhatHappened();
            GoOnFromARowThatWent();
            FinishTextEcho();
        }

        /// <summary>
        /// The game let go of the screen in front, and nobody has said since where the player
        /// is now. An introduction settles it, and so does a way back that was said.
        /// </summary>
        private bool _wayBackIsOwed;

        /// <summary>
        /// The way back from a screen the game let go of (round 147). It is said here and not
        /// at the release: the encyclopedia lets go of one page and builds the next in one go,
        /// and the name of the town menu beneath was heard between the two. What came in front
        /// since then has introduced itself, and nothing more is owed.
        /// </summary>
        private void SayTheWayBack()
        {
            if (_wayBackIsOwed)
            {
                AnnounceRestoredTop();
            }
        }

        /// <summary>
        /// A press that the game answered with a question of its own came to something while
        /// that question was up (ListSource.WhatHappened): the screen in front tells it now,
        /// behind its own name and what the game said. Where a press turns the list into another,
        /// the answer did that as well (round 163, a siege's engine thrown away): the cursor goes
        /// where the source says, and an outcome without words reads the row it landed on.
        /// </summary>
        private void SayWhatHappened()
        {
            NarrationContext? top = Top;
            Func<string?>? whatHappened = top?.Source?.WhatHappened;
            if (whatHappened == null || !top!.IsAvailable())
            {
                return;
            }

            string? outcome = ReflectionAccess.Guard<string?>(_log, "what happened", null, whatHappened);
            if (outcome != null && top.Descriptor.ActivateRebuildsList)
            {
                outcome = RestartBrowsing(top, top.Navigator?.CurrentIndex ?? -1, outcome);
            }

            if (!string.IsNullOrWhiteSpace(outcome))
            {
                _screenReader.Announce(outcome!, AnnouncementPriority.High);
            }
        }

        /// <summary>The context that had the focus at the last upkeep, for LetGoOfTheListLeft.</summary>
        private NarrationContext? _focusedAtLastTick;

        /// <summary>
        /// A list that holds something open in the game lets it go once the focus has left
        /// it (round 118): the settlement panel's party popup holds the game's time still,
        /// so Slash back to the menu, or any screen that opens above the panel, closes it. The
        /// list has other rows then, and its cursor goes where the source says, for a player who
        /// comes back to it (round 158, the turn to the map).
        /// A list whose screen is gone is not asked: the game's own teardown closes it.
        /// </summary>
        private void LetGoOfTheListLeft()
        {
            NarrationContext? focused = Top;
            if (ReferenceEquals(focused, _focusedAtLastTick))
            {
                return;
            }

            NarrationContext? left = _focusedAtLastTick;
            _focusedAtLastTick = focused;
            Action? leave = left?.Source?.Leave;
            if (leave != null && _contexts.Contains(left!))
            {
                _log.Debug($"Focus left '{left!.Descriptor.ScreenName}': its list lets go.");
                ReflectionAccess.Guard(_log, "list leave", false, () =>
                {
                    int previous = left.Navigator?.CurrentIndex ?? -1;
                    leave();
                    RestartBrowsing(left, previous, outcome: null);
                    return true;
                });
            }
        }

        /// <summary>
        /// A screen that is in charge again without any event of its own says so (round
        /// 94, from the field log: walking out of the tavern back to the Backstreet menu
        /// said nothing — the menu had stayed in the stack under the mission, its layer
        /// inactive, and was never popped; and round 92's pause menu closing over a
        /// conversation, whose layer dies without a release). Judged on the top screen
        /// only (side panels and embedded popups aside): it lost charge when another
        /// screen loaded above it or when its layer went inactive after having been
        /// active, and it announces itself the frame it is back, unless the path that
        /// brought it back already did (a release or a screen pop).
        /// </summary>
        private void AnnounceScreenBackInCharge()
        {
            NarrationContext? top = null;
            bool popupAbove = false;
            for (int i = _contexts.Count - 1; i >= 0; i--)
            {
                NarrationContext context = _contexts[i];
                if (context.Descriptor.IsAuxiliary)
                {
                    continue;
                }

                if (context.Opener != null || context.IsSearch)
                {
                    popupAbove |= top == null; // lives on its host's layer: the host stays in charge
                    continue;
                }

                if (top == null)
                {
                    top = context;
                }
                else
                {
                    context.InCharge = false; // another screen is above it
                }
            }

            if (top == null)
            {
                return;
            }

            if (!top.IsAvailable())
            {
                if (top.SeenAvailable)
                {
                    top.InCharge = false; // buried: a mission or a covering layer took over
                }

                return;
            }

            top.SeenAvailable = true;
            if (top.InCharge)
            {
                return;
            }

            TakesCharge(top);
            if (popupAbove)
            {
                return; // its popup is what the player is on
            }

            if (!top.Announced)
            {
                if (top.Descriptor.ShownProperty != null)
                {
                    _log.Info($"Screen shown: '{top.Descriptor.ScreenName}'.");
                    OpenWith(top);
                    return;
                }

                Introduce(top);
                return;
            }

            string? name = RestoredName(top);
            if (!string.IsNullOrWhiteSpace(name))
            {
                _log.Debug($"Screen back in charge: '{top.Descriptor.ScreenName}'.");
                _screenReader.Announce(name!, AnnouncementPriority.High);
            }
        }

        /// <summary>
        /// Escape: the game's own key, but on the few screens that have one of the mod's
        /// (ScreenEscape, NoteEscapeWentDown). A popup that says what its close means
        /// (PopupCanceledAnnouncement) arms it, to be spoken once the game closes it.
        /// </summary>
        public void NoteEscapePressed()
        {
            PurgeDeadContexts();
            _gestures++;

            // The focused top only: an open popup always is, and a screen that attached
            // silently beneath another must not introduce itself on the key closing it.
            NarrationContext? context = Top;
            if (context == null || !context.IsAvailable())
            {
                return;
            }

            TheGameActsNow(cutsOff: false);
            context.PendingClose = context.Descriptor.PopupCanceledAnnouncement != null
                ? PopupClose.Canceled
                : PopupClose.None;
        }

        /// <param name="isNavigationAvailable">
        /// Live gate polled before every navigation action — in game, the owning layer's
        /// IsActive flag, so a covering screen silences us and popping it restores us.
        /// </param>
        /// <param name="isAlive">
        /// Live probe for whether the owning layer still exists — in game, its UIContext
        /// staying non-null. A context whose layer died without ReleaseMovie gets purged.
        /// </param>
        /// <param name="buttons">The buttons of the movie, for the few whose widget has a part in what they do (<see cref="IMovieButtons"/>).</param>
        public void OnMovieLoaded(
            string movieName,
            object? dataSource,
            Func<bool>? isNavigationAvailable = null,
            Func<bool>? isAlive = null,
            IMovieButtons? buttons = null)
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

            descriptor = StandInFor(descriptor, dataSource) ?? descriptor;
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
                var entry = new OverlayEntry(dataSource, descriptor, isAlive ?? AlwaysAvailable, buttons);
                _overlays.Add(entry);
                _log.Info($"Overlay narration attached: '{descriptor.ScreenName}' ({dataSource.GetType().Name}, movie '{movieName}').");
                // Describe the initial state when the panel arrives with content (empty
                // composers keep boot-time hosts silent).
                AnnounceOverlay(entry, Attached);
                TryOpenOverlaySession(entry); // its flag may already be up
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
            Func<bool> layerGate = isNavigationAvailable ?? AlwaysAvailable;
            Func<bool> gate = descriptor.ShownProperty == null
                ? layerGate
                : () => layerGate() && IsShown(dataSource, descriptor);
            var context = new NarrationContext(dataSource, descriptor, gate, isAlive ?? AlwaysAvailable)
            {
                MovieButtons = buttons,
            };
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

                context.UseList(WithTheModsRows(descriptor, dataSource, source));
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

            // A yielding surface loading later slots BENEATH any live higher-priority
            // one (the encounter menu loads over the conversation while the
            // conversation stays the game's interactive surface) — but only while that
            // surface is genuinely still interactive: a screen that COVERS the
            // conversation deactivates its layer (round 61's trade-from-conversation),
            // and the newcomer then belongs on top. Any other screen takes the top
            // (round 92: the pause menu over a conversation).
            int insertAt = _contexts.Count;
            while (descriptor.YieldsToHigherPriority
                && insertAt > 0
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

            if (!IsShown(dataSource, descriptor))
            {
                // Loaded, and kept hidden by the game: the upkeep introduces it the frame the
                // game shows it (ScreenDescriptor.ShownProperty), and a screen taken away
                // unseen goes without a word.
                _log.Info($"Screen narration attached, not shown yet: '{descriptor.ScreenName}' ({dataSource.GetType().Name}, movie '{movieName}', depth {_contexts.Count}).");
                return;
            }

            _log.Info($"Screen narration attached: '{descriptor.ScreenName}' ({dataSource.GetType().Name}, movie '{movieName}', depth {_contexts.Count}).");
            OpenWith(context);
        }

        /// <summary>
        /// A screen's opening: its introduction, the row it begins at where it names one, and an
        /// auto popup that may already be showing (a map notification opens the kingdom screen
        /// straight onto a decision).
        /// </summary>
        private void OpenWith(NarrationContext context)
        {
            Introduce(context);
            BeginAtItsRow(context);
            CheckAutoPopups(context);
        }

        /// <summary>Whether the game shows the screen now (ScreenDescriptor.ShownProperty). A flag that cannot be read counts as shown; the read says so in the log.</summary>
        private bool IsShown(object viewModel, ScreenDescriptor descriptor) =>
            descriptor.ShownProperty == null
            || !(ReflectionAccess.ReadProperty<object>(viewModel, descriptor.ShownProperty, _log) is bool shown)
            || shown;

        /// <summary>The first declaration that holds for what this view model shows now, in place of the registered one (ScreenDescriptor.StandIns).</summary>
        private ScreenDescriptor? StandInFor(ScreenDescriptor registered, object viewModel)
        {
            if (registered.StandIns != null)
            {
                foreach ((Func<object, LogService, bool> holds, ScreenDescriptor standIn) in registered.StandIns)
                {
                    if (ReflectionAccess.Guard(_log, $"'{standIn.ScreenName}' in place of '{registered.ScreenName}'", false, () => holds(viewModel, _log)))
                    {
                        return standIn;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The screen's introduction: its name, its content and the usage hint — or, when
        /// the game has not filled its text yet (IntroductionWaitsForContent: a
        /// conversation's first line, a game menu's text), only the name now, the content
        /// and the hint when the content arrives; a hint composed now would describe a
        /// screen the game has not built yet. A screen without a spoken name
        /// (ScreenNameSpeech.Never) waits in silence.
        /// </summary>
        private void Introduce(NarrationContext context)
        {
            ScreenDescriptor descriptor = context.Descriptor;
            context.Announced = true;
            TakesCharge(context);
            _wayBackIsOwed = false;
            string name = NameToOpenWith(descriptor);
            List<string> content = BuildContentParts(context);
            if (descriptor.IntroductionWaitsForContent && !HasSomethingToSay(context, content))
            {
                context.IntroductionPending = true;
                if (name.Length > 0)
                {
                    _screenReader.Announce(name, AnnouncementPriority.High);
                }

                return;
            }

            List<string> parts = AssembleParts(context, content, includeHint: true, name);
            if (parts.Count > 0)
            {
                _screenReader.Announce(Sentences.Join(parts), AnnouncementPriority.High);
            }
        }

        /// <summary>
        /// Whether the content has something to say, for an introduction that waits for it. A
        /// part without a letter or a digit is none (round 150: an encounter's menu came back
        /// from its talk with such a part, and its keys were said before its text). What such
        /// a part held is logged once, by its characters.
        /// </summary>
        private bool HasSomethingToSay(NarrationContext context, List<string> content)
        {
            if (content.Exists(Sentences.SaysSomething))
            {
                return true;
            }

            if (content.Count > 0)
            {
                _log.DebugOnce($"'{context.Descriptor.ScreenName}': its content says nothing yet: "
                    + string.Join(", ", content.ConvertAll(CharactersOf))
                    + ". The introduction waits for it.");
            }

            return false;
        }

        /// <summary>A text by the codes of its characters, for the log: "U+0020".</summary>
        private static string CharactersOf(string text)
        {
            var codes = new List<string>();
            foreach (char sign in text)
            {
                codes.Add($"U+{(int)sign:X4}");
            }

            return string.Join(" ", codes);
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
            List<NarrationContext> removed = _contexts.FindAll(c => ReferenceEquals(c.ViewModel, dataSource));
            if (removed.Count == 0)
            {
                return;
            }

            _contexts.RemoveAll(removed.Contains);
            _focusOffset = 0;

            _log.Info($"Screen narration detached ({dataSource.GetType().Name}, depth {_contexts.Count}).");
            removed.ForEach(SayWhatEscapeCameTo);
            if (top != null && ReferenceEquals(top.ViewModel, dataSource))
            {
                _wayBackIsOwed = true;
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

        /// <param name="inside">The player never left what the screen belongs to: the encyclopedia's search was open over one of its pages.</param>
        private void AnnounceRestoredTop(bool inside = false)
        {
            _wayBackIsOwed = false;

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
                    if (!restored.Announced)
                    {
                        // It loaded silently beneath the surface that just closed (an
                        // encounter's menu under its conversation): this is its opening.
                        Introduce(restored);
                        return;
                    }

                    SayTheWayBackTo(restored, inside);
                }

                return;
            }
        }

        /// <summary>The player is on this screen again: it is in charge, and says the name it goes by then.</summary>
        private void SayTheWayBackTo(NarrationContext screen, bool inside = false)
        {
            TakesCharge(screen);
            string? name = RestoredName(screen, inside);
            if (!string.IsNullOrWhiteSpace(name))
            {
                _screenReader.Announce(name!, AnnouncementPriority.High);
            }
        }

        /// <summary>
        /// The name a screen is said by: none where its own text names it
        /// (ScreenNameSpeech.Never), its shorter one inside what it belongs to
        /// (ScreenNameInside), and else its name.
        /// </summary>
        private static string SpokenName(ScreenDescriptor screen, bool inside)
        {
            if (screen.ScreenNameSpeech == ScreenNameSpeech.Never)
            {
                return string.Empty;
            }

            return inside ? screen.ScreenNameInside ?? screen.ScreenName : screen.ScreenName;
        }

        /// <summary>
        /// The name a screen opens with. The first page of what it belongs to says that name
        /// too, and from then on every page only its own, until the bar has gone and come
        /// again: that is the encyclopedia opened anew.
        /// </summary>
        private string NameToOpenWith(ScreenDescriptor screen)
        {
            bool inside = false;
            if (screen.BackCompanionName != null && _companions.TryGetValue(screen.BackCompanionName, out CompanionEntry bar))
            {
                inside = bar.HasSaidItsName;
                bar.HasSaidItsName = true;
            }

            return SpokenName(screen, inside);
        }

        /// <summary>
        /// What a screen is called when the player comes back to it: its name, or, for a
        /// screen without one to say (SpokenName), the first part of its own text that says
        /// something: a game menu's title, or the description of an untitled one. A part of
        /// signs alone names nothing (round 156: the game's menu during a talk on the map has
        /// the text ".", and the mod said it as the talk ended); with none, nothing is said.
        /// </summary>
        private string? RestoredName(NarrationContext context, bool inside = false)
        {
            string name = SpokenName(context.Descriptor, inside);
            if (name.Length > 0)
            {
                return name;
            }

            return BuildContentParts(context).Find(Sentences.SaysSomething);
        }

        /// <summary>
        /// Screen name, body properties (read live), tab state, then the usage hint, for a
        /// screen the player is on already: it goes by its name inside what it belongs to
        /// (ScreenNameInside). A re-announcement of changed content, or a re-read, may leave
        /// the name out (ScreenNameSpeech).
        /// </summary>
        private List<string> BuildAttachParts(NarrationContext context, bool includeHint = true, bool includeScreenName = true)
        {
            string name = includeScreenName ? SpokenName(context.Descriptor, inside: true) : string.Empty;
            return AssembleParts(context, BuildContentParts(context), includeHint, name);
        }

        /// <summary>
        /// The announcement around content read once by the caller: the announce body may
        /// consume what it reports (the board game's moves since the last announcement),
        /// so a caller that inspects the content first must not read it twice. An empty
        /// name is left out.
        /// </summary>
        private List<string> AssembleParts(NarrationContext context, List<string> content, bool includeHint, string name)
        {
            var parts = new List<string>();
            if (name.Length > 0 && !BeginsWithTheName(content, name))
            {
                parts.Add(name);
            }

            parts.AddRange(content);
            parts.AddRange(context.TabParts);
            if (includeHint)
            {
                parts.AddRange(Hint(context));
            }

            return parts;
        }

        /// <summary>
        /// The usage hint as it is now, for an announcement that says it: one text, or its parts
        /// (ScreenDescriptor.AttachHintParts), which count as heard from here on.
        /// </summary>
        private IReadOnlyList<string> Hint(NarrationContext context)
        {
            ScreenDescriptor descriptor = context.Descriptor;
            if (descriptor.AttachHintParts != null)
            {
                context.HintHeard = ReflectionAccess.Guard<IReadOnlyList<string>>(_log, "the hint's parts", Array.Empty<string>(),
                    () => descriptor.AttachHintParts(context.ViewModel, _log));
                return context.HintHeard;
            }

            string? hint = descriptor.DynamicAttachHint != null
                ? ReflectionAccess.Guard<string?>(_log, "dynamic hint", null, () => descriptor.DynamicAttachHint(context.ViewModel, _log))
                : descriptor.AttachHint;
            return string.IsNullOrEmpty(hint) ? Array.Empty<string>() : new[] { hint! };
        }

        /// <summary>
        /// Whether a screen's own text begins with the word the mod names it by. The word
        /// is then said once, as the game writes it (round 129: the arena's leaderboard is
        /// titled "Leaderboard" by the game, and a session's log showed the word twice).
        /// </summary>
        private static bool BeginsWithTheName(List<string> content, string name) =>
            content.Count > 0 && string.Equals(content[0].Trim(), name, StringComparison.OrdinalIgnoreCase);

        /// <summary>Whether a re-read of the screen text (Home, the header, a list-less screen's arrows) speaks the name.</summary>
        private static bool RereadSpeaksName(NarrationContext context) =>
            context.Descriptor.ScreenNameSpeech != ScreenNameSpeech.OnOpenOnly;

        /// <summary>
        /// The screen's own content, read live: the announce lead (what just happened),
        /// the announce properties (gates honored), then the announce body.
        /// </summary>
        private List<string> BuildContentParts(NarrationContext context)
        {
            var parts = new List<string>();
            if (context.Descriptor.AnnounceLead != null)
            {
                string? lead = ReflectionAccess.Guard<string?>(_log, "announce lead", null,
                    () => context.Descriptor.AnnounceLead(context.ViewModel, _log));
                if (!string.IsNullOrEmpty(lead))
                {
                    parts.Add(lead!);
                }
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

                string? value = ReflectionAccess.ReadPropertyAsText(context.ViewModel, name, _log);
                if (value != null)
                {
                    parts.Add(value);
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

            return parts;
        }

        private void PurgeDeadContexts()
        {
            for (int i = _contexts.Count - 1; i >= 0; i--)
            {
                if (!ReflectionAccess.Guard(_log, "context liveness probe", true, _contexts[i].IsAlive))
                {
                    NarrationContext dead = _contexts[i];
                    _contexts.RemoveAt(i);
                    _focusOffset = 0;
                    SayWhyItWent(dead);
                    AnnouncePopupClose(dead);
                    AnnounceSessionClose(dead);
                    SayWhatEscapeCameTo(dead);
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
        /// Why a context went (round 154). A popup whose screen is still there was shut by its
        /// own flag. One that the game shut before any key of the player's reached it says that
        /// it closed, and the log warns: the town's governor list was shut in the frame it
        /// opened, and the player heard nothing of it. Any other context went with a layer that
        /// the game tore down without releasing its movie.
        /// </summary>
        private void SayWhyItWent(NarrationContext dead)
        {
            string name = dead.Descriptor.ScreenName;
            NarrationContext? opener = dead.Opener;
            if (opener == null || !ReflectionAccess.Guard(_log, "popup opener liveness probe", false, opener.IsAlive))
            {
                _log.Info($"Context purged (owning layer finalized without release): '{name}'.");
                return;
            }

            if (dead.OpenedAtGesture != _gestures)
            {
                _log.Info($"Popup closed by its flag: '{name}'.");
                return;
            }

            _log.Info($"Popup closed by its flag before any key: '{name}'.");
            _log.WarnOnce($"The game shut the popup '{name}' before any key reached it. A popup that the game shuts as it opens "
                + "may wait for the record of a click on its button (ScreenDescriptor.PopupButton).");
            _screenReader.Announce(PopupWords.ClosedByTheGame(name), AnnouncementPriority.Interrupt);
        }

        private static bool AlwaysAvailable() => true;
    }
}

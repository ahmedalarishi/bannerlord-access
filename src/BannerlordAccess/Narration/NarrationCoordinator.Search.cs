using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The encyclopedia search session: a synthetic context over the navigator bar, native widget focus with query polling, and the capture fallback.
    /// </summary>
    public sealed partial class NarrationCoordinator
    {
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
        /// <summary>
        /// Opens the search that the screen on top declares (ScreenDescriptor.Search), over its
        /// back companion: Slash, and the search's row on top of the list (round 150).
        /// </summary>
        public bool TryOpenSearch()
        {
            PurgeDeadContexts();
            ScreenDescriptor? top = Top?.Descriptor;
            return top?.Search != null
                && top.BackCompanionName != null
                && TryOpenCompanionSearch(top.BackCompanionName, top.Search);
        }

        public bool TryOpenCompanionSearch(string companionName, ScreenDescriptor searchDescriptor)
        {
            PurgeDeadContexts();
            NarrationContext? top = Top;
            if (top == null || top.IsSearch || !top.IsAvailable()
                || !string.Equals(top.Descriptor.BackCompanionName, companionName, StringComparison.Ordinal))
            {
                return false;
            }

            if (!TryGetLiveCompanion(companionName, out object bar))
            {
                return false;
            }

            if (searchDescriptor.OnOpenMethod != null)
            {
                // The game's own click on its search box calls it (round 150).
                ReflectionAccess.InvokeParameterlessMethod(bar, searchDescriptor.OnOpenMethod, _log);
            }

            if (searchDescriptor.TextEchoProperty != null)
            {
                // A fresh session must not resume last time's query.
                ReflectionAccess.WriteProperty(bar, searchDescriptor.TextEchoProperty, string.Empty, _log);
            }

            CompanionEntry companion = _companions[companionName];
            var context = new NarrationContext(
                companion.ViewModel, searchDescriptor, companion.IsAlive, companion.IsAlive)
            {
                IsSearch = true,
                SearchFocusPending = true,
            };
            ListSource? source = ViewModelListSourceFactory.TryCreate(
                companion.ViewModel, searchDescriptor, _log);
            context.UseList(source);
            SeedTextEchoState(context);

            _contexts.Add(context);
            _focusOffset = 0;
            _log.Info($"Search session opened over companion '{companionName}'.");
            Introduce(context);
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
            if (context == null || !context.IsSearch || !context.SearchFocusPending
                || _tryFocusSearchField == null)
            {
                return;
            }

            context.SearchFocusPending = false;

            context.SearchNativeTyping = ReflectionAccess.Guard(
                _log, "search field focus", false, () => _tryFocusSearchField());
            if (!context.SearchNativeTyping)
            {
                _log.Warn("Search field focus unavailable; using key-capture typing "
                    + "(the game's own panel keys stay live).");
            }
        }

        /// <summary>
        /// Ends the search session and re-announces the page below. Where the game's own Escape
        /// follows, the page is said only while the game keeps it (EscapeClearsWhileProperty).
        /// </summary>
        public void CloseSearch(bool theGamesEscapeFollows = false)
        {
            PurgeDeadContexts();
            NarrationContext? search = _contexts.Find(c => c.IsSearch);
            if (search == null)
            {
                return;
            }

            bool theScreenStays = !theGamesEscapeFollows || TheGamesEscapeKeepsTheScreen(search);
            _contexts.RemoveAll(c => c.IsSearch);
            _focusOffset = 0;
            ReleaseSearchFieldFocus();
            if (theScreenStays)
            {
                _log.Info("Search session closed.");
                AnnounceRestoredTop(inside: true);
            }
            else
            {
                _log.Info("Search session closed; the game's Escape closes the screen, so the page is not said.");
            }
        }

        /// <summary>The game's Escape only clears the search: its flag is up, or cannot be read.</summary>
        private bool TheGamesEscapeKeepsTheScreen(NarrationContext search)
        {
            string? flag = search.Descriptor.EscapeClearsWhileProperty;
            return flag == null
                || !(ReflectionAccess.ReadProperty<object>(search.ViewModel, flag, _log) is bool clears)
                || clears;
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
    }
}

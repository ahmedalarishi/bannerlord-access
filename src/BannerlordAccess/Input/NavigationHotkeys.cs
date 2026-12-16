using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Frame-polled keyboard navigation: Up/Down move through the active screen's items,
    /// Enter activates (when the key comes up), Left/Right adjust the focused option's value, and Tab/Shift+Tab
    /// switch option categories (mirrors Civ V Access, per user preference). Bannerlord's
    /// own menus are mouse-first, so these keys are free at the screens we narrate;
    /// collisions get documented here as they are discovered. Keys are read through
    /// IInputSource, so every rule in this table runs under the offline tests.
    /// </summary>
    public sealed class NavigationHotkeys
    {
        private readonly NarrationCoordinator _coordinator;
        private readonly IInputSource _input;
        private readonly LogService? _log;

        /// <summary>Widget focus is deferred one tick past the opening keypress.</summary>
        private bool _pendingSearchFocus;

        public NavigationHotkeys(NarrationCoordinator coordinator, IInputSource input, LogService? log = null)
        {
            _coordinator = coordinator;
            _input = input;
            _log = log;
        }

        private bool CtrlHeld() => _input.IsKeyDown(Key.LeftControl) || _input.IsKeyDown(Key.RightControl);

        private bool ShiftHeld() => _input.IsKeyDown(Key.LeftShift) || _input.IsKeyDown(Key.RightShift);

        /// <summary>
        /// Left/Right step size on screens that opt into magnitudes (barter gold,
        /// round 66, user design): Ctrl thousands, Shift hundreds, bare ones.
        /// </summary>
        private int AdjustMagnitude(bool ctrlHeld)
        {
            if (ctrlHeld)
            {
                return 1000;
            }

            return ShiftHeld() ? 100 : 1;
        }

        public void Tick()
        {
            // An overlay that speaks once a frame speaks here (round 129): this call comes
            // every frame, and such an overlay floats over a scene, where no screen is up.
            _coordinator.SpeakOverlaysThatChanged();

            // Ctrl+O: review objectives/hints on demand — works everywhere, including
            // missions where no navigation context exists (modifier combo per keybind
            // convention; O is unbound with Ctrl held in the game's key categories).
            bool ctrlHeld = CtrlHeld();
            LogModifierDiagnostics(ctrlHeld);
            if (ctrlHeld && _input.IsKeyPressed(Key.O))
            {
                _coordinator.AnnounceOverlays();
                return;
            }

            // Enter (round 96): the mod acts when the key comes up, on what it went down
            // on. The game reads Enter's release too. On the campaign map and in a scene
            // that release opens its event log (ChatLogHotKeyCategory "FinalizeChat"), and
            // a scene layer notes every key that goes down while another layer holds the
            // keyboard (SceneLayer is a focus layer; ScreenManager.EarlyUpdate and
            // InputContext.IsGameKeyReleased, decompile-verified v1.5.7). So an Enter the
            // mod acted on at key-down, where the action handed the keyboard back to the
            // scene (a story notice dismissed, "Return to the Game" on the pause menu),
            // came up in the scene and opened the log. At key-up the scene does not hold
            // the keyboard yet in that frame, and the key's edge is spent by the next.
            //
            // Full-screen story notifications come first: they are modal and sit above
            // everything, but never own a context (their host loads once at boot), and
            // the game itself only takes a mouse click on them.
            //
            // Shift plus Enter presses the screen's main row (round 122). Shift counts as
            // Enter goes down: a hand lets go of the two in either order.
            if (_input.IsKeyPressed(Key.Enter) || _input.IsKeyPressed(Key.NumpadEnter))
            {
                _coordinator.NoteEnterPressed(ShiftHeld());
            }

            if ((_input.IsKeyReleased(Key.Enter) || _input.IsKeyReleased(Key.NumpadEnter))
                && _coordinator.NoteEnterReleased())
            {
                return;
            }

            if (!_coordinator.HasActiveNavigation)
            {
                return;
            }

            // Upkeep every frame: a popup the game closed on a key's release is noticed
            // here, and speaks what its close meant (round 91).
            _coordinator.Tick();

            // Encyclopedia search: Slash opens a session on any encyclopedia page (bare
            // key, verified unbound in every context). Preferred mode gives the REAL
            // search box widget focus: the game consumes typing itself and mutes its
            // own hotkeys (the Q/E page keys that killed sessions in the field), our
            // echo comes from polling the query, and Escape cancels (the game's own
            // Exit closes just the search dropdown while results are shown). Fallback
            // mode (focus unavailable) captures keys as before, with Slash to cancel.
            // Arrows, Enter, Home and End fall through and operate on the results list.
            if (_coordinator.IsSearchOpen)
            {
                // Focus the real widget one tick AFTER the opening keypress, so that
                // press's own character event cannot land in the field as a stray "/".
                if (_pendingSearchFocus)
                {
                    _pendingSearchFocus = false;
                    _coordinator.TryEnableNativeSearchTyping();
                }

                _coordinator.PollSearchEcho();
                if (_coordinator.IsSearchNativeTyping)
                {
                    if (_input.IsKeyPressed(Key.Escape))
                    {
                        _coordinator.CloseSearch();
                        return;
                    }
                }
                else
                {
                    if (_input.IsKeyPressed(Key.Slash))
                    {
                        _coordinator.CloseSearch();
                        return;
                    }

                    if (_input.IsKeyPressed(Key.BackSpace))
                    {
                        _coordinator.RemoveLastSearchCharacter();
                        return;
                    }

                    if (TryGetTypedCharacter(out char typed))
                    {
                        _coordinator.AppendSearchCharacter(typed);
                        return;
                    }
                }
            }
            else if (_input.IsKeyPressed(Key.Slash))
            {
                if (_coordinator.TryOpenCompanionSearch("EncyclopediaBar", KnownScreens.EncyclopediaSearch))
                {
                    _pendingSearchFocus = true;
                }
                else
                {
                    // Outside the encyclopedia, Slash is the panel-focus gesture — it
                    // reaches the settlement panel on menu screens, where Tab belongs
                    // to the game as the universal Leave key.
                    _coordinator.CyclePanelFocus(+1);
                }

                return;
            }

            if (_input.IsKeyPressed(Key.Period))
            {
                if (ctrlHeld)
                {
                    // Ctrl+Period: open the focused person or troop's encyclopedia
                    // page (round 63; Period is game-free on panels, so the combo
                    // cannot double-act — TW hotkeys ignore modifiers, which rules
                    // out Ctrl+letter combos over bound letters).
                    _coordinator.OpenEncyclopediaForCurrentItem();
                    return;
                }

                // The hover-tooltip gesture: item stats on screens that declare an
                // inspector (the trade screen); silent elsewhere.
                _coordinator.InspectCurrentItem();
            }
            else if (_input.IsKeyPressed(Key.U))
            {
                // The alternate per-item action (equip/unequip on the trade screen);
                // silent elsewhere. U is unbound on panel layers (verified: the
                // inventory category binds only LeftAlt) — but inside campaign missions
                // it is the fleet key (round 70), so screens hosted there yield it and
                // rely on Ctrl+Space below.
                if (!_coordinator.BareAlternateActionSuppressed)
                {
                    _coordinator.AlternateActivateCurrentItem();
                }
            }
            else if (_input.IsKeyPressed(Key.Down))
            {
                _coordinator.MoveNext();
            }
            else if (_input.IsKeyPressed(Key.Up))
            {
                _coordinator.MovePrevious();
            }
            else if (_input.IsKeyPressed(Key.Left))
            {
                _coordinator.AdjustCurrent(-1, AdjustMagnitude(ctrlHeld));
            }
            else if (_input.IsKeyPressed(Key.Right))
            {
                _coordinator.AdjustCurrent(+1, AdjustMagnitude(ctrlHeld));
            }
            else if (_input.IsKeyPressed(Key.Home))
            {
                // Jump to the screen's text above the first item (re-listen to the
                // title/question/article); Down from there enters the list at item one.
                _coordinator.FocusHeader();
            }
            else if (_input.IsKeyPressed(Key.End))
            {
                _coordinator.FocusLast();
            }
            else if (_input.IsKeyPressed(Key.H))
            {
                // The heading key (round 95, the user's design): next heading, Shift for
                // the previous. No game panel binds H (verified v1.5.7: only the
                // multiplayer scoreboard and photo mode do), and on a screen without
                // headings the coordinator does nothing at all, so an "h" typed into a
                // name field or the encyclopedia's search box stays just a letter.
                if (ShiftHeld())
                {
                    _coordinator.FocusPreviousHeading();
                }
                else
                {
                    _coordinator.FocusNextHeading();
                }
            }
            else if (_input.IsKeyPressed(Key.F1))
            {
                // The screen's numbers in one line (round 122). F1 for the date and time is
                // another key table's, live only on the map itself and in character creation.
                _coordinator.ReadSummary();
            }
            else if (_input.IsKeyPressed(Key.Tab))
            {
                if (ShiftHeld())
                {
                    _coordinator.PreviousTab();
                }
                else
                {
                    _coordinator.NextTab();
                }
            }
            else if (_input.IsKeyPressed(Key.Space))
            {
                if (ctrlHeld)
                {
                    // Ctrl+Space: the alternate action on every screen (user's choice,
                    // round 70) — the one alternate key that survives mission-hosted
                    // screens, where the game owns U. Our Space is game-free on those
                    // layers, so the chord cannot double-act.
                    _coordinator.AlternateActivateCurrentItem();
                }
                else if (!_coordinator.BareSpaceActivationSuppressed)
                {
                    // Conversations reserve Space as the game's continue key.
                    _coordinator.ActivateCurrentItem();
                }
            }
            else if (TryGetPressedDigit(out int digit))
            {
                _coordinator.ActivateItemAtPosition(digit);
            }
            else if (_input.IsKeyPressed(Key.Escape))
            {
                // Escape stays the game's everywhere (our polling is passive); a popup
                // that says what its close means is told, to speak it once it closes.
                _coordinator.NoteEscapePressed();
            }
        }

        /// <summary>
        /// Field diagnostics (round 86): a Ctrl+Space report where the game itself saw
        /// no Ctrl (the party screen transferred single troops, and the game's own
        /// whole-stack modifier is Ctrl). Every Control press and every Space press
        /// logs the modifier state the game reports, so the next report says whether
        /// Ctrl reached the game at all.
        /// </summary>
        private void LogModifierDiagnostics(bool ctrlHeld)
        {
            if (_log == null)
            {
                return;
            }

            if (_input.IsKeyPressed(Key.LeftControl) || _input.IsKeyPressed(Key.RightControl))
            {
                _log.Debug("Control key pressed.");
            }

            if (_input.IsKeyPressed(Key.Space))
            {
                _log.Debug($"Space pressed: ctrl={ctrlHeld}, shift={ShiftHeld()}.");
            }
        }

        private static readonly (Key Key, char Character)[] TypableKeys =
        {
            (Key.A, 'a'), (Key.B, 'b'), (Key.C, 'c'), (Key.D, 'd'),
            (Key.E, 'e'), (Key.F, 'f'), (Key.G, 'g'), (Key.H, 'h'),
            (Key.I, 'i'), (Key.J, 'j'), (Key.K, 'k'), (Key.L, 'l'),
            (Key.M, 'm'), (Key.N, 'n'), (Key.O, 'o'), (Key.P, 'p'),
            (Key.Q, 'q'), (Key.R, 'r'), (Key.S, 's'), (Key.T, 't'),
            (Key.U, 'u'), (Key.V, 'v'), (Key.W, 'w'), (Key.X, 'x'),
            (Key.Y, 'y'), (Key.Z, 'z'),
            (Key.D0, '0'), (Key.D1, '1'), (Key.D2, '2'), (Key.D3, '3'),
            (Key.D4, '4'), (Key.D5, '5'), (Key.D6, '6'), (Key.D7, '7'),
            (Key.D8, '8'), (Key.D9, '9'),
            (Key.Space, ' '), (Key.Apostrophe, '\''), (Key.Minus, '-'),
        };

        private bool TryGetTypedCharacter(out char character)
        {
            foreach ((Key key, char mapped) in TypableKeys)
            {
                if (_input.IsKeyPressed(key))
                {
                    character = mapped;
                    return true;
                }
            }

            character = default;
            return false;
        }

        private static readonly Key[] DigitKeys =
        {
            Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9,
        };

        private bool TryGetPressedDigit(out int digit)
        {
            for (int i = 0; i < DigitKeys.Length; i++)
            {
                if (_input.IsKeyPressed(DigitKeys[i]))
                {
                    digit = i + 1;
                    return true;
                }
            }

            digit = 0;
            return false;
        }
    }
}

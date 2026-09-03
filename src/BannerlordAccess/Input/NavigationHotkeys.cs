using BannerlordAccess.Narration;
using TaleWorlds.InputSystem;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// Frame-polled keyboard navigation: Up/Down move through the active screen's items,
    /// Enter activates, Left/Right adjust the focused option's value, and Tab/Shift+Tab
    /// switch option categories (mirrors Civ V Access, per user preference). Bannerlord's
    /// own menus are mouse-first, so these keys are free at the screens we narrate;
    /// collisions get documented here as they are discovered.
    /// </summary>
    public sealed class NavigationHotkeys
    {
        private readonly NarrationCoordinator _coordinator;

        /// <summary>Widget focus is deferred one tick past the opening keypress.</summary>
        private bool _pendingSearchFocus;

        public NavigationHotkeys(NarrationCoordinator coordinator)
        {
            _coordinator = coordinator;
        }

        /// <summary>
        /// Left/Right step size on screens that opt into magnitudes (barter gold,
        /// round 66, user design): Ctrl thousands, Shift hundreds, bare ones.
        /// </summary>
        private static int AdjustMagnitude(bool ctrlHeld)
        {
            if (ctrlHeld)
            {
                return 1000;
            }

            bool shiftHeld = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftShift)
                             || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.RightShift);
            return shiftHeld ? 100 : 1;
        }

        public void Tick()
        {
            // Ctrl+O: review objectives/hints on demand — works everywhere, including
            // missions where no navigation context exists (modifier combo per keybind
            // convention; O is unbound with Ctrl held in the game's key categories).
            bool ctrlHeld = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftControl)
                            || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.RightControl);
            if (ctrlHeld && TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.O))
            {
                _coordinator.AnnounceOverlays();
                return;
            }

            // Full-screen story notifications are modal and sit above everything, but never
            // own a context (their host loads once at boot) — a showing one gets Enter
            // first, regardless of what else is on the stack (the game wants a mouse click).
            if ((TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Enter)
                    || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.NumpadEnter))
                && _coordinator.TryActivateModalOverlay())
            {
                return;
            }

            if (!_coordinator.HasActiveNavigation)
            {
                return;
            }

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
                    if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Escape))
                    {
                        _coordinator.CloseSearch();
                        return;
                    }
                }
                else
                {
                    if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Slash))
                    {
                        _coordinator.CloseSearch();
                        return;
                    }

                    if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.BackSpace))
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
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Slash))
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

            if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Period))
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
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.U))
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
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Down))
            {
                _coordinator.MoveNext();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Up))
            {
                _coordinator.MovePrevious();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Left))
            {
                _coordinator.AdjustCurrent(-1, AdjustMagnitude(ctrlHeld));
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Right))
            {
                _coordinator.AdjustCurrent(+1, AdjustMagnitude(ctrlHeld));
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Home))
            {
                // Jump to the screen's text above the first item (re-listen to the
                // title/question/article); Down from there enters the list at item one.
                _coordinator.FocusHeader();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.End))
            {
                _coordinator.FocusLast();
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Tab))
            {
                bool shiftHeld = TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.LeftShift)
                                 || TaleWorlds.InputSystem.Input.IsKeyDown(InputKey.RightShift);
                if (shiftHeld)
                {
                    _coordinator.PreviousTab();
                }
                else
                {
                    _coordinator.NextTab();
                }
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Space))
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
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.Enter)
                     || TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.NumpadEnter))
            {
                _coordinator.Activate();
            }
        }

        private static readonly (InputKey Key, char Character)[] TypableKeys =
        {
            (InputKey.A, 'a'), (InputKey.B, 'b'), (InputKey.C, 'c'), (InputKey.D, 'd'),
            (InputKey.E, 'e'), (InputKey.F, 'f'), (InputKey.G, 'g'), (InputKey.H, 'h'),
            (InputKey.I, 'i'), (InputKey.J, 'j'), (InputKey.K, 'k'), (InputKey.L, 'l'),
            (InputKey.M, 'm'), (InputKey.N, 'n'), (InputKey.O, 'o'), (InputKey.P, 'p'),
            (InputKey.Q, 'q'), (InputKey.R, 'r'), (InputKey.S, 's'), (InputKey.T, 't'),
            (InputKey.U, 'u'), (InputKey.V, 'v'), (InputKey.W, 'w'), (InputKey.X, 'x'),
            (InputKey.Y, 'y'), (InputKey.Z, 'z'),
            (InputKey.D0, '0'), (InputKey.D1, '1'), (InputKey.D2, '2'), (InputKey.D3, '3'),
            (InputKey.D4, '4'), (InputKey.D5, '5'), (InputKey.D6, '6'), (InputKey.D7, '7'),
            (InputKey.D8, '8'), (InputKey.D9, '9'),
            (InputKey.Space, ' '), (InputKey.Apostrophe, '\''), (InputKey.Minus, '-'),
        };

        private static bool TryGetTypedCharacter(out char character)
        {
            foreach ((InputKey key, char mapped) in TypableKeys)
            {
                if (TaleWorlds.InputSystem.Input.IsKeyPressed(key))
                {
                    character = mapped;
                    return true;
                }
            }

            character = default;
            return false;
        }

        private static bool TryGetPressedDigit(out int digit)
        {
            InputKey[] digitKeys =
            {
                InputKey.D1, InputKey.D2, InputKey.D3, InputKey.D4, InputKey.D5,
                InputKey.D6, InputKey.D7, InputKey.D8, InputKey.D9,
            };
            for (int i = 0; i < digitKeys.Length; i++)
            {
                if (TaleWorlds.InputSystem.Input.IsKeyPressed(digitKeys[i]))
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

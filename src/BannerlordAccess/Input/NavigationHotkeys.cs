using System;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// The keys of every menu and screen, read once a frame: through the rows, a row's value
    /// and its actions, the headings, the tabs and the panels, and the encyclopedia's search.
    /// Rows, values and tabs move as in Civ V Access, the user's preference. Which key an
    /// action is on stands in the catalog, Services/ScreenActions and SmithyActions, and what
    /// the game does with that key in docs/KEYS.md. Keys come through the reader, so every
    /// rule of this table runs under the offline tests. Where a text field of the game's has
    /// the keyboard, its own keys go first (round 150, TextBoxActions). While a story notice is
    /// up it has the keyboard, and all of them rest but Enter, what only reads (round 158), and
    /// where the notice has buttons the keys to those (round 159).
    /// </summary>
    internal sealed class NavigationHotkeys
    {
        // The steps of a value where a screen counts an amount (the gold of a barter, round
        // 66, the user's design). Every other screen takes each of them as one step.
        private const int Step = 1;
        private const int BigStep = 100;
        private const int BiggestStep = 1000;

        private readonly NarrationCoordinator _coordinator;
        private readonly KeyReader _keys;
        private readonly SearchTyping _typing;
        private readonly CaretWatch _caret;
        private readonly LogService? _log;
        private readonly FirstPressed _onTheScreen;
        private readonly FirstPressed _onTheMap;
        private readonly FirstPressed _underAStoryNotice;
        private readonly FirstPressed _underAQuestion;
        private readonly FirstPressed _inATextField;

        /// <summary>
        /// The keys of a menu that do nothing while the player is turned to the map from it (round
        /// 158), and say so: on the map the mod has nothing on them, and the game does nothing with
        /// them under a menu. Its arrows steer the party, and only where no menu is open
        /// (MapCameraView, read from the game's code, v1.5.7). A menu's other keys are there the
        /// map's, or the game's.
        /// </summary>
        private static readonly KeyAction[] RestOnTheMap =
        {
            ScreenActions.NextRow, ScreenActions.PreviousRow, ScreenActions.StepBack, ScreenActions.StepForward,
            ScreenActions.BigStepBack, ScreenActions.BigStepForward, ScreenActions.BiggestStepBack, ScreenActions.BiggestStepForward,
            ScreenActions.LastRow, ScreenActions.NextHeading, ScreenActions.PreviousHeading, ScreenActions.SecondActionByLetter,
        };

        /// <summary>
        /// What goes on elsewhere while a story notice is up (round 158): Enter, which closes it,
        /// and the map's keys that only read. Every other key of the screens and of the map rests
        /// behind it, whatever is there, and says so here for all of them: the map's own tables are
        /// told that nothing of them reaches (<see cref="NarrationCoordinator.MapKeysReach"/>).
        /// </summary>
        private static readonly KeyAction[] GoesOnUnderAStoryNotice =
        {
            ScreenActions.Confirm,
            MapActions.DateAndTime, MapActions.Resources, MapActions.WhereYouAre, MapActions.Character,
        };

        /// <param name="caret">The watch over the game's text field that has the keyboard.</param>
        internal NavigationHotkeys(NarrationCoordinator coordinator, KeyReader keys, SearchTyping typing, CaretWatch caret, LogService? log = null)
        {
            _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _typing = typing ?? throw new ArgumentNullException(nameof(typing));
            _caret = caret ?? throw new ArgumentNullException(nameof(caret));
            _log = log;

            // In the game's text field (round 150, by the owner's word) these move its cursor, as
            // in every text field: the game does it, and the watch says where it went. Home and
            // End, the first key and the second of their actions, are the mod's (round 151).
            _inATextField = new FirstPressed(keys)
            {
                { TextBoxActions.ByLetter, () => caret.Pressed(CaretMove.Letter) },
                { TextBoxActions.ByWord, () => caret.Pressed(CaretMove.Word) },
                { TextBoxActions.ToAnEnd, key => caret.JumpToAnEnd(toTheEnd: key == 1, selecting: false) },
                { TextBoxActions.Select, () => caret.Pressed(CaretMove.Select) },
                { TextBoxActions.SelectToAnEnd, key => caret.JumpToAnEnd(toTheEnd: key == 1, selecting: true) },
                { TextBoxActions.SelectAll, () => caret.Pressed(CaretMove.Select) },
            };
            _onTheScreen = new FirstPressed(keys, coordinator.ArrowIsOver)
            {
                { ScreenActions.EncyclopediaPage, coordinator.OpenEncyclopediaForCurrentItem },
                { ScreenActions.Details, coordinator.InspectCurrentItem },
                { ScreenActions.SecondActionByLetter, SecondActionByLetter },
                { ScreenActions.NextRow, coordinator.MoveNext, () => coordinator.GoOnMoving(+1) },
                { ScreenActions.PreviousRow, coordinator.MovePrevious, () => coordinator.GoOnMoving(-1) },
                { ScreenActions.StepBack, () => coordinator.AdjustCurrent(-1, Step), () => coordinator.GoOnAdjusting(-1, Step) },
                { ScreenActions.BigStepBack, () => coordinator.AdjustCurrent(-1, BigStep), () => coordinator.GoOnAdjusting(-1, BigStep) },
                { ScreenActions.BiggestStepBack, () => coordinator.AdjustCurrent(-1, BiggestStep), () => coordinator.GoOnAdjusting(-1, BiggestStep) },
                { ScreenActions.StepForward, () => coordinator.AdjustCurrent(+1, Step), () => coordinator.GoOnAdjusting(+1, Step) },
                { ScreenActions.BigStepForward, () => coordinator.AdjustCurrent(+1, BigStep), () => coordinator.GoOnAdjusting(+1, BigStep) },
                { ScreenActions.BiggestStepForward, () => coordinator.AdjustCurrent(+1, BiggestStep), () => coordinator.GoOnAdjusting(+1, BiggestStep) },
                { ScreenActions.ScreenText, ReadTheScreensText },
                { ScreenActions.LastRow, coordinator.FocusLast },
                // On a screen without headings the coordinator does nothing at all, so an "h"
                // typed into a name field or the encyclopedia's search box stays just a letter.
                { ScreenActions.NextHeading, coordinator.FocusNextHeading },
                { ScreenActions.PreviousHeading, coordinator.FocusPreviousHeading },
                { ScreenActions.Summary, coordinator.ReadSummary },
                { ScreenActions.NextTab, coordinator.NextTab },
                { ScreenActions.PreviousTab, coordinator.PreviousTab },
                { ScreenActions.SecondAction, SecondActionOrTheWholeStack },
                { ScreenActions.Activate, Activate },
                { ScreenActions.PutBack, PutBack },
                { ScreenActions.Answer, key => coordinator.ActivateItemAtPosition(key + 1) },
                // Back stays the game's everywhere (the mod only listens); a popup that says
                // what its close means is told, to speak it once it closes.
                { ScreenActions.Back, coordinator.NoteEscapePressed },
            };
            _onTheMap = new FirstPressed(keys);
            foreach (KeyAction action in RestOnTheMap)
            {
                _onTheMap.Add(action, coordinator.SayTheScreenRests);
            }

            // The first line of a key answers it: these stand before the lines below, by which
            // every key rests. On a notice that waits for no button these rest too, and the
            // coordinator says so.
            _underAStoryNotice = new FirstPressed(keys)
            {
                { ScreenActions.Summary, coordinator.ReadSummary },
                { ScreenActions.NextRow, coordinator.NextButton },
                { ScreenActions.PreviousRow, coordinator.PreviousButton },
                { ScreenActions.ScreenText, coordinator.ReadTheNotice },
                { ScreenActions.LastRow, coordinator.LastButton },
                { ScreenActions.Details, coordinator.ReadTheButtonsDetails },
                { ScreenActions.Activate, coordinator.NoteSpaceOnANotice },
                { ScreenActions.Back, coordinator.NoteEscapeOnANotice },
            };
            TheOthersRest(_underAStoryNotice, coordinator.SayAStoryNoticeIsUp);

            _underAQuestion = new FirstPressed(keys) { { ScreenActions.Back, coordinator.NoteEscapePressed } };
            TheOthersRest(_underAQuestion, coordinator.SayTheQuestionAgain);
        }

        /// <summary>
        /// The keys of the screens and of the map that the table does not answer yet, where
        /// something waits for an answer first: each says what does.
        /// </summary>
        private static void TheOthersRest(FirstPressed table, Action sayWhatWaits)
        {
            foreach (KeyAction action in ScreenActions.All.Concat(MapActions.All).Except(GoesOnUnderAStoryNotice))
            {
                // The game's own keys are the game's to answer, and it takes none there.
                if (action.Owner == KeyOwner.Mod)
                {
                    table.Add(action, sayWhatWaits);
                }
            }
        }

        /// <param name="dt">How long the frame took, in seconds.</param>
        public void Tick(float dt)
        {
            // An overlay that speaks once a frame speaks here (round 129): this call comes
            // every frame, and such an overlay floats over a scene, where no screen is up.
            _coordinator.SpeakOverlaysThatChanged();

            LogModifierDiagnostics();

            // A key of the text field is the field's, and the rows behind give way to it. The
            // frame's upkeep still runs. Behind a story notice no field has the keyboard.
            bool theFieldsKey = _caret.IsInATextBox && !_coordinator.IsModalOverlayShowing && _inATextField.Act();
            if (IsTheFrameSpent() || theFieldsKey)
            {
                _onTheScreen.GiveWay();
            }
            else
            {
                _onTheScreen.Act(dt);
            }

            _caret.Tick();
        }

        /// <summary>Whether a key was answered that the table looks at before those of the list, or the list has no keys now: no screen is up, or a story notice is over it.</summary>
        private bool IsTheFrameSpent()
        {
            // The objectives and hints answer everywhere, also in a mission where no screen
            // is up.
            if (_keys.WentDown(AnywhereActions.Objectives))
            {
                _coordinator.AnnounceOverlays();
                return true;
            }

            // A screen with a key table of its own (the mod's console, round 149) gets its
            // upkeep here and nothing else.
            if (_coordinator.HasItsOwnKeys)
            {
                _coordinator.ForgetEnter();
                _coordinator.Tick();
                return true;
            }

            // The confirm key (round 96): the mod acts when it comes up, on what it went down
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
            // The screen's main row is the same key with Shift (round 122). Shift counts as
            // the key goes down: a hand lets go of the two in either order. Where a screen has
            // no main row, Shift plus Enter is Enter, on the row in focus. A key a player chose
            // for it (round 153) is the mod's alone where it is asked, so it is asked only where
            // a screen has a main row, and acts as it comes up, as Enter does.
            bool asksTheMainRow = !_keys.IsChosen(SmithyActions.MainRow) || _coordinator.HasMainRow;
            bool mainRow = asksTheMainRow && _keys.WentDown(SmithyActions.MainRow);
            if (mainRow || _keys.WentDown(ScreenActions.Confirm))
            {
                _onTheScreen.GiveWay();
                _coordinator.NoteEnterPressed(mainRow);
            }

            if ((_keys.CameUp(ScreenActions.Confirm) || (asksTheMainRow && _keys.CameUp(SmithyActions.MainRow))) && _coordinator.NoteEnterReleased())
            {
                return true;
            }

            bool isAScreenUp = _coordinator.HasActiveNavigation;
            if (isAScreenUp)
            {
                // Upkeep every frame: a popup the game closed on a key's release is noticed
                // here, and speaks what its close meant (round 91).
                _coordinator.Tick();
            }

            // A story notice has the keyboard, whatever is behind it. This stands before every
            // key below, the turn to the map's too.
            if (_coordinator.IsModalOverlayShowing)
            {
                if (!ANoticesButtonIsPressed())
                {
                    _underAStoryNotice.Act();
                }

                return true;
            }

            if (!isAScreenUp)
            {
                return true;
            }

            // The mod asks something on the screen (round 160). Enter was looked at above.
            if (_coordinator.IsEscapeAsked)
            {
                _underAQuestion.Act();
                return true;
            }

            if (_coordinator.IsSearchOpen)
            {
                return TypeIntoTheSearch();
            }

            // From a menu to the map's keys, and back (round 158). The game's own Tab
            // is the same key and leaves the menu: so this one is asked, which is its claim, in
            // every menu, and acts on a press that the game does not see.
            if (_coordinator.TakesTheMapTurn && _keys.WentDownAlone(MapActions.TurnToTheMap))
            {
                _coordinator.TurnToTheMapOrBack();
                return true;
            }

            if (_coordinator.IsTurnedToTheMap)
            {
                _onTheMap.Act();
                return true;
            }

            if (_keys.WentDown(ScreenActions.NextPanel))
            {
                OpenTheSearchOrTheNextPanel();
                return true;
            }

            return false;
        }

        /// <summary>Space and Escape press a story notice's button as they come up, on what they went down on. True where one of them did, or said why not.</summary>
        private bool ANoticesButtonIsPressed() =>
            (_keys.CameUp(ScreenActions.Activate) && _coordinator.NoteSpaceReleasedOnANotice())
            || (_keys.CameUp(ScreenActions.Back) && _coordinator.NoteEscapeReleasedOnANotice());

        /// <summary>
        /// On a page of the encyclopedia the panel key opens its search, and elsewhere it goes
        /// to the next panel. It reaches the settlement panel on menu screens, where Tab
        /// belongs to the game as the universal Leave key.
        /// </summary>
        private void OpenTheSearchOrTheNextPanel()
        {
            if (!_coordinator.TryOpenSearch())
            {
                _coordinator.CyclePanelFocus(+1);
            }
        }

        /// <summary>
        /// The encyclopedia's search while it is open. Preferred mode gives the REAL search
        /// box widget focus: the game consumes typing itself and mutes its own hotkeys (the
        /// Q/E page keys that killed sessions in the field), our echo comes from polling the
        /// query, and the back key cancels (the game's own Exit closes just the search
        /// dropdown while results are shown, and the whole encyclopedia while none are, so
        /// the page is said only in the first case). Fallback mode (focus unavailable) captures the
        /// letters as before, with the key that opened it to cancel. True where the frame's
        /// key was the search's; the arrows, the confirm key, Home and End fall through and
        /// operate on the results list.
        /// </summary>
        private bool TypeIntoTheSearch()
        {
            // Focus the real widget one tick AFTER the opening keypress, so that press's own
            // character event cannot land in the field as a stray "/". It is tried once.
            _coordinator.TryEnableNativeSearchTyping();

            _coordinator.PollSearchEcho();
            bool nativeTyping = _coordinator.IsSearchNativeTyping;
            KeyAction cancel = nativeTyping ? ScreenActions.Back : ScreenActions.NextPanel;
            if (_keys.WentDown(cancel))
            {
                _coordinator.CloseSearch(theGamesEscapeFollows: nativeTyping);
                return true;
            }

            if (nativeTyping)
            {
                return false;
            }

            if (_typing.BackspaceWentDown)
            {
                _coordinator.RemoveLastSearchCharacter();
                return true;
            }

            if (_typing.TryGetCharacter(out char typed))
            {
                _coordinator.AppendSearchCharacter(typed);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Under a wait with nothing to choose the map's keys are asked in the same frame. The one
        /// that would take the camera back to the party says there why it stays (round 152, the
        /// owner's word). Both start on Home: where the map's went down, the screen's rests, so a
        /// press gives one line (round 158).
        /// </summary>
        private void ReadTheScreensText()
        {
            if (_coordinator.MapKeysReach != MapKeysReach.TimeAndLook || !_keys.WentDown(MapActions.BackToParty))
            {
                _coordinator.FocusHeader();
            }
        }

        /// <summary>A text field of the game's deletes a letter with Backspace: the row behind it keeps its default (round 153).</summary>
        private void PutBack()
        {
            if (!_caret.IsInATextBox)
            {
                _coordinator.PutBackCurrentItem();
            }
        }

        /// <summary>A screen that is hosted in a campaign's mission yields the letter to the game, whose fleet key it is there (round 70).</summary>
        private void SecondActionByLetter()
        {
            if (!_coordinator.BareAlternateActionSuppressed)
            {
                _coordinator.AlternateActivateCurrentItem();
            }
        }

        /// <summary>Where Space moves things, the Ctrl that is held with it is the game's, which moves the whole stack for it (round 147).</summary>
        private void SecondActionOrTheWholeStack()
        {
            if (_coordinator.CtrlSpaceMovesTheStack)
            {
                _coordinator.ActivateCurrentItem();
            }
            else
            {
                _coordinator.AlternateActivateCurrentItem();
            }
        }

        /// <summary>Conversations reserve the key as the game's own "continue".</summary>
        private void Activate()
        {
            if (!_coordinator.BareSpaceActivationSuppressed)
            {
                _coordinator.ActivateCurrentItem();
            }
        }

        /// <summary>
        /// Field diagnostics (round 86): a Ctrl+Space report where the game itself saw
        /// no Ctrl (the party screen transferred single troops, and the game's own
        /// whole-stack modifier is Ctrl). Every Control press and every Space press
        /// logs the modifier state the game reports, so the next report says whether
        /// Ctrl reached the game at all.
        /// </summary>
        private void LogModifierDiagnostics()
        {
            if (_log == null)
            {
                return;
            }

            if (_keys.CtrlWentDown)
            {
                _log.Debug("Control key pressed.");
            }

            if (_keys.WentDown(ScreenActions.Activate) || _keys.WentDown(ScreenActions.SecondAction))
            {
                KeyModifiers held = _keys.Modifiers;
                _log.Debug($"Space pressed: ctrl={(held & KeyModifiers.Ctrl) != 0}, shift={(held & KeyModifiers.Shift) != 0}.");
            }
        }
    }
}

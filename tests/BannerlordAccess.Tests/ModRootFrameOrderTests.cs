using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests
{
    /// <summary>
    /// The order of the frame's parts (round 169). In every frame ModRoot.Tick runs 32 of them. Many
    /// speak, so their order is the order of speech, and the answer to a key cuts off what a part
    /// before it has just said:
    /// 1. _keyFilter: whether the mod can keep a key from the game. Says nothing.
    /// 2. OnScreenPopped: the screen under one that the game took off says its name.
    /// 3. _keyModes: which keys the screen in front takes. To answer that, the engine takes dead
    ///    screens off its stack, and what their close came to is said here.
    /// 4. The campaign map that has come: its first line, and how many notices it has.
    /// 5. _keyPressTiming.Start: the clock over the work for the keys.
    /// 6. _mapTimeHotkeys: the game's time keys on the map.
    /// 7. _hotkeys: the keys of every screen, and among them, while a screen is up, the engine's upkeep.
    /// 8. _mapStatusHotkeys: the map's keys for the date, the gold, the place and the character.
    /// 9. _mapTravelHotkeys: the map's keys for places and for travel.
    /// 10. _mapLookupHotkeys: the map's keys for the ground, and what the moved camera shows.
    /// 11. _repeatingKey: the key that Windows repeats. Says nothing.
    /// 12. SayAgainWhatAKeyCutOff: what that key cut off, once it is up.
    /// 13. _partiesInSight: who came into sight.
    /// 14. _siegeWatch: what is ready in the player's siege.
    /// 15. _soundCheckHotkeys: the sound check's key.
    /// 16. _soundCheck: the sound check. It also tells all who wait for the sound output what came of
    ///     its opening.
    /// 17. OpenSoundOutputAtTheMainMenu: asks for that output, where a cue is on.
    /// 18. A check start opens the hearing quiz.
    /// 19. _hearingQuizHotkeys: the quiz's keys.
    /// 20. _hearingQuiz: the quiz.
    /// 21. Three lines about the keys for the log, as the main menu comes up.
    /// 22. A check start opens the options.
    /// 23. _modOptionsHotkeys: the options' keys.
    /// 24. _modOptions: the options.
    /// 25. FinishOptionsCheck: that check start closes them.
    /// 26. _onTheMap: the mod's other four screens, each with its keys before it.
    /// 27. _engineConsoleWatch: the key of the console, which opens and closes the mod's.
    /// 28. _consoleHotkeys: the console's keys.
    /// 29. A check start asks for the console's check.
    /// 30. _consoleCheck: that check, a step a second.
    /// 31. _keyPressTiming.Finish: the clock stops.
    /// 32. TickTour: the unattended tour.
    ///
    /// Each test names its parts by these numbers. They act in one frame, and the test holds all that
    /// is said in it, in its order and with whether a line cuts in. Where a part says nothing itself,
    /// the test holds what another part makes of it.
    ///
    /// Some that follow each other have no test, and most of those have one over the part between:
    /// 10, 11: 11 says nothing, and what it notes is read by 12 alone. In their place 10, 12.
    /// 14, 15: 15 says nothing. It plays the first tick or asks for the sound output, and 16 says what
    /// came of it. In their place 14, 16.
    /// 16, 17: 17 says nothing. The output opens beside the game's thread, and 16 says in a later
    /// frame what came of it. In their place 15, 17 and 16, 19.
    /// 17, 18: both ask for the output. The order decides who is told first what came of it, and the
    /// beacon and the pulses, for which 17 asks, say nothing when they are told.
    /// 20, 21 and 21, 22: 21 only writes into the log, and a check start finds each line of it wherever
    /// it stands (tools/smoke-start.ps1). In their place 20, 23.
    /// 25, 26: 25 closes the options at the main menu, two seconds after a check start opened them. The
    /// screens of 26 open on the campaign map. In their place 24, 26.
    /// 28, 29: 29 says nothing. It lines up the steps that 30 takes. In their place 28, 30.
    /// 29, 30: the other way round, the check would begin a frame later, and nothing hangs on that. The
    /// test of 30, 31 and 32 holds it all the same.
    ///
    /// So the tests here would not notice eight parts somewhere else: 21 anywhere, 17 further down, 25
    /// anywhere behind 24, and 11, 15, 18, 22 and 29 further up.
    /// </summary>
    public class ModRootFrameOrderTests : ModRootHarness
    {
        /// <summary>How a line stands to the one that is being said: it cuts that off, or waits for its end.</summary>
        private const bool CutsIn = true;
        private const bool Waits = false;

        private const string Gold = "Gold 1200. Influence 15. Party 34 of 40. Morale 67";
        private const string Poros = "Poros, north, about 2 hours away, 1 of 1.";
        private const string TheGround = "Steppe, north, about 3 hours away.";
        private const string TheObjective = "Objective. Defend from left.";
        private const string LootersInSight = "Hostile Looters in sight.";
        private const string CampReady = "Siege camp ready.";
        private const string SoundCheckReady =
            "Sound check ready, binaural. Press F11 again for a tick on the left, then one on the right.";

        private const string TheQuizOpens =
            "Hearing quiz. The numpad is a compass: 8 ahead, 6 right, 2 behind, 4 left, the corners between. NumLock on. "
            + "Press a compass key to hear that direction. Down for the rows. Escape closes.";

        private const string TheOptionsOpen =
            "Bannerlord Access options. Sound tab, 1 of 5. Tab switches tabs. Up and Down move through the options, "
            + "H jumps to the next heading. Space switches an option on or off. Left and Right choose. Period explains the option. "
            + "Escape closes.";

        private const string TheNoticesOpen = "Notices. 1 notice. Up and Down browse. Space opens a notice, U puts it away. Escape closes.";
        private const string TheConsoleOpens = "Console. " + ConsoleWords.Usage;

        /// <summary>A screen of the game's. Each test declares what it has.</summary>
        private sealed class AScreen
        {
        }

        /// <summary>Another one, which comes up over it.</summary>
        private sealed class AScreenOver
        {
            public bool Stands { get; set; } = true;

            /// <summary>What Escape runs on it: the game takes the screen away.</summary>
            public void ExecuteLater() => Stands = false;
        }

        private readonly AScreenOver _over = new AScreenOver();
        private readonly FakeNoticeViewModel _objective = new FakeNoticeViewModel { NoticeContentText = "Go to trainer." };

        // ---- the game's side ----

        private string TheMapsFirstLine => MapHint.Arrival(Root.Bindings);

        private void Declare<T>(ScreenDescriptor screen) => Root.Catalog.Register(typeof(T).FullName!, screen);

        /// <summary>A screen comes up, and the frame it came in is over.</summary>
        private void AScreenComesUp(string name)
        {
            Declare<AScreen>(new ScreenDescriptor(name));
            Root.BeforeInitialScreen();
            Root.Coordinator.OnMovieLoaded("the screen", new AScreen());
            NextFrame();
        }

        private void AnotherComesUpOverIt(ScreenDescriptor screen)
        {
            Declare<AScreenOver>(screen);
            Root.Coordinator.OnMovieLoaded("the other", _over, () => _over.Stands, () => _over.Stands);
        }

        private void TheMainMenuComesUp()
        {
            Declare<FakeMenu>(new ScreenDescriptor("Main menu"));
            Root.Coordinator.OnMovieLoaded("InitialScreen", new FakeMenu());
        }

        /// <summary>A key goes down and stays down. An objective of the game's comes by itself meanwhile, and the key's repeats cut it off.</summary>
        private void AnObjectiveComesUnderAHeldKey(Key key)
        {
            Declare<FakeNoticeViewModel>(new ScreenDescriptor("Objective")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { nameof(FakeNoticeViewModel.NoticeContentText) },
                OverlayComposer = (viewModel, _) => "Objective. " + ((FakeNoticeViewModel)viewModel).NoticeContentText,
            });
            Root.Coordinator.OnMovieLoaded("objectives", _objective);
            Down(key);
            NextFrame();
            _input.Hold(key);
            Down();
            _objective.NoticeContentText = "Defend from left.";
            Root.Coordinator.OnViewModelPropertyChanged(_objective, nameof(FakeNoticeViewModel.NoticeContentText));
            Frames(20);
        }

        private void ThePlaceIsKnown() =>
            _travel.Destinations.Add(new MapDestination("poros", "Poros", 0f, 20f, MapDestinationCategories.Towns));

        /// <summary>The camp of the player's siege is being built, and the mod has looked at it.</summary>
        private void TheCampIsBeingBuilt()
        {
            _siege.CampIsAt(0.4f);
            NextFrame(SiegeWatch.LookEverySeconds);
        }

        // ---- the player's side ----

        /// <summary>These keys go down, and those that went down before come up.</summary>
        private void Down(params Key[] keys) => _input.Press(keys);

        /// <summary>A key goes down with others held.</summary>
        private void DownWith(Key key, params Key[] held)
        {
            _input.Hold(held);
            Down(key);
        }

        /// <summary>The player has moved the camera away from the party, and still holds the key for it.</summary>
        private void TheCameraIsMoved()
        {
            _camera.Camera = new MapCameraPoint(0f, 30f, isLockedToParty: false);
            Down(Key.W);
            NextFrame();
            _input.Hold(Key.W);
            Down();
            Frames(20);
        }

        /// <summary>The sound check has played its two ticks, and in the next frame its words are due.</summary>
        private void TheSoundChecksWordsAreDue()
        {
            Tap(Key.F11);
            Tap(Key.F11);
        }

        /// <summary>The quiz is open at the main menu. A sound came from the right, and in the next frame its name is due.</summary>
        private void TheQuizsWordIsDue()
        {
            ArriveAtTheMainMenu();
            TheMainMenuComesUp();
            NextFrame();
            DownWith(Key.F11, Key.LeftControl, Key.LeftShift);
            NextFrame();
            _input.ReleaseAll();
            NextFrame();
            Tap(Key.Numpad6);
        }

        /// <summary>The options are open, and Escape has gone down on them.</summary>
        private void EscapeIsDownOnTheOptions()
        {
            Root.BeforeInitialScreen();
            PressTheOptionsKey();
            _input.ReleaseAll();
            NextFrame();
            Down(Key.Escape);
            NextFrame();
        }

        // ---- a frame ----

        private void Frames(int count)
        {
            for (int frame = 0; frame < count; frame++)
            {
                NextFrame();
            }
        }

        /// <summary>All that is said in one frame, in its order: in what the game and the player do, and in the mod's turn behind it.</summary>
        private (string, bool)[] InOneFrame(Action? happens = null, float length = Frame)
        {
            int before = _speech.Spoken.Count;
            happens?.Invoke();
            NextFrame(length);
            return _speech.Spoken.Skip(before).ToArray();
        }

        private static (string, bool)[] Lines(params (string, bool)[] lines) => lines;

        // ---- before the keys ----

        /// <summary>
        /// 1, 2. In this frame the filter is found in its place for the first time: now the mod can keep
        /// F5 from the game. The menu that the pop uncovers names its key for the map only where the mod
        /// can do that.
        /// </summary>
        [Fact]
        public void The_filter_is_looked_at_before_a_pop_introduces_the_menu_underneath()
        {
            _keys = "Map.TurnToTheMap=Ctrl+F5\r\n";
            _location.IsOnCampaignMap = true;
            Declare<FakeGameMenuVM>(Root.Catalog.Find(GameMenu)!);
            Root.BeforeInitialScreen();
            AnotherComesUpOverIt(new ScreenDescriptor("Talk") { StackPriority = 10 });
            Root.Coordinator.OnMovieLoaded("the menu", ATownsMenu());
            Assert.Empty(InOneFrame());

            Assert.Equal(
                Lines((
                    "Town Center. You have arrived. Up and down browse options, Space selects. Ctrl plus F5 turns to the map. Tab chooses Leave.",
                    Waits)),
                InOneFrame(() =>
                {
                    _over.Stands = false;
                    Root.ScreenPopped();
                }));
        }

        /// <summary>
        /// 2, 3. The pop finds the dead screen on the stack and says the one underneath. If the modes
        /// had taken it off already, the upkeep would say that name, behind the map's first line.
        /// </summary>
        [Fact]
        public void A_pop_says_the_screen_underneath_before_the_modes_ask_what_is_in_front()
        {
            AScreenComesUp("Party");
            AnotherComesUpOverIt(new ScreenDescriptor("Options"));
            NextFrame();

            Assert.Equal(Lines(("Party", Waits), (TheMapsFirstLine, Waits)), InOneFrame(() =>
            {
                _over.Stands = false;
                Root.ScreenPopped();
                Root.MapScreenPushed();
            }));
        }

        /// <summary>3, 4. Escape has run on a notice, and the game has taken it away: what that came to is said as the modes are asked.</summary>
        [Fact]
        public void What_an_Escape_came_to_is_said_before_the_maps_first_line()
        {
            Root.BeforeInitialScreen();
            AnotherComesUpOverIt(new ScreenDescriptor("Notice")
            {
                Escape = new ScreenEscape(nameof(AScreenOver.ExecuteLater)) { HeardIn = new[] { ("AView", "OnFrameTick") }, WhenGone = "Left for later." },
            });
            NextFrame();

            Assert.Equal(Lines(("Left for later.", Waits), (TheMapsFirstLine, Waits)), InOneFrame(() =>
            {
                Root.Coordinator.NoteEscapeWentDown();
                Root.Coordinator.NoteEscapeReleasedOn(_over);
                Root.MapScreenPushed();
            }));
        }

        /// <summary>
        /// 4, 5 and 5, 6. The map's first line answers no key, so the clock starts behind it. The answer
        /// to Space is timed, and it cuts the map's line off.
        /// </summary>
        [Fact]
        public void The_clock_starts_between_the_maps_first_line_and_a_time_keys_answer()
        {
            OnTheCampaignMap();
            Down(Key.Space);
            Assert.Empty(InOneFrame());
            Down();
            _timing.Calls.Clear();
            _speech.WhileSpeaking = () => _timing.Calls.Add("a line");

            Assert.Equal(Lines((TheMapsFirstLine, Waits), ("Playing.", CutsIn)), InOneFrame(Root.MapScreenPushed));
            Assert.Equal(new[] { "a line", "start", "a line", "on MapScreen" }, _timing.Calls);
        }

        // ---- the keys on the map ----

        /// <summary>6, 7. Space has set the time running, which is said a frame later, and in that frame an arrow goes down in the menu.</summary>
        [Fact]
        public void A_time_keys_answer_is_said_before_the_answer_to_a_screens_key()
        {
            OnTheFirstOptionOfASiege(isEnabled: false);
            Tap(Key.Home);
            Down(Key.Space);
            Assert.Empty(InOneFrame());

            Assert.Equal(
                Lines(("Playing.", CutsIn), ("Lead an assault, disabled: You need to wait for the siege equipment to be prepared, 1 of 1", CutsIn)),
                InOneFrame(() => Down(Key.Down)));
        }

        /// <summary>7, 8. The upkeep says the screen under one that the game released, and the answer to F2 cuts that off.</summary>
        [Fact]
        public void The_screen_that_is_back_is_said_before_the_answer_to_a_status_key()
        {
            _location.IsOnCampaignMap = true;
            AScreenComesUp("Town");
            AnotherComesUpOverIt(new ScreenDescriptor("Question"));
            NextFrame();

            Assert.Equal(Lines(("Town", Waits), (Gold, CutsIn)), InOneFrame(() =>
            {
                Root.Coordinator.OnMovieReleased(_over);
                Down(Key.F2);
            }));
        }

        /// <summary>8, 9. F2 and a bracket go down together.</summary>
        [Fact]
        public void A_status_key_is_answered_before_a_travel_key()
        {
            ThePlaceIsKnown();
            OnTheCampaignMap();

            Assert.Equal(Lines((Gold, CutsIn), (Poros, CutsIn)), InOneFrame(() => Down(Key.F2, Key.CloseBraces)));
        }

        /// <summary>
        /// 9, 10. The key of the camera comes up as a bracket goes down. The line about the ground answers
        /// the first of the two, and it is left out behind an answer about a place.
        /// </summary>
        [Fact]
        public void A_place_that_is_chosen_as_the_camera_stops_leaves_the_ground_unsaid()
        {
            ThePlaceIsKnown();
            OnTheCampaignMap();
            TheCameraIsMoved();

            Assert.Equal(Lines((Poros, CutsIn)), InOneFrame(() =>
            {
                _input.LetGo(Key.W);
                Down(Key.CloseBraces);
            }));
        }

        /// <summary>
        /// 10, 12 and 11, 12. The key of the camera comes up. The ground is the answer to that, and what
        /// the key had cut off waits behind it, in the same frame.
        /// </summary>
        [Fact]
        public void The_ground_is_said_before_what_the_key_of_the_camera_cut_off()
        {
            OnTheCampaignMap();
            _camera.Camera = new MapCameraPoint(0f, 30f, isLockedToParty: false);
            AnObjectiveComesUnderAHeldKey(Key.W);

            Assert.Equal(Lines((TheGround, CutsIn), (TheObjective, Waits)), InOneFrame(() =>
            {
                _input.LetGo(Key.W);
                Down();
            }));
        }

        // ---- what comes by itself ----

        /// <summary>12, 13. An enemy comes into sight as the key comes up that had cut a line off.</summary>
        [Fact]
        public void What_a_key_cut_off_is_said_again_before_who_comes_into_sight()
        {
            OnTheCampaignMap();
            AnObjectiveComesUnderAHeldKey(Key.H);

            Assert.Equal(Lines((TheObjective, Waits), (LootersInSight, Waits)), InOneFrame(() =>
            {
                _input.LetGo(Key.H);
                Down();
                ComesIntoSight("looters", "Looters", PartyType.Enemy);
            }));
        }

        /// <summary>13, 14. An enemy comes into sight as the camp gets ready: the enemy's line cuts in, and the camp's waits behind it.</summary>
        [Fact]
        public void Who_comes_into_sight_is_said_before_what_is_ready_in_a_siege()
        {
            OnTheCampaignMap();
            TheCampIsBeingBuilt();

            Assert.Equal(Lines((LootersInSight, CutsIn), (CampReady, Waits)), InOneFrame(length: SiegeWatch.LookEverySeconds, happens: () =>
            {
                _siege.CampIsAt(1f);
                ComesIntoSight("looters", "Looters", PartyType.Enemy);
            }));
        }

        /// <summary>14, 16. The camp gets ready as the sound check's key goes down for the first time.</summary>
        [Fact]
        public void What_is_ready_in_a_siege_is_said_before_the_sound_check()
        {
            OnTheCampaignMap();
            TheCampIsBeingBuilt();

            Assert.Equal(Lines((CampReady, Waits), (SoundCheckReady, Waits)), InOneFrame(length: SiegeWatch.LookEverySeconds, happens: () =>
            {
                _siege.CampIsAt(1f);
                Down(Key.F11);
            }));
        }

        // ---- the sound check and the quiz ----

        /// <summary>15, 16. The key goes down as the words behind the two ticks are due: the ticks begin anew, and those words are not said.</summary>
        [Fact]
        public void The_sound_checks_key_is_read_before_its_words_are_due()
        {
            Root.BeforeInitialScreen();
            TheSoundChecksWordsAreDue();
            int played = _device.Played.Count;

            Assert.Empty(InOneFrame(() => Down(Key.F11)));
            Assert.Equal(played + 1, _device.Played.Count);
        }

        /// <summary>
        /// 15, 17. The key goes down in the frame in which the output is asked for at the main menu, for a
        /// cue that is on. The key comes first, so the output opens with the sound check's words. The other
        /// way round it would open for the cue without a word, and the key would have no answer.
        /// </summary>
        [Fact]
        public void The_sound_checks_key_is_read_before_the_output_is_asked_for_at_the_main_menu()
        {
            _file.Set(ModSettings.SoundOutputAtMainMenuKey, "true");
            _file.Set(ModSettings.PathBeaconKey, "true");
            Root.BeforeInitialScreen();
            _location.IsAtMainMenu = true;

            Assert.Equal(Lines((SoundCheckReady, Waits)), InOneFrame(() => Down(Key.F11)));
            Assert.Equal(1, _device.OpenCalls);
        }

        /// <summary>16, 19. The quiz's key goes down as the words behind the two ticks are due, and its answer cuts them off.</summary>
        [Fact]
        public void The_sound_checks_words_are_said_before_the_answer_to_the_quizs_key()
        {
            Root.BeforeInitialScreen();
            TheSoundChecksWordsAreDue();

            Assert.Equal(
                Lines(("Left, then right.", Waits), ("The hearing quiz opens at the main menu.", CutsIn)),
                InOneFrame(() => DownWith(Key.F11, Key.LeftControl, Key.LeftShift)));
        }

        /// <summary>18, 19. A key is pressed in a check start: it finds the quiz open, and closes it.</summary>
        [Fact]
        public void The_quiz_of_a_check_start_opens_before_its_key_is_read()
        {
            _variables[ModRoot.SoundCheckAtStartVariable] = "1";
            _variables[ModRoot.QuizAtStartVariable] = "1";
            ArriveAtTheMainMenu();
            NextFrame();

            Assert.Equal(
                Lines(("Main menu", Waits), (TheQuizOpens, Waits), ("Hearing quiz closed.", CutsIn)),
                InOneFrame(() =>
                {
                    TheMainMenuComesUp();
                    DownWith(Key.F11, Key.LeftControl, Key.LeftShift);
                }));
        }

        /// <summary>19, 20. Escape goes down on the quiz as a direction's name is due: that name is not said.</summary>
        [Fact]
        public void Escape_closes_the_quiz_before_a_word_that_is_due()
        {
            TheQuizsWordIsDue();

            Assert.Equal(Lines(("Hearing quiz closed.", CutsIn)), InOneFrame(() => Down(Key.Escape)));
        }

        /// <summary>20, 23. The options' key goes down as a direction's name is due, and its answer cuts that off.</summary>
        [Fact]
        public void A_word_of_the_quiz_is_said_before_the_answer_to_the_options_key()
        {
            TheQuizsWordIsDue();

            Assert.Equal(
                Lines(("Right.", Waits), ("Close the hearing quiz first.", CutsIn)),
                InOneFrame(() => DownWith(Key.F11, Key.LeftControl)));
        }

        // ---- the options ----

        /// <summary>22, 23. A key is pressed in a check start: the options are open when it is read, and a key that was down before they were does nothing to them.</summary>
        [Fact]
        public void The_options_of_a_check_start_open_before_their_key_is_read()
        {
            _variables[ModRoot.OptionsAtStartVariable] = "1";
            ArriveAtTheMainMenu();

            Assert.Equal(Lines(("Main menu", Waits), (TheOptionsOpen, Waits)), InOneFrame(() =>
            {
                TheMainMenuComesUp();
                DownWith(Key.F11, Key.LeftControl);
            }));
            Assert.True(_modalHost.IsHeld);
            Assert.Contains(Logged(LogLevel.Info), line => line.StartsWith("Options check: open; ", StringComparison.Ordinal));
        }

        /// <summary>
        /// 23, 24. Escape comes up as a screen of the game's comes over the options. They close by the key,
        /// and what they say cuts that screen's name off. By themselves they would let it be heard first.
        /// </summary>
        [Fact]
        public void Escape_closes_the_options_before_they_notice_what_came_over_them()
        {
            EscapeIsDownOnTheOptions();

            Assert.Equal(Lines(("Pause menu", Waits), ("Options closed.", CutsIn)), InOneFrame(() =>
            {
                AnotherComesUpOverIt(new ScreenDescriptor("Pause menu"));
                Down();
            }));
        }

        /// <summary>
        /// 24, 25. A question of the game's comes over the options in the frame in which their check is to
        /// close them. The log says that they had closed by themselves.
        /// </summary>
        [Fact]
        public void The_options_notice_what_came_over_them_before_their_check_ends()
        {
            _variables[ModRoot.OptionsAtStartVariable] = "1";
            ArriveAtTheMainMenu();
            TheMainMenuComesUp();
            NextFrame();
            Assert.True(_modalHost.IsHeld);
            NextFrame();

            Assert.Equal(
                Lines(("Question", Waits), ("Options closed.", Waits)),
                InOneFrame(() => AnotherComesUpOverIt(new ScreenDescriptor("Question"))));
            Assert.Contains(
                Logged(LogLevel.Info), line => line.StartsWith("Options check: it had closed by itself, NOT as expected", StringComparison.Ordinal));
        }

        // ---- the mod's screens on the map ----

        /// <summary>
        /// 24, 26. The options lose the keyboard for good and close as Slash goes down on the map: no
        /// screen of the mod's own is in the way of the notices then.
        /// </summary>
        [Fact]
        public void The_options_that_lose_the_keyboard_close_before_Slash_is_read()
        {
            _onTheMap.Add("WarMapNotification", "Declaration of War", "War was declared.");
            _location.IsOnCampaignMap = true;
            Root.BeforeInitialScreen();
            PressTheOptionsKey();
            _input.ReleaseAll();
            NextFrame();

            // Lost once: the notices, which open behind them, keep theirs.
            _modalHost.Lose = true;
            _speech.WhileSpeaking = () => _modalHost.Lose = false;

            Assert.Equal(Lines(("Options closed.", CutsIn), (TheNoticesOpen, Waits)), InOneFrame(() => Down(Key.Slash)));
        }

        /// <summary>26, the keys of a screen and the screen: as 23, 24.</summary>
        [Fact]
        public void Escape_closes_the_notices_before_they_notice_what_came_over_them()
        {
            OpenTheNotices();
            Down(Key.Escape);
            NextFrame();

            Assert.Equal(Lines(("Pause menu", Waits), ("Notices closed.", CutsIn)), InOneFrame(() =>
            {
                AnotherComesUpOverIt(new ScreenDescriptor("Pause menu"));
                Down();
            }));
        }

        /// <summary>
        /// 26, the short list of an army and the two lists that it opens. The notices hear in the frame
        /// they open in that they are open, so an Escape right behind it closes them as it comes up.
        /// </summary>
        [Fact]
        public void A_list_that_the_short_list_opened_takes_a_key_in_the_very_next_frame()
        {
            _army.OnTheMap = new FakeArmyOverlay();
            OpenTheNotices();
            Tap(Key.Down);
            Tap(Key.Space);
            Assert.True(_modalHost.IsHeld);

            Assert.Empty(InOneFrame(() => Down(Key.Escape)));
            Assert.Equal(Lines(("Notices closed.", CutsIn)), InOneFrame(() => Down()));
        }

        // ---- the console and the end of the frame ----

        /// <summary>26, 27. Escape comes up on the notices together with the console's key: they are gone when it is answered, so the console opens.</summary>
        [Fact]
        public void The_notices_close_before_the_consoles_key_is_answered()
        {
            BeforeTheConsolesKey();
            OpenTheNotices();
            Down(Key.Escape);
            _engineConsole.Frame(Key.LeftAlt, Key.Tilde);
            NextFrame();

            Assert.Equal(Lines(("Notices closed.", CutsIn), (TheConsoleOpens, Waits)), InOneFrame(() =>
            {
                Down();
                _engineConsole.Frame();
            }));
        }

        /// <summary>
        /// 27, 28. An arrow goes down in the frame in which the watch is sure of the console's key: the
        /// console closes, and the arrow says nothing of it. The engine's own window was open as well,
        /// so this press shuts it, and the keys that show it are in sight.
        /// </summary>
        [Fact]
        public void The_key_that_closes_the_console_comes_before_the_consoles_own_keys()
        {
            BeforeTheConsolesKey();
            PressTheConsolesKey();
            Assert.NotNull(_console.Window);

            _engineConsole.IsOpen = true;
            _engineConsole.Frame(Key.LeftAlt, Key.Tilde);
            NextFrame();
            _engineConsole.Frame(Key.A);
            _input.Hold(Key.A);
            Frames(EngineConsoleWatch.FramesToBeSure - 1);
            Assert.NotNull(_console.Window);

            Assert.Equal(Lines((ConsoleWords.Closed, CutsIn)), InOneFrame(() => Down(Key.Up)));
        }

        /// <summary>28, 30. A key is pressed in a check start: the arrow brings the last command back, and then the check's last step closes the console.</summary>
        [Fact]
        public void The_consoles_keys_are_answered_before_its_check_closes_it()
        {
            _variables[ModRoot.ConsoleAtStartVariable] = "1";
            BeforeTheConsolesKey();
            TheMainMenuComesUp();
            Frames(8);
            Assert.Equal(2, _console.Ran.Count);

            Assert.Equal(
                Lines((ConsoleCheck.UnknownCommand, CutsIn), (ConsoleWords.Closed, CutsIn)),
                InOneFrame(() => Down(Key.Up)));
        }

        /// <summary>30, 31 and 31, 32. What the console's check does is timed with the keys, and the tour is not. The check begins in the frame it is asked for in.</summary>
        [Fact]
        public void The_clock_stops_between_the_consoles_check_and_the_tour()
        {
            _variables[ModRoot.ConsoleAtStartVariable] = "1";
            BeforeTheConsolesKey();
            Root.StartTour(new FailingTourGame(() => _timing.Calls.Add("the tour")));
            _screens.TopScreenName = "InitialScreen";
            _timing.Calls.Clear();
            _speech.WhileSpeaking = () => _timing.Calls.Add("a line");

            Assert.Equal(Lines(("Main menu", Waits), (TheConsoleOpens, Waits)), InOneFrame(TheMainMenuComesUp));
            Assert.Equal(new[] { "a line", "start", "a line", "on InitialScreen", "the tour" }, _timing.Calls);
        }
    }
}

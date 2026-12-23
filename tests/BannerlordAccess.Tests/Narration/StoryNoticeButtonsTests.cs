using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A story notice with buttons (round 159): the game asks on one before a lord is executed, and
    /// three more have one button. The declaration is the real one, the keys go through the real
    /// table, and the notice and its picture do what the game's do.
    /// </summary>
    public class StoryNoticeButtonsTests : ScreenBuilderTests
    {
        private const string Notice = "TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM";
        private const string TheQuestion =
            "Notice. Do you want to execute dey Tervagne? Hurts your reputation. Starts a blood feud. Severe relation loss with the dey Tihr. "
            + "Moderate relation loss with the dey Tihr's allies. Down goes to Forget It, then to Execute Him. "
            + "Enter or Space presses the one you are on. Escape is Forget It.";
        private const string ForgetIt = "Forget It, 1 of 2";
        private const string ExecuteHim = "Execute Him, You will not be able to undo this action. 2 of 2";
        private const string NoneChosen = "No button chosen yet. Down goes to Forget It, then to Execute Him.";
        private const string BothAreWaiting = "A story notice is up. Down goes to Forget It, then to Execute Him.";
        private const string Executed = "On Summer 5, 1084, dey Tervagne was executed. Press Enter to continue.";

        private readonly FakeSceneNotification _notice = new FakeSceneNotification();
        private readonly FakeSceneWidget _picture;
        private readonly FakeInputSource _keyboard = new FakeInputSource();
        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly NarrationCoordinator _screens;
        private readonly NavigationHotkeys _table;
        private int _clicks;

        /// <summary>The screen behind the notice, with a row.</summary>
        private sealed class PartyScreen
        {
            public int Pressed { get; set; }
        }

        /// <summary>A panel beside that screen.</summary>
        private sealed class SidePanel
        {
        }

        /// <summary>A screen that comes up with an answer.</summary>
        private sealed class NextScreen
        {
        }

        public StoryNoticeButtonsTests()
        {
            _picture = new FakeSceneWidget(_notice);
            var catalog = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(catalog);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeSceneNotification).FullName!, catalog.Find(Notice)!);
            registry.Register(typeof(PartyScreen).FullName!, new ScreenDescriptor("Party")
            {
                CustomListSource = (screen, _) => new ListSource(
                    () => 1, _ => "dey Tervagne", _ => false, _ => false, _ => ((PartyScreen)screen).Pressed++),
                ScreenSummary = (_, _) => "20 of 45 troops",
            });
            registry.Register(typeof(SidePanel).FullName!, new ScreenDescriptor("Panel")
            {
                SidePanelOf = "Party",
                CustomListSource = (_, _) => new ListSource(() => 1, _ => "A row", _ => false, _ => false, _ => { }),
            });
            registry.Register(typeof(NextScreen).FullName!, new ScreenDescriptor("Loot")
            {
                CustomListSource = (_, _) => new ListSource(() => 1, _ => "A sword", _ => false, _ => false, _ => { }),
            });
            _screens = new NarrationCoordinator(_reader, registry, Log, playActivationSound: () => _clicks++);
            _table = KeyTables.Navigation(_screens, _keyboard);
            _notice.Tell = property => _screens.OnViewModelPropertyChanged(_notice, property);
        }

        // ---- the game's notices ----

        /// <summary>The question before the player executes a lord (HeroExecutionSceneNotificationData.CreateForPlayerExecutingHero).</summary>
        private static FakeSceneNotification.Words BeforeAnExecution(string lord = "dey Tervagne") => new FakeSceneNotification.Words
        {
            Title = $"Do you want to execute {lord}?",
            Description = "- Hurts your reputation\n- Starts a blood feud\n- Severe relation loss with the dey Tihr\n"
                + "- Moderate relation loss with the dey Tihr's allies",
            Negative = "Forget It",
            Affirmative = "Execute Him",
            AffirmativeNote = "You will not be able to undo this action.",
            AffirmativeTitle = $"On Summer 5, 1084, {lord} was executed.",
            Tooltip = "Relation Changes:\ndey Tihr: -20\nAnd 2 more...\nHold Left Alt for more info.",
            LongTooltip = "Relation Changes:\ndey Tihr: -20\ndey Meroc: -10\ndey Fortes: -10",
        };

        /// <summary>One of the family quest's executions (HeroExecutionSceneNotificationData.CreateForInformingPlayer).</summary>
        private static FakeSceneNotification.Words TheFamilyQuests() => new FakeSceneNotification.Words
        {
            Title = "Radagos's execution by order of Thyreans",
            Affirmative = "Proceed",
            AffirmativeTitle = "On Summer 5, 1084, Radagos was executed.",
        };

        /// <summary>The third piece of the banner (FindingThirdBannerPieceSceneNotificationItem).</summary>
        private static FakeSceneNotification.Words TheThirdPiece() => new FakeSceneNotification.Words
        {
            Title = "On Summer 5, 1084, you found the last piece.",
            Affirmative = "Assemble",
            AffirmativeNote = "Assemble the dragon banner!",
            AffirmativeTitle = "The Dragon Banner stands tall once again.",
        };

        private static FakeSceneNotification.Words WithoutButtons() => new FakeSceneNotification.Words { Title = "Vostrum has fallen." };

        // ---- the game's frames, and what is said in them ----

        private void Frame(params Key[] pressed)
        {
            _keyboard.Press(pressed);
            _table.Tick(1f / 60f);
        }

        private string[] Said(Action action)
        {
            int before = _reader.Announced.Count;
            action();
            return _reader.Announced.Skip(before).Select(line => line.Text).ToArray();
        }

        /// <summary>Everything said at a key that goes down in one frame, with others held, and comes up in the next.</summary>
        private string[] Tap(Key key, params Key[] held) => Said(() =>
        {
            _keyboard.Hold(held);
            Frame(key);
            Frame();
            _keyboard.ReleaseAll();
        });

        /// <summary>The game's one screen for its notices, made as it starts, with nothing on it.</summary>
        private void TheGameStarts() =>
            Assert.Empty(Said(() => _screens.OnMovieLoaded("SceneNotification", _notice, buttons: _picture)));

        private void ThePartyScreenOpens() => _screens.OnMovieLoaded("PartyScreen", new PartyScreen());

        /// <summary>The game starts, and later such a notice comes up. What is said of it.</summary>
        private string[] ComesUp(FakeSceneNotification.Words words)
        {
            TheGameStarts();
            return Said(() => _notice.ComesUp(words));
        }

        // ---- the question ----

        [Fact]
        public void A_question_is_read_with_what_it_costs_its_buttons_and_their_keys()
        {
            Assert.Equal(new[] { TheQuestion }, ComesUp(BeforeAnExecution()));
        }

        /// <summary>Of a clan that has a blood feud with the player already, and of a lord without a clan.</summary>
        [Theory]
        [InlineData("Hurts your reputation", "Notice. Do you want to execute dey Tervagne? Hurts your reputation. Down goes to")]
        [InlineData("", "Notice. Do you want to execute dey Tervagne? Down goes to")]
        public void A_question_is_read_as_long_as_it_is(string description, string beginning)
        {
            FakeSceneNotification.Words words = BeforeAnExecution();
            words.Description = description;

            Assert.StartsWith(beginning, Assert.Single(ComesUp(words)));
        }

        [Fact]
        public void Down_and_Up_go_to_the_buttons_and_above_them_to_the_question()
        {
            ComesUp(BeforeAnExecution());

            Assert.Equal(new[] { ForgetIt }, Tap(Key.Down));
            Assert.Equal(new[] { ExecuteHim }, Tap(Key.Down));
            Assert.Equal(new[] { ExecuteHim }, Tap(Key.Down));
            Assert.Equal(new[] { ForgetIt }, Tap(Key.Up));
            Assert.Equal(new[] { TheQuestion }, Tap(Key.Up));
            Assert.Equal(new[] { TheQuestion }, Tap(Key.Up));
            Assert.Equal(new[] { ExecuteHim }, Tap(Key.End));
            Assert.Equal(new[] { TheQuestion }, Tap(Key.Home));
            Assert.Equal(new[] { ForgetIt }, Tap(Key.Down));
            Assert.Empty(_picture.Pressed);
        }

        /// <summary>What a key of the player's brings cuts off what is being said, and the question itself waits its turn.</summary>
        [Fact]
        public void The_question_waits_its_turn_and_the_answers_to_a_key_cut_in()
        {
            AnnouncementPriority Last(Action act)
            {
                Assert.Single(Said(act));
                return _reader.Announced.Last().Priority;
            }

            TheGameStarts();
            Assert.Equal(AnnouncementPriority.Normal, Last(() => _notice.ComesUp(BeforeAnExecution())));
            Assert.Equal(AnnouncementPriority.Interrupt, Last(() => Tap(Key.Enter)));
            Assert.Equal(AnnouncementPriority.Interrupt, Last(() => Tap(Key.G)));
            Assert.Equal(AnnouncementPriority.Interrupt, Last(() => Tap(Key.End)));
            Assert.Equal(AnnouncementPriority.Interrupt, Last(() => Tap(Key.Period)));
            Assert.Equal(AnnouncementPriority.Interrupt, Last(() => Tap(Key.Enter)));
        }

        /// <summary>
        /// The right button leaves the notice up. What the game says while it is pressed is heard
        /// first, and what the notice says by then waits behind it (round 162).
        /// </summary>
        [Fact]
        public void What_the_game_says_of_a_button_is_heard_before_the_notices_new_words()
        {
            const string GamesLine = "Your relation is decreased by 20 to -20 with dey Tihr.";
            ComesUp(BeforeAnExecution());
            Tap(Key.End);
            _notice.WhenAffirmed = () => _screens.SayMessage(GamesLine);
            int before = _reader.Announced.Count;

            Tap(Key.Enter);

            Assert.Equal(
                new[] { (GamesLine, AnnouncementPriority.Normal), (Executed, AnnouncementPriority.High) },
                _reader.Announced.Skip(before));
        }

        /// <summary>The owner's choice: an Enter out of habit executes nobody.</summary>
        [Theory]
        [InlineData(Key.Enter)]
        [InlineData(Key.NumpadEnter)]
        [InlineData(Key.Space)]
        public void Before_a_button_is_chosen_Enter_and_Space_press_none_and_say_so(Key key)
        {
            ComesUp(BeforeAnExecution());

            Assert.Equal(new[] { NoneChosen }, Tap(key));
            Tap(Key.Down);
            Tap(Key.Up); // back on the question itself
            Assert.Equal(new[] { NoneChosen }, Tap(key));

            Assert.Empty(_notice.Did);
            Assert.True(_notice.IsShown);
            Assert.Equal(0, _clicks);
        }

        [Theory]
        [InlineData(Key.Enter)]
        [InlineData(Key.NumpadEnter)]
        [InlineData(Key.Space)]
        public void On_Execute_Him_the_key_presses_it_and_Enter_then_closes_the_notice(Key key)
        {
            ThePartyScreenOpens();
            ComesUp(BeforeAnExecution());
            Tap(Key.End);

            Assert.Equal(new[] { Executed }, Tap(key));
            Assert.Equal(new[] { "AffirmativeButton" }, _picture.Pressed);
            Assert.Equal(new[] { "affirmed" }, _notice.Did);
            Assert.True(_notice.IsShown);
            Assert.Equal(1, _clicks);

            Assert.Equal(new[] { "Party" }, Tap(Key.Enter));
            Assert.Equal(new[] { "affirmed", "closed, and the deed is done" }, _notice.Did);
            Assert.False(_screens.IsModalOverlayShowing);
        }

        [Theory]
        [InlineData(Key.Enter)]
        [InlineData(Key.Space)]
        [InlineData(Key.Escape)]
        public void On_Forget_It_the_key_presses_it_and_the_screen_behind_is_back(Key key)
        {
            ThePartyScreenOpens();
            ComesUp(BeforeAnExecution());
            Tap(Key.Down);

            Assert.Equal(new[] { "Party" }, Tap(key));

            Assert.Equal(new[] { "CancelButton" }, _picture.Pressed);
            Assert.Equal(new[] { "forgotten" }, _notice.Did);
            Assert.Equal(1, _clicks);
            Assert.False(_screens.IsModalOverlayShowing);
        }

        /// <summary>Escape is always the button that calls it off, also from the other one.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void Escape_is_Forget_It_wherever_the_cursor_is(int timesDown)
        {
            ComesUp(BeforeAnExecution());
            for (int time = 0; time < timesDown; time++)
            {
                Tap(Key.Down);
            }

            Assert.Empty(Tap(Key.Escape)); // over the open map there is no screen to name

            Assert.Equal(new[] { "forgotten" }, _notice.Did);
        }

        /// <summary>What Forget It leads to can bring up a screen of its own, which says its own name: the one behind is not said over it.</summary>
        [Fact]
        public void Where_Forget_It_brings_up_a_screen_the_one_behind_is_not_named()
        {
            ThePartyScreenOpens();
            ComesUp(BeforeAnExecution());
            _notice.WhenForgotten = () => _screens.OnMovieLoaded("LootScreen", new NextScreen());

            Assert.Equal(new[] { "Loot" }, Tap(Key.Escape));
        }

        /// <summary>The arrows are where they were, in the panel beside the screen, and that is what is named.</summary>
        [Fact]
        public void Where_the_player_was_in_a_panel_the_panel_is_named()
        {
            ThePartyScreenOpens();
            _screens.OnMovieLoaded("the panel", new SidePanel());
            Tap(Key.Slash);
            ComesUp(BeforeAnExecution());

            Assert.Equal(new[] { "Panel" }, Tap(Key.Escape));
            Assert.Equal(new[] { "A row, 1 of 1" }, Tap(Key.Down));
        }

        /// <summary>A mission over the screen has the keyboard: the screen beneath it is not where the player is.</summary>
        [Fact]
        public void A_screen_that_is_covered_is_not_named()
        {
            _screens.OnMovieLoaded("PartyScreen", new PartyScreen(), isNavigationAvailable: () => false);
            ComesUp(BeforeAnExecution());

            Assert.Empty(Tap(Key.Escape));
            Assert.Equal(new[] { "forgotten" }, _notice.Did);
        }

        // ---- a key acts as it comes up ----

        /// <summary>
        /// The game's screens behind read Enter, Space and Escape as they come up, the conversation
        /// its continue and the party screen its way out. A press that closed the notice as the key
        /// went down would be followed by theirs.
        /// </summary>
        [Theory]
        [InlineData(Key.Enter)]
        [InlineData(Key.Space)]
        [InlineData(Key.Escape)]
        public void The_button_is_pressed_as_the_key_comes_up(Key key)
        {
            ComesUp(BeforeAnExecution());
            Tap(Key.Down);
            _keyboard.Hold(key);

            Assert.Empty(Said(() => Frame(key)));
            Assert.Empty(Said(() => Frame()));
            Assert.Empty(_picture.Pressed);

            _keyboard.LetGo(key);
            Frame();
            Assert.Equal(new[] { "CancelButton" }, _picture.Pressed);
        }

        /// <summary>A key that went down on the screen behind, such as the U or the Enter that brought the question, presses nothing on it.</summary>
        [Theory]
        [InlineData(Key.Enter)]
        [InlineData(Key.Space)]
        [InlineData(Key.Escape)]
        public void A_key_that_went_down_before_the_notice_came_presses_nothing_on_it(Key key)
        {
            TheGameStarts();
            _keyboard.Hold(key);
            Frame(key);
            _notice.ComesUp(BeforeAnExecution());

            _keyboard.LetGo(key);

            Assert.Empty(Said(() => Frame()));
            Assert.Empty(_picture.Pressed);
            Assert.True(_notice.IsShown);
        }

        /// <summary>A press belongs to the notice it went down on: the game can close it and bring the next one before the key comes up.</summary>
        [Theory]
        [InlineData(Key.Enter)]
        [InlineData(Key.Space)]
        [InlineData(Key.Escape)]
        public void A_key_that_went_down_on_one_notice_presses_nothing_on_the_next(Key key)
        {
            ComesUp(BeforeAnExecution());
            Tap(Key.Down);
            _keyboard.Hold(key);
            Frame(key);
            _notice.ExecuteNegativeProcess(); // the mouse
            _notice.ComesUp(BeforeAnExecution("Derthert"));

            _keyboard.LetGo(key);

            Assert.Empty(Said(() => Frame()));
            Assert.Empty(_picture.Pressed);
            Assert.True(_notice.IsShown);
        }

        /// <summary>The same where the first one had no button, and Enter was to close it.</summary>
        [Fact]
        public void An_Enter_that_went_down_on_a_notice_without_buttons_does_not_close_the_next()
        {
            ComesUp(WithoutButtons());
            _keyboard.Hold(Key.Enter);
            Frame(Key.Enter);
            _notice.ExecuteClose(); // the mouse
            _notice.ComesUp(BeforeAnExecution());

            _keyboard.LetGo(Key.Enter);

            Assert.Empty(Said(() => Frame()));
            Assert.True(_notice.IsShown);
        }

        /// <summary>The key is for the button it went down on, wherever the cursor went by then.</summary>
        [Theory]
        [InlineData(Key.Enter)]
        [InlineData(Key.Space)]
        public void The_key_presses_the_button_it_went_down_on(Key key)
        {
            ComesUp(BeforeAnExecution());
            Tap(Key.Down);
            _keyboard.Hold(key);
            Frame(key);
            Frame(Key.Down);

            _keyboard.LetGo(key);
            Frame();

            Assert.Equal(new[] { "CancelButton" }, _picture.Pressed);
        }

        /// <summary>What a key went down on is used once: a release whose press the mod did not see, as where the key went down in another window, does nothing.</summary>
        [Fact]
        public void A_release_whose_press_was_not_seen_does_nothing()
        {
            ComesUp(BeforeAnExecution());
            Assert.Equal(new[] { NoneChosen }, Tap(Key.Space));

            _keyboard.LetGo(Key.Space);

            Assert.Empty(Said(() => Frame()));
        }

        // ---- Period ----

        /// <summary>The mouse shows more over Execute Him, and all of it with a key held (SceneNotificationVM.SetAffirmativeHintProperties): Period reads all.</summary>
        [Fact]
        public void Period_reads_the_whole_tooltip_of_the_button()
        {
            ComesUp(BeforeAnExecution());

            Assert.Equal(new[] { BothAreWaiting }, Tap(Key.Period));
            Tap(Key.Down);
            Assert.Equal(new[] { "No details." }, Tap(Key.Period));
            Tap(Key.Down);
            Assert.Equal(new[] { "Relation Changes: dey Tihr: -20. dey Meroc: -10. dey Fortes: -10" }, Tap(Key.Period));
        }

        /// <summary>The game makes the tooltip without a line where there is a blood feud already.</summary>
        [Fact]
        public void Period_on_a_button_whose_tooltip_is_empty_says_that_there_are_no_details()
        {
            FakeSceneNotification.Words words = BeforeAnExecution();
            words.Tooltip = words.LongTooltip = null;
            ComesUp(words);
            Tap(Key.End);

            Assert.Equal(new[] { "No details." }, Tap(Key.Period));
        }

        /// <summary>A button that the game gave no text is a row all the same.</summary>
        [Fact]
        public void A_button_without_a_text_is_not_passed_over()
        {
            FakeSceneNotification.Words words = BeforeAnExecution();
            words.Negative = string.Empty;
            ComesUp(words);

            Assert.Equal(new[] { "Unnamed item, 1 of 2" }, Tap(Key.Down));
            Tap(Key.Enter);
            Assert.Equal(new[] { "forgotten" }, _notice.Did);
        }

        // ---- a notice with one button ----

        [Fact]
        public void A_notice_with_one_button_says_that_Enter_presses_it()
        {
            Assert.Equal(new[] { "Notice. Radagos's execution by order of Thyreans. Enter presses Proceed." }, ComesUp(TheFamilyQuests()));
        }

        [Fact]
        public void What_stands_under_the_one_button_is_read_with_the_notice()
        {
            Assert.Equal(
                new[] { "Notice. On Summer 5, 1084, you found the last piece. Assemble the dragon banner! Enter presses Assemble." },
                ComesUp(TheThirdPiece()));
        }

        /// <summary>Until this round Enter only closed such a notice, and what the button means did not happen.</summary>
        [Fact]
        public void Enter_presses_the_one_button_and_the_next_Enter_closes_the_notice()
        {
            ComesUp(TheFamilyQuests());

            Assert.Equal(new[] { "On Summer 5, 1084, Radagos was executed. Press Enter to continue." }, Tap(Key.Enter));
            Assert.Equal(new[] { "affirmed" }, _notice.Did);

            Assert.Empty(Tap(Key.Enter));
            Assert.Equal(new[] { "affirmed", "closed, and the deed is done" }, _notice.Did);
        }

        /// <summary>Space is the map's time key, and a press out of habit must press nothing unheard: it presses the button only on its row. Escape has no button here.</summary>
        [Fact]
        public void Space_presses_the_one_button_only_on_its_row_and_Escape_does_nothing()
        {
            ComesUp(TheFamilyQuests());

            Assert.Equal(new[] { "A story notice is up. Enter presses Proceed." }, Tap(Key.Space));
            Assert.Empty(Tap(Key.Escape));
            Assert.Empty(_notice.Did);

            Assert.Equal(new[] { "Proceed, 1 of 1" }, Tap(Key.Down));
            Assert.Equal(new[] { "On Summer 5, 1084, Radagos was executed. Press Enter to continue." }, Tap(Key.Space));
        }

        /// <summary>A notice that takes on no new title keeps the one it has.</summary>
        [Fact]
        public void Where_the_title_stays_it_is_said_again_with_the_key_to_go_on()
        {
            FakeSceneNotification.Words words = TheThirdPiece();
            words.AffirmativeTitle = string.Empty;
            ComesUp(words);

            Assert.Equal(new[] { "On Summer 5, 1084, you found the last piece. Press Enter to continue." }, Tap(Key.Enter));
        }

        // ---- the other keys ----

        [Fact]
        public void Every_other_key_says_what_the_notice_waits_for()
        {
            ComesUp(BeforeAnExecution());
            foreach (Key key in new[] { Key.G, Key.M, Key.Left, Key.Right, Key.Tab, Key.D1, Key.H, Key.U, Key.Slash })
            {
                Assert.Equal(new[] { BothAreWaiting }, Tap(key));
            }

            Tap(Key.End);
            Tap(Key.Enter);
            foreach (Key key in new[] { Key.G, Key.Space, Key.Down, Key.Up, Key.Home, Key.End, Key.Period })
            {
                Assert.Equal(new[] { "A story notice is up. Enter closes it." }, Tap(key));
            }

            Assert.Empty(Tap(Key.Escape));
            Assert.True(_notice.IsShown);
        }

        [Fact]
        public void The_screen_behind_is_pressed_by_none_of_them_and_its_numbers_can_be_read()
        {
            var party = new PartyScreen();
            _screens.OnMovieLoaded("PartyScreen", party);
            Tap(Key.Down);
            ComesUp(BeforeAnExecution());

            Assert.Equal(new[] { "20 of 45 troops" }, Tap(Key.F1));
            Tap(Key.Space);
            Tap(Key.Enter);
            Tap(Key.Escape);
            Assert.Equal(0, party.Pressed);

            Tap(Key.Space);
            Assert.Equal(1, party.Pressed);
        }

        /// <summary>Ctrl plus O reads the notice again, as it is by then.</summary>
        [Fact]
        public void The_notice_is_read_again_as_it_stands()
        {
            ComesUp(BeforeAnExecution());
            Assert.Equal(new[] { TheQuestion }, Tap(Key.O, Key.LeftControl));

            Tap(Key.End);
            Tap(Key.Enter);
            Assert.Equal(new[] { Executed }, Tap(Key.O, Key.LeftControl));

            Tap(Key.Enter);
            Assert.Equal(new[] { "No objectives." }, Tap(Key.O, Key.LeftControl));
        }

        /// <summary>A key that is held cuts off what comes meanwhile. The question is said once more when it is up.</summary>
        [Fact]
        public void A_question_that_a_held_key_cut_off_is_said_again()
        {
            TheGameStarts();
            _screens.SayAgainWhatAKeyCutOff(1f);
            _notice.ComesUp(BeforeAnExecution());
            _screens.SayAgainWhatAKeyCutOff(1.1f);

            Assert.Equal(new[] { TheQuestion }, Said(() => _screens.SayAgainWhatAKeyCutOff(null)));
        }

        // ---- the mouse, the game's errors, and a later version of it ----

        /// <summary>The picture alone knows of a click of the mouse, and tells nobody: the next key finds it out.</summary>
        [Fact]
        public void After_a_click_of_the_mouse_Enter_closes_the_notice()
        {
            ComesUp(BeforeAnExecution());
            _picture.Press("AffirmativeButton");

            Assert.Equal(new[] { "A story notice is up. Enter closes it." }, Tap(Key.Down));
            Tap(Key.Enter);

            Assert.Equal(new[] { "affirmed", "closed, and the deed is done" }, _notice.Did);
        }

        /// <summary>A click of the mouse while the key is down has answered the notice: the key then presses nothing more.</summary>
        [Theory]
        [InlineData(Key.Enter)]
        [InlineData(Key.Space)]
        [InlineData(Key.Escape)]
        public void Where_the_mouse_was_quicker_the_key_presses_nothing(Key key)
        {
            ComesUp(BeforeAnExecution());
            Tap(Key.Down);
            _keyboard.Hold(key);
            Frame(key);
            _picture.Press("AffirmativeButton");

            _keyboard.LetGo(key);

            Assert.Empty(Said(() => Frame()));
            Assert.Equal(new[] { "AffirmativeButton" }, _picture.Pressed);
            Assert.True(_notice.IsShown);
        }

        /// <summary>
        /// The game makes a notice's picture a frame after the notice, and a press before that
        /// breaks off in it: a close then would run neither what the button means nor what calls it
        /// off (GauntletSceneNotification, read from the game's code, v1.5.7).
        /// </summary>
        [Theory]
        [InlineData(Key.Enter)]
        [InlineData(Key.Escape)]
        public void Before_the_picture_is_there_nothing_is_pressed(Key key)
        {
            TheGameStarts();
            _notice.ComesUp(BeforeAnExecution(), withItsPicture: false);
            Tap(Key.Down);

            Assert.Equal(new[] { "The notice is not ready yet." }, Tap(key));
            Assert.Empty(_picture.Pressed);

            _notice.ItsPictureComes();
            Tap(key);
            Assert.Equal(new[] { "forgotten" }, _notice.Did);
        }

        /// <summary>Should the picture never come, the player is not stuck: the refusal comes once, and the next press goes through. The game breaks off behind the close.</summary>
        [Fact]
        public void Where_the_picture_never_comes_the_second_press_goes_through()
        {
            ThePartyScreenOpens();
            TheGameStarts();
            _notice.ComesUp(BeforeAnExecution(), withItsPicture: false);
            Assert.Equal(new[] { "The notice is not ready yet." }, Tap(Key.Escape));

            Assert.Equal(new[] { "Forget It did not work.", "Party" }, Tap(Key.Escape));

            Assert.False(_notice.IsShown);
            Assert.Empty(_notice.Did);
            Assert.Single(TakeWarnings());
        }

        /// <summary>A press that broke off in the game is said, and the way out is the one every notice has.</summary>
        [Fact]
        public void A_press_that_fails_is_said_and_Enter_then_closes_the_notice()
        {
            ThePartyScreenOpens();
            ComesUp(BeforeAnExecution());
            Tap(Key.End);
            _notice.Fails = true;

            Assert.Equal(new[] { "Execute Him did not work. Enter closes the notice." }, Tap(Key.Enter));
            Assert.Equal(0, _clicks);

            Assert.Equal(new[] { "A story notice is up. Enter closes it." }, Tap(Key.Down));
            Assert.Equal(
                new[] { "Notice. Do you want to execute dey Tervagne? You will not be able to undo this action. Press Enter to continue." },
                Tap(Key.O, Key.LeftControl));
            Assert.Equal(new[] { "Party" }, Tap(Key.Enter));
            Assert.Equal(new[] { "closed" }, _notice.Did);
            Assert.Single(TakeWarnings());
        }

        /// <summary>The close itself can break off in the game with the notice gone: the player still hears where they are.</summary>
        [Fact]
        public void Where_the_close_breaks_off_with_the_notice_gone_the_screen_behind_is_named()
        {
            ThePartyScreenOpens();
            ComesUp(BeforeAnExecution());
            Tap(Key.End);
            Tap(Key.Enter);
            _notice.Fails = true;

            Assert.Equal(new[] { "Party" }, Tap(Key.Enter));

            Assert.Equal(new[] { "affirmed" }, _notice.Did);
            Assert.Single(TakeErrors());
        }

        /// <summary>Where it breaks off with the notice still up, no screen is named over it, and the next Enter closes it.</summary>
        [Fact]
        public void Where_the_close_fails_the_notice_is_still_up_and_the_screen_behind_is_not_named()
        {
            ThePartyScreenOpens();
            ComesUp(BeforeAnExecution());
            Tap(Key.End);
            Tap(Key.Enter);
            _notice.DoesNotClose = true;

            Assert.Empty(Tap(Key.Enter));
            Assert.True(_screens.IsModalOverlayShowing);
            Assert.Single(TakeErrors());

            Assert.Equal(new[] { "Party" }, Tap(Key.Enter));
            Assert.Equal(new[] { "affirmed", "closed, and the deed is done" }, _notice.Did);
        }

        /// <summary>Where the picture has no button of that name, after an update of the game, the view model is told of the press itself, and nobody is stuck.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Where_the_buttons_are_not_found_they_are_pressed_all_the_same(bool thePictureIsThere)
        {
            _picture.KnowsNoSuchButton = true;
            Assert.Empty(Said(() => _screens.OnMovieLoaded("SceneNotification", _notice, buttons: thePictureIsThere ? _picture : null)));
            _notice.ComesUp(BeforeAnExecution());
            Tap(Key.End);

            Assert.Equal(new[] { Executed }, Tap(Key.Enter));
            Assert.Equal(new[] { "A story notice is up. Enter closes it." }, Tap(Key.Down));
            Tap(Key.Enter);

            Assert.Equal(new[] { "affirmed", "closed, and the deed is done" }, _notice.Did);
        }

        // ---- one notice after another ----

        /// <summary>The game has one view model for all of them: nothing of one is left on the next.</summary>
        [Fact]
        public void The_next_notice_starts_anew()
        {
            ComesUp(BeforeAnExecution());
            Tap(Key.End);
            Tap(Key.Enter);
            Tap(Key.Enter);

            Assert.Equal(new[] { TheQuestion.Replace("dey Tervagne", "Derthert") }, Said(() => _notice.ComesUp(BeforeAnExecution("Derthert"))));
            Assert.Equal(new[] { NoneChosen }, Tap(Key.Enter));
            Tap(Key.Escape);

            Assert.Equal(new[] { "Notice. Vostrum has fallen. Press Enter to continue." }, Said(() => _notice.ComesUp(WithoutButtons())));
            Assert.Equal(new[] { "A story notice is up. Enter closes it." }, Tap(Key.Down));
            Assert.Empty(Tap(Key.Escape));
            Assert.Empty(Tap(Key.Enter));
            Assert.Equal(new[] { "affirmed", "closed, and the deed is done", "forgotten", "closed" }, _notice.Did);
        }

        /// <summary>Only a notice that comes up or goes begins its buttons anew: where the words change on one that is up, they are read and the cursor stays.</summary>
        [Fact]
        public void Words_that_change_on_a_notice_leave_the_cursor_on_its_button()
        {
            ComesUp(BeforeAnExecution());
            Tap(Key.Down);

            Assert.Equal(
                new[] { TheQuestion.Replace("dey Tervagne", "Derthert") },
                Said(() => _notice.AsksSomethingElse("Do you want to execute Derthert?")));
            Assert.Equal(new[] { ExecuteHim }, Tap(Key.Down));
        }

        // ---- a notice without buttons ----

        /// <summary>
        /// Round 161, the owner's answer to Q107: a notice that asks nothing names the screen behind it
        /// too as it closes. Until then the player had to remember that screen.
        /// </summary>
        [Fact]
        public void A_notice_without_buttons_names_the_screen_behind_it_too()
        {
            ThePartyScreenOpens();
            Assert.Equal(new[] { "Notice. Vostrum has fallen. Press Enter to continue." }, ComesUp(WithoutButtons()));

            Assert.Equal(new[] { "Party" }, Tap(Key.Enter));

            Assert.Equal(new[] { "closed" }, _notice.Did);
        }

        /// <summary>Over the open map there is no screen to name.</summary>
        [Fact]
        public void Over_the_open_map_a_notice_without_buttons_closes_without_a_word()
        {
            ComesUp(WithoutButtons());

            Assert.Empty(Tap(Key.Enter));

            Assert.Equal(new[] { "closed" }, _notice.Did);
        }

        /// <summary>Where the close breaks off with the notice still up, nothing is said as if it were gone, and the next Enter closes it.</summary>
        [Fact]
        public void Where_a_notice_without_buttons_does_not_close_the_screen_behind_is_not_named()
        {
            ThePartyScreenOpens();
            ComesUp(WithoutButtons());
            _notice.DoesNotClose = true;

            Assert.Empty(Tap(Key.Enter));
            Assert.True(_screens.IsModalOverlayShowing);
            Assert.Single(TakeErrors());

            Assert.Equal(new[] { "Party" }, Tap(Key.Enter));
        }
    }
}

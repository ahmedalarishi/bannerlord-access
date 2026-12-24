using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A key makes the game do something, and the game says a line of its own about it (round
    /// 162): "Your relation is increased by 3 to 100 with Leonipardes." came at the support of a
    /// clan, and the row that the mod read again behind it cut it off within nine milliseconds.
    /// The game's line is heard first now, whichever of the mod's keys it was.
    /// </summary>
    public class NarrationCoordinatorAnswerTests
    {
        private const string GamesLine = "Your relation is increased by 3 to 100 with Leonipardes.";

        private sealed class FakeKingdom
        {
            public string Title { get; set; } = "Vlandia";

            public FakeQuestion Question { get; } = new FakeQuestion();
        }

        /// <summary>A popup of the screen, which a choice in it takes away.</summary>
        private sealed class FakeQuestion
        {
            public bool IsVisible { get; set; }
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeKingdom _kingdom = new FakeKingdom();
        private readonly FakeNoticeViewModel _news = new FakeNoticeViewModel { NoticeContentText = string.Empty };
        private NarrationCoordinator _coordinator = null!;

        /// <summary>What the game does and says while the mod has it do something.</summary>
        private Action _theGame = () => { };

        private void Open(PanelRow row, Action<ScreenDescriptor>? configure = null)
        {
            var descriptor = new ScreenDescriptor("Kingdom")
            {
                CustomListSource = (_, __) => PanelRow.ToSource(() => new List<PanelRow> { row }),
                AnnounceProperties = new[] { "Title" },
                ReannounceOnPropertyChange = new[] { "Title" },
                AnnounceCurrentAfterActivate = true,
            };
            configure?.Invoke(descriptor);
            _registry.Register(typeof(FakeKingdom).FullName!, descriptor);
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("News")
            {
                IsOverlay = true,
                ReannounceOnPropertyChange = new[] { "NoticeContentText" },
                OverlayComposer = (vm, _) => ((FakeNoticeViewModel)vm).NoticeContentText,
            });
            _coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            _coordinator.OnMovieLoaded("GameNotificationUI", _news);
            _coordinator.OnMovieLoaded("Kingdom", _kingdom);
            _coordinator.MoveNext();
            _screenReader.Announced.Clear();
            _screenReader.StopCalls = 0;
        }

        /// <summary>A row that a press only does something with: the mod reads it again.</summary>
        private PanelRow Support() => new PanelRow(() => "Support Leonipardes", activate: () => _theGame());

        private void TheGameSaysItInItsMessageLog() => _coordinator.SayMessage(GamesLine);

        private void TheGamePutsUpANotice() => _coordinator.SayNotice(GamesLine);

        private void TheGameShowsItAsNews()
        {
            _news.NoticeContentText = GamesLine;
            _coordinator.OnViewModelPropertyChanged(_news, "NoticeContentText");
        }

        /// <summary>
        /// The three ways the game has of saying something. A notice of the map waits as the others
        /// do, and no warning cuts it off: no other line brings it again.
        /// </summary>
        [Theory]
        [InlineData("the message log", AnnouncementPriority.Normal)]
        [InlineData("news on the screen", AnnouncementPriority.Normal)]
        [InlineData("a notice of the map", AnnouncementPriority.High)]
        public void The_games_own_line_about_a_press_is_heard_before_the_row(string way, AnnouncementPriority itsOwn)
        {
            Open(Support());
            _theGame = way == "the message log" ? TheGameSaysItInItsMessageLog
                : way == "news on the screen" ? TheGameShowsItAsNews
                : TheGamePutsUpANotice;

            _coordinator.ActivateCurrentItem();

            Assert.Equal(
                new[] { (GamesLine, itsOwn), ("Support Leonipardes, 1 of 1", AnnouncementPriority.High) },
                _screenReader.Announced);
        }

        /// <summary>The row may still be read as it is pressed: that is over before the game says anything.</summary>
        [Fact]
        public void What_was_being_read_is_cut_off_before_the_press()
        {
            Open(Support());
            int cutOffBefore = 0;
            _theGame = () => cutOffBefore = _screenReader.StopCalls;

            _coordinator.ActivateCurrentItem();

            Assert.Equal(1, cutOffBefore);
            Assert.Equal(1, _screenReader.StopCalls);
        }

        [Fact]
        public void Where_the_game_says_nothing_the_row_is_said_at_once()
        {
            Open(Support());

            _coordinator.ActivateCurrentItem();

            Assert.Equal(new[] { ("Support Leonipardes, 1 of 1", AnnouncementPriority.Interrupt) }, _screenReader.Announced);
        }

        /// <summary>News that came by itself, before the key, is cut off as ever: the player has moved on.</summary>
        [Fact]
        public void A_line_from_before_the_press_does_not_hold_the_answer_up()
        {
            Open(Support());
            TheGameSaysItInItsMessageLog();

            _coordinator.ActivateCurrentItem();

            Assert.Equal(("Support Leonipardes, 1 of 1", AnnouncementPriority.Interrupt), _screenReader.Announced.Last());
        }

        /// <summary>
        /// The mod's own words about what changed on the screen are no line of the game's. At each
        /// perk the game sets the hero of the character sheet twice, and the sheet's name would be
        /// heard twice before the perk.
        /// </summary>
        [Fact]
        public void The_screens_own_name_does_not_hold_the_answer_up()
        {
            Open(Support());
            _theGame = () => _coordinator.OnViewModelPropertyChanged(_kingdom, "Title");

            _coordinator.ActivateCurrentItem();

            Assert.Equal(
                new[] { ("Kingdom. Vlandia", AnnouncementPriority.High), ("Support Leonipardes, 1 of 1", AnnouncementPriority.Interrupt) },
                _screenReader.Announced);
        }

        /// <summary>Every key of the mod's that makes the game do something, with what the mod says of it.</summary>
        [Theory]
        [InlineData("Space")]
        [InlineData("Enter")]
        [InlineData("Enter of the row's own")]
        [InlineData("U")]
        [InlineData("U of the screen's")]
        [InlineData("Right")]
        public void Every_key_that_acts_waits_behind_the_games_line(string key)
        {
            string? Answer()
            {
                _theGame();
                return "Done.";
            }

            bool isTheScreens = key == "U of the screen's";
            Open(
                new PanelRow(
                    () => "Support Leonipardes",
                    adjust: _ => Answer(),
                    item: () => _kingdom,
                    alternate: isTheScreens ? (Func<string?>?)null : Answer,
                    activateForResult: Answer,
                    enter: key == "Enter of the row's own" ? Answer : (Func<string?>?)null),
                screen => screen.ItemAlternateAction = isTheScreens ? (_, _) => Answer() : (Func<object, LogService, string?>?)null);

            foreach (Action theGame in new Action[] { TheGameSaysItInItsMessageLog, () => { } })
            {
                _theGame = theGame;
                _screenReader.Announced.Clear();

                Press(key);

                bool said = _screenReader.Announced.Count == 2;
                Assert.Equal(theGame == TheGameSaysItInItsMessageLog, said);
                Assert.Equal(("Done.", said ? AnnouncementPriority.High : AnnouncementPriority.Interrupt), _screenReader.Announced.Last());
            }
        }

        private void Press(string key)
        {
            switch (key)
            {
                case "Space":
                    _coordinator.ActivateCurrentItem();
                    break;
                case "U":
                case "U of the screen's":
                    _coordinator.AlternateActivateCurrentItem();
                    break;
                case "Right":
                    _coordinator.AdjustCurrent(+1);
                    break;
                default:
                    _coordinator.NoteEnterPressed();
                    _coordinator.NoteEnterReleased();
                    break;
            }
        }

        /// <summary>A choice that takes its own popup away is answered over the screen that is back, and there too the game's line comes first.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_choice_that_closes_its_popup_waits_behind_the_games_line_too(bool theGameSaysALine)
        {
            _kingdom.Question.IsVisible = true;
            Open(Support(), screen =>
            {
                screen.ChildViewModelProperties = new[] { "Question" };
                screen.AutoPopups = new[]
                {
                    ("Question", "IsVisible", new ScreenDescriptor("Question")
                    {
                        CustomListSource = (_, __) => PanelRow.ToSource(() => new List<PanelRow>
                        {
                            new PanelRow(() => "Yes", activateForResult: () =>
                            {
                                _kingdom.Question.IsVisible = false;
                                _coordinator.OnViewModelPropertyChanged(_kingdom, "Question");
                                _theGame();
                                return "Supported.";
                            }),
                        }),
                    }),
                };
            });
            _theGame = theGameSaysALine ? TheGameSaysItInItsMessageLog : () => { };

            _coordinator.ActivateCurrentItem();

            Assert.Equal(
                theGameSaysALine
                    ? new[] { (GamesLine, AnnouncementPriority.Normal), ("Supported.", AnnouncementPriority.High) }
                    : new[] { ("Supported.", AnnouncementPriority.Interrupt) },
                _screenReader.Announced);
        }

        /// <summary>
        /// A key that presses nothing cuts nothing off. A Space may be meant for what stood there
        /// before, and reach a screen that has just begun to read itself (round 89). In a wait it is
        /// the game's key for time. And most rows have no second action.
        /// </summary>
        [Theory]
        [InlineData("nothing in focus")]
        [InlineData("the text of a wait")]
        [InlineData("a row without a second action")]
        public void A_key_that_presses_nothing_cuts_nothing_off(string where)
        {
            Open(Support(), screen => screen.GameTimeKeys = where == "the text of a wait" ? (_, _) => true : (Func<object, LogService, bool>?)null);
            _screenReader.Announced.Clear();
            if (where == "a row without a second action")
            {
                _coordinator.AlternateActivateCurrentItem();
            }
            else
            {
                _coordinator.FocusHeader();
                _screenReader.Announced.Clear();
                _coordinator.ActivateCurrentItem();
            }

            Assert.Equal(0, _screenReader.StopCalls);
            Assert.Equal(
                where == "nothing in focus" ? new[] { ("Nothing focused", AnnouncementPriority.Again) } : new (string, AnnouncementPriority)[0],
                _screenReader.Announced);
        }

        /// <summary>A held arrow steps ten times a second, and at the end of a scale it says nothing: the last value stays heard.</summary>
        [Fact]
        public void A_step_cuts_nothing_off_by_itself()
        {
            Open(new PanelRow(() => "Gold: 100", adjust: _ => null));

            _coordinator.AdjustCurrent(+1);

            Assert.Equal(0, _screenReader.StopCalls);
            Assert.Empty(_screenReader.Announced);
        }
    }
}

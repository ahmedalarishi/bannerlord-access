using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    public class ListNavigatorTests
    {
        private sealed class Item
        {
            public string Text = string.Empty;
            public bool Disabled;
            public bool Hidden;
            public int Activations;
            public string? DisabledReason;
        }

        private static ListNavigator CreateNavigator(List<Item> items)
        {
            // The navigator re-queries live state on every call — it never caches items.
            return new ListNavigator(new ListSource(
                count: () => items.Count,
                textAt: i => items[i].Text,
                isDisabledAt: i => items[i].Disabled,
                isHiddenAt: i => items[i].Hidden,
                activateAt: i => items[i].Activations++));
        }

        private static List<Item> MainMenuItems()
        {
            return new List<Item>
            {
                new Item { Text = "Campaign" },
                new Item { Text = "Custom Battle" },
                new Item { Text = "Multiplayer", Disabled = true },
                new Item { Text = "Hidden Entry", Hidden = true },
                new Item { Text = "Options" },
                new Item { Text = "Exit" },
            };
        }

        [Fact]
        public void MoveNext_FromStart_AnnouncesFirstVisibleItem_TextFirst()
        {
            var navigator = CreateNavigator(MainMenuItems());
            var announcement = navigator.MoveNext();
            // 5 visible items (one is hidden); distinguishing word first, position after.
            Assert.Equal("Campaign, 1 of 5", announcement);
        }

        /// <summary>
        /// Round 129, from a session's log: a row whose text is a sentence was followed by
        /// a comma and then its position, "handcrafted and maintained., 1 of 2". After a
        /// sentence the position stands by itself.
        /// </summary>
        [Theory]
        [InlineData("Hand over your goods.", "Hand over your goods. 1 of 1")]
        [InlineData("Attack!", "Attack! 1 of 1")]
        [InlineData("Do you yield?", "Do you yield? 1 of 1")]
        [InlineData("Campaign", "Campaign, 1 of 1")]
        [InlineData("Hand over your goods. ", "Hand over your goods. 1 of 1")]
        [InlineData("Campaign ", "Campaign, 1 of 1")]
        public void AfterARowThatEndsASentence_ThePositionFollowsWithoutAComma(string text, string spoken)
        {
            var navigator = CreateNavigator(new List<Item> { new Item { Text = text } });

            Assert.Equal(spoken, navigator.MoveNext());
        }

        /// <summary>
        /// Round 132: the game's Japanese and Chinese end a sentence in a full stop of their own and write "!" and
        /// "?" wide. A row that ends in one of them is a sentence as well.
        /// </summary>
        [Theory]
        [InlineData(HandOverTheMoney + FullStop)]
        [InlineData(HandOverYourGoods + ExclamationMark)]
        [InlineData(WhoAreYou + QuestionMark)]
        public void AfterARowThatEndsASentenceInTheGamesOwnMarks_ThePositionFollowsWithoutAComma(string text)
        {
            var navigator = CreateNavigator(new List<Item> { new Item { Text = text } });

            Assert.Equal(text + " 1 of 1", navigator.MoveNext());
        }

        [Fact]
        public void MoveNext_SkipsHiddenItems()
        {
            var navigator = CreateNavigator(MainMenuItems());
            navigator.MoveNext(); // Campaign
            navigator.MoveNext(); // Custom Battle
            navigator.MoveNext(); // Multiplayer (disabled, still focusable)
            var announcement = navigator.MoveNext(); // skips Hidden Entry -> Options
            Assert.Equal("Options, 4 of 5", announcement);
        }

        [Fact]
        public void DisabledItem_IsAnnouncedAsDisabled_ButStillFocusable()
        {
            var navigator = CreateNavigator(MainMenuItems());
            navigator.MoveNext();
            navigator.MoveNext();
            var announcement = navigator.MoveNext();
            Assert.Equal("Multiplayer, disabled, 3 of 5", announcement);
        }

        [Fact]
        public void MoveNext_AtBottomEdge_StaysOnLastItem()
        {
            var navigator = CreateNavigator(MainMenuItems());
            for (int i = 0; i < 5; i++)
            {
                navigator.MoveNext();
            }
            var announcement = navigator.MoveNext(); // already at Exit
            Assert.Equal("Exit, 5 of 5", announcement);
        }

        [Fact]
        public void MovePrevious_AtTopEdge_StaysOnFirstItem()
        {
            var navigator = CreateNavigator(MainMenuItems());
            navigator.MoveNext();
            var announcement = navigator.MovePrevious();
            Assert.Equal("Campaign, 1 of 5", announcement);
        }

        [Fact]
        public void MovePrevious_BeforeAnyMove_LandsOnFirstVisibleItem()
        {
            var navigator = CreateNavigator(MainMenuItems());
            var announcement = navigator.MovePrevious();
            Assert.Equal("Campaign, 1 of 5", announcement);
        }

        [Fact]
        public void EmptyList_Move_AnnouncesEmptyMenu()
        {
            var navigator = CreateNavigator(new List<Item>());
            Assert.Equal("Menu is empty", navigator.MoveNext());
        }

        [Fact]
        public void Activate_OnEnabledItem_InvokesActionOnce()
        {
            var items = MainMenuItems();
            var navigator = CreateNavigator(items);
            navigator.MoveNext();
            var result = navigator.Activate();
            Assert.True(result.Activated);
            Assert.Equal(1, items[0].Activations);
        }

        [Fact]
        public void Activate_OnDisabledItem_DoesNotInvoke_AndReportsDisabled()
        {
            var items = MainMenuItems();
            var navigator = CreateNavigator(items);
            navigator.MoveNext();
            navigator.MoveNext();
            navigator.MoveNext(); // Multiplayer, disabled
            var result = navigator.Activate();
            Assert.False(result.Activated);
            Assert.Equal("Multiplayer, disabled", result.Announcement);
            Assert.Equal(0, items[2].Activations);
        }

        [Fact]
        public void Activate_BeforeAnyMove_DoesNothing()
        {
            var items = MainMenuItems();
            var navigator = CreateNavigator(items);
            var result = navigator.Activate();
            Assert.False(result.Activated);
            Assert.True(result.NothingToActivate);
            Assert.Equal(0, items.Sum(i => i.Activations));
        }

        /// <summary>What has to happen before a press, happens before it, and only where a row is pressed.</summary>
        [Theory]
        [InlineData(0, 1)]
        [InlineData(2, 0)]
        [InlineData(-1, 0)]
        public void What_comes_before_a_press_comes_only_where_a_row_is_pressed(int row, int times)
        {
            var items = MainMenuItems();
            int before = 0;
            int pressedBefore = 0;

            CreateNavigator(items).Activate(row, () =>
            {
                before++;
                pressedBefore += items.Sum(item => item.Activations);
            });

            Assert.Equal(times, before);
            Assert.Equal(0, pressedBefore);
            Assert.Equal(times, items.Sum(item => item.Activations));
        }

        /// <summary>
        /// Round 89, from the field: Space on the player's own party in the clan screen
        /// did nothing and said nothing — the game shows no button there. A source can
        /// say why an enabled row has no action right now; the row is not run, and the
        /// refusal is not mistaken for an activation.
        /// </summary>
        [Fact]
        public void Activate_OnARowTheSourceRefuses_DoesNotInvoke_AndSpeaksTheReason()
        {
            var items = MainMenuItems();
            var navigator = new ListNavigator(new ListSource(
                count: () => items.Count,
                textAt: i => items[i].Text,
                isDisabledAt: i => items[i].Disabled,
                isHiddenAt: i => items[i].Hidden,
                activateAt: i => items[i].Activations++,
                activationRefusalAt: i => i == 0 ? "No action here." : null));

            navigator.MoveNext(); // Campaign, refused
            var refused = navigator.Activate();
            navigator.MoveNext(); // Custom Battle, allowed
            var allowed = navigator.Activate();

            Assert.False(refused.Activated);
            Assert.False(refused.NothingToActivate);
            Assert.Equal("No action here.", refused.Announcement);
            Assert.Equal(0, items[0].Activations);
            Assert.True(allowed.Activated);
            Assert.Equal(1, items[1].Activations);
        }

        private static ListNavigator CreateNavigatorWithReasons(List<Item> items)
        {
            return new ListNavigator(new ListSource(
                count: () => items.Count,
                textAt: i => items[i].Text,
                isDisabledAt: i => items[i].Disabled,
                isHiddenAt: i => items[i].Hidden,
                activateAt: i => items[i].Activations++,
                disabledReasonAt: i => items[i].DisabledReason));
        }

        [Fact]
        public void DisabledItem_WithAReason_SpeaksTheReason()
        {
            // A blind player cannot hover for the tooltip: "disabled" alone strands them
            // ("Attack, disabled" — but why?). The reason rides along, trailing period
            // trimmed so the position readout still flows.
            var items = new List<Item>
            {
                new Item
                {
                    Text = "Attack", Disabled = true,
                    DisabledReason = "You are not strong enough to attack.",
                },
                new Item { Text = "Leave" },
            };
            var navigator = CreateNavigatorWithReasons(items);

            var announcement = navigator.MoveNext();

            Assert.Equal("Attack, disabled: You are not strong enough to attack, 1 of 2", announcement);
        }

        [Fact]
        public void ActivatingADisabledItem_AlsoSpeaksTheReason()
        {
            var items = new List<Item>
            {
                new Item
                {
                    Text = "Attack", Disabled = true,
                    DisabledReason = "You are not strong enough to attack.",
                },
            };
            var navigator = CreateNavigatorWithReasons(items);
            navigator.MoveNext();

            var result = navigator.Activate();

            Assert.False(result.Activated);
            Assert.Equal("Attack, disabled: You are not strong enough to attack", result.Announcement);
            Assert.Equal(0, items[0].Activations);
        }

        /// <summary>
        /// Round 132: the game's Chinese ends its reason in its own full stop, which goes as a period does,
        /// and the place follows the reason.
        /// </summary>
        [Fact]
        public void DisabledItem_WithAReasonInChinese_LosesItsFullStop()
        {
            var items = new List<Item>
            {
                new Item { Text = SavedGames, Disabled = true, DisabledReason = NoSavedGames + FullStop },
            };
            var navigator = CreateNavigatorWithReasons(items);

            Assert.Equal(SavedGames + ", disabled: " + NoSavedGames + ", 1 of 1", navigator.MoveNext());
            Assert.Equal(SavedGames + ", disabled: " + NoSavedGames, navigator.Activate().Announcement);
        }

        [Fact]
        public void DisabledItem_WithoutAReason_KeepsThePlainSuffix()
        {
            var items = new List<Item> { new Item { Text = "Attack", Disabled = true } };
            var navigator = CreateNavigatorWithReasons(items);

            Assert.Equal("Attack, disabled, 1 of 1", navigator.MoveNext());
        }

        /// <summary>
        /// Round 149, from a log: "Send in your troops., disabled: ..." in an encounter's menu. A
        /// row's own period goes where its state or its details come after it.
        /// </summary>
        [Fact]
        public void ARowThatIsASentence_LosesItsPeriod_BeforeWhatFollowsIt()
        {
            var items = new List<Item>
            {
                new Item { Text = "Send in your troops.", Disabled = true, DisabledReason = "Not during the tutorial." },
                new Item { Text = "Hold the line.", Disabled = true },
                new Item { Text = "Attack! ", Disabled = true },
                new Item { Text = "Break out." },
            };
            var navigator = CreateNavigatorWithDetails(items, new Dictionary<int, string> { [3] = "Some may fall." });

            Assert.Equal("Send in your troops, disabled: Not during the tutorial, 1 of 4", navigator.MoveNext());
            Assert.Equal("Hold the line, disabled, 2 of 4", navigator.MoveNext());
            Assert.Equal("Attack!, disabled, 3 of 4", navigator.MoveNext());
            Assert.Equal("Break out, Some may fall. 4 of 4", navigator.MoveNext());
        }

        /// <summary>
        /// Round 154, from the owner's log: Space on a conversation's answer that could not be
        /// chosen said "That sounds like a great deal., disabled: You already possess this
        /// information", where browsing had said it with one stop. Space says a disabled row as
        /// browsing does, without its place.
        /// </summary>
        [Fact]
        public void SpaceOnADisabledRowThatIsASentence_LosesItsPeriod_AsBrowsingDoes()
        {
            var items = new List<Item>
            {
                new Item { Text = "That sounds like a great deal.", Disabled = true, DisabledReason = "You already possess this information" },
                new Item { Text = "Hold the line.", Disabled = true },
            };
            var navigator = CreateNavigatorWithReasons(items);

            Assert.Equal("That sounds like a great deal, disabled: You already possess this information", navigator.Activate(0).Announcement);
            Assert.Equal("Hold the line, disabled", navigator.Activate(1).Announcement);
        }

        private static ListNavigator CreateNavigatorWithDetails(List<Item> items, Dictionary<int, string> details)
        {
            return new ListNavigator(new ListSource(
                count: () => items.Count,
                textAt: i => items[i].Text,
                isDisabledAt: i => items[i].Disabled,
                isHiddenAt: i => items[i].Hidden,
                activateAt: i => items[i].Activations++,
                disabledReasonAt: i => items[i].DisabledReason,
                detailsAt: i => details.TryGetValue(i, out string? text) ? text : null));
        }

        /// <summary>
        /// Round 92, the user's ask: a long row (a role candidate's card with its skill,
        /// effects and perks) buried its disabled reason at the very end, where it was
        /// easy to miss. A row's details now come after its name AND after
        /// the disabled reason.
        /// </summary>
        [Fact]
        public void ARowsDetails_FollowItsNameAndItsDisabledReason()
        {
            var items = new List<Item>
            {
                new Item { Text = "Gudra the Shieldmaiden" },
                new Item
                {
                    Text = "Polmarc", Disabled = true,
                    DisabledReason = "This hero is already assigned to the maximum amount of roles allowed.",
                },
                new Item { Text = "No Assignee" },
            };
            var details = new Dictionary<int, string>
            {
                [0] = "Medicine 62. Effects: +6% healing rate",
                [1] = "Medicine 4. No relevant perks/effects",
            };
            var navigator = CreateNavigatorWithDetails(items, details);

            Assert.Equal("Gudra the Shieldmaiden, Medicine 62. Effects: +6% healing rate, 1 of 3", navigator.MoveNext());
            Assert.Equal(
                "Polmarc, disabled: This hero is already assigned to the maximum amount of roles allowed, "
                    + "Medicine 4. No relevant perks/effects, 2 of 3",
                navigator.MoveNext());
            Assert.Equal("No Assignee, 3 of 3", navigator.MoveNext());
        }

        [Fact]
        public void SpaceOnADisabledRowWithDetails_SaysItsNameAndWhy_NotTheDetailsAgain()
        {
            var items = new List<Item>
            {
                new Item
                {
                    Text = "Polmarc", Disabled = true,
                    DisabledReason = "This hero is already assigned to the maximum amount of roles allowed.",
                },
            };
            var navigator = CreateNavigatorWithDetails(
                items, new Dictionary<int, string> { [0] = "Medicine 4. No relevant perks/effects" });
            navigator.MoveNext();

            var result = navigator.Activate();

            Assert.False(result.Activated);
            Assert.Equal(
                "Polmarc, disabled: This hero is already assigned to the maximum amount of roles allowed",
                result.Announcement);
            Assert.Equal(0, items[0].Activations);
        }

        [Fact]
        public void ListShrinksUnderneath_MoveClampsToLiveState_NeverCachesStale()
        {
            var items = MainMenuItems();
            var navigator = CreateNavigator(items);
            for (int i = 0; i < 5; i++)
            {
                navigator.MoveNext(); // land on Exit (last)
            }
            items.RemoveRange(2, 4); // list now: Campaign, Custom Battle
            var announcement = navigator.MoveNext();
            Assert.Equal("Custom Battle, 2 of 2", announcement);
        }

        [Fact]
        public void MoveToHeader_ClearsFocus_AndNextEntersAtItemOne()
        {
            var navigator = CreateNavigator(MainMenuItems());
            navigator.MoveNext();
            navigator.MoveNext(); // Custom Battle

            navigator.MoveToHeader();

            Assert.True(navigator.CurrentIndex < 0);
            Assert.Equal("Campaign, 1 of 5", navigator.MoveNext());
        }

        [Fact]
        public void MoveToLast_FocusesTheLastVisibleItem()
        {
            var navigator = CreateNavigator(MainMenuItems());
            Assert.Equal("Exit, 5 of 5", navigator.MoveToLast());
        }

        [Fact]
        public void MoveToLast_OnAnEmptyList_AnnouncesEmptyMenu()
        {
            var navigator = CreateNavigator(new List<Item>());
            Assert.Equal("Menu is empty", navigator.MoveToLast());
        }

        [Fact]
        public void ReadCurrent_RepeatsCurrentItemWithoutMoving()
        {
            var navigator = CreateNavigator(MainMenuItems());
            navigator.MoveNext();
            navigator.MoveNext();
            Assert.Equal("Custom Battle, 2 of 5", navigator.ReadCurrent());
            Assert.Equal("Custom Battle, 2 of 5", navigator.ReadCurrent());
        }

        /// <summary>
        /// The big button is a screen's last row, and a hand-built list builds itself anew for
        /// every row it is asked about (round 122): the smithy's has more than forty.
        /// </summary>
        [Fact]
        public void FindMainRow_LooksFromTheEnd()
        {
            var asked = new List<int>();
            var navigator = new ListNavigator(new ListSource(
                count: () => 40,
                textAt: i => $"Row {i}",
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: _ => { },
                marksAt: i =>
                {
                    asked.Add(i);
                    return i == 39 ? RowMarks.MainAction : RowMarks.None;
                }));

            Assert.Equal(39, navigator.FindMainRow());
            Assert.Equal(new[] { 39 }, asked);
        }
    }
}

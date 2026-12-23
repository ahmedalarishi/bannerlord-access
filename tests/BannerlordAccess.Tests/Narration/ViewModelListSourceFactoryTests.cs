using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    public class ViewModelListSourceFactoryTests
    {
        private readonly FakeLogSink _log = new FakeLogSink();

        private LogService Log => new LogService(_log);

        private static ScreenDescriptor MenuDescriptor()
        {
            return new ScreenDescriptor("Main menu")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemDisabledProperty = "IsDisabled",
                ItemHiddenProperty = "IsHidden",
                ItemActivateMethod = "ExecuteAction",
            };
        }

        [Fact]
        public void TryCreate_ReadsCountTextFlagsAndActivates_ThroughReflection()
        {
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("Campaign"));
            vm.MenuOptions.Add(new FakeMenuOption("Multiplayer") { IsDisabled = true });
            vm.MenuOptions.Add(new FakeMenuOption("Secret") { IsHidden = true });

            var source = ViewModelListSourceFactory.TryCreate(vm, MenuDescriptor(), Log);

            Assert.NotNull(source);
            Assert.Equal(3, source!.Count());
            Assert.Equal("Campaign", source.TextAt(0));
            Assert.False(source.IsDisabledAt(0));
            Assert.True(source.IsDisabledAt(1));
            Assert.True(source.IsHiddenAt(2));
            new ListNavigator(source).Activate(0);
            Assert.Equal(1, vm.MenuOptions[0].Activations);
        }

        /// <summary>
        /// Round 162: a list whose rows do nothing at Space says so, as the champions of an arena.
        /// Where browsing itself chooses the row in the game, as the clan that gets a fief, Space
        /// says that it is chosen. A list with an action of its own leaves the word to it.
        /// </summary>
        [Fact]
        public void WhereSpaceHasNothingToDo_TheListSaysWhatHolds()
        {
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("Derthert"));
            string? Answer(ScreenDescriptor descriptor)
            {
                descriptor.ListPropertyName = "MenuOptions";
                descriptor.ItemTextProperty = "NameText";
                return ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!.ActivationRefusalAt?.Invoke(0);
            }

            Assert.Equal("No action here.", Answer(new ScreenDescriptor("Leaderboard")));
            Assert.Equal("selected", Answer(new ScreenDescriptor("Give settlement") { ItemFocusMethod = "OnSelect" }));
            Assert.Null(Answer(new ScreenDescriptor("Main menu") { ItemActivateMethod = "ExecuteAction" }));
            Assert.Null(Answer(new ScreenDescriptor("Dialog") { ItemActivateToggleProperty = "IsSelected" }));
        }

        private sealed class FakeTradeItem
        {
            public string ItemDescription { get; set; } = string.Empty;

            public int ItemCost { get; set; }

            public int ItemCount { get; set; }

            public int TransactionCount { get; set; }
        }

        private sealed class FakeTradeViewModel
        {
            public System.Collections.Generic.List<FakeTradeItem> Items { get; } =
                new System.Collections.Generic.List<FakeTradeItem>();
        }

        [Fact]
        public void ExtraParts_ComposeLabeledValues_AndSkipZerosWhenAsked()
        {
            // The trade line: "Grain, cost 12, stock 40" while browsing; the pending
            // transaction count appears only once something is in the cart.
            var vm = new FakeTradeViewModel();
            vm.Items.Add(new FakeTradeItem
            {
                ItemDescription = "Grain", ItemCost = 12, ItemCount = 40, TransactionCount = 0,
            });
            var descriptor = new ScreenDescriptor("Trade")
            {
                ListPropertyName = "Items",
                ItemTextProperty = "ItemDescription",
                ItemTextExtraParts = new[]
                {
                    ("cost", "ItemCost", false),
                    ("stock", "ItemCount", false),
                    ("in cart", "TransactionCount", true),
                },
            };

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log);

            Assert.Equal("Grain, cost 12, stock 40", source!.TextAt(0));

            vm.Items[0].TransactionCount = 2;
            Assert.Equal("Grain, cost 12, stock 40, in cart 2", source.TextAt(0));
        }

        [Fact]
        public void FlagSuffixes_SpeakAWordWhileTheFlagIsTrue()
        {
            // Round 68: bookmarked encyclopedia entries say so; the word vanishes with the flag.
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("Caladog") { IsFavorite = true });
            vm.MenuOptions.Add(new FakeMenuOption("Derthert"));
            var descriptor = new ScreenDescriptor("List")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemFlagSuffixes = new[] { ("IsFavorite", "bookmarked") },
            };

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log);

            Assert.Equal("Caladog, bookmarked", source!.TextAt(0));
            Assert.Equal("Derthert", source.TextAt(1));

            vm.MenuOptions[0].IsFavorite = false;
            Assert.Equal("Caladog", source.TextAt(0));
        }

        [Fact]
        public void TryCreate_NoListProperty_InDescriptor_ReturnsNull()
        {
            var source = ViewModelListSourceFactory.TryCreate(
                new FakeMenuViewModel(), new ScreenDescriptor("No list here"), Log);
            Assert.Null(source);
        }

        [Fact]
        public void TryCreate_ListPropertyMissingOnViewModel_ReturnsNullAndLogsError()
        {
            var descriptor = new ScreenDescriptor("Broken")
            {
                ListPropertyName = "DoesNotExist",
                ItemTextProperty = "NameText",
            };

            var source = ViewModelListSourceFactory.TryCreate(new FakeMenuViewModel(), descriptor, Log);

            Assert.Null(source);
            Assert.Contains(_log.Entries, e => e.Level == BannerlordAccess.Abstractions.LogLevel.Error);
        }

        [Fact]
        public void Count_ReQueriesLivePropertyEveryCall()
        {
            var vm = new FakeMenuViewModel();
            var source = ViewModelListSourceFactory.TryCreate(vm, MenuDescriptor(), Log)!;
            Assert.Equal(0, source.Count());
            vm.MenuOptions.Add(new FakeMenuOption("Late arrival"));
            Assert.Equal(1, source.Count());
        }

        [Fact]
        public void TextAt_NullOrEmptyText_FallsBackToUnnamed()
        {
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption(string.Empty));
            var source = ViewModelListSourceFactory.TryCreate(vm, MenuDescriptor(), Log)!;
            Assert.Equal("Unnamed", source.TextAt(0));
        }

        [Fact]
        public void TextAt_ARowThatCannotBeRead_IsSaidUnnamed_AndTheFaultIsLogged()
        {
            // A value of the row that cannot be put into words: the guard logs the fault,
            // and the row is named as one without a name, never said empty (round 137).
            var vm = new RowsWithAFaultyValue();
            vm.Rows.Add(new RowWithAFaultyValue());
            var descriptor = new ScreenDescriptor("Rows")
            {
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
                ItemTextExtraParts = new[] { (string.Empty, "Value", false) },
            };

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!;

            Assert.Equal("Unnamed", source.TextAt(0));
            Assert.Contains(_log.Entries, e => e.Level == BannerlordAccess.Abstractions.LogLevel.Error
                && e.Message.Contains("Live text read failed"));
        }

        [Fact]
        public void SecondaryTextProperty_ComposesTitleColonValue()
        {
            var descriptor = new ScreenDescriptor("Review")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemTextSecondaryProperty = "SecondaryText",
            };
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("Culture") { SecondaryText = "Vlandia" });
            vm.MenuOptions.Add(new FakeMenuOption("Age") { SecondaryText = string.Empty });
            // As the game has it on the last stage of character creation (round 149: "Culture:: Vlandia").
            vm.MenuOptions.Add(new FakeMenuOption("Culture:") { SecondaryText = "Vlandia" });

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!;

            Assert.Equal("Culture: Vlandia", source.TextAt(0));
            Assert.Equal("Age", source.TextAt(1)); // empty secondary adds nothing
            Assert.Equal("Culture: Vlandia", source.TextAt(2));
        }

        /// <summary>Round 149, from a log: every choice of character creation that was taken read "your way with people., selected".</summary>
        [Fact]
        public void ATextThatIsASentence_LosesItsPeriod_BeforeWhatFollowsIt()
        {
            var descriptor = new ScreenDescriptor("Childhood")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemTextExtraParts = new[] { ("group", "SecondaryText", false) },
                ItemSelectedProperty = "IsFavorite",
                ItemFlagSuffixes = new[] { ("IsHidden", "new") },
            };
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("your way with people.") { IsFavorite = true });
            vm.MenuOptions.Add(new FakeMenuOption("your leadership skills.") { IsHidden = true });
            vm.MenuOptions.Add(new FakeMenuOption("your brawn.") { SecondaryText = "body" });
            vm.MenuOptions.Add(new FakeMenuOption("your attention to detail."));

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!;

            Assert.Equal("your way with people, selected", source.TextAt(0));
            Assert.Equal("your leadership skills, new", source.TextAt(1));
            Assert.Equal("your brawn, group body", source.TextAt(2));
            Assert.Equal("your attention to detail.", source.TextAt(3));
        }

        [Fact]
        public void ItemEnabledProperty_PositiveSense_MapsFalseToDisabled()
        {
            // Conversation answers and game-menu options carry IsEnabled (positive), not IsDisabled.
            var descriptor = new ScreenDescriptor("Menu")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemEnabledProperty = "IsEnabled",
            };
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("Trade"));
            vm.MenuOptions.Add(new FakeMenuOption("Persuade") { IsEnabled = false });

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!;

            Assert.False(source.IsDisabledAt(0));
            Assert.True(source.IsDisabledAt(1));
        }

        private sealed class NestedHost
        {
            public FakeMenuViewModel Controller { get; } = new FakeMenuViewModel();
        }

        [Fact]
        public void ListPropertyName_SupportsDottedPaths_ForNestedLists()
        {
            // A conversation keeps its answers on DialogController.AnswerList.
            var descriptor = new ScreenDescriptor("Conversation")
            {
                ListPropertyName = "Controller.MenuOptions",
                ItemTextProperty = "NameText",
            };
            var host = new NestedHost();
            host.Controller.MenuOptions.Add(new FakeMenuOption("I need to leave now."));

            var source = ViewModelListSourceFactory.TryCreate(host, descriptor, Log);

            Assert.NotNull(source);
            Assert.Equal(1, source!.Count());
            Assert.Equal("I need to leave now.", source.TextAt(0));
        }

        [Fact]
        public void ItemActivateToggleProperty_FlipsTheBool()
        {
            // Multi-selection dialog elements have no execute method; selection is the
            // IsSelected setter (which fires the game's own callback).
            var descriptor = new ScreenDescriptor("Dialog")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemActivateToggleProperty = "IsDisabled",
            };
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("Save and exit"));

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!;
            new ListNavigator(source).Activate(0);
            Assert.True(vm.MenuOptions[0].IsDisabled);
            new ListNavigator(source).Activate(0);
            Assert.False(vm.MenuOptions[0].IsDisabled);
        }

        private sealed class FakeHint
        {
            // A public FIELD holding a TextObject-like value, exactly the game's
            // HintViewModel.HintText shape.
            public object HintText = new FakeTextObject(string.Empty);
        }

        private sealed class FakeGameMenuOption
        {
            public string Item { get; set; } = string.Empty;

            public bool IsEnabled { get; set; } = true;

            public FakeHint ItemHint { get; } = new FakeHint();
        }

        private sealed class FakeGameMenu
        {
            public System.Collections.Generic.List<FakeGameMenuOption> ItemList { get; } =
                new System.Collections.Generic.List<FakeGameMenuOption>();
        }

        [Fact]
        public void ItemDisabledDetailProperty_ReadsTheReasonThroughAFieldPath()
        {
            // The game refreshes GameMenuItemVM.ItemHint.HintText with the live tooltip
            // (including the disabled reason) — HintText is a field, not a property.
            var vm = new FakeGameMenu();
            vm.ItemList.Add(new FakeGameMenuOption { Item = "Attack", IsEnabled = false });
            vm.ItemList[0].ItemHint.HintText = new FakeTextObject("You are not strong enough to attack.");
            var descriptor = new ScreenDescriptor("Menu")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "Item",
                ItemEnabledProperty = "IsEnabled",
                ItemDisabledDetailProperty = "ItemHint.HintText",
            };

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!;

            Assert.True(source.IsDisabledAt(0));
            Assert.NotNull(source.DisabledReasonAt);
            Assert.Equal("You are not strong enough to attack.", source.DisabledReasonAt!(0));
        }

        [Fact]
        public void ItemDisabledDetailProperty_EmptyHint_YieldsNoReason()
        {
            var vm = new FakeGameMenu();
            vm.ItemList.Add(new FakeGameMenuOption { Item = "Leave", IsEnabled = false });
            var descriptor = new ScreenDescriptor("Menu")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "Item",
                ItemEnabledProperty = "IsEnabled",
                ItemDisabledDetailProperty = "ItemHint.HintText",
            };

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!;

            Assert.Null(source.DisabledReasonAt!(0));
        }

        [Fact]
        public void MissingOptionalProperties_DefaultToVisibleAndEnabled()
        {
            var descriptor = new ScreenDescriptor("Minimal")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                // No disabled/hidden/activate configured.
            };
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("Campaign") { IsDisabled = true, IsHidden = true });

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!;

            Assert.False(source.IsDisabledAt(0));
            Assert.False(source.IsHiddenAt(0));
        }

        [Fact]
        public void ConfiguredButAbsentItemProperty_DefaultsSafely_AndLogs()
        {
            var descriptor = new ScreenDescriptor("Typo screen")
            {
                ListPropertyName = "MenuOptions",
                ItemTextProperty = "NameText",
                ItemDisabledProperty = "NoSuchProperty",
            };
            var vm = new FakeMenuViewModel();
            vm.MenuOptions.Add(new FakeMenuOption("Campaign"));

            var source = ViewModelListSourceFactory.TryCreate(vm, descriptor, Log)!;

            Assert.False(source.IsDisabledAt(0));
            Assert.Contains(_log.Entries, e => e.Level == BannerlordAccess.Abstractions.LogLevel.Warning);
        }

        private sealed class RowsWithAFaultyValue
        {
            public System.Collections.Generic.List<RowWithAFaultyValue> Rows { get; } =
                new System.Collections.Generic.List<RowWithAFaultyValue>();
        }

        private sealed class RowWithAFaultyValue
        {
            public string Name => "Grain";

            public object Value => new ValueThatCannotBeSaid();
        }

        private sealed class ValueThatCannotBeSaid
        {
            public override string ToString() => throw new System.InvalidOperationException("A value planted by the test.");
        }
    }
}

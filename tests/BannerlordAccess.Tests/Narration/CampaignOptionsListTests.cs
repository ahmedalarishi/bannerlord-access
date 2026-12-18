using System;
using System.Collections.Generic;
using System.Globalization;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The game's campaign options, as the pause menu's Campaign Options screen and the last
    /// stage of character creation show them (round 133), over fakes with the game's member
    /// names. Read from the game's code and the screen's prefab, v1.5.7: each row is a
    /// CampaignOptionItemVM whose OptionType says its kind, 0 a toggle, 1 a slider, 2 a
    /// selector, 3 a button; every change commits at once through the row's own setters, and a
    /// change of one row can move others (the difficulty preset sets the difficulty rows, and
    /// one of those that no longer fits it turns the preset to Custom). The owner's ruling:
    /// after a change, one other row that moved is named with its new value, more are counted.
    /// </summary>
    public class CampaignOptionsListTests : ScreenBuilderTests
    {
        private const string CampaignOptionsScreen = "TaleWorlds.CampaignSystem.ViewModelCollection.CampaignOptionsVM";

        private const string OptionsStage =
            "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.OptionsStage.CharacterCreationOptionsStageVM";

        private const string IronmanReason = "This option can only be changed in character creation.";

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorItemVM")]
        private sealed class FakeSelectorItem
        {
            public FakeSelectorItem(string text, bool canBeSelected = true)
            {
                StringItem = text;
                CanBeSelected = canBeSelected;
            }

            public string StringItem { get; }

            public bool CanBeSelected { get; }

            // The game shows it when the pointer rests on a choice that cannot be chosen.
            public FakeHint? Hint { get; set; }
        }

        // CampaignOptionSelectorVM takes all of these from SelectorVM.
        [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorVM`1")]
        private sealed class FakeSelector
        {
            private int _selectedIndex;

            public FakeSelector(int selectedIndex, params string[] choices)
            {
                foreach (string choice in choices)
                {
                    ItemList.Add(new FakeSelectorItem(choice));
                }

                _selectedIndex = selectedIndex;
            }

            public List<FakeSelectorItem> ItemList { get; } = new List<FakeSelectorItem>();

            // The game's setter tells the row, which commits the choice and tells the
            // controller, as here.
            public int SelectedIndex
            {
                get => _selectedIndex;
                set
                {
                    if (value != _selectedIndex)
                    {
                        _selectedIndex = value;
                        OnChange?.Invoke();
                    }
                }
            }

            public FakeSelectorItem SelectedItem => ItemList[SelectedIndex];

            [OnlyInTheFake]
            public Action? OnChange { get; set; }

            public void ExecuteSelectNextItem() => Step(1);

            public void ExecuteSelectPreviousItem() => Step(-1);

            // The game's arrows go round, and step over a choice that cannot be chosen.
            private void Step(int direction)
            {
                for (int index = Next(SelectedIndex, direction); index != SelectedIndex; index = Next(index, direction))
                {
                    if (ItemList[index].CanBeSelected)
                    {
                        SelectedIndex = index;
                        return;
                    }
                }
            }

            private int Next(int index, int direction) => (index + direction + ItemList.Count) % ItemList.Count;
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.CampaignOptionDisableStatus")]
        private sealed class FakeDisableStatus
        {
            public FakeDisableStatus(bool isDisabled, string disabledReason)
            {
                IsDisabled = isDisabled;
                DisabledReason = disabledReason;
            }

            public bool IsDisabled { get; }

            public string DisabledReason { get; }
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.CampaignOptionData")]
        private sealed class FakeOptionData
        {
            [OnlyInTheFake]
            public string? Reason { get; set; }

            public FakeDisableStatus GetIsDisabledWithReason() => new FakeDisableStatus(Reason != null, Reason ?? string.Empty);
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.CampaignOptionItemVM")]
        private sealed class FakeOption
        {
            private bool _valueAsBoolean;

            private float _valueAsRange;

            public string Name { get; set; } = string.Empty;

            public int OptionType { get; set; }

            public bool IsDisabled { get; set; }

            public bool ValueAsBoolean
            {
                get => _valueAsBoolean;
                set => _valueAsBoolean = value;
            }

            // The game's setter writes the slider's text with one decimal and commits.
            public float ValueAsRange
            {
                get => _valueAsRange;
                set
                {
                    _valueAsRange = value;
                    ValueAsString = value.ToString("F1", CultureInfo.InvariantCulture);
                }
            }

            public string ValueAsString { get; set; } = string.Empty;

            public float MinRange { get; set; }

            public float MaxRange { get; set; }

            public bool IsDiscrete { get; set; }

            public FakeSelector? SelectionSelector { get; set; }

            public FakeHint Hint { get; } = new FakeHint();

            public FakeOptionData OptionData { get; } = new FakeOptionData();

            [OnlyInTheFake]
            public int Presses { get; private set; }

            public void ExecuteAction() => Presses++;
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.CampaignOptionsControllerVM")]
        private sealed class FakeController
        {
            public List<FakeOption> Options { get; } = new List<FakeOption>();
        }

        [StandsFor(CampaignOptionsScreen)]
        private sealed class FakeCampaignOptions
        {
            public FakeController OptionsController { get; } = new FakeController();
        }

        [StandsFor(OptionsStage)]
        private sealed class FakeOptionsStage
        {
            public FakeController OptionsController { get; } = new FakeController();
        }

        private readonly FakeCampaignOptions _screen = new FakeCampaignOptions();

        private readonly FakeOption _preset;

        private readonly FakeOption _damage;

        private readonly FakeOption _combat;

        private readonly FakeOption _perks;

        private readonly FakeOption _ironman;

        private readonly FakeOption _autosave;

        private readonly FakeOption _reset;

        /// <summary>
        /// The rows in the game's order, and its preset as CampaignOptionsControllerVM keeps it:
        /// a new preset sets each difficulty row to the preset's place, and a difficulty row that
        /// no longer matches the others turns the preset to Custom.
        /// </summary>
        public CampaignOptionsListTests()
        {
            _preset = Selector("Difficulty Presets", 1, "Freebooter", "Warrior", "Bannerlord", "Custom");
            _damage = Selector("Friendly Troops Received Damage", 1, "Very Easy (-50% Damage)", "Easy (-%25 Damage)", "Realistic");
            _combat = Selector("Combat AI Difficulty", 1, "Normal", "Veteran", "Challenging");
            _perks = new FakeOption { Name = "Auto Allocate Clan Member Perks", OptionType = 0, ValueAsBoolean = true };
            _perks.Hint.HintText = "Enable auto allocation of perks for members in your clan.";
            _ironman = new FakeOption { Name = "Ironman Mode", OptionType = 0, IsDisabled = true };
            _ironman.OptionData.Reason = IronmanReason;
            _ironman.Hint.HintText =
                "Ironman mode limits you to a single save file and automatically saves when you quit the game.\n\n" + IronmanReason;
            _autosave = new FakeOption { Name = "Auto Save Interval", OptionType = 1, MinRange = 0f, MaxRange = 2f, ValueAsRange = 1f };
            _reset = new FakeOption { Name = "Reset Tutorial", OptionType = 3 };
            _reset.Hint.HintText = "Reset all tutorials";
            _screen.OptionsController.Options.AddRange(new[] { _preset, _damage, _combat, _perks, _ironman, _autosave, _reset });

            bool updating = false;
            void Follow(Action change)
            {
                if (updating)
                {
                    return;
                }

                updating = true;
                change();
                updating = false;
            }

            _preset.SelectionSelector!.OnChange = () => Follow(() =>
            {
                if (_preset.SelectionSelector.SelectedIndex < 3)
                {
                    _damage.SelectionSelector!.SelectedIndex = _preset.SelectionSelector.SelectedIndex;
                    _combat.SelectionSelector!.SelectedIndex = _preset.SelectionSelector.SelectedIndex;
                }
            });
            Action fitThePreset = () => Follow(() =>
                _preset.SelectionSelector.SelectedIndex = _damage.SelectionSelector!.SelectedIndex == _combat.SelectionSelector!.SelectedIndex
                    ? _damage.SelectionSelector.SelectedIndex
                    : 3);
            _damage.SelectionSelector!.OnChange = fitThePreset;
            _combat.SelectionSelector!.OnChange = fitThePreset;
        }

        private static FakeOption Selector(string name, int selected, params string[] choices) =>
            new FakeOption { Name = name, OptionType = 2, SelectionSelector = new FakeSelector(selected, choices) };

        private static ScreenDescriptor Descriptor(string screen)
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(screen)!;
        }

        private ListSource Source() => Descriptor(CampaignOptionsScreen).CustomListSource!(_screen, Log)!;

        [Fact]
        public void Each_row_says_its_name_its_kind_and_its_value_in_the_game_order()
        {
            ListSource source = Source();

            Assert.Equal(
                new[]
                {
                    "Difficulty Presets, selector, Warrior, 2 of 4",
                    "Friendly Troops Received Damage, selector, Easy (-%25 Damage), 2 of 3",
                    "Combat AI Difficulty, selector, Veteran, 2 of 3",
                    "Auto Allocate Clan Member Perks, toggle, on",
                    "Ironman Mode, toggle, off",
                    "Auto Save Interval, slider, 1.0",
                    "Reset Tutorial, button",
                },
                Rows(source));
            Assert.Same(_perks, source.ItemAt!(3));
        }

        [Fact]
        public void Left_and_Right_change_the_focused_option_through_the_game_own_setters()
        {
            ListSource source = Source();

            Assert.Equal("off", source.AdjustAt!(3, 1));
            Assert.False(_perks.ValueAsBoolean);
            Assert.Equal("on", source.AdjustAt!(3, -1));
            Assert.True(_perks.ValueAsBoolean);

            // A tenth of the slider's range a press, and no further than its end.
            Assert.Equal("1.2", source.AdjustAt!(5, 1));
            Assert.Equal(1.2f, _autosave.ValueAsRange, 3);
            Assert.Equal("1.0", source.AdjustAt!(5, -1));
            _autosave.ValueAsRange = 2f;
            Assert.Equal("2.0", source.AdjustAt!(5, 1));

            // A discrete slider moves one a press.
            _autosave.IsDiscrete = true;
            _autosave.MaxRange = 60f;
            Assert.Equal("3.0", source.AdjustAt!(5, 1));

            // A button has nothing to change, and Left and Right leave it alone.
            Assert.Null(source.AdjustAt!(6, 1));
            Assert.Equal(0, _reset.Presses);
        }

        [Fact]
        public void A_slider_goes_on_while_held_and_no_other_option() =>
            Assert.Equal(new[] { "Auto Save Interval, slider, 1.0" }, RowsThatGoOn(Source()));

        [Fact]
        public void A_change_that_moves_one_other_row_names_that_row_with_its_new_value()
        {
            ListSource source = Source();

            Assert.Equal("Challenging, 3 of 3. Difficulty Presets: Custom", source.AdjustAt!(2, 1));

            Assert.Equal(2, _combat.SelectionSelector!.SelectedIndex);
            Assert.Equal(3, _preset.SelectionSelector!.SelectedIndex);
        }

        [Fact]
        public void A_change_that_moves_several_rows_counts_them()
        {
            ListSource source = Source();

            Assert.Equal("Bannerlord, 3 of 4. 2 other options changed", source.AdjustAt!(0, 1));

            Assert.Equal(2, _damage.SelectionSelector!.SelectedIndex);
            Assert.Equal(2, _combat.SelectionSelector!.SelectedIndex);
        }

        [Fact]
        public void A_row_the_game_has_closed_says_the_game_own_reason_and_stays_as_it_is()
        {
            ListSource source = Source();

            Assert.True(source.IsDisabledAt(4));
            Assert.False(source.IsDisabledAt(3));
            Assert.Equal(IronmanReason, source.DisabledReasonAt!(4));

            Assert.Equal("disabled: This option can only be changed in character creation", source.AdjustAt!(4, 1));
            Assert.False(_ironman.ValueAsBoolean);
        }

        /// <summary>
        /// The game puts a second reason on a line of its own, after an empty one (v1.5.7:
        /// CampaignOptionData.GetIsDisabledWithReason, as at character creation's last stage
        /// when no save slot is left). The row reads the reasons as one line.
        /// </summary>
        [Fact]
        public void A_reason_on_lines_of_its_own_is_read_as_one_line()
        {
            _ironman.OptionData.Reason = IronmanReason + "\n\nIronman mode requires at least one available save slot.";
            ListSource source = Source();

            Assert.Equal(IronmanReason + " Ironman mode requires at least one available save slot.", source.DisabledReasonAt!(4));
            Assert.Equal(
                "disabled: This option can only be changed in character creation. Ironman mode requires at least one available save slot",
                source.AdjustAt!(4, 1));
        }

        /// <summary>
        /// A row reads the game's choice, so a walk through a selector's choices starts from it
        /// again wherever the cursor lands, as on the campaign start screen. The game closes no
        /// choice of these in v1.5.7, but the walk is the same for every screen.
        /// </summary>
        [Fact]
        public void A_walk_through_the_choices_starts_from_the_game_choice_where_the_cursor_lands()
        {
            _combat.SelectionSelector!.ItemList[2] = new FakeSelectorItem("Challenging", canBeSelected: false)
            {
                Hint = new FakeHint("Locked for this campaign."),
            };
            ListSource source = Source();
            const string OnTheClosedChoice = "Challenging, disabled: Locked for this campaign, 3 of 3";
            Assert.Equal(OnTheClosedChoice, source.AdjustAt!(2, 1));

            source.FocusAt!(0);
            source.FocusAt!(2);

            Assert.Equal(OnTheClosedChoice, source.AdjustAt!(2, 1));
            Assert.Equal(1, _combat.SelectionSelector.SelectedIndex);
        }

        [Fact]
        public void Space_switches_a_toggle_presses_a_button_and_says_how_the_rest_change()
        {
            ListSource source = Source();

            Assert.Null(source.ActivationRefusalAt!(3));
            Assert.Equal("off", source.ActivateForResultAt!(3));
            Assert.False(_perks.ValueAsBoolean);

            Assert.Null(source.ActivationRefusalAt!(6));
            Assert.Null(source.ActivateForResultAt!(6));
            Assert.Equal(0, _reset.Presses);
            new ListNavigator(source).Activate(6);
            Assert.Equal(1, _reset.Presses);

            Assert.Equal("Left and Right change it.", source.ActivationRefusalAt!(0));
            Assert.Equal("Left and Right change it.", source.ActivationRefusalAt!(5));
        }

        [Fact]
        public void Period_reads_the_option_description_and_the_game_reason_beside_it()
        {
            ScreenDescriptor descriptor = Descriptor(CampaignOptionsScreen);

            Assert.Equal("Enable auto allocation of perks for members in your clan.", descriptor.ItemInspect!(_perks, Log));
            Assert.Equal(
                "Ironman mode limits you to a single save file and automatically saves when you quit the game. " + IronmanReason,
                descriptor.ItemInspect!(_ironman, Log));

            // Nothing to read: the screen then says "No details.", never nothing at all.
            Assert.Null(descriptor.ItemInspect!(_preset, Log));
        }

        [Fact]
        public void The_campaign_options_screen_says_its_keys()
        {
            ScreenDescriptor descriptor = Descriptor(CampaignOptionsScreen);

            Assert.Equal(
                "Up and down browse. Left and Right change the focused option, Space switches a toggle or presses a button, "
                + "Period reads its description. Changes take effect at once. Escape closes.",
                descriptor.AttachHint);
            Assert.True(descriptor.SuppressEnterActivation);
        }

        /// <summary>
        /// Round 150, from the owner's log: the review stage said that Enter starts the campaign,
        /// and Enter brought the campaign options. They are the last stage, after the review, in
        /// the sandbox and the story alike (CharacterCreationCampaignBehavior and
        /// StoryModeCharacterCreationCampaignBehavior, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void The_review_before_the_last_stage_says_that_Enter_continues()
        {
            ScreenDescriptor review = Descriptor("TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationReviewStageVM");

            Assert.EndsWith("Enter continues, Escape goes back.", review.AttachHint);
        }

        /// <summary>
        /// Character creation's last stage shows the same rows (CharacterCreationOptionsStageVM.
        /// OptionsController, v1.5.7). Its Enter and Escape stay the game's: the next stage and back.
        /// </summary>
        [Fact]
        public void Character_creation_last_stage_reads_and_changes_the_same_rows()
        {
            var stage = new FakeOptionsStage();
            var ironman = new FakeOption { Name = "Ironman Mode", OptionType = 0 };
            stage.OptionsController.Options.Add(ironman);
            ScreenDescriptor descriptor = Descriptor(OptionsStage);

            ListSource source = descriptor.CustomListSource!(stage, Log)!;

            Assert.Equal(new[] { "Ironman Mode, toggle, off" }, Rows(source));
            Assert.Equal("on", source.AdjustAt!(0, 1));
            Assert.True(ironman.ValueAsBoolean);
            Assert.NotNull(descriptor.ItemInspect);
            Assert.Equal(
                "Up and down browse. Left and Right change the focused option, Space switches a toggle or presses a button, "
                + "Period reads its description. Enter continues, Escape goes back.",
                descriptor.AttachHint);
            Assert.True(descriptor.SuppressEnterActivation);
        }
    }
}

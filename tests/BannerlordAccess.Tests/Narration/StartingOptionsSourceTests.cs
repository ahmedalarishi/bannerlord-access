using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The campaign start screen v1.5.7 shows before a Sandbox campaign (SandBox's
    /// CampaignStartingOptionsVM, movie 'CampaignStartingOptionsScreen'), over fakes with
    /// the game's member names. Stage one chooses the default or the advanced start (no
    /// start is chosen at first, so the game's Enter does nothing until Space picks one);
    /// stage two lists the advanced options by category, read and changed per type.
    /// </summary>
    public class StartingOptionsSourceTests
    {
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

        private sealed class FakeSelector
        {
            public List<FakeSelectorItem> ItemList { get; } = new List<FakeSelectorItem>();

            public int SelectedIndex { get; set; }

            public FakeSelectorItem SelectedItem => ItemList[SelectedIndex];

            // The game's selector skips choices that cannot be selected, and wraps.
            public void ExecuteSelectNextItem() => Step(+1);

            public void ExecuteSelectPreviousItem() => Step(-1);

            private void Step(int direction)
            {
                int count = ItemList.Count;
                for (int i = (SelectedIndex + direction + count) % count; i != SelectedIndex; i = (i + direction + count) % count)
                {
                    if (ItemList[i].CanBeSelected)
                    {
                        SelectedIndex = i;
                        return;
                    }
                }
            }
        }

        private sealed class FakeOption
        {
            private float _valueAsFloat;

            public string Name { get; set; } = string.Empty;

            public int OptionType { get; set; }

            public bool IsDisabled { get; set; }

            public bool IsHidden { get; set; }

            public bool ValueAsBoolean { get; set; }

            public float ValueAsFloat
            {
                get => _valueAsFloat;
                set
                {
                    _valueAsFloat = value;
                    ValueAsString = value.ToString(IsDiscrete ? "0" : "0.##", System.Globalization.CultureInfo.InvariantCulture);
                }
            }

            public string ValueAsString { get; set; } = string.Empty;

            public int ValueAsInt { get; set; }

            public float MinRange { get; set; }

            public float MaxRange { get; set; }

            public bool IsDiscrete { get; set; }

            public bool AllowRandomization { get; set; }

            public FakeSelector? Selector { get; set; }

            public FakeHint DescriptionHint { get; } = new FakeHint();

            public string? ComposedDescription { get; set; }

            public FakeTextObject? GetComposedDescription() =>
                ComposedDescription == null ? null : new FakeTextObject(ComposedDescription);

            public void ExecuteRandomize() => ValueAsInt = 424242;
        }

        private sealed class FakeCategory
        {
            public string Name { get; set; } = string.Empty;

            public string DescriptionText { get; set; } = string.Empty;

            public List<FakeOption> Options { get; } = new List<FakeOption>();
        }

        private sealed class FakeStartingOptions
        {
            public bool IsASOShown { get; set; }

            public bool IsDefaultStartSelected { get; set; }

            public bool IsAdvancedStartSelected { get; set; }

            public bool CanConfirmStartType => IsDefaultStartSelected || IsAdvancedStartSelected;

            public string DefaultStartTitle { get; } = "Default Start";

            public string DefaultStartDescription { get; } = "Default starting options, handcrafted and maintained.";

            public string AdvancedStartTitle { get; } = "Advanced Starting Options";

            public string AdvancedStartDescription { get; } = "Tailor your starting options to your liking.";

            public string AdvancedStartSecondaryDescription { get; } =
                "Game balance may be affected. Recommended for experienced players only.";

            public string TitleLabel { get; } = "Advanced Starting Options";

            public List<FakeCategory> Categories { get; } = new List<FakeCategory>();

            public void ExecuteSelectDefaultStart()
            {
                IsDefaultStartSelected = true;
                IsAdvancedStartSelected = false;
            }

            public void ExecuteSelectAdvancedStart()
            {
                IsDefaultStartSelected = false;
                IsAdvancedStartSelected = true;
            }
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

        private static (FakeStartingOptions Host, FakeOption FastMode, FakeOption Seed, FakeOption Scenario, FakeOption Speed, FakeOption Hidden)
            Advanced()
        {
            var host = new FakeStartingOptions { IsASOShown = true };
            var general = new FakeCategory { Name = "General" };
            var fastMode = new FakeOption { Name = "Fast Mode", OptionType = 0 };
            var seed = new FakeOption { Name = "Seed", OptionType = 3, ValueAsInt = 1234, AllowRandomization = true };
            seed.DescriptionHint.HintText = "The seed shapes the world.";
            general.Options.Add(fastMode);
            general.Options.Add(seed);

            var scenarios = new FakeCategory { Name = "World Scenarios", DescriptionText = "United Empire" };
            var selector = new FakeSelector();
            selector.ItemList.Add(new FakeSelectorItem("None"));
            selector.ItemList.Add(new FakeSelectorItem("Last Stand", canBeSelected: false));
            selector.ItemList.Add(new FakeSelectorItem("United Empire"));
            var scenario = new FakeOption { Name = "Scenario", OptionType = 2, Selector = selector };
            var hidden = new FakeOption { Name = "Unifier", OptionType = 2, IsHidden = true, Selector = new FakeSelector() };
            scenarios.Options.Add(scenario);
            scenarios.Options.Add(hidden);

            var modifiers = new FakeCategory { Name = "Global Modifiers" };
            var speed = new FakeOption { Name = "Movement Speed", OptionType = 1, MinRange = 0.5f, MaxRange = 1.5f, IsDisabled = true };
            speed.ValueAsFloat = 1f;
            modifiers.Options.Add(speed);

            host.Categories.Add(general);
            host.Categories.Add(scenarios);
            host.Categories.Add(modifiers);
            return (host, fastMode, seed, scenario, speed, hidden);
        }

        [Fact]
        public void StageOneOffersTheTwoStarts_AndSpaceChoosesOne()
        {
            var host = new FakeStartingOptions();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;

            Assert.Equal(2, source.Count());
            Assert.Equal("Default Start. Default starting options, handcrafted and maintained.", source.TextAt(0));
            Assert.Equal(
                "Advanced Starting Options. Tailor your starting options to your liking. "
                + "Game balance may be affected. Recommended for experienced players only.",
                source.TextAt(1));

            source.ActivateAt(0);
            Assert.True(host.IsDefaultStartSelected);
            Assert.StartsWith("Default Start, selected.", source.TextAt(0));

            source.ActivateAt(1);
            Assert.True(host.IsAdvancedStartSelected);
            Assert.False(host.IsDefaultStartSelected);
            Assert.StartsWith("Advanced Starting Options, selected.", source.TextAt(1));
        }

        [Fact]
        public void StageTwoListsCategoriesAndVisibleOptions_ReadPerType()
        {
            var (host, _, _, _, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;

            Assert.Equal(7, source.Count());
            Assert.Equal("General", source.TextAt(0));
            Assert.Equal("Fast Mode, toggle, off", source.TextAt(1));
            Assert.Equal("Seed, number, 1234", source.TextAt(2));
            Assert.Equal("World Scenarios", source.TextAt(3));
            Assert.Equal("Scenario, selector, None, 1 of 3", source.TextAt(4));
            Assert.Equal("Global Modifiers", source.TextAt(5));
            Assert.Equal("Movement Speed, slider, 1", source.TextAt(6));
            Assert.True(source.IsDisabledAt(6));
            Assert.False(source.IsDisabledAt(1));

            // Round 95: each group's name row is a heading.
            Assert.Equal(RowMarks.Heading, source.MarksAt!(0));
            Assert.Equal(RowMarks.None, source.MarksAt!(1));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(3));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(5));
        }

        /// <summary>The first stage's two starts are plain rows: no headings there.</summary>
        [Fact]
        public void StageOneHasNoHeadings()
        {
            ListSource source = KnownScreens.CreateStartingOptionsSource(new FakeStartingOptions(), _log)!;

            Assert.Equal(RowMarks.None, source.MarksAt!(0));
            Assert.Equal(RowMarks.None, source.MarksAt!(1));
        }

        [Fact]
        public void LeftRightChangeTheFocusedOption_ThroughTheGameOwnSetters()
        {
            var (host, fastMode, _, scenario, speed, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;

            Assert.Equal("on", source.AdjustAt!(1, 1));
            Assert.True(fastMode.ValueAsBoolean);

            scenario.ComposedDescription = "The Empire stands united.";
            Assert.Equal("United Empire, 3 of 3. The Empire stands united.", source.AdjustAt!(4, 1));
            Assert.Equal(2, scenario.Selector!.SelectedIndex);
            Assert.Equal("None, 1 of 3", source.AdjustAt!(4, 1)!.Split('.')[0]);

            speed.IsDisabled = false;
            Assert.Equal("1.1", source.AdjustAt!(6, 1));
            Assert.Equal(1.1f, speed.ValueAsFloat, 3);
            source.AdjustAt!(6, 1);
            source.AdjustAt!(6, 1);
            source.AdjustAt!(6, 1);
            source.AdjustAt!(6, 1);
            source.AdjustAt!(6, 1);
            Assert.Equal("1.5", source.AdjustAt!(6, 1));
        }

        [Fact]
        public void SpaceTogglesAToggle_AndPicksARandomSeed()
        {
            var (host, fastMode, seed, _, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;

            source.ActivateAt(1);
            Assert.True(fastMode.ValueAsBoolean);

            source.ActivateAt(2);
            Assert.Equal(424242, seed.ValueAsInt);
            Assert.Equal("Seed, number, 424242", source.TextAt(2));
            Assert.Equal("Space picks a random seed.", source.AdjustAt!(2, 1));
        }

        [Fact]
        public void PeriodReadsTheChoiceDescription_OrTheOptionHint_OrTheCategorySummary()
        {
            var (host, _, seed, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;
            scenario.ComposedDescription = "No scenario: the classic Calradia.";

            Assert.Equal("The seed shapes the world.", KnownScreens.InspectStartingOption(source.ItemAt!(2)!, _log));
            Assert.StartsWith("No scenario: the classic Calradia.", KnownScreens.InspectStartingOption(source.ItemAt!(4)!, _log));
            Assert.Equal("United Empire", KnownScreens.InspectStartingOption(source.ItemAt!(3)!, _log));
            Assert.Same(seed, source.ItemAt!(2));
        }

        /// <summary>
        /// Round 129, from a session's log: Right on the Type row went from the first of
        /// seven choices to the fifth. Read from the game's code and prefab (v1.5.7): the
        /// dropdown lists every choice, one that cannot be chosen is greyed there, and the
        /// pointer on it shows why (SelectorItemVM.CanBeSelected and Hint,
        /// Standard.DropdownWithHorizontalControl). The arrows step over such a choice, in
        /// the game and here, so Period names it, in the words of a row that is disabled.
        /// </summary>
        [Fact]
        public void PeriodOnASelectorNamesEachChoiceThatCannotBeChosen_WithTheGameOwnReason()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;
            scenario.ComposedDescription = "No scenario: the classic Calradia.";
            scenario.Selector!.ItemList[1].Hint = new FakeHint("Win a campaign to unlock this scenario.");
            scenario.Selector.ItemList.Add(new FakeSelectorItem("Invasion", canBeSelected: false));

            Assert.Equal(
                "No scenario: the classic Calradia. Last Stand, disabled: Win a campaign to unlock this scenario. "
                + "Invasion, disabled",
                KnownScreens.InspectStartingOption(source.ItemAt!(4)!, _log));
        }

        [Fact]
        public void ASelectorWhoseChoicesCanAllBeChosen_ReadsItsDescriptionOnly()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;
            scenario.ComposedDescription = "No scenario: the classic Calradia.";
            scenario.Selector!.ItemList.RemoveAt(1);

            Assert.Equal("No scenario: the classic Calradia.", KnownScreens.InspectStartingOption(source.ItemAt!(4)!, _log));
        }

        /// <summary>Nothing to read is nothing, not an empty line.</summary>
        [Fact]
        public void ASelectorWithNothingToSay_ReadsNothing()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;
            scenario.Selector!.ItemList.RemoveAt(1);

            Assert.Null(KnownScreens.InspectStartingOption(source.ItemAt!(4)!, _log));
        }

        /// <summary>Where the chosen item has no description, the option's own hint is read, as before round 129.</summary>
        [Fact]
        public void ASelectorWhoseChoiceHasNoDescription_ReadsTheOptionHint_AndThenWhatCannotBeChosen()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;
            scenario.DescriptionHint.HintText = "How the world begins.";

            Assert.Equal("How the world begins. Last Stand, disabled", KnownScreens.InspectStartingOption(source.ItemAt!(4)!, _log));
        }

        /// <summary>A selector without a description of its own still names what cannot be chosen.</summary>
        [Fact]
        public void ASelectorWithoutADescription_StillNamesWhatCannotBeChosen()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, _log)!;

            Assert.Equal("Last Stand, disabled", KnownScreens.InspectStartingOption(source.ItemAt!(4)!, _log));
        }

        private const string StartScreenType = "SandBox.ViewModelCollection.CampaignStartingOptions.CampaignStartingOptionsVM";
        private const string MainMenuType = "TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM";

        /// <summary>
        /// The real registrations of the start screen and of the main menu, filed under
        /// the fakes' types, so what the mod declares of the two runs through the real
        /// coordinator.
        /// </summary>
        private (NarrationCoordinator Coordinator, FakeScreenReader Reader) StartScreenAndMainMenu()
        {
            var real = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(real);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeStartingOptions).FullName!, real.Find(StartScreenType)!);
            registry.Register(typeof(FakeMenuViewModel).FullName!, real.Find(MainMenuType)!);
            var reader = new FakeScreenReader();
            return (new NarrationCoordinator(reader, registry, _log), reader);
        }

        private static FakeMenuViewModel MainMenu()
        {
            var menu = new FakeMenuViewModel();
            menu.MenuOptions.Add(new FakeMenuOption("Saved Games"));
            menu.MenuOptions.Add(new FakeMenuOption("SandBox"));
            return menu;
        }

        /// <summary>
        /// Round 129, from a session's log and the game's code (v1.5.7,
        /// SandBoxViewSubModule.OnBeforeInitialModuleScreenSetAsRoot): Escape on the first
        /// stage of character creation leads back to the main menu, and when the advanced
        /// options were changed the game puts the start screen up again first, in front of
        /// the menu and with the keyboard. The menu, which loads after it, took the mod's
        /// keys: the arrows read a menu that lay behind.
        /// </summary>
        [Fact]
        public void BroughtBackBeforeTheMainMenu_TheStartScreenKeepsTheKeys()
        {
            var (coordinator, reader) = StartScreenAndMainMenu();
            coordinator.OnMovieLoaded("CampaignStartingOptionsScreen", new FakeStartingOptions());
            int spoken = reader.Announced.Count;

            coordinator.OnMovieLoaded("InitialScreen", MainMenu());

            Assert.Equal(spoken, reader.Announced.Count);
            coordinator.MoveNext();
            Assert.StartsWith("Default Start.", reader.Announced.Last().Text);
        }

        /// <summary>The menu behind it speaks when the start screen is gone, and has the keys then.</summary>
        [Fact]
        public void WhenTheStartScreenCloses_TheMainMenuBehindItSpeaks()
        {
            var (coordinator, reader) = StartScreenAndMainMenu();
            bool open = true;
            coordinator.OnMovieLoaded("CampaignStartingOptionsScreen", new FakeStartingOptions(), isAlive: () => open);
            coordinator.OnMovieLoaded("InitialScreen", MainMenu());
            int spoken = reader.Announced.Count;

            open = false;
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(spoken + 1, reader.Announced.Count);
            Assert.Equal("Main menu", reader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.Equal("Saved Games, 1 of 2", reader.Announced.Last().Text);
        }

        /// <summary>The usual order, the menu first and the start screen from its SandBox entry, stays as it was.</summary>
        [Fact]
        public void OpenedFromTheMainMenu_TheStartScreenTakesTheKeys()
        {
            var (coordinator, reader) = StartScreenAndMainMenu();
            coordinator.OnMovieLoaded("InitialScreen", MainMenu());

            coordinator.OnMovieLoaded("CampaignStartingOptionsScreen", new FakeStartingOptions());

            Assert.StartsWith("Campaign start. Up and down browse the two ways to start.", reader.Announced.Last().Text);
            coordinator.MoveNext();
            Assert.StartsWith("Default Start.", reader.Announced.Last().Text);
        }
    }
}

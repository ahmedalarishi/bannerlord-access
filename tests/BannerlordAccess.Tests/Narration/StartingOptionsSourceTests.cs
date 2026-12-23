using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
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
    /// Each fake names the game type it stands for, and a warning from the builder fails
    /// the test, so every name the screen reads is held to the game (round 129: a choice
    /// that cannot be chosen is told by one of those names).
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class StartingOptionsSourceTests : ScreenBuilderTests
    {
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

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorVM`1")]
        private sealed class FakeSelector
        {
            public List<FakeSelectorItem> ItemList { get; } = new List<FakeSelectorItem>();

            public int SelectedIndex { get; set; }

            public FakeSelectorItem SelectedItem => ItemList[SelectedIndex];

            // How often one of the game's two arrow methods was called.
            [OnlyInTheFake]
            public int Steps { get; private set; }

            // A step that does not take: the method is called and the choice stays.
            [OnlyInTheFake]
            public bool Stuck { get; set; }

            // The game's selector skips choices that cannot be selected, and wraps.
            public void ExecuteSelectNextItem() => Step(+1);

            public void ExecuteSelectPreviousItem() => Step(-1);

            private void Step(int direction)
            {
                Steps++;
                if (Stuck)
                {
                    return;
                }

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

        [StandsFor("SandBox.ViewModelCollection.CampaignStartingOptions.StartingOptionVM")]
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

            [OnlyInTheFake]
            public string? ComposedDescription { get; set; }

            public FakeTextObject? GetComposedDescription() =>
                ComposedDescription == null ? null : new FakeTextObject(ComposedDescription);

            public void ExecuteRandomize() => ValueAsInt = 424242;
        }

        [StandsFor("SandBox.ViewModelCollection.CampaignStartingOptions.StartingOptionCategoryVM")]
        private sealed class FakeCategory
        {
            public string Name { get; set; } = string.Empty;

            public string DescriptionText { get; set; } = string.Empty;

            public List<FakeOption> Options { get; } = new List<FakeOption>();
        }

        [StandsFor("SandBox.ViewModelCollection.CampaignStartingOptions.CampaignStartingOptionsVM")]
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
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;

            Assert.Equal(2, source.Count());
            Assert.Equal("Default Start. Default starting options, handcrafted and maintained.", source.TextAt(0));
            Assert.Equal(
                "Advanced Starting Options. Tailor your starting options to your liking. "
                + "Game balance may be affected. Recommended for experienced players only.",
                source.TextAt(1));

            new ListNavigator(source).Activate(0);
            Assert.True(host.IsDefaultStartSelected);
            Assert.StartsWith("Default Start, selected.", source.TextAt(0));

            new ListNavigator(source).Activate(1);
            Assert.True(host.IsAdvancedStartSelected);
            Assert.False(host.IsDefaultStartSelected);
            Assert.StartsWith("Advanced Starting Options, selected.", source.TextAt(1));
        }

        /// <summary>
        /// The translation's trial (round 129): with the game's texts in German, a chosen
        /// start is said chosen in German. The start's own words come from the game.
        /// </summary>
        [Fact]
        public void InGerman_AChosenStart_IsSaidChosenInGerman()
        {
            var host = new FakeStartingOptions();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            new ListNavigator(source).Activate(0);

            using (SpokenLanguage.German())
            {
                Assert.StartsWith("Default Start, ausgewählt.", source.TextAt(0));
            }
        }

        /// <summary>
        /// The translation's trial (round 129): in German the walk's words and the places of
        /// the choices are German. What kind of option it is came with the next family
        /// (round 131).
        /// </summary>
        [Fact]
        public void InGerman_TheWalkAndTheChoicesSayTheirPlaceInGerman()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            scenario.Selector!.ItemList[1] = new FakeSelectorItem(string.Empty, canBeSelected: false)
            {
                Hint = new FakeHint("Gewinnt zuerst eine Kampagne."),
            };

            using (SpokenLanguage.German())
            {
                Assert.Equal("Scenario, Auswahl, None, 1 von 3", source.TextAt(4));
                Assert.Equal("Unbenannte Auswahl, deaktiviert: Gewinnt zuerst eine Kampagne, 2 von 3", source.AdjustAt!(4, 1));
            }
        }

        /// <summary>
        /// The translation's second family (round 131): in German each option says what kind
        /// it is in German, and a switch its state, when it is read and when it changes. The
        /// options' own names and values are the game's.
        /// </summary>
        [Fact]
        public void InGerman_EachOptionSaysItsKind_AndASwitchItsState()
        {
            var (host, fastMode, _, _, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;

            using (SpokenLanguage.German())
            {
                Assert.Equal("Fast Mode, Umschalter, aus", source.TextAt(1));
                Assert.Equal("Seed, Zahl, 1234", source.TextAt(2));
                Assert.Equal("Scenario, Auswahl, None, 1 von 3", source.TextAt(4));
                Assert.Equal("Movement Speed, Schieberegler, 1", source.TextAt(6));
                Assert.Equal("ein", source.AdjustAt!(1, 1));
                Assert.True(fastMode.ValueAsBoolean);
            }
        }

        [Fact]
        public void StageTwoListsCategoriesAndVisibleOptions_ReadPerType()
        {
            var (host, _, _, _, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;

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
            Assert.Equal("No action here.", new ListNavigator(source).Activate(0).Announcement);
        }

        /// <summary>The translation's fifth family (round 139): in German, an option past the end has a German name.</summary>
        [Fact]
        public void InGerman_ARowPastTheEnd_IsAnUnnamedOptionInGerman()
        {
            var (host, _, _, _, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;

            using (SpokenLanguage.German())
            {
                Assert.Equal("Unbenannte Option", source.TextAt(source.Count()));
            }
        }

        /// <summary>A row asked for past the end of the options, or before their start, has a name of the mod's own.</summary>
        [Fact]
        public void StageTwo_ARowPastTheEnd_ReadsAsAnUnnamedOption()
        {
            var (host, _, _, _, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;

            Assert.Equal("Unnamed option", source.TextAt(source.Count()));
            Assert.Equal("Unnamed option", source.TextAt(-1));
        }

        /// <summary>The first stage's two starts are plain rows: no headings there.</summary>
        [Fact]
        public void StageOneHasNoHeadings()
        {
            ListSource source = KnownScreens.CreateStartingOptionsSource(new FakeStartingOptions(), Log)!;

            Assert.Equal(RowMarks.None, source.MarksAt!(0));
            Assert.Equal(RowMarks.None, source.MarksAt!(1));
        }

        [Fact]
        public void LeftRightChangeTheFocusedOption_ThroughTheGameOwnSetters()
        {
            var (host, fastMode, _, scenario, speed, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;

            Assert.Equal("on", source.AdjustAt!(1, 1));
            Assert.True(fastMode.ValueAsBoolean);

            scenario.ComposedDescription = "The Empire stands united.";
            // Left from the first choice goes round to the last, as the game's arrow does.
            Assert.Equal("United Empire, 3 of 3. The Empire stands united.", source.AdjustAt!(4, -1));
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
        public void ASliderGoesOnWhileHeld_AndNoOtherOption()
        {
            ListSource source = KnownScreens.CreateStartingOptionsSource(Advanced().Item1, Log)!;

            Assert.Equal(Spoken(source).Where(row => row.Contains(", slider, ")), RowsThatGoOn(source));
            Assert.NotEmpty(RowsThatGoOn(source));
            Assert.Empty(RowsThatGoOn(KnownScreens.CreateStartingOptionsSource(new FakeStartingOptions(), Log)!));
        }

        /// <summary>Space has nothing to press on a slider or a selector, and says what changes it (round 162). Before, it read the row again.</summary>
        [Fact]
        public void OnASliderAndASelector_SpaceSaysWhatChangesThem()
        {
            var (host, _, seed, _, speed, _) = Advanced();
            speed.IsDisabled = false;
            var navigator = new ListNavigator(KnownScreens.CreateStartingOptionsSource(host, Log)!);

            Assert.Equal("Left and Right change it.", navigator.Activate(4).Announcement);
            Assert.Equal("Left and Right change it.", navigator.Activate(6).Announcement);

            // A number that the game does not draw by itself cannot be changed yet.
            seed.AllowRandomization = false;
            Assert.Equal("No action here.", navigator.Activate(2).Announcement);
        }

        [Fact]
        public void SpaceTogglesAToggle_AndPicksARandomSeed()
        {
            var (host, fastMode, seed, _, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;

            new ListNavigator(source).Activate(1);
            Assert.True(fastMode.ValueAsBoolean);

            new ListNavigator(source).Activate(2);
            Assert.Equal(424242, seed.ValueAsInt);
            Assert.Equal("Seed, number, 424242", source.TextAt(2));
            Assert.Equal("Space picks a random seed.", source.AdjustAt!(2, 1));
        }

        [Fact]
        public void PeriodReadsTheChoiceDescription_OrTheOptionHint_OrTheCategorySummary()
        {
            var (host, _, seed, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            scenario.ComposedDescription = "No scenario: the classic Calradia.";

            Assert.Equal("The seed shapes the world.", KnownScreens.InspectStartingOption(source.ItemAt!(2)!, Log));
            Assert.Equal("No scenario: the classic Calradia.", KnownScreens.InspectStartingOption(source.ItemAt!(4)!, Log));
            Assert.Equal("United Empire", KnownScreens.InspectStartingOption(source.ItemAt!(3)!, Log));
            Assert.Same(seed, source.ItemAt!(2));
        }

        /// <summary>
        /// Round 129, from a session's log and then the owner's ruling. Right on the Type
        /// row went from the first of seven choices to the fifth. Read from the game's code
        /// and prefab (v1.5.7): the dropdown lists every choice, one that cannot be chosen
        /// is greyed there, and the pointer on it shows why (SelectorItemVM.CanBeSelected
        /// and Hint, Standard.DropdownWithHorizontalControl). The game's arrows step over
        /// such a choice. Left and Right here stop on it: it is said in the words of a row
        /// that is disabled, and the game keeps the choice it has.
        /// </summary>
        [Fact]
        public void RightStopsOnAChoiceThatCannotBeChosen_SaysTheGameOwnReason_AndTheGameKeepsItsChoice()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            scenario.Selector!.ItemList[1].Hint = new FakeHint("Win a campaign to unlock this scenario.");

            Assert.Equal("Last Stand, disabled: Win a campaign to unlock this scenario, 2 of 3", source.AdjustAt!(4, 1));

            Assert.Equal(0, scenario.Selector.SelectedIndex);
            Assert.Equal(0, scenario.Selector.Steps);
            Assert.Equal("Scenario, selector, None, 1 of 3", source.TextAt(4));
        }

        /// <summary>The next press goes on to the choice the game's own arrow would have gone to.</summary>
        [Fact]
        public void RightFromAClosedChoice_ChoosesTheNextOneThatCanBeChosen()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            scenario.ComposedDescription = "The Empire stands united.";
            source.AdjustAt!(4, 1);

            Assert.Equal("United Empire, 3 of 3. The Empire stands united.", source.AdjustAt!(4, 1));

            Assert.Equal(2, scenario.Selector!.SelectedIndex);
            Assert.Equal(1, scenario.Selector.Steps);
        }

        /// <summary>Back from a closed choice to the chosen one: it is read, and nothing is asked of the game.</summary>
        [Fact]
        public void LeftFromAClosedChoice_ReadsTheChosenOneAgain_AndAsksNothingOfTheGame()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            scenario.ComposedDescription = "No scenario: the classic Calradia.";
            source.AdjustAt!(4, 1);

            Assert.Equal("None, 1 of 3. No scenario: the classic Calradia.", source.AdjustAt!(4, -1));

            Assert.Equal(0, scenario.Selector!.SelectedIndex);
            Assert.Equal(0, scenario.Selector.Steps);
        }

        /// <summary>A closed choice without a reason of the game's is plainly disabled.</summary>
        [Fact]
        public void AClosedChoiceWithoutAReason_IsPlainlyDisabled()
        {
            var (host, _, _, _, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;

            Assert.Equal("Last Stand, disabled, 2 of 3", source.AdjustAt!(4, 1));
        }

        /// <summary>
        /// A row like the Type row of the owner's log: the first choice is chosen and the
        /// next three are closed. Each press is one choice, and the fourth press chooses
        /// the fifth, the one the game's own arrow goes to. The way back is the same.
        /// </summary>
        [Fact]
        public void ThreeClosedChoicesInARow_AreEachStoppedOn_BeforeTheNextOpenOneIsChosen()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            FakeSelector type = scenario.Selector!;
            type.ItemList.Clear();
            type.ItemList.Add(new FakeSelectorItem("Default"));
            foreach (string closed in new[] { "King", "Vassal", "Mercenary" })
            {
                type.ItemList.Add(new FakeSelectorItem(closed, canBeSelected: false) { Hint = new FakeHint("Play as one first.") });
            }

            type.ItemList.Add(new FakeSelectorItem("Trader"));

            Assert.Equal("King, disabled: Play as one first, 2 of 5", source.AdjustAt!(4, 1));
            Assert.Equal("Vassal, disabled: Play as one first, 3 of 5", source.AdjustAt!(4, 1));
            Assert.Equal("Mercenary, disabled: Play as one first, 4 of 5", source.AdjustAt!(4, 1));
            Assert.Equal(0, type.SelectedIndex);
            Assert.Equal("Trader, 5 of 5", source.AdjustAt!(4, 1));
            Assert.Equal(4, type.SelectedIndex);

            Assert.Equal("Mercenary, disabled: Play as one first, 4 of 5", source.AdjustAt!(4, -1));
            Assert.Equal("Vassal, disabled: Play as one first, 3 of 5", source.AdjustAt!(4, -1));
            Assert.Equal("King, disabled: Play as one first, 2 of 5", source.AdjustAt!(4, -1));
            Assert.Equal(4, type.SelectedIndex);
            Assert.Equal("Default, 1 of 5", source.AdjustAt!(4, -1));
            Assert.Equal(0, type.SelectedIndex);
            Assert.Equal(2, type.Steps);
        }

        /// <summary>
        /// Where the game's next and previous arrows lead to different open choices, Right
        /// goes the way of the next one and Left the way of the previous one, also from a
        /// closed choice and round the ends. In a list with two open choices both arrows
        /// lead to the same one (round 129: a break on purpose showed it).
        /// </summary>
        [Fact]
        public void RightAndLeftGoTheWayOfTheGameOwnArrows_WhereTheTwoLeadToDifferentChoices()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            FakeSelector type = scenario.Selector!;
            type.ItemList.Clear();
            type.ItemList.Add(new FakeSelectorItem("Default"));
            type.ItemList.Add(new FakeSelectorItem("King", canBeSelected: false));
            type.ItemList.Add(new FakeSelectorItem("Trader"));
            type.ItemList.Add(new FakeSelectorItem("Smith"));

            Assert.Equal("Smith, 4 of 4", source.AdjustAt!(4, -1));
            Assert.Equal(3, type.SelectedIndex);

            Assert.Equal("Default, 1 of 4", source.AdjustAt!(4, 1));
            Assert.Equal(0, type.SelectedIndex);

            Assert.Equal("King, disabled, 2 of 4", source.AdjustAt!(4, 1));
            Assert.Equal("Trader, 3 of 4", source.AdjustAt!(4, 1));
            Assert.Equal(2, type.SelectedIndex);

            Assert.Equal("King, disabled, 2 of 4", source.AdjustAt!(4, -1));
            Assert.Equal("Default, 1 of 4", source.AdjustAt!(4, -1));
            Assert.Equal(0, type.SelectedIndex);
            Assert.Equal(4, type.Steps);
        }

        /// <summary>
        /// Where every other choice is closed, the walk goes round and comes back to the
        /// chosen one. The game's own arrow is never asked: with nothing to choose it
        /// would have nothing to stop at.
        /// </summary>
        [Fact]
        public void WhereOnlyTheChosenOneIsOpen_TheWalkGoesRound_AndAsksNothingOfTheGame()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            FakeSelector selector = scenario.Selector!;
            selector.ItemList.RemoveAt(2);

            Assert.Equal("Last Stand, disabled, 2 of 2", source.AdjustAt!(4, 1));
            Assert.Equal("None, 1 of 2", source.AdjustAt!(4, 1));
            Assert.Equal("Last Stand, disabled, 2 of 2", source.AdjustAt!(4, -1));

            Assert.Equal(0, selector.Steps);
            Assert.Equal(0, selector.SelectedIndex);
        }

        /// <summary>
        /// The row itself always reads the game's choice. So the walk through the choices
        /// starts from that choice again once the cursor has left the row and come back:
        /// the real coordinator tells the list where the cursor lands.
        /// </summary>
        [Fact]
        public void AfterTheCursorLeftTheRow_TheWalkStartsFromTheChosenOneAgain()
        {
            var (coordinator, reader, scenario) = OnTheScenarioRow();
            TheWalkStartsFromTheChosenOne(coordinator, reader, scenario);

            coordinator.MoveNext();
            coordinator.MovePrevious();

            TheWalkStartsFromTheChosenOne(coordinator, reader, scenario);
        }

        /// <summary>Reading the row again is leaving and coming back: the row says the game's choice, and the walk starts there.</summary>
        [Fact]
        public void AfterTheRowWasReadAgain_TheWalkStartsFromTheChosenOneAgain()
        {
            var (coordinator, reader, scenario) = OnTheScenarioRow();
            coordinator.AdjustCurrent(1);

            coordinator.ReadCurrent();

            TheWalkStartsFromTheChosenOne(coordinator, reader, scenario);
        }

        /// <summary>The real coordinator on the advanced options, with the cursor on the Scenario row.</summary>
        private (NarrationCoordinator Coordinator, FakeScreenReader Reader, FakeOption Scenario) OnTheScenarioRow()
        {
            var (coordinator, reader) = StartScreenAndMainMenu();
            var (host, _, _, scenario, _, _) = Advanced();
            coordinator.OnMovieLoaded("CampaignStartingOptionsScreen", host);
            for (int row = 0; row < 5; row++)
            {
                coordinator.MoveNext();
            }

            return (coordinator, reader, scenario);
        }

        /// <summary>The row reads the game's choice, and Right goes from it to the closed choice after it, choosing nothing.</summary>
        private static void TheWalkStartsFromTheChosenOne(NarrationCoordinator coordinator, FakeScreenReader reader, FakeOption scenario)
        {
            Assert.StartsWith("Scenario, selector, None, 1 of 3", reader.Announced.Last().Text);
            coordinator.AdjustCurrent(1);

            Assert.Equal("Last Stand, disabled, 2 of 3", reader.Announced.Last().Text);
            Assert.Equal(0, scenario.Selector!.SelectedIndex);
        }

        /// <summary>
        /// The game can move its own choice (v1.5.7: StartingOptionVM.UpdateOptionState
        /// does, when the chosen one closes). The walk belongs to the choice it started
        /// from, so the next press starts from where the game stands now.
        /// </summary>
        [Fact]
        public void WhenTheGameMovesItsChoiceUnderTheWalk_TheNextPressStartsFromTheGameChoice()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            source.AdjustAt!(4, 1);
            scenario.Selector!.SelectedIndex = 2;

            Assert.Equal("None, 1 of 3", source.AdjustAt!(4, 1));

            Assert.Equal(0, scenario.Selector.SelectedIndex);
        }

        /// <summary>
        /// What is said after the game's own step is what the game then has, read anew. A
        /// step that did not take is not announced as taken.
        /// </summary>
        [Fact]
        public void WhenTheGameStepDoesNotTake_TheChoiceTheGameStillHasIsRead()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            scenario.Selector!.Stuck = true;

            Assert.Equal("None, 1 of 3", source.AdjustAt!(4, -1));

            Assert.Equal(1, scenario.Selector.Steps);
        }

        /// <summary>
        /// Period reads the description and nothing else. That it once listed the closed
        /// choices was this round's first answer, and the owner chose the stops in its place.
        /// </summary>
        [Fact]
        public void PeriodOnASelector_ReadsItsDescription_AndDoesNotListTheClosedChoices()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            scenario.ComposedDescription = "No scenario: the classic Calradia.";
            scenario.Selector!.ItemList[1].Hint = new FakeHint("Win a campaign to unlock this scenario.");

            Assert.Equal("No scenario: the classic Calradia.", KnownScreens.InspectStartingOption(source.ItemAt!(4)!, Log));
        }

        /// <summary>Where the chosen item has no description, the option's own hint is read.</summary>
        [Fact]
        public void ASelectorWhoseChoiceHasNoDescription_ReadsTheOptionHint()
        {
            var (host, _, _, scenario, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;
            scenario.DescriptionHint.HintText = "How the world begins.";

            Assert.Equal("How the world begins.", KnownScreens.InspectStartingOption(source.ItemAt!(4)!, Log));
        }

        /// <summary>Nothing to read is nothing, not an empty line.</summary>
        [Fact]
        public void ASelectorWithNothingToSay_ReadsNothing()
        {
            var (host, _, _, _, _, _) = Advanced();
            ListSource source = KnownScreens.CreateStartingOptionsSource(host, Log)!;

            Assert.Null(KnownScreens.InspectStartingOption(source.ItemAt!(4)!, Log));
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
            return (new NarrationCoordinator(reader, registry, Log), reader);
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

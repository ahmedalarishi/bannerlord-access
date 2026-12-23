using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The town management screen (round 152, the owner's note that it was silent): "Manage
    /// town" in the town menu, "Manage castle" in the castle menu. Its parts top to bottom as
    /// one list, read from TownManagementVM and the TownManagement prefabs (v1.5.7): the
    /// shops, the villages, the governor, the eight numbers, the reserve, the projects, the
    /// daily defaults, the queue, and Done. Every change holds at once, as in the game.
    /// </summary>
    public sealed class TownManagementTests : ScreenBuilderTests
    {
        private const string Screen = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementVM";

        private static readonly string[] TheTown =
        {
            "Shops in Settlement",
            "Brewery",
            "Pottery Shop",
            "Consumption",
            "Bound village(s)",
            "Ilvia",
            "Hertogea",
            "Governor: Aldric",
            "Settlement Tax: 152",
            "Construction: 12",
            "Prosperity: 4520 (+2)",
            "Food: 30 (-1)",
            "Loyalty: 22 (-1), warning",
            "Security: 40",
            "Militia: 51 (+1)",
            "Garrison: 120",
            "Reserve: 500. Boosting a project adds +30 construction and costs 60 denars / day.",
            "Add gold to the reserve: 0 of 5432",
            "Projects",
            "Granary, level 1, Completion: 3 Days (45%), Granary explained.",
            "Walls, level 2, In Queue: 1 (10%), Walls explained.",
            "Barracks, level 0 (30%), Barracks explained.",
            "Marketplace, level 3, Marketplace explained.",
            "Daily Defaults",
            "Training, selected, Training explained.",
            "Festival, Festival explained.",
            "(Daily defaults become active when there are no projects under construction)",
            "Queue",
            "Granary, Completion: 3 Days (45%)",
            "Walls, In Queue: 1",
            "Daily Defaults: Training",
            "Done",
        };

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame, tooltips: new FakeGameTooltips());
            return registry.Find(Screen)!;
        }

        private static ScreenDescriptor GovernorList() => Descriptor().AutoPopups!.Single().Descriptor;

        private ListSource Source(FakeTownManagement town) => Descriptor().CustomListSource!(town, Log)!;

        private ListSource Governors(FakeTownManagement town) =>
            GovernorList().PopupListSource!(town.GovernorSelection, town, Log)!;

        private static int At(ListSource source, string row)
        {
            string[] rows = Rows(source);
            int index = Array.IndexOf(rows, row);
            Assert.True(index >= 0, $"No row '{row}' among: {string.Join(" | ", rows)}");
            return index;
        }

        private static ActivationResult Press(ListSource source, string row) => new ListNavigator(source).Activate(At(source, row));

        private static string? Second(ListSource source, string row) => source.AlternateAt!(At(source, row));

        private static string? Step(ListSource source, string row, int direction) => source.AdjustAt!(At(source, row), direction);

        private string? Period(ListSource source, string row) =>
            Descriptor().ItemInspect!(source.ItemAt!(At(source, row))!, Log);

        /// <summary>Down until the cursor stands on the row.</summary>
        private static void MoveTo(ScreenInPlay play, string row)
        {
            for (int step = 0; step < 60; step++)
            {
                if (play.Said(play.Keys.MoveNext).Any(line => line.StartsWith(row, StringComparison.Ordinal)))
                {
                    return;
                }
            }

            throw new InvalidOperationException($"The cursor never came to '{row}'.");
        }

        private ScreenInPlay Play(FakeTownManagement town)
        {
            var play = new ScreenInPlay(Descriptor(), town, Log);
            town.Reports = play.Report;
            return play;
        }

        // ---- what the list holds ----

        [Fact]
        public void TheScreen_IsOneList_FromTheShopsDownToDone()
        {
            Assert.Equal(TheTown, Rows(Source(new FakeTownManagement())));
        }

        /// <summary>The prefab shows the shops and the consumption for a town only; a castle has its villages too.</summary>
        [Fact]
        public void ACastle_ShowsItsVillages_ButNoShopsAndNoConsumption()
        {
            var castle = new FakeTownManagement { IsTown = false };

            Assert.Equal(
                new[] { "Bound village(s)", "Ilvia", "Hertogea", "Governor: Aldric" },
                Rows(Source(castle)).Take(4));
        }

        [Fact]
        public void TheHeadings_AreHeadings_AndTheBigPartsStartASection()
        {
            ListSource source = Source(new FakeTownManagement());
            RowMarks[] marks = Marks(source);
            string[] rows = Rows(source);

            Assert.Equal(
                new[] { "Shops in Settlement", "Bound village(s)", "Projects", "Daily Defaults", "Queue" },
                rows.Where((_, index) => (marks[index] & RowMarks.Heading) != 0));
            Assert.Equal(
                new[] { "Governor: Aldric", "Settlement Tax: 152", "Reserve: 500. Boosting a project adds +30 construction and costs 60 denars / day.", "Done" },
                rows.Where((_, index) => (marks[index] & RowMarks.SectionStart) != 0));
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            var town = new FakeTownManagement();
            AssertEveryRowHasAnIdentityOfItsOwn(Source(town));
            AssertEveryRowHasAnIdentityOfItsOwn(Governors(town));
        }

        /// <summary>The frame's title is the game's "Manage"; the mod's name for the screen is for the log.</summary>
        [Fact]
        public void TheOpening_IsTheFramesTitle_AndTheHint()
        {
            var play = Play(new FakeTownManagement());

            Assert.Equal($"Manage. {Descriptor().AttachHint}", Assert.Single(play.Opening));
        }

        [Fact]
        public void TheHint_SaysWhatTheKeysDo()
        {
            Assert.Equal(
                "Up and down browse, Space chooses. On a project Space adds it to the queue or takes it out, "
                + "U makes it the active one, and in the queue Left and Right move it. "
                + "On the gold for the reserve, Left and Right set the amount, and Space adds it. "
                + "Period reads more. Every change holds at once; Escape closes.",
                Descriptor().AttachHint);
        }

        /// <summary>
        /// Round 163, the owner's choice: the game closes the whole screen with Enter, from its list
        /// of governors too, and nothing is left to confirm. The key is taken from it for the row.
        /// </summary>
        [Fact]
        public void Enter_IsTakenFromTheGame_OnTheScreenAndInItsListOfGovernors()
        {
            Assert.All(
                new[] { Descriptor(), GovernorList() },
                screen => Assert.Equal((true, true), (screen.SuppressEnterActivation, screen.TakesScreenKeys)));
            Assert.Equal("Up and down browse, Space chooses. Escape closes the list.", GovernorList().AttachHint);
        }

        [Fact]
        public void EnterOnTheGovernor_OpensTheList_AndOnANameThereItChooses()
        {
            var town = new FakeTownManagement();
            ScreenInPlay play = Play(town);
            MoveTo(play, "Governor: Aldric");

            play.SaidAtEnter();
            Assert.True(town.IsSelectingGovernor);

            MoveTo(play, "Gudra");
            play.SaidAtEnter();
            Assert.False(town.IsSelectingGovernor);
            Assert.Equal(1, town.GovernorSelection.AvailableGovernors[2].Questions);
        }

        // ---- the shops, the villages, the consumption ----

        /// <summary>
        /// Round 164: the mouse shows the game's tooltip over a shop, whose it is and what it makes of
        /// what, and over a village, the one the map shows. Both are pictures with nothing to press.
        /// </summary>
        [Fact]
        public void PeriodOnAShopOrAVillage_ReadsTheGamesTooltipOverIt_AndThereIsNothingToPress()
        {
            var town = new FakeTownManagement();
            ScreenInPlay play = Play(town);
            MoveTo(play, "Brewery");

            Assert.Equal(new[] { "The workshop Brewery ()" }, play.SaidAt(Key.Period));
            MoveTo(play, "Ilvia");
            Assert.Equal(new[] { "The settlement Ilvia ()" }, play.SaidAt(Key.Period));
            Assert.Equal("No action here.", Press(Source(town), "Brewery").Announcement);
        }

        /// <summary>A place where no workshop stands: the game has no tooltip over it, and asks for none.</summary>
        [Fact]
        public void PeriodOnAnEmptyShop_HasNoDetails()
        {
            var town = new FakeTownManagement();
            town.Shops[0].IsEmpty = true;
            ScreenInPlay play = Play(town);
            MoveTo(play, "Brewery");

            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
        }

        [Fact]
        public void PeriodOnTheConsumption_ReadsItsTooltip()
        {
            Assert.Equal("Consumption. Grain: 3", Period(Source(new FakeTownManagement()), "Consumption"));
        }

        /// <summary>The icon has no words on the screen: the row says its tooltip's title, the game's word for it.</summary>
        [Fact]
        public void TheConsumption_IsCalledByItsTooltipsTitle()
        {
            var town = new FakeTownManagement
            {
                ConsumptionTooltip = new FakeBasicTooltip(() => new List<object> { FakeTooltipRow.Title("Verbrauch") }),
            };

            Assert.Contains("Verbrauch", Rows(Source(town)));
        }

        // ---- the governor ----

        /// <summary>With no governor the game shows a plus and no name; its list's first choice is "None".</summary>
        [Fact]
        public void WithNoGovernor_TheRowSaysTheListsFirstChoice()
        {
            var town = new FakeTownManagement { CurrentGovernor = new FakeHeroVM() };

            Assert.Contains("Governor: None", Rows(Source(town)));
        }

        [Fact]
        public void WhileTheNewGovernorIsOnTheWay_TheRowIsGrey_WithTheGamesReason()
        {
            var town = new FakeTownManagement
            {
                CurrentGovernor = new FakeHeroVM("Gudra"),
                IsGovernorSelectionEnabled = false,
                GovernorSelectionDisabledHint = new FakeHint("Gudra is on the way to be the new governor of Lyron"),
            };

            ActivationResult pressed = Press(Source(town), "Governor: Gudra");

            Assert.False(pressed.Activated);
            Assert.Equal("Governor: Gudra, disabled: Gudra is on the way to be the new governor of Lyron", pressed.Announcement);
            Assert.False(town.IsSelectingGovernor);
        }

        [Fact]
        public void PeriodOnTheGovernor_ReadsTheGovernorsEffects()
        {
            Assert.Equal("Aldric governs: +1 Security", Period(Source(new FakeTownManagement()), "Governor: Aldric"));
        }

        [Fact]
        public void SpaceOnTheGovernor_OpensTheGamesList()
        {
            var town = new FakeTownManagement();
            ScreenInPlay play = Play(town);
            MoveTo(play, "Governor: Aldric");

            string[] said = play.SaidAt(Key.Space);

            Assert.True(town.IsSelectingGovernor);
            Assert.True(play.Keys.IsOnTop(town.GovernorSelection));
            Assert.Equal($"Governor. {GovernorList().AttachHint}", Assert.Single(said));
        }

        /// <summary>
        /// Round 154, the owner's choice: the game shuts the list unless the last click was on
        /// the screen's governor button (AutoClosePopupWidget, read from the game's code, v1.5.7),
        /// so the record of a click is left there as the list opens.
        /// </summary>
        [Fact]
        public void SpaceOnTheGovernor_LeavesTheRecordOfAClickOnTheGamesButton()
        {
            var town = new FakeTownManagement();
            ScreenInPlay play = Play(town);
            MoveTo(play, "Governor: Aldric");

            play.SaidAt(Key.Space);

            Assert.Equal(new[] { "GovernorSelectionButton" }, play.ClicksLeftOn);
        }

        /// <summary>Round 154, from the owner's log: where the game still shuts the list at once, the player hears it closed.</summary>
        [Fact]
        public void AGovernorListTheGameShutsAtOnce_IsSaidToHaveClosed()
        {
            var town = new FakeTownManagement();
            ScreenInPlay play = Play(town);
            MoveTo(play, "Governor: Aldric");
            play.SaidAt(Key.Space);

            string[] said = play.Said(() => town.IsSelectingGovernor = false);

            Assert.Equal(new[] { "Governor closed." }, said);
            Assert.True(play.Keys.IsOnTop(town));
            Assert.Contains("'Governor'", Assert.Single(TakeWarnings()));
        }

        [Fact]
        public void TheGovernorList_HoldsTheGamesChoices()
        {
            Assert.Equal(new[] { "None", "Aldric", "Gudra" }, Rows(Governors(new FakeTownManagement())));
        }

        /// <summary>A choice closes the list, as a click does, and the game asks its question if the choice changes anything.</summary>
        [Fact]
        public void InTheList_SpaceClosesIt_AndHasTheGameAsk()
        {
            var town = new FakeTownManagement { IsSelectingGovernor = true };
            FakeGovernorChoice gudra = town.GovernorSelection.AvailableGovernors[2];

            ActivationResult pressed = Press(Governors(town), "Gudra");

            Assert.True(pressed.Activated);
            Assert.False(town.IsSelectingGovernor);
            Assert.Equal(1, gudra.Questions);
        }

        /// <summary>The governor there is now: the game asks nothing, and the list closes on the screen with its governor.</summary>
        [Fact]
        public void ChoosingTheGovernorThereIsNow_SaysTheGovernorOverTheScreen()
        {
            var town = new FakeTownManagement();
            ScreenInPlay play = Play(town);
            MoveTo(play, "Governor: Aldric");
            play.SaidAt(Key.Space);
            MoveTo(play, "Aldric");

            string[] said = play.SaidAt(Key.Space);

            Assert.Equal(new[] { "Governor: Aldric" }, said);
            Assert.True(play.Keys.IsOnTop(town));
            Assert.Equal(0, town.GovernorSelection.AvailableGovernors[1].Questions);
        }

        [Fact]
        public void EscapeInTheList_ClosesIt_AndSaysSo()
        {
            var town = new FakeTownManagement();
            ScreenInPlay play = Play(town);
            town.IsSelectingGovernor = true;

            string[] said = play.Said(() =>
            {
                play.Keys.NoteEscapePressed();
                town.IsSelectingGovernor = false;
            });

            Assert.Equal(new[] { "Canceled." }, said);
            Assert.True(play.Keys.IsOnTop(town));
        }

        [Fact]
        public void PeriodInTheList_ReadsWhatAHeroWouldDo_AndNoneHasNothing()
        {
            var town = new FakeTownManagement();
            ListSource source = Governors(town);

            Assert.Equal("Gudra would govern: +1 Security", GovernorList().ItemInspect!(source.ItemAt!(At(source, "Gudra"))!, Log));
            Assert.Null(GovernorList().ItemInspect!(source.ItemAt!(At(source, "None"))!, Log));
        }

        // ---- the numbers ----

        [Fact]
        public void ANumber_HasNothingToPress_AndPeriodReadsItsBreakdown()
        {
            ListSource source = Source(new FakeTownManagement());

            Assert.Equal("No action here.", Press(source, "Loyalty: 22 (-1), warning").Announcement);
            Assert.Equal("Loyalty breakdown", Period(source, "Loyalty: 22 (-1), warning"));
        }

        /// <summary>The game makes its numbers anew after every change: the cursor finds its number by the title.</summary>
        [Fact]
        public void ANumber_IsTheSameRow_AfterTheGameMadeTheNumbersAnew()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);
            object? before = source.Identities!()![At(source, "Food: 30 (-1)")];

            town.MiddleFirstTextList = town.MiddleFirstTextList.Select(stat => new FakeTownStat(stat.Title, stat.Value, stat.ValueChange, "anew")).ToList();

            Assert.Equal(before, source.Identities!()![At(source, "Food: 30 (-1)")]);
        }

        // ---- the reserve ----

        /// <summary>
        /// The game's popup for the gold closes itself on the frame after the mod would open it
        /// (SliderPopupWidget, v1.5.7, which wants the mouse that opened it), so the row sets the
        /// popup's amount, and Space confirms it as the popup's button does.
        /// </summary>
        [Fact]
        public void TheGold_StepsAHundred_AThousandWithShift_AndToTheEndWithCtrl()
        {
            ListSource source = Source(new FakeTownManagement());

            Assert.Equal("Add gold to the reserve: 100 of 5432", Step(source, "Add gold to the reserve: 0 of 5432", 1));
            Assert.Equal("Add gold to the reserve: 1100 of 5432", Step(source, "Add gold to the reserve: 100 of 5432", 100));
            Assert.Equal("Add gold to the reserve: 5432 of 5432", Step(source, "Add gold to the reserve: 1100 of 5432", 1000));
            Assert.Equal("Add gold to the reserve: 5400 of 5432", Step(source, "Add gold to the reserve: 5432 of 5432", -1));
            Assert.Equal("Add gold to the reserve: 4400 of 5432", Step(source, "Add gold to the reserve: 5400 of 5432", -100));
            Assert.Equal("Add gold to the reserve: 0 of 5432", Step(source, "Add gold to the reserve: 4400 of 5432", -1000));
        }

        [Fact]
        public void TheGold_StaysBetweenNothingAndAll()
        {
            ListSource source = Source(new FakeTownManagement());

            Assert.Equal("Add gold to the reserve: 0 of 5432", Step(source, "Add gold to the reserve: 0 of 5432", -1));
            Step(source, "Add gold to the reserve: 0 of 5432", 1000);
            Assert.Equal("Add gold to the reserve: 5432 of 5432", Step(source, "Add gold to the reserve: 5432 of 5432", 1));
        }

        /// <summary>
        /// Round 154, the owner's word: the answer says the construction the gold brought, by
        /// the screen's own number, read after the game made its numbers anew
        /// (TownManagementReserveControlVM.ExecuteConfirm and TownManagementVM.OnReserveUpdated, v1.5.7).
        /// </summary>
        [Fact]
        public void Space_GivesTheGold_AndSaysTheReserveAndTheConstructionNow()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);
            Step(source, "Add gold to the reserve: 0 of 5432", 100);

            ActivationResult pressed = Press(source, "Add gold to the reserve: 1000 of 5432");

            Assert.Equal("Reserve: 1500. Construction: 42.", pressed.Announcement);
            Assert.Equal(1000, town.ReserveControl.Paid);
            Assert.Contains("Add gold to the reserve: 0 of 4432", Rows(source));
            Assert.Contains("Construction: 42", Rows(source));
        }

        /// <summary>The construction is known by its kind of number, so it is found in any language, by the game's words.</summary>
        [Fact]
        public void TheConstructionAfterTheGold_IsTheNumberOfItsKind_InTheGamesWords()
        {
            var town = new FakeTownManagement();
            town.ReserveControl.OnReserveUpdated = () => town.MiddleFirstTextList = new List<FakeTownStat>
            {
                new FakeTownStat("Construction:", 99, 0, "Not this one", FakeTownStat.Food),
                new FakeTownStat("Bauleistung:", 42, 0, "Bau", FakeTownStat.Production),
            };
            ListSource source = Source(town);
            Step(source, "Add gold to the reserve: 0 of 5432", 1);

            Assert.Equal("Reserve: 600. Bauleistung: 42.", Press(source, "Add gold to the reserve: 100 of 5432").Announcement);
        }

        /// <summary>The construction's kind of number is the game's DescriptionType.Production (TownManagementDescriptionItemVM, v1.5.7).</summary>
        [Fact]
        public void TheKindOfTheConstruction_IsTheGamesProduction()
        {
            using (var game = new GameMetadata())
            {
                FieldInfo? production = game
                    .Find("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementDescriptionItemVM+DescriptionType")
                    .GetField("Production", BindingFlags.Public | BindingFlags.Static);

                Assert.NotNull(production);
                Assert.Equal(TownManagementList.ConstructionKind, Convert.ToInt32(production!.GetRawConstantValue()));
                Assert.Equal(FakeTownStat.Production, TownManagementList.ConstructionKind);
            }
        }

        [Fact]
        public void WithNoGoldChosen_SpaceSaysTheArrowsChangeIt()
        {
            var town = new FakeTownManagement();

            Assert.Equal("Left and Right change it.", Press(Source(town), "Add gold to the reserve: 0 of 5432").Announcement);
            Assert.Equal(0, town.ReserveControl.Paid);
        }

        [Fact]
        public void OnlyTheGold_GoesOnWhileAnArrowIsHeld()
        {
            Assert.Equal(new[] { "Add gold to the reserve: 0 of 5432" }, RowsThatGoOn(Source(new FakeTownManagement())));
        }

        [Fact]
        public void ShiftAndCtrl_TakeTheirStepsToTheGold()
        {
            ScreenInPlay play = Play(new FakeTownManagement());
            MoveTo(play, "Add gold to the reserve");

            Assert.Equal(new[] { "Add gold to the reserve: 1000 of 5432" }, play.SaidAt(Key.Right, Key.LeftShift));
            Assert.Equal(new[] { "Add gold to the reserve: 5432 of 5432" }, play.SaidAt(Key.Right, Key.LeftControl));
        }

        /// <summary>Round 154, the owner's word: the game's line under the reserve is said with it, as one row.</summary>
        [Fact]
        public void TheReserve_SaysWhatABoostDoes_AndHasNothingToPress()
        {
            ListSource source = Source(new FakeTownManagement());

            Assert.Equal(
                "No action here.",
                Press(source, "Reserve: 500. Boosting a project adds +30 construction and costs 60 denars / day.").Announcement);
            Assert.DoesNotContain("Boosting a project adds +30 construction and costs 60 denars / day.", Rows(source));
        }

        // ---- the projects ----

        [Fact]
        public void Space_PutsAProjectInTheQueue_AndTakesItOut()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);

            Assert.Equal("Barracks, level 0, In Queue: 2 (30%)", Press(source, "Barracks, level 0 (30%), Barracks explained.").Announcement);
            Assert.Equal("Barracks, level 0 (30%)", Press(source, "Barracks, level 0, In Queue: 2 (30%), Barracks explained.").Announcement);
            Assert.Equal(new[] { "Granary", "Walls" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
        }

        [Fact]
        public void AtTheHighestLevel_SpaceAndUSayTheGamesWords()
        {
            ListSource source = Source(new FakeTownManagement());

            Assert.Equal("Already at Max", Press(source, "Marketplace, level 3, Marketplace explained.").Announcement);
            Assert.Equal("Already at Max", Second(source, "Marketplace, level 3, Marketplace explained."));
        }

        [Fact]
        public void U_MakesAProjectTheActiveOne()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);

            Assert.Equal("Walls, level 2, Completion: 9 Days (10%)", Second(source, "Walls, level 2, In Queue: 1 (10%), Walls explained."));
            Assert.Equal(new[] { "Walls", "Granary" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
        }

        /// <summary>The game greys the button on the head of the queue, and its hover says why.</summary>
        [Fact]
        public void UOnTheActiveProject_SaysTheGamesWords()
        {
            var town = new FakeTownManagement();

            Assert.Equal("Already active development", Second(Source(town), "Granary, level 1, Completion: 3 Days (45%), Granary explained."));
            Assert.Equal(new[] { "Granary", "Walls" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
        }

        [Fact]
        public void PeriodOnAProject_ReadsTheDetailsPanel()
        {
            Assert.Equal(
                "Granary. Completion: 3 Days (45%). Granary explained. L-I : Granary now. L-II : Granary next. Construction Cost: 2000",
                Period(Source(new FakeTownManagement()), "Granary, level 1, Completion: 3 Days (45%), Granary explained."));
        }

        /// <summary>
        /// Round 154, the owner's word: a project's row says what the project is for, the
        /// details panel's explanation, last. An empty one is left out.
        /// </summary>
        [Fact]
        public void AProjectsRow_EndsWithTheGamesExplanation()
        {
            var town = new FakeTownManagement();
            FakeBuildingProject barracks = town.ProjectSelection.AvailableProjects[2];
            barracks.Name = "Siege Workshop";
            barracks.Level = 1;
            barracks.Progress = 0;
            barracks.Explanation = "Builds and maintains siege engines for defense of the settlement.";
            town.ProjectSelection.AvailableProjects[3].Explanation = string.Empty;

            string[] rows = Rows(Source(town));

            Assert.Contains("Siege Workshop, level 1, Builds and maintains siege engines for defense of the settlement.", rows);
            Assert.Contains("Marketplace, level 3", rows);
        }

        /// <summary>The answer to a key stays short: the explanation is the row's, and Period reads it with the rest of the panel.</summary>
        [Fact]
        public void TheAnswersOnAProject_LeaveTheExplanationOut()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);

            Assert.Equal("Barracks, level 0, In Queue: 2 (30%)", Press(source, "Barracks, level 0 (30%), Barracks explained.").Announcement);
            Assert.Equal("Barracks, level 0, Completion: 5 Days (30%)", Second(source, "Barracks, level 0, In Queue: 2 (30%), Barracks explained."));
            Assert.Equal("Training, selected", Press(source, "Training, selected, Training explained.").Announcement);
        }

        // ---- the daily defaults ----

        [Fact]
        public void Space_ChoosesTheDailyDefault()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);

            Assert.Equal("Festival, selected", Press(source, "Festival, Festival explained.").Announcement);
            Assert.Contains("Training, Training explained.", Rows(source));
            Assert.Contains("Daily Defaults: Festival", Rows(source));
        }

        [Fact]
        public void PeriodOnADailyProject_ReadsTheDetailsPanel_WithoutTheNextLevel()
        {
            Assert.Equal("Training. Training explained. Training every day", Period(Source(new FakeTownManagement()), "Training, selected, Training explained."));
        }

        [Fact]
        public void TheExplanation_HasNothingToPress()
        {
            ListSource source = Source(new FakeTownManagement());

            Assert.Equal(
                "No action here.",
                Press(source, "(Daily defaults become active when there are no projects under construction)").Announcement);
        }

        // ---- the queue ----

        [Fact]
        public void SpaceInTheQueue_TakesTheProjectOut()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);

            Assert.Equal("Walls removed from queue.", Press(source, "Walls, In Queue: 1").Announcement);
            Assert.Equal(new[] { "Granary" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
        }

        /// <summary>
        /// Round 154, from the owner's log: projects that stood at the highest level
        /// stayed in the queue, and Space there only read the row again. The game's small button
        /// acts only below the highest level (SettlementBuildingProjectVM.ExecuteAddRemoveToQueue,
        /// v1.5.7): the row says the game's words, as the project's own row does.
        /// </summary>
        [Fact]
        public void SpaceInTheQueue_AtTheHighestLevel_SaysTheGamesWords()
        {
            var town = new FakeTownManagement();
            town.ProjectSelection.AvailableProjects[1].Level = 3;

            ActivationResult pressed = Press(Source(town), "Walls, In Queue: 1");

            Assert.False(pressed.Activated);
            Assert.Equal("Already at Max", pressed.Announcement);
            Assert.Equal(new[] { "Granary", "Walls" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
        }

        /// <summary>
        /// Round 154, from the owner's log: "-2147483648%" on the head of the queue is the game's
        /// own text. At the highest level the game divides by a cost of 0 and turns what comes out
        /// into the lowest whole number (SettlementBuildingProjectVM.RefreshProductionText and
        /// BuildingHelper.GetProgressOfBuilding, v1.5.7). The mod says the game's text as it is,
        /// and adds no percentage of its own.
        /// </summary>
        [Fact]
        public void AtTheHighestLevel_TheGamesOwnPercentage_IsSaidAsItIs()
        {
            var town = new FakeTownManagement();
            FakeBuildingProject granary = town.ProjectSelection.AvailableProjects[0];
            granary.Level = 3;
            granary.Progress = int.MinValue;
            granary.ProductionText = "Completion: 1 Day (-2147483648%)";

            string[] rows = Rows(Source(town));

            Assert.Contains("Granary, level 3, Completion: 1 Day (-2147483648%), Granary explained.", rows);
            Assert.Contains("Granary, Completion: 1 Day (-2147483648%)", rows);
        }

        /// <summary>
        /// The game moves a queued project only by dragging it (ExecuteChangeQueueOrder, v1.5.7):
        /// the place to drop it one later is its own place plus two, one earlier its place minus one.
        /// </summary>
        [Fact]
        public void LeftAndRight_MoveAProjectOnePlaceInTheQueue()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);

            Assert.Equal("Granary, In Queue: 1", Step(source, "Granary, Completion: 3 Days (45%)", 1));
            Assert.Equal(new[] { "Walls", "Granary" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
            Assert.Equal("Granary, Completion: 3 Days (45%)", Step(source, "Granary, In Queue: 1", -1));
            Assert.Equal(new[] { "Granary", "Walls" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
        }

        [Fact]
        public void AtAnEndOfTheQueue_NothingMoves()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);

            Assert.Equal("Granary, Completion: 3 Days (45%)", Step(source, "Granary, Completion: 3 Days (45%)", -1));
            Assert.Equal("Walls, In Queue: 1", Step(source, "Walls, In Queue: 1", 1));
            Assert.Equal(new[] { "Granary", "Walls" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
        }

        /// <summary>Shift and Ctrl hand over a bigger step for the gold; in the queue it is one place still.</summary>
        [Fact]
        public void ABigStepInTheQueue_IsOnePlace()
        {
            var town = new FakeTownManagement();
            town.ProjectSelection.AvailableProjects[2].ExecuteAddRemoveToQueue();
            ListSource source = Source(town);

            Step(source, "Granary, Completion: 3 Days (45%)", 1000);

            Assert.Equal(new[] { "Walls", "Granary", "Barracks" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
        }

        /// <summary>One earlier is one place, and not the head: in a queue of three the last goes to the middle.</summary>
        [Fact]
        public void OneEarlierInTheQueue_IsOnePlace()
        {
            var town = new FakeTownManagement();
            town.ProjectSelection.AvailableProjects[2].ExecuteAddRemoveToQueue();
            ListSource source = Source(town);

            Assert.Equal("Barracks, In Queue: 1", Step(source, "Barracks, In Queue: 2", -1));
            Assert.Equal(new[] { "Granary", "Barracks", "Walls" }, town.ProjectSelection.CurrentDevelopmentQueue.Select(project => project.Name));
        }

        [Fact]
        public void TheCursor_GoesWithTheProjectItMoved()
        {
            var town = new FakeTownManagement();
            ScreenInPlay play = Play(town);
            MoveTo(play, "Granary, Completion");

            play.SaidAt(Key.Right);
            string[] said = play.SaidAt(Key.Down);

            Assert.Equal(new[] { "Daily Defaults: Training, 31 of 32" }, said);
        }

        [Fact]
        public void UInTheQueue_MakesTheProjectTheActiveOne()
        {
            var town = new FakeTownManagement();
            ListSource source = Source(town);

            Assert.Equal("Already active development", Second(source, "Granary, Completion: 3 Days (45%)"));
            Assert.Equal("Walls, Completion: 9 Days (10%)", Second(source, "Walls, In Queue: 1"));
        }

        [Fact]
        public void PeriodInTheQueue_ReadsTheDetailsPanel()
        {
            Assert.Equal(
                "Walls. In Queue: 1. Walls explained. L-I : Walls now. L-II : Walls next. Construction Cost: 2000",
                Period(Source(new FakeTownManagement()), "Walls, In Queue: 1"));
        }

        [Fact]
        public void TheDailyDefaultUnderTheQueue_HasNothingToPress()
        {
            Assert.Equal("No action here.", Press(Source(new FakeTownManagement()), "Daily Defaults: Training").Announcement);
        }

        // ---- done ----

        [Fact]
        public void Done_RunsTheGamesDone()
        {
            var town = new FakeTownManagement();

            ActivationResult pressed = Press(Source(town), "Done");

            Assert.True(pressed.Activated);
            Assert.False(pressed.Speak);
            Assert.Equal(1, town.DonePressed);
        }
    }
}

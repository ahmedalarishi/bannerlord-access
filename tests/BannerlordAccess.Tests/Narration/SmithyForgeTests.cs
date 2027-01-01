using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The Forge tab (round 122). Left and Right on a piece put the next one on at once, and
    /// the line after it says each number that changed with its difference: both are the
    /// owner's choices. The numbers are those of the game's own first sword.
    /// </summary>
    public class SmithyForgeTests : SmithyTests
    {
        private const string Locked = "You haven't unlocked some of the selected pieces.";

        private readonly FakePieceList _blades;

        public SmithyForgeTests()
        {
            foreach (string tier in new[] { "All", "I", "II", "III", "IV", "V" })
            {
                Design.TierFilters.Add(new FakeTierFilter(tier, Design.TierFilters));
            }

            Design.TierFilters[0].ExecuteSelectTier();
            _blades = Design.AddPieces("Blade", "Simple Warsword Blade", "Tournament Flat Blade");
            Design.AddPieces("Guard", "None").Pieces[0].IsEmpty = true;
            Design.AddPieces("Pommel", "Flat Pommel").IsEnabled = false;
            Design.WeaponFlagIconsList.Add(new FakeItemFlag("Civillian"));
            Design.WeaponFlagIconsList.Add(new FakeItemFlag("One Handed"));
            Design.SecondaryUsageSelector.Add("One Handed");
            Design.SetNumber("Weight: ", "1.25");
            Design.SetNumber("Weapon Reach: ", "101");
            Design.SetNumber("Swing Speed: ", "94");
            _blades.Pieces[1].Taken = () =>
            {
                Design.SetNumber("Weight: ", "1.15");
                Design.SetNumber("Weapon Reach: ", "91");
                Design.SetNumber("Swing Speed: ", "100");
            };
        }

        private FakeWeaponDesign Design => Smithy.WeaponDesign;

        private FakeOrder TakeOrder()
        {
            var order = new FakeOrder("Dagger", "Ector", 310) { IsQuestOrder = true };
            Design.CurrentCraftedWeaponTypeText = "Dagger";
            Design.CraftingOrderPopup.QuestType = 2;
            return Design.ActiveCraftingOrder = order;
        }

        [Fact]
        public void FreeBuild_ReadsThePanelFromTopToBottom()
        {
            Assert.Equal(
                new[]
                {
                    "Forge tab, 2 of 3",
                    "Orders (6)",
                    "Free Build, selected",
                    "One Handed Sword, Choose What to Craft",
                    "Show only unlocked pieces: off",
                    "Tier: All",
                    "Blade: Simple Warsword Blade, tier 1",
                    "Blade size: 100 percent",
                    "Guard: None",
                    "Civillian, One Handed",
                    "One Handed, selected",
                    "Weight: 1.25",
                    "Weapon Reach: 101",
                    "Swing Speed: 94",
                    "Difficulty: 50",
                    "Smithing: 35",
                    "Randomize",
                    "Crafting History",
                    "Undo",
                    "Redo",
                    "Smith: Ira, stamina 100%, skill 120",
                },
                Spoken(Source()).Take(21));
        }

        /// <summary>The client's number stands behind the weapon's own, in green where it is reached and in red where it is not.</summary>
        [Fact]
        public void AnOrder_ReadsItsClientItsPriceAndWhatItWants()
        {
            TakeOrder();
            Design.PrimaryPropertyList[0].IsExceedingBeneficial = false;
            Want(0, 1.25f, 1.4f, "1.40");
            Want(1, 101f, 101f, "101");
            Want(2, 94f, 100f, "100");
            Design.MissingPropertyWarningText = "Weapon should have Swing Cut Damage";

            string[] rows = Spoken(Source());

            Assert.Equal(
                new[] { "Orders (6), selected, part of your quest", "Free Build", "Dagger, for Ector, part of your quest, price 310" },
                rows.Skip(1).Take(3));
            Assert.Contains("Weight: 1.25 of 1.40, met", rows);
            Assert.Contains("Weapon Reach: 101 of 101, met", rows);
            Assert.Contains("Swing Speed: 94 of 100, not met", rows);
            Assert.Equal(new[] { "Difficulty: 50", "Order Difficulty: 80", "Smithing: 35" }, rows.SkipWhile(row => row != "Difficulty: 50").Take(3));
            Assert.Equal("Weapon should have Swing Cut Damage", rows.SkipWhile(row => row != "Redo").ElementAt(1));
            Assert.Equal("Forge tab, 2 of 3. Dagger, for Ector, part of your quest, price 310", TabLine());
        }

        private void Want(int number, float value, float target, string text)
        {
            FakeDesignProperty property = Design.PrimaryPropertyList[number];
            (property.PropertyValue, property.TargetValue, property.TargetValueText) = (value, target, text);
        }

        [Fact]
        public void Right_PutsTheNextPieceOn_AndSaysWhatItChanged()
        {
            Assert.Equal(
                "Tournament Flat Blade, tier 1. Weight 1.15, minus 0.10. Weapon Reach 91, minus 10. Swing Speed 100, plus 6.",
                Adjust(Source(), "Blade:", 1));
            Assert.Same(_blades.Pieces[1], _blades.SelectedPiece);
        }

        /// <summary>The filters hide cards. The one in use can be hidden too, and stays in use.</summary>
        [Fact]
        public void LeftAndRight_PassOverTheCardsTheFiltersHide_AndStopAtTheEnds()
        {
            _blades.Pieces[1].IsFilteredOut = true;
            Assert.Equal("No more pieces.", Adjust(Source(), "Blade:", 1));
            Assert.Equal("No more pieces.", Adjust(Source(), "Blade:", -1));
            Assert.Same(_blades.Pieces[0], _blades.SelectedPiece);

            FakePiece spatha = _blades.Add("Iron Spatha Blade", tier: 2);
            Assert.Equal("Iron Spatha Blade, tier 2.", Adjust(Source(), "Blade:", 100));
            Assert.Same(spatha, _blades.SelectedPiece);
        }

        [Fact]
        public void APieceThatIsNotUnlocked_SaysSo_AndWhatItDoesToTheForgeRow()
        {
            FakePiece spatha = _blades.Add("Iron Spatha Blade", tier: 2);
            spatha.PlayerHasPiece = false;
            spatha.Taken = () =>
            {
                Design.CurrentDifficultyText = "Difficulty: 75";
                Smithy.ForgeReason = Locked;
            };
            _blades.Pieces[1].ExecuteSelect();

            Assert.Equal(
                "Iron Spatha Blade, tier 2, locked. Forge, disabled: You haven't unlocked some of the selected pieces. "
                    + "Difficulty 75, plus 25.",
                Adjust(Source(), "Blade:", 1));
            Assert.Equal("Blade: Iron Spatha Blade, tier 2, locked", Read(Source(), "Blade:"));
        }

        /// <summary>A card that was just unlocked has a frame, and loses it as soon as it is put on.</summary>
        [Fact]
        public void ANewPiece_IsToldOnce_AndItsRowSaysThatTheListHasSome()
        {
            _blades.Pieces[1].IsNewlyUnlocked = true;
            _blades.HasNewlyUnlockedPieces = true;
            _blades.Pieces[1].Taken = () => _blades.HasNewlyUnlockedPieces = false;

            Assert.Equal("Blade: Simple Warsword Blade, tier 1, new pieces", Read(Source(), "Blade:"));
            Assert.Equal("Tournament Flat Blade, tier 1, new.", Adjust(Source(), "Blade:", 1));
            Assert.Equal("Blade: Tournament Flat Blade, tier 1", Read(Source(), "Blade:"));
        }

        /// <summary>In the game's data 55 groups of pieces share name and tier in one list; the hint's length tells them apart.</summary>
        [Fact]
        public void TwoPiecesOfOneNameAndTier_SayTheirLength()
        {
            _blades.Add("Iron Spatha Blade", tier: 2, length: 0.92f);
            _blades.Add("Iron Spatha Blade", tier: 2, length: 0.82f);
            _blades.Add("Iron Spatha Blade", tier: 3, length: 0.72f);
            _blades.Pieces[1].ExecuteSelect();
            ListSource source = Source();

            Assert.Equal("Iron Spatha Blade, length 92, tier 2.", Adjust(source, "Blade:", 1));
            Assert.Equal("Iron Spatha Blade, length 82, tier 2.", Adjust(source, "Blade:", 1));
            Assert.Equal("Iron Spatha Blade, tier 3.", Adjust(source, "Blade:", 1));
        }

        [Fact]
        public void Space_OnAPiece_SaysWhichKeysChangeIt()
        {
            Assert.Equal("Left and Right change the piece.", Press(Source(), "Blade:"));
            Assert.Equal("Left and Right change the size.", Press(Source(), "Blade size"));
            Assert.NotNull(Source().ItemAt!(Find(Source(), "Blade:")));
        }

        /// <summary>The screen's slider goes from 90 to 110 percent; the game's own setter would take any number.</summary>
        [Fact]
        public void TheSize_GoesByOne_WithShiftToTheEnd_AndNoFurther()
        {
            ListSource source = Source();

            Assert.Equal("101 percent.", Adjust(source, "Blade size", 1));
            Assert.Equal("Blade size: 101 percent", Read(source, "Blade size"));
            Assert.Equal("110 percent.", Adjust(source, "Blade size", 100));
            Assert.Equal("110 percent.", Adjust(source, "Blade size", 1));
            Assert.Equal(10, Design.BladeSize);
            Assert.Equal("90 percent.", Adjust(source, "Blade size", -1000));
            Assert.Equal(-10, Design.BladeSize);
        }

        /// <summary>Each kind of piece has a slider of its own. Its name in the game is put together from the kind, and only the fake holds it to the game.</summary>
        [Fact]
        public void EveryKindOfPiece_HasItsOwnSize()
        {
            Design.PieceLists.Clear();
            foreach (string kind in new[] { "Blade", "Guard", "Handle", "Pommel" })
            {
                Design.AddPieces(kind, "Plain");
            }

            Design.BladeSize = 1;
            Design.GuardSize = 2;
            Design.HandleSize = -3;
            Design.PommelSize = 4;

            Assert.Equal(
                new[] { "Blade size: 101 percent", "Guard size: 102 percent", "Handle size: 97 percent", "Pommel size: 104 percent" },
                Spoken(Source()).Where(row => row.Contains(" size: ")));
            Assert.Equal("98 percent.", Adjust(Source(), "Handle size", 1));
            Assert.Equal(-2, Design.HandleSize);
        }

        /// <summary>
        /// Round 149: held, Left and Right go on along a size. A piece is read card by card, and the tier chooses among six.
        /// </summary>
        [Fact]
        public void TheSizesGoOnWhileHeld_AndNoOtherRow()
        {
            ListSource source = Source();

            Assert.Equal(Spoken(source).Where(row => row.Contains(" size: ")), RowsThatGoOn(source));
            Assert.NotEmpty(RowsThatGoOn(source));
        }

        /// <summary>
        /// The card "None" has no slider on the screen, and so no size row here. The game sets
        /// each piece that is put on to its normal size: for an empty place that is nothing to say.
        /// </summary>
        [Fact]
        public void NoPiece_HasNoSizeToSay()
        {
            FakePiece none = _blades.Add("None");
            none.IsEmpty = true;
            none.Taken = () => Design.BladeSize = 0;
            _blades.Pieces[1].ExecuteSelect();
            Design.BladeSize = 4;

            Assert.Equal("None.", Adjust(Source(), "Blade:", 1));
            Assert.DoesNotContain("percent", string.Join(" ", Spoken(Source())));
        }

        [Fact]
        public void AUsage_IsChosenWithSpace_AndSaysItsNumbers()
        {
            Design.SecondaryUsageSelector.Add("Two Handed").Taken = () => Design.SetNumber("Swing Speed: ", "97");

            Assert.Equal("Two Handed", Read(Source(), "Two Handed"));
            Assert.Equal("Two Handed, selected. Swing Speed 97, plus 3.", Press(Source(), "Two Handed"));
            Assert.Equal("Two Handed, selected", Press(Source(), "Two Handed"));
        }

        /// <summary>
        /// The game left the first use marked too, and the mod went on naming that one (found
        /// by the review of round 122). On the screen two buttons were lit.
        /// </summary>
        [Fact]
        public void OnlyTheChosenUseIsNamed_AndOnlyItsButtonIsLit()
        {
            FakeUsage second = Design.SecondaryUsageSelector.Add("Two Handed");
            Press(Source(), "Two Handed");

            Assert.Contains("One Handed", Spoken(Source()));
            Assert.Contains("Two Handed, selected", Spoken(Source()));
            Assert.StartsWith("One Handed Sword, Two Handed. Weight", Screen.ScreenSummary!(Smithy, Log));
            Assert.Equal(new[] { second }, Design.SecondaryUsageSelector.ItemList.FindAll(usage => usage.IsSelected));
        }

        /// <summary>The window with the finished weapon chooses the use on the Forge tab too, and leaves the first one marked there.</summary>
        [Fact]
        public void AUseThatTheGameChose_IsToldByItsIndex()
        {
            Design.SecondaryUsageSelector.Choose(Design.SecondaryUsageSelector.Add("Two Handed"));

            Assert.Contains("One Handed", Spoken(Source()));
            Assert.Contains("Two Handed, selected", Spoken(Source()));
        }

        [Fact]
        public void TheTwoFilters_SayWhatTheyAreSetTo()
        {
            ListSource source = Source();

            Assert.Equal("Show only unlocked pieces: on", Press(source, "Show only"));
            Assert.Equal("Tier: All", Adjust(source, "Tier", -1));
            Assert.Equal("Tier: 1", Adjust(source, "Tier", 1));
            Assert.Equal("Tier: 2", Adjust(source, "Tier", 100));
            Assert.Equal("Left and Right choose the tier.", Press(source, "Tier"));
            Design.TierFilters[5].ExecuteSelectTier();
            Assert.Equal("Tier: 5", Adjust(source, "Tier", 1));
        }

        [Fact]
        public void Randomize_SaysEveryPieceItPutOn()
        {
            Design.Randomized = () =>
            {
                _blades.Pieces[1].ExecuteSelect();
                Design.BladeSize = 4;
            };

            Assert.Equal(
                "Blade: Tournament Flat Blade, tier 1. Blade size 104 percent. "
                    + "Weight 1.15, minus 0.10. Weapon Reach 91, minus 10. Swing Speed 100, plus 6.",
                Press(Source(), "Randomize"));
            Assert.Equal("Nothing changed.", Press(Source(), "Undo"));
            Assert.Equal("Nothing changed.", Press(Source(), "Redo"));
        }

        [Fact]
        public void TheHistory_SaysTheGamesReasonWhileItIsEmpty_AndOpens()
        {
            Assert.Equal(
                "Crafting History, disabled: There are no available items in history", Press(Source(), "Crafting History"));

            Design.CraftingHistory.Add("Crafted Dagger", "Dagger", () => { });
            Assert.Null(Press(Source(), "Crafting History"));
            Assert.True(Design.CraftingHistory.IsVisible);
        }

        [Fact]
        public void TheWorkRow_OpensTheWeaponTypes_OrWithAnOrderTheOrders()
        {
            Assert.Null(Press(Source(), "One Handed Sword"));
            Assert.True(Design.WeaponClassSelectionPopup.IsVisible);

            TakeOrder();
            Assert.Null(Press(Source(), "Dagger"));
            Assert.True(Design.CraftingOrderPopup.IsVisible);
        }

        /// <summary>The button takes the first order the smith can do, and with it another weapon: the whole of it is said.</summary>
        [Fact]
        public void Orders_TakesAnOrder_AndSaysTheWholeWeapon()
        {
            Design.OrdersTabOpened = () => TakeOrder();

            Assert.Equal(
                "Dagger, for Ector, part of your quest, price 310, One Handed. Blade: Simple Warsword Blade, tier 1. Guard: None. "
                    + "Weight 1.25, Weapon Reach 101, Swing Speed 94. Difficulty 50, Order Difficulty 80, Smithing 35.",
                Press(Source(), "Orders"));
        }

        /// <summary>On the screen the button is gray all the time, so it is said wherever a player comes to a weapon.</summary>
        [Fact]
        public void AWeaponThatCannotBeForged_SaysSo_WhenItComesUp()
        {
            Design.OrdersTabOpened = () => TakeOrder();
            Smithy.ForgeReason = Locked;

            Assert.Equal("Forge tab, 2 of 3. One Handed Sword. Forge, disabled: " + Locked, TabLine());
            Assert.EndsWith("Smithing 35. Forge, disabled: " + Locked, Press(Source(), "Orders"));
            Assert.EndsWith("Smithing 35. Forge, disabled: " + Locked, Screen.ScreenSummary!(Smithy, Log));
        }

        /// <summary>The screen's two buttons do nothing either while they are lit.</summary>
        [Fact]
        public void TheKindOfWorkThatIsOnAlready_SaysSo()
        {
            Assert.Equal("Free Build, selected", Press(Source(), "Free Build"));

            TakeOrder();
            Assert.Equal(
                "Orders (6), selected, part of your quest. Space on the order opens the list", Press(Source(), "Orders"));
        }

        [Fact]
        public void FreeBuild_FromAnOrder_SaysTheWholeWeapon()
        {
            TakeOrder();
            Design.FreeBuildOpened = () => Design.ActiveCraftingOrder = null;

            Assert.StartsWith("Dagger, One Handed. Blade: Simple Warsword Blade, tier 1.", Press(Source(), "Free Build"));
        }

        [Fact]
        public void Orders_SaysTheGamesReasonWhileTheSmithCanDoNone()
        {
            Design.IsOrderButtonActive = false;

            Assert.Equal("Orders (6), disabled: Cannot complete any orders", Press(Source(), "Orders"));
        }

        /// <summary>The materials that the weapon takes are numbers on the screen too, with the same signs as in their rows.</summary>
        [Fact]
        public void F1_ReadsAllNumbers_AndWhatTheWeaponTakes_OnThisTabOnly()
        {
            (Smithy.Material("Crude Iron").ResourceAmount, Smithy.Material("Crude Iron").ResourceChangeAmount) = (12, -2);
            (Smithy.Material("Charcoal").ResourceAmount, Smithy.Material("Charcoal").ResourceChangeAmount) = (3, -1);
            Smithy.Material("Steel").ResourceAmount = 7;

            Assert.Equal(
                "One Handed Sword, One Handed. Weight 1.25, Weapon Reach 101, Swing Speed 94. Difficulty 50, Smithing 35. "
                    + "Crude Iron 12 (-2), Charcoal 3 (-1).",
                Screen.ScreenSummary!(Smithy, Log));

            Smithy.ExecuteSwitchToSmelting();
            Assert.Null(Screen.ScreenSummary!(Smithy, Log));
        }

        /// <summary>The hint a sighted player hovers on a piece: the game's own tooltip, through the smithy's seam (round 139).</summary>
        [Fact]
        public void Period_OnAPiece_ReadsTheHintOfTheCardThatIsOn()
        {
            var game = new FakeSmithyGame();
            game.PieceStatsOf[_blades.Pieces[0]] = "Simple Warsword Blade. Blade Length: 85";
            game.PieceStatsOf[_blades.Pieces[1]] = "Tournament Flat Blade. Blade Length: 70";

            Assert.Equal("Simple Warsword Blade. Blade Length: 85", Inspect(game, "Blade:"));
            Assert.Null(Inspect(game, "Guard:"));

            Adjust(Source(), "Blade:", 1);
            Assert.Equal("Tournament Flat Blade. Blade Length: 70", Inspect(game, "Blade:"));
        }

        [Fact]
        public void Period_ReadsTheGamesWordsOnTheDifficulty()
        {
            Assert.Equal("Smithing Difficulty", Inspect(Source(), "Difficulty"));
            Assert.Equal("Smithing Difficulty", Inspect(Source(), "Smithing"));
        }

        [Fact]
        public void TheHeadingKey_StopsAtEachPartOfTheScreen()
        {
            Assert.Equal(
                new[]
                {
                    "Blade: Simple Warsword Blade, tier 1",
                    "Civillian, One Handed",
                    "Difficulty: 50",
                    "Randomize",
                    "Smith: Ira, stamina 100%, skill 120",
                    "Iron Ore: 0",
                },
                HeadingStops(Source()));
        }
    }
}

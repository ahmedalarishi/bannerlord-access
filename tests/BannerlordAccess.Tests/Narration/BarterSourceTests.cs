using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Barter (round 61): both sides' offerable things flatten by owner and category;
    /// Space moves a thing in or out of the offer via the game's own ExecuteAction,
    /// and Left/Right drive the pending-amount spinner on stacks and gold.
    /// </summary>
    public class BarterSourceTests : ScreenBuilderTests
    {
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterItemVM")]
        private sealed class FakeBarterItem
        {
            public FakeBarterItem(string label)
            {
                ItemLbl = label;
            }

            public string ItemLbl { get; }

            /// <summary>What the row stands for: gold, an item, a prisoner.</summary>
            public object? Barterable { get; set; }

            /// <summary>Its kind, by the game's word for it.</summary>
            public string BarterableType { get; set; } = "transfer_prisoner_barterable";

            /// <summary>The page that a right click opens; empty for gold and for an item.</summary>
            public string ActiveLink { get; set; } = string.Empty;

            public bool IsMultiple { get; set; }

            public int CurrentOfferedAmount { get; set; } = 1;

            public int TotalItemCount { get; set; } = 1;

            // The game shortens an amount from ten thousand on, for the slider
            // (CampaignUIHelper.GetAbbreviatedValueTextFromValue, read from the game's code, v1.5.7).
            public string CurrentOfferedAmountText => Shortened(CurrentOfferedAmount);

            public string TotalItemCountText => Shortened(TotalItemCount);

            public bool IsOffered { get; set; }

            public bool IsItemTransferrable { get; set; } = true;

            [OnlyInTheFake]
            public int Transfers { get; private set; }

            [OnlyInTheFake]
            public int Added { get; private set; }

            [OnlyInTheFake]
            public int Removed { get; private set; }

            /// <summary>The offer the thing goes into and comes out of; without one a transfer is only counted.</summary>
            [OnlyInTheFake]
            public List<FakeBarterItem>? Offer { get; set; }

            /// <summary>
            /// As the game's: the thing keeps its row among what its side has, and gets another
            /// one in the offer or loses it. The amount of a stack is one again, either way
            /// (BarterVM.OnTransferItem, read from the game's code, v1.5.7).
            /// </summary>
            public void ExecuteAction()
            {
                Transfers++;
                if (Offer == null)
                {
                    return;
                }

                IsOffered = !IsOffered;
                if (IsOffered)
                {
                    Offer.Add(this);
                }
                else
                {
                    Offer.Remove(this);
                }

                if (IsMultiple)
                {
                    CurrentOfferedAmount = 1;
                }
            }

            public void ExecuteAddOffered() => Added++;

            public void ExecuteRemoveOffered() => Removed++;

            private static string Shortened(int amount) => amount < 10000 ? $"{amount}" : $"{amount / 1000}k";
        }

        private const string Barterables = "TaleWorlds.CampaignSystem.BarterSystem.Barterables.";

        /// <summary>Gold as the game keeps it behind its row: there is no item to read on it.</summary>
        [StandsFor(Barterables + "GoldBarterable")]
        private sealed class FakeGold
        {
        }

        [StandsFor(Barterables + "TransferPrisonerBarterable")]
        private sealed class FakePrisoner
        {
        }

        /// <summary>An item as the game keeps it behind its row: with its quality, which the row's own name leaves out.</summary>
        [StandsFor(Barterables + "ItemBarterable")]
        private sealed class FakeGoods
        {
            public FakeGoods(string item, string? quality)
            {
                ItemRosterElement = new FakeStack(item, quality);
            }

            public FakeStack ItemRosterElement { get; }
        }

        [StandsFor("TaleWorlds.Core.ItemRosterElement")]
        private sealed class FakeStack
        {
            public FakeStack(string item, string? quality)
            {
                EquipmentElement = new FakeEquipmentElement(item, quality);
            }

            public FakeEquipmentElement EquipmentElement { get; }
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterVM")]
        private sealed class FakeBarter
        {
            private bool _isOfferDisabled = true;

            public string LeftNameLbl { get; set; } = "Minarvina";

            public string RightNameLbl { get; set; } = "Polmarc";

            public int ResultBarOtherPercentage { get; set; } = 40;

            /// <summary>The button that proposes the deal, by the game's word for it.</summary>
            public string OfferLbl { get; set; } = "Confirm";

            /// <summary>Up while the other side would not accept, and while nothing is on the table. The game sets it anew with each change of the table.</summary>
            public bool IsOfferDisabled
            {
                get => TheyWant == null ? _isOfferDisabled : !TheyWant(RightOfferList);
                set => _isOfferDisabled = value;
            }

            /// <summary>What the player's side has to have on the table for them to accept; without it the flag is as a test sets it.</summary>
            [OnlyInTheFake]
            public Func<List<FakeBarterItem>, bool>? TheyWant { get; set; }

            /// <summary>The tooltip of the button in the middle, which is all that names it.</summary>
            public FakeHint AutoBalanceHint { get; } = new FakeHint { HintText = "Auto Offer" };

            /// <summary>What the game's own search for an offer does on the table, as a test sets it.</summary>
            [OnlyInTheFake]
            public Action? AutoBalance { get; set; }

            public void ExecuteAutoBalance() => AutoBalance!();

            /// <summary>The buttons over the groups that were pressed, in order, by the list of each.</summary>
            [OnlyInTheFake]
            public List<List<FakeBarterItem>> WholeGroups { get; } = new List<List<FakeBarterItem>>();

            public void ExecuteTransferAllLeftItem() => TransferAll(LeftItemList);

            public void ExecuteTransferAllRightItem() => TransferAll(RightItemList);

            public void ExecuteTransferAllLeftPrisoner() => TransferAll(LeftPrisonerList);

            public void ExecuteTransferAllRightPrisoner() => TransferAll(RightPrisonerList);

            public void ExecuteTransferAllLeftFief() => TransferAll(LeftFiefList);

            public void ExecuteTransferAllRightFief() => TransferAll(RightFiefList);

            public void ExecuteTransferAllLeftOther() => TransferAll(LeftOtherList);

            public void ExecuteTransferAllRightOther() => TransferAll(RightOtherList);

            /// <summary>As the game's (v1.5.7): whatever is not on the table yet goes there, and then each stack of the group is offered whole.</summary>
            [OnlyInTheFake]
            private void TransferAll(List<FakeBarterItem> group)
            {
                WholeGroups.Add(group);
                foreach (FakeBarterItem thing in group.Where(thing => !thing.IsOffered).ToList())
                {
                    thing.ExecuteAction();
                }

                foreach (FakeBarterItem thing in group)
                {
                    thing.CurrentOfferedAmount = thing.TotalItemCount;
                }
            }

            public List<FakeBarterItem> LeftGoldList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightGoldList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftItemList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightItemList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftPrisonerList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightPrisonerList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftFiefList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightFiefList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftOtherList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightOtherList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftDiplomaticList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightDiplomaticList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftOfferList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightOfferList { get; } = new List<FakeBarterItem>();
        }

        private static FakeBarter SimpleDeal()
        {
            var barter = new FakeBarter();
            barter.LeftGoldList.Add(Gold(1500, barter.LeftOfferList));
            barter.RightItemList.Add(Item("Sumpter Horse", offer: barter.RightOfferList));
            return barter;
        }

        /// <summary>The row of a side's gold.</summary>
        private static FakeBarterItem Gold(int count, List<FakeBarterItem>? offer = null) =>
            new FakeBarterItem("Denars")
            {
                BarterableType = "gold_barterable",
                Barterable = new FakeGold(),
                IsMultiple = count > 1,
                TotalItemCount = count,
                Offer = offer,
            };

        /// <summary>The row of an item, whose name on it is the plain one.</summary>
        private static FakeBarterItem Item(string name, string? quality = null, int count = 1, List<FakeBarterItem>? offer = null) =>
            new FakeBarterItem(name)
            {
                BarterableType = "item_barterable",
                Barterable = new FakeGoods(name, quality),
                IsMultiple = count > 1,
                TotalItemCount = count,
                Offer = offer,
            };

        /// <summary>The game's dialog that asks for the amount of gold.</summary>
        private readonly FakeNameDialog _dialog = new FakeNameDialog();

        /// <summary>The table's list, as the screen has it.</summary>
        private ListSource Table(FakeBarter barter) => KnownScreens.CreateBarterSource(barter, _dialog, Log)!;

        /// <summary>The registered screen, with the game's item popup and its dialog as a test sets them.</summary>
        private static ScreenDescriptor Screen(IItemPopup? popup = null, INameDialog? dialog = null)
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), popup ?? noGame, noGame, noGame, dialog ?? noGame);
            return registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterVM")!;
        }

        /// <summary>Down from the top, as often as it takes to stand on a row.</summary>
        private static void GoTo(ScreenInPlay play, int row)
        {
            for (int index = 0; index <= row; index++)
            {
                Assert.Single(play.SaidAt(Key.Down));
            }
        }

        /// <summary>
        /// Round 158, from a session's notes: the row of a masterwork weapon and the row of a rusty
        /// one read the same. The game writes the plain name on the table and keeps the quality
        /// behind it; the trade screen has it in the name, and so has the row here, and what Space
        /// says of it.
        /// </summary>
        [Fact]
        public void AnItemIsCalledWithItsQuality()
        {
            FakeBarter barter = SimpleDeal();
            barter.RightItemList.Add(Item("Spatha", "Masterwork", offer: barter.RightOfferList));
            barter.RightItemList.Add(Item("Spatha", "Rusty", count: 2, offer: barter.RightOfferList));
            ListSource source = Table(barter);

            Assert.Equal("Sumpter Horse", source.TextAt(5));
            Assert.Equal("Masterwork Spatha", source.TextAt(6));
            Assert.Equal("Rusty Spatha, 1 of 2 to offer", source.TextAt(7));

            Assert.Equal("Offered Masterwork Spatha.", Space(source, 6));
            Assert.Equal("Masterwork Spatha, offered", source.TextAt(6));
            Assert.Equal("Masterwork Spatha, offered", source.TextAt(9));
            Assert.Equal("Took back Masterwork Spatha.", Space(source, 9));
        }

        /// <summary>Gold, a prisoner and a promise have no item behind them, and none is looked for. Nor is a row left without a name where the game keeps no item.</summary>
        [Fact]
        public void WhatHasNoItemBehindIt_KeepsTheNameOfTheScreen()
        {
            FakeBarter barter = SimpleDeal();
            barter.RightPrisonerList.Add(new FakeBarterItem("Caladog") { Barterable = new FakePrisoner() });
            barter.RightItemList[0].Barterable = null;
            ListSource source = Table(barter);

            Assert.Equal(
                new[]
                {
                    "Offer appeal: 40 percent, they would not accept",
                    "Auto Offer",
                    "Minarvina, gold",
                    "Denars, 1 of 1500 to offer",
                    "Polmarc, items",
                    "Sumpter Horse",
                    "Polmarc, prisoners",
                    "Caladog",
                },
                Rows(source));
        }

        /// <summary>
        /// Period reads an item's numbers, the popup of the trade screen. Nothing else on the table has
        /// any, and the game is not asked for them. The small pictures belong to the card of the trade
        /// screen, which no item on this table brings up (round 167; BarterScreen.xml and
        /// BarterItemTuple.xml, read from the game's files, v1.5.7).
        /// </summary>
        [Fact]
        public void PeriodReadsAnItemsNumbers()
        {
            FakeBarter barter = SimpleDeal();
            FakeBarterItem spatha = Item("Spatha", "Masterwork");
            barter.RightItemList.Insert(0, spatha);
            var popup = new FakeItemPopup();
            popup.StatsOf[spatha.Barterable!] = "Masterwork Spatha. Swing Damage: 71 Cut.";
            popup.PicturesOf[spatha.Barterable!] = new[] { "Civillian", "One Handed" };
            var play = new ScreenInPlay(Screen(popup), barter, Log);

            GoTo(play, 3);
            Assert.Equal(new[] { "No details." }, play.Said(play.Keys.InspectCurrentItem));
            Assert.Empty(popup.Asked);

            play.SaidAt(Key.Down);
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Masterwork Spatha. Swing Damage: 71 Cut." }, play.Said(play.Keys.InspectCurrentItem));
            Assert.Equal(new[] { spatha.Barterable }, popup.Asked);
        }

        /// <summary>Ctrl plus Period opens the page that a right click opens: a prisoner's, a fief's, a kingdom's. Gold and items have none.</summary>
        [Fact]
        public void TheRightClicksPage_OpensWithTheEncyclopediasKey()
        {
            FakeBarter barter = SimpleDeal();
            barter.RightPrisonerList.Add(new FakeBarterItem("Caladog") { Barterable = new FakePrisoner(), ActiveLink = "Hero-lord_5_1" });
            var reader = new FakeScreenReader();
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeBarter).FullName!, Screen());
            registry.Register(typeof(FakePage).FullName!, new ScreenDescriptor("Page"));
            var opened = new List<string>();
            NarrationCoordinator keys = null!;
            keys = new NarrationCoordinator(reader, registry, Log, openEncyclopediaLink: link =>
            {
                opened.Add(link);
                keys.OnMovieLoaded("the page", new FakePage());
                return null;
            });
            keys.OnMovieLoaded("BarterScreen", barter);

            keys.FocusLast();
            Assert.StartsWith("Caladog,", reader.Announced.Last().Text);
            keys.MovePrevious();
            keys.MovePrevious();
            Assert.StartsWith("Sumpter Horse,", reader.Announced.Last().Text);
            keys.OpenEncyclopediaForCurrentItem();
            Assert.Equal("No encyclopedia entry here.", reader.Announced.Last().Text);
            Assert.Empty(opened);

            keys.FocusLast();
            keys.OpenEncyclopediaForCurrentItem();
            Assert.Equal(new[] { "Hero-lord_5_1" }, opened);
            Assert.Equal("Page", reader.Announced.Last().Text);
        }

        private sealed class FakePage
        {
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            FakeBarter barter = SimpleDeal();
            barter.LeftGoldList[0].ExecuteAction();
            barter.RightItemList[0].ExecuteAction();

            AssertEveryRowHasAnIdentityOfItsOwn(Table(barter));
        }

        // Round 147: what each side offers comes last, under a heading that stands there only
        // while that side offers something. Held by its place alone, the cursor there slid onto
        // another thing as soon as Space took one back, and the next Space took that one back.
        [Fact]
        public void AThingTakenBackFromTheOffer_LeavesAGap_AndTheNextSpaceTakesNothing()
        {
            FakeBarter barter = SimpleDeal();
            barter.LeftItemList.Add(new FakeBarterItem("Grain") { Offer = barter.LeftOfferList });
            barter.LeftGoldList[0].ExecuteAction();
            barter.LeftItemList[0].ExecuteAction();
            barter.RightItemList[0].ExecuteAction();
            var navigator = new ListNavigator(Table(barter));
            Assert.True(navigator.TryFocusIndex(9));
            Assert.Equal("Denars, 1 of 1500 to offer, offered, 10 of 13", navigator.ReadCurrent());

            Assert.True(navigator.Activate().Activated);

            Assert.True(navigator.Activate().NothingToActivate);
            Assert.True(barter.LeftItemList[0].IsOffered);
            Assert.Equal("Grain, offered, 10 of 12", navigator.MoveNext());
        }

        [Fact]
        public void WhenTheLastOfAnOfferIsTakenBack_ItsHeadingGoesToo_AndTheCursorStaysBetweenItsNeighbours()
        {
            foreach (bool down in new[] { true, false })
            {
                FakeBarter barter = SimpleDeal();
                barter.LeftGoldList[0].ExecuteAction();
                barter.RightItemList[0].ExecuteAction();
                var navigator = new ListNavigator(Table(barter));
                Assert.True(navigator.TryFocusIndex(7));

                navigator.Activate();

                Assert.Equal(
                    down ? "Offered by Polmarc, heading, 7 of 8" : "Sumpter Horse, offered, 6 of 8",
                    down ? navigator.MoveNext() : navigator.MovePrevious());
            }
        }

        /// <summary>A thing keeps its row among what its side has, and the cursor keeps the row, whatever the offers below hold.</summary>
        [Fact]
        public void AThingPutIntoTheOffer_KeepsTheCursorOnItsOwnRow()
        {
            FakeBarter barter = SimpleDeal();
            barter.RightItemList[0].ExecuteAction();
            var navigator = new ListNavigator(Table(barter));
            Assert.True(navigator.TryFocusIndex(7));
            Assert.Equal("Sumpter Horse, offered, 8 of 8", navigator.ReadCurrent());

            barter.LeftGoldList[0].ExecuteAction();
            Assert.Equal("Sumpter Horse, offered, 10 of 10", navigator.ReadCurrent());

            Assert.True(navigator.TryFocusIndex(5));
            navigator.Activate();
            Assert.Equal("Sumpter Horse, 6 of 8", navigator.ReadCurrent());
        }

        // Round 147: the keys and the manual say to choose how many first, and then to offer
        // them. The game sets the amount of a stack back to one as it goes into the offer, so
        // Space offered one of them, whatever had been chosen, and said nothing.
        [Theory]
        [InlineData(1)]
        [InlineData(500)]
        [InlineData(1500)]
        public void SpaceOffersAsManyAsWereChosen(int chosen)
        {
            FakeBarter barter = SimpleDeal();
            FakeBarterItem denars = barter.LeftGoldList[0];
            ListSource source = Table(barter);
            denars.CurrentOfferedAmount = chosen;

            Assert.Equal(chosen == 1 ? "Offered one Denars." : $"Offered {chosen} Denars.", Space(source, 3));

            Assert.True(denars.IsOffered);
            Assert.Equal(chosen, denars.CurrentOfferedAmount);
            Assert.Equal($"Denars, {chosen} of 1500 to offer, offered", source.TextAt(3));
        }

        /// <summary>Taken back, a stack starts at one again, as the game leaves it. What is said is how many lay on the table.</summary>
        [Fact]
        public void WhatIsTakenBack_StartsAtOneAgain()
        {
            FakeBarter barter = SimpleDeal();
            FakeBarterItem denars = barter.LeftGoldList[0];
            ListSource source = Table(barter);
            denars.CurrentOfferedAmount = 500;
            Space(source, 3);

            Assert.Equal("Took back 500 Denars.", Space(source, 3));

            Assert.False(denars.IsOffered);
            Assert.Equal(1, denars.CurrentOfferedAmount);
        }

        /// <summary>Round 147, the owner's choice: Space says what was done. A thing there is one of goes by its name.</summary>
        [Fact]
        public void SpaceSaysWhatWasOffered_AndWhatWasTakenBack()
        {
            FakeBarter barter = SimpleDeal();
            ListSource source = Table(barter);

            Assert.Equal("Offered Sumpter Horse.", Space(source, 5));
            Assert.Equal("Took back Sumpter Horse.", Space(source, 5));

            barter.RightItemList[0].Offer = null;
            Assert.Equal("Nothing moved.", Space(source, 5));
        }

        /// <summary>
        /// Round 164: the picture in the middle turns with the press that brings it about, and so
        /// Space says it behind what it did. Once they would accept, each press says so. While they
        /// would not yet, nothing is said of it, and the press that spoils a good offer says that.
        /// </summary>
        [Fact]
        public void SpaceSaysWhetherTheyWouldAccept_OnceTheyWould_AndWhenAPressSpoilsIt()
        {
            FakeBarter barter = SimpleDeal();
            barter.RightItemList.Add(Item("Spatha", "Masterwork", offer: barter.RightOfferList));
            barter.TheyWant = offers => offers.Contains(barter.RightItemList[0]);
            ListSource source = Table(barter);

            Assert.Equal("Offered Masterwork Spatha.", Space(source, 6));
            Assert.Equal("Offered Sumpter Horse. They would accept.", Space(source, 5));
            Assert.Equal("Sumpter Horse, offered", source.TextAt(5));
            Assert.Equal("Took back Masterwork Spatha. They would accept.", Space(source, 6));
            Assert.Equal("Took back Sumpter Horse. They would not accept.", Space(source, 5));
        }

        /// <summary>
        /// The same with the amount of what lies on the table: a step says it behind the number, and
        /// so does the row, which is what is read when a held arrow is let go and when an amount was
        /// typed. An amount that is not on the table yet turns nothing, and says nothing of it.
        /// </summary>
        [Fact]
        public void AnAmountOnTheTableSaysWhetherTheyWouldAccept()
        {
            FakeBarter barter = SimpleDeal();
            FakeBarterItem denars = Gold(9000, barter.RightOfferList);
            barter.RightGoldList.Add(denars);
            barter.TheyWant = offers => offers.Contains(denars) && denars.CurrentOfferedAmount >= 5000;
            var play = new ScreenInPlay(Screen(dialog: _dialog), barter, Log);
            GoTo(play, 5);

            Assert.Equal("Denars, 6000 of 9000 to offer", SaidAtTyped(play, "6000"));
            Assert.Equal(new[] { "Offered 6000 Denars. They would accept." }, play.SaidAt(Key.Space));
            Assert.Equal("101 of 1500 to offer", Table(barter).AdjustAt!(3, +100));
            Assert.Equal("Denars, 101 of 1500 to offer", Table(barter).TextAt(3));
            Assert.Equal(new[] { "5000 of 9000 to offer, they would accept" }, play.SaidAt(Key.Left, Key.LeftControl));
            Assert.Equal(new[] { "4900 of 9000 to offer, they would not accept" }, play.SaidAt(Key.Left, Key.LeftShift));
            Assert.Equal(new[] { "4800 of 9000 to offer" }, play.SaidAt(Key.Left, Key.LeftShift));
            Assert.Equal("Denars, 7000 of 9000 to offer, offered, they would accept", SaidAtTyped(play, "7000"));
            Assert.Equal(new[] { "Denars, 7000 of 9000 to offer, offered, they would accept, 6 of 10" }, play.Said(play.Keys.ReadCurrent));

            play.SaidAtEnter();
            Assert.Equal("Denars, 7000 of 9000 to offer, offered", _dialog.AskedTitle);
        }

        /// <summary>
        /// Round 164: the picture in the middle is a button too, "Auto Offer" by its tooltip. The
        /// game then searches for an offer that the other side would accept. It puts things of the
        /// player's on the table or takes some away, one thing or many, and it can fall short
        /// (BarterVM.ExecuteAutoBalance and BarterHelper, read from the game's code, v1.5.7). What
        /// the player would give away is said by name, each thing with how many of it.
        /// </summary>
        [Fact]
        public void TheAutoOfferSaysWhatItChanged_AndWhetherTheyWouldAccept()
        {
            FakeBarter barter = SimpleDeal();
            FakeBarterItem denars = Gold(9000, barter.RightOfferList);
            FakeBarterItem horse = barter.RightItemList[0];
            FakeBarterItem grain = Item("Grain", count: 40, offer: barter.RightOfferList);
            barter.RightGoldList.Add(denars);
            barter.RightItemList.Add(grain);
            barter.TheyWant = offers => offers.Contains(denars) && denars.CurrentOfferedAmount >= 5000;
            ListSource source = Table(barter);

            barter.AutoBalance = () => Offer(denars, 5001);
            Assert.Equal("Offered 5001 Denars. They would accept.", Space(source, 1));

            barter.AutoBalance = () => { };
            Assert.Equal("Nothing moved. They would accept.", Space(source, 1));

            barter.AutoBalance = () => denars.CurrentOfferedAmount = 5000;
            Assert.Equal("Took back one Denars. They would accept.", Space(source, 1));

            barter.AutoBalance = () =>
            {
                Offer(horse, 1);
                Offer(grain, 12);
                denars.CurrentOfferedAmount = 4000;
            };
            Assert.Equal("Offered Sumpter Horse, 12 Grain. Took back 1000 Denars. They would not accept.", Space(source, 1));
        }

        /// <summary>
        /// Round 165, the owner's answer to Q121. A button stands over each group, and puts all of it
        /// on the table: whatever is not there yet, and the whole of each stack, also of one that lay
        /// there in part (BarterToggleTuple.xml and BarterVM.ExecuteTransferAll, read from the game's
        /// files, v1.5.7). Ctrl plus Space presses it from the group's heading and from any row of it.
        /// </summary>
        [Theory]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        public void CtrlAndSpaceOffersTheWholeGroup_FromAnyRowOfIt(int row)
        {
            FakeBarter barter = GrainAndHorses();
            barter.TheyWant = offers => offers.Count == 2;
            var play = new ScreenInPlay(Screen(), barter, Log);
            GoTo(play, row);

            Assert.Equal(new[] { "Offered 3 Sumpter Horse, 12 Grain. They would accept." }, play.SaidAt(Key.Space, Key.LeftControl));
            Assert.Equal(new[] { 3, 12 }, barter.RightOfferList.Select(thing => thing.CurrentOfferedAmount));
            Assert.Same(barter.RightItemList, Assert.Single(barter.WholeGroups));

            Assert.Equal(new[] { "Nothing moved. They would accept." }, play.SaidAt(Key.Space, Key.LeftControl));
        }

        /// <summary>Only what the press added is named: the rest of a stack, and nothing of what lay there whole.</summary>
        [Fact]
        public void TheWholeGroup_NamesWhatWasNotOnTheTableYet()
        {
            FakeBarter barter = GrainAndHorses();
            Offer(barter.RightItemList[0], 3);
            Offer(barter.RightItemList[1], 4);
            var play = new ScreenInPlay(Screen(), barter, Log);
            GoTo(play, 5);

            Assert.Equal(new[] { "Offered 8 Grain." }, play.SaidAt(Key.Space, Key.LeftControl));
        }

        /// <summary>Four groups have the button, on either side. Each presses its own.</summary>
        [Fact]
        public void EachGroupHasItsOwnButton()
        {
            var barter = new FakeBarter();
            List<FakeBarterItem>[] groups =
            {
                barter.LeftItemList, barter.LeftPrisonerList, barter.LeftFiefList, barter.LeftOtherList,
                barter.RightItemList, barter.RightPrisonerList, barter.RightFiefList, barter.RightOtherList,
            };
            foreach (List<FakeBarterItem> group in groups)
            {
                group.Add(new FakeBarterItem("Thing"));
            }

            ListSource source = Table(barter);
            for (int group = 0; group < groups.Length; group++)
            {
                source.AlternateAt!(2 + (2 * group));
                source.AlternateAt!(3 + (2 * group));
                Assert.Equal(new[] { groups[group], groups[group] }, barter.WholeGroups);
                barter.WholeGroups.Clear();
            }
        }

        /// <summary>
        /// Gold has no such button. The one over the promises between realms calls something that the
        /// game does not have, so it does nothing (BarterScreen.xml against BarterVM, v1.5.7). And
        /// what lies on the table has none.
        /// </summary>
        [Fact]
        public void WhatHasNoButtonForAWholeGroup_SaysSo()
        {
            FakeBarter barter = SimpleDeal();
            barter.LeftDiplomaticList.Add(new FakeBarterItem("Tribute"));
            barter.RightDiplomaticList.Add(new FakeBarterItem("Peace"));
            Offer(barter.RightItemList[0], 1);
            var play = new ScreenInPlay(Screen(), barter, Log);

            int[] theirItems = { 6, 7 };
            for (int row = 0; row < 12; row++)
            {
                play.SaidAt(Key.Down);
                if (!theirItems.Contains(row))
                {
                    Assert.Equal(new[] { "No second action here." }, play.SaidAt(Key.Space, Key.LeftControl));
                }
            }

            Assert.Empty(barter.WholeGroups);
        }

        /// <summary>U is a second action on other screens. Here it stays the game's, which has a key on it in a scene, and a slip of the finger gives nothing away.</summary>
        [Fact]
        public void TheLetterForASecondAction_OffersNothing()
        {
            FakeBarter barter = GrainAndHorses();
            var play = new ScreenInPlay(Screen(), barter, Log);
            GoTo(play, 5);

            Assert.Empty(play.SaidAt(Key.U));
            Assert.Empty(barter.WholeGroups);
        }

        /// <summary>The player has three horses and twelve grain to offer, rows 5 and 6 under their heading.</summary>
        private static FakeBarter GrainAndHorses()
        {
            FakeBarter barter = SimpleDeal();
            barter.RightItemList.Clear();
            barter.RightItemList.Add(Item("Sumpter Horse", count: 3, offer: barter.RightOfferList));
            barter.RightItemList.Add(Item("Grain", count: 12, offer: barter.RightOfferList));
            return barter;
        }

        /// <summary>The game puts so many of a thing on the table.</summary>
        private static void Offer(FakeBarterItem thing, int amount)
        {
            thing.ExecuteAction();
            thing.CurrentOfferedAmount = amount;
        }

        /// <summary>What is said once an amount was typed for the gold under the cursor.</summary>
        private string SaidAtTyped(ScreenInPlay play, string amount)
        {
            Assert.Empty(play.SaidAtEnter());
            return Assert.Single(play.Said(() => _dialog.Answer!(amount)));
        }

        /// <summary>What a press of Space on a row says.</summary>
        private static string Space(ListSource source, int row)
        {
            ActivationResult result = new ListNavigator(source).Activate(row);
            Assert.True(result.Speak);
            return result.Announcement;
        }

        /// <summary>
        /// Round 158, the owner's answer: Enter on gold, either side's and on the table too, asks
        /// for the amount in the game's own dialog for a text. Its title is the row, which has the
        /// amount as it stands and the most there is. Its box is empty, since the keys would
        /// write behind what stands in it. On every other row Enter stays the game's, which
        /// proposes the deal.
        /// </summary>
        [Fact]
        public void EnterOnGoldAsksForTheAmount_AndIsTheGamesOnEveryOtherRow()
        {
            FakeBarter barter = SimpleDeal();
            barter.RightGoldList.Add(Gold(9550, barter.RightOfferList));
            barter.RightGoldList[0].ExecuteAction();
            barter.RightPrisonerList.Add(new FakeBarterItem("Caladog") { Barterable = new FakePrisoner() });
            barter.IsOfferDisabled = false;
            var play = new ScreenInPlay(Screen(dialog: _dialog), barter, Log);
            var gold = new List<string>();
            foreach (string row in Rows(Table(barter)))
            {
                Assert.StartsWith(row, Assert.Single(play.SaidAt(Key.Down)));
                int askedBefore = _dialog.AskedTitles.Count;

                Assert.Empty(play.SaidAtEnter());

                bool wasAsked = _dialog.AskedTitles.Count > askedBefore;
                Assert.Equal(wasAsked, play.Keys.TakesEnterFrom(barter));
                if (wasAsked)
                {
                    Assert.StartsWith(_dialog.AskedTitle, row);
                    Assert.Equal((NameKind.Amount, string.Empty), (_dialog.AskedKind, _dialog.AskedStart));
                    gold.Add(_dialog.AskedTitle!);
                }
            }

            Assert.Equal(
                new[] { "Denars, 1 of 1500 to offer", "Denars, 1 of 9550 to offer, offered", "Denars, 1 of 9550 to offer, offered" },
                gold);
        }

        /// <summary>
        /// Round 164: the game's button is grey until the other side would accept, and its Enter
        /// does nothing then (both barter views and BarterVM.SendOffer, read from the game's code,
        /// v1.5.7). Nobody said so. On gold Enter is the mod's, and asks for the amount all the same.
        /// </summary>
        [Fact]
        public void WhileTheyWouldNotAccept_EnterSaysThatTheButtonIsGrey()
        {
            FakeBarter barter = SimpleDeal();
            var play = new ScreenInPlay(Screen(dialog: _dialog), barter, Log);

            foreach (string row in Rows(Table(barter)))
            {
                Assert.StartsWith(row, Assert.Single(play.SaidAt(Key.Down)));

                string[] said = play.SaidAtEnter();

                Assert.Equal(row.StartsWith("Denars", StringComparison.Ordinal) ? Array.Empty<string>() : new[] { "Confirm, disabled" }, said);
            }

            Assert.Equal("Denars, 1 of 1500 to offer", Assert.Single(_dialog.AskedTitles));
        }

        /// <summary>The number typed is set as the slider sets it, and the row says the amount that was set. An empty box leaves it as it was.</summary>
        [Theory]
        [InlineData("500", 500)]
        [InlineData("1500", 1500)]
        [InlineData("1501", 1500)]
        [InlineData("99999999999999999999", 1500)]
        [InlineData("0", 1)]
        [InlineData("", 20)]
        public void TheAmountTyped_IsHeldToWhatThereIs_AndTheRowSaysItOnce(string typed, int amount)
        {
            FakeBarter barter = SimpleDeal();
            FakeBarterItem denars = barter.LeftGoldList[0];
            denars.CurrentOfferedAmount = 20;
            var play = new ScreenInPlay(Screen(dialog: _dialog), barter, Log);
            GoTo(play, 3);

            play.SaidAtEnter();
            Assert.Equal(20, denars.CurrentOfferedAmount);

            Assert.Equal(new[] { $"Denars, {amount} of 1500 to offer" }, play.Said(() => _dialog.Answer!(typed)));
            Assert.Equal(amount, denars.CurrentOfferedAmount);
            Assert.Empty(play.Said(() => { }));
        }

        /// <summary>Typed for gold that lies on the table, the amount is changed there, and it goes on lying there.</summary>
        [Fact]
        public void TheAmountOfOfferedGold_IsChangedOnTheTable()
        {
            FakeBarter barter = SimpleDeal();
            FakeBarterItem denars = barter.LeftGoldList[0];
            denars.ExecuteAction();
            var play = new ScreenInPlay(Screen(dialog: _dialog), barter, Log);
            play.Keys.FocusLast();

            play.SaidAtEnter();

            Assert.Equal(new[] { "Denars, 500 of 1500 to offer, offered" }, play.Said(() => _dialog.Answer!("500")));
            Assert.Equal((500, true, 1), (denars.CurrentOfferedAmount, denars.IsOffered, denars.Transfers));
        }

        /// <summary>A side's one coin is gold too: Enter there asks, and proposes nothing.</summary>
        [Fact]
        public void EnterOnASingleCoinAsksToo()
        {
            FakeBarter barter = SimpleDeal();
            barter.LeftGoldList[0] = Gold(1, barter.LeftOfferList);
            var play = new ScreenInPlay(Screen(dialog: _dialog), barter, Log);
            GoTo(play, 3);

            play.SaidAtEnter();

            Assert.Equal("Denars", _dialog.AskedTitle);
            Assert.True(play.Keys.TakesEnterFrom(barter));
        }

        /// <summary>
        /// An amount is said in full, as the box that takes it and the pile on the table have it
        /// (round 158). The short form beside the slider, "43k", could not say whether the number
        /// that was typed is the one that was set.
        /// </summary>
        [Fact]
        public void AnAmountIsSaidInFull()
        {
            FakeBarter barter = SimpleDeal();
            barter.LeftGoldList[0].TotalItemCount = 9550123;
            barter.LeftGoldList[0].CurrentOfferedAmount = 43125;
            ListSource source = Table(barter);

            Assert.Equal("Denars, 43125 of 9550123 to offer", source.TextAt(3));
            Assert.Equal("44125 of 9550123 to offer", source.AdjustAt!(3, +1000));
        }

        /// <summary>
        /// The keys name only keys that act on a keyboard. The game's reset of the offer has none:
        /// both barter views reset on the game's Reset, a gamepad button only, and R is the
        /// game's Randomize, which they do not read (MissionGauntletBarterView,
        /// GauntletMapConversationBarterView and GenericPanelGameKeyCategory, read from the
        /// game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void TheKeysNameNoKeyForTheGamesReset_WhichHasNoneOnAKeyboard()
        {
            Assert.Equal(
                "Up and down browse both sides' offerings and the current offer. "
                    + "Space moves the focused thing in or out of the offer, and with Ctrl it offers the whole group. "
                    + "Left and Right choose how many first, "
                    + "Shift steps by hundreds and Ctrl by thousands. "
                    + "Enter on gold lets you type the amount, and on any other row it proposes the deal. "
                    + "Escape calls it off. "
                    + "Period reads an item's stats.",
                Screen().AttachHint);
        }

        /// <summary>
        /// "Escape calls it off" holds in a scene too (round 155). There the game's talk, which
        /// is switched off under the barter, still heard the key and opened the pause menu
        /// (MissionGauntletConversationView, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void EscapeIsTheBartersInASceneToo()
        {
            Assert.True(Screen().KeepsEscapeFromTheScene);
        }

        [Fact]
        public void SidesFlattenByOwnerAndCategory_EmptyPoolsSkipped()
        {
            var source = Table(SimpleDeal());

            Assert.Equal(6, source.Count());
            Assert.Equal("Offer appeal: 40 percent, they would not accept", source.TextAt(0));
            Assert.Equal("Auto Offer", source.TextAt(1));
            Assert.Equal("Minarvina, gold", source.TextAt(2));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(2));
            Assert.Equal("Denars, 1 of 1500 to offer", source.TextAt(3));
            Assert.Equal("Polmarc, items", source.TextAt(4));
            Assert.Equal("Sumpter Horse", source.TextAt(5));
        }

        /// <summary>
        /// Round 164: the screen shows the whole time whether the other side would accept, by the
        /// colour of its bar and by the picture in the middle. Both follow the game's flag and not
        /// the number: that is rounded, and reads 100 where a little is missing (BarterVM.SendOffer
        /// and RefreshResultBar, BarterScreen.xml, read from the game's code, v1.5.7).
        /// </summary>
        [Theory]
        [InlineData(true, "Offer appeal: 100 percent, they would not accept")]
        [InlineData(false, "Offer appeal: 100 percent, they would accept")]
        public void TheAppealSaysWhetherTheyWouldAccept(bool buttonIsGrey, string row)
        {
            FakeBarter barter = SimpleDeal();
            ListSource source = Table(barter);
            barter.ResultBarOtherPercentage = 100;
            barter.IsOfferDisabled = buttonIsGrey;

            Assert.Equal(row, source.TextAt(0));
        }

        [Fact]
        public void SpaceTransfers_AndLeftRightDriveThePendingAmount()
        {
            var barter = SimpleDeal();
            var source = Table(barter);

            Space(source, 5); // on the horse: into the offer
            Assert.Equal(1, barter.RightItemList[0].Transfers);

            Assert.Equal("1 of 1500 to offer", source.AdjustAt!(3, +1));
            Assert.Equal(1, barter.LeftGoldList[0].Added);
            Assert.Null(source.AdjustAt!(5, +1)); // singles have no amount spinner
        }

        /// <summary>Held, Left and Right go on along an amount (round 149); a single thing has none.</summary>
        [Fact]
        public void TheAmountOfAStackGoesOnWhileHeld()
        {
            ListSource source = Table(SimpleDeal());

            Assert.Equal(Spoken(source).Where(row => row.EndsWith(" to offer", StringComparison.Ordinal)), RowsThatGoOn(source));
            Assert.NotEmpty(RowsThatGoOn(source));
        }

        [Fact]
        public void MagnifiedSteps_WriteTheClampedAmountDirectly()
        {
            // Shift steps by hundreds, Ctrl by thousands (round 66: the 10,000-gold
            // slider at one per press). The signed step arrives whole; the game's
            // one-step spinner stays in charge of bare presses.
            var barter = SimpleDeal();
            var source = Table(barter);

            Assert.NotNull(source.AdjustAt!(3, +100));
            Assert.Equal(101, barter.LeftGoldList[0].CurrentOfferedAmount);
            Assert.Equal(0, barter.LeftGoldList[0].Added); // direct write, not the spinner

            Assert.NotNull(source.AdjustAt!(3, +1000));
            Assert.Equal(1101, barter.LeftGoldList[0].CurrentOfferedAmount);

            Assert.NotNull(source.AdjustAt!(3, +1000));
            Assert.Equal(1500, barter.LeftGoldList[0].CurrentOfferedAmount); // clamped to the stack

            Assert.NotNull(source.AdjustAt!(3, -1000));
            Assert.Equal(500, barter.LeftGoldList[0].CurrentOfferedAmount);
        }

        [Fact]
        public void OfferedAndUntransferableStatesRead()
        {
            var barter = SimpleDeal();
            barter.RightItemList[0].IsOffered = true;
            barter.RightItemList[0].IsItemTransferrable = false;
            var source = Table(barter);

            Assert.Equal("Sumpter Horse, offered", source.TextAt(5));
            Assert.True(source.IsDisabledAt(5));
        }

        // Round 137: the cases that breaking the moved code on purpose found untested.
        [Fact]
        public void ASidesPools_KeepTheirOrder_GoldBeforeItems()
        {
            var barter = SimpleDeal();
            barter.LeftItemList.Add(new FakeBarterItem("Grain"));
            var source = Table(barter);

            Assert.Equal("Minarvina, gold", source.TextAt(2));
            Assert.Equal("Minarvina, items", source.TextAt(4));
            Assert.Equal("Grain", source.TextAt(5));
        }

        [Fact]
        public void TheTwoOffers_ComeLast_EachUnderWhoOffersIt()
        {
            var barter = SimpleDeal();
            barter.LeftOfferList.Add(new FakeBarterItem("Denars"));
            barter.RightOfferList.Add(new FakeBarterItem("Sumpter Horse"));
            var source = Table(barter);

            Assert.Equal(10, source.Count());
            Assert.Equal("Offered by Minarvina", source.TextAt(6));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(6));
            Assert.Equal("Denars", source.TextAt(7));
            Assert.Equal("Offered by Polmarc", source.TextAt(8));
            Assert.Equal("Sumpter Horse", source.TextAt(9));
        }

        [Fact]
        public void ABareLeft_UsesTheGamesOwnSpinnerToo()
        {
            var barter = SimpleDeal();
            var source = Table(barter);

            Assert.Equal("1 of 1500 to offer", source.AdjustAt!(3, -1));
            Assert.Equal(1, barter.LeftGoldList[0].Removed);
            Assert.Equal(1, barter.LeftGoldList[0].CurrentOfferedAmount); // the spinner's own work
        }

        [Fact]
        public void AMagnifiedStepDown_NeverOffersLessThanOne()
        {
            var barter = SimpleDeal();
            barter.LeftGoldList[0].CurrentOfferedAmount = 500;
            var source = Table(barter);

            Assert.NotNull(source.AdjustAt!(3, -1000));
            Assert.Equal(1, barter.LeftGoldList[0].CurrentOfferedAmount);
        }
    }
}

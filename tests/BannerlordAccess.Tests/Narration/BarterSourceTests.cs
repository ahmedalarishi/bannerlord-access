using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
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

            public bool IsMultiple { get; set; }

            public int CurrentOfferedAmount { get; set; } = 1;

            public int TotalItemCount { get; set; } = 1;

            // The game writes an amount below ten thousand in full (CampaignUIHelper, v1.5.7).
            public string CurrentOfferedAmountText => $"{CurrentOfferedAmount}";

            public string TotalItemCountText => $"{TotalItemCount}";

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
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterVM")]
        private sealed class FakeBarter
        {
            public string LeftNameLbl { get; set; } = "Minarvina";

            public string RightNameLbl { get; set; } = "Polmarc";

            public int ResultBarOtherPercentage { get; set; } = 40;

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
            barter.LeftGoldList.Add(new FakeBarterItem("Denars")
            {
                IsMultiple = true,
                TotalItemCount = 1500,
                Offer = barter.LeftOfferList,
            });
            barter.RightItemList.Add(new FakeBarterItem("Sumpter Horse") { Offer = barter.RightOfferList });
            return barter;
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            FakeBarter barter = SimpleDeal();
            barter.LeftGoldList[0].ExecuteAction();
            barter.RightItemList[0].ExecuteAction();

            AssertEveryRowHasAnIdentityOfItsOwn(KnownScreens.CreateBarterSource(barter, Log)!);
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
            var navigator = new ListNavigator(KnownScreens.CreateBarterSource(barter, Log)!);
            Assert.True(navigator.TryFocusIndex(8));
            Assert.Equal("Denars, 1 of 1500 to offer, offered, 9 of 12", navigator.ReadCurrent());

            Assert.True(navigator.Activate().Activated);

            Assert.True(navigator.Activate().NothingToActivate);
            Assert.True(barter.LeftItemList[0].IsOffered);
            Assert.Equal("Grain, offered, 9 of 11", navigator.MoveNext());
        }

        [Fact]
        public void WhenTheLastOfAnOfferIsTakenBack_ItsHeadingGoesToo_AndTheCursorStaysBetweenItsNeighbours()
        {
            foreach (bool down in new[] { true, false })
            {
                FakeBarter barter = SimpleDeal();
                barter.LeftGoldList[0].ExecuteAction();
                barter.RightItemList[0].ExecuteAction();
                var navigator = new ListNavigator(KnownScreens.CreateBarterSource(barter, Log)!);
                Assert.True(navigator.TryFocusIndex(6));

                navigator.Activate();

                Assert.Equal(
                    down ? "Offered by Polmarc, heading, 6 of 7" : "Sumpter Horse, offered, 5 of 7",
                    down ? navigator.MoveNext() : navigator.MovePrevious());
            }
        }

        /// <summary>A thing keeps its row among what its side has, and the cursor keeps the row, whatever the offers below hold.</summary>
        [Fact]
        public void AThingPutIntoTheOffer_KeepsTheCursorOnItsOwnRow()
        {
            FakeBarter barter = SimpleDeal();
            barter.RightItemList[0].ExecuteAction();
            var navigator = new ListNavigator(KnownScreens.CreateBarterSource(barter, Log)!);
            Assert.True(navigator.TryFocusIndex(6));
            Assert.Equal("Sumpter Horse, offered, 7 of 7", navigator.ReadCurrent());

            barter.LeftGoldList[0].ExecuteAction();
            Assert.Equal("Sumpter Horse, offered, 9 of 9", navigator.ReadCurrent());

            Assert.True(navigator.TryFocusIndex(4));
            navigator.Activate();
            Assert.Equal("Sumpter Horse, 5 of 7", navigator.ReadCurrent());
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
            ListSource source = KnownScreens.CreateBarterSource(barter, Log)!;
            denars.CurrentOfferedAmount = chosen;

            Assert.Equal(chosen == 1 ? "Offered one Denars." : $"Offered {chosen} Denars.", Space(source, 2));

            Assert.True(denars.IsOffered);
            Assert.Equal(chosen, denars.CurrentOfferedAmount);
            Assert.Equal($"Denars, {chosen} of 1500 to offer, offered", source.TextAt(2));
        }

        /// <summary>Taken back, a stack starts at one again, as the game leaves it. What is said is how many lay on the table.</summary>
        [Fact]
        public void WhatIsTakenBack_StartsAtOneAgain()
        {
            FakeBarter barter = SimpleDeal();
            FakeBarterItem denars = barter.LeftGoldList[0];
            ListSource source = KnownScreens.CreateBarterSource(barter, Log)!;
            denars.CurrentOfferedAmount = 500;
            Space(source, 2);

            Assert.Equal("Took back 500 Denars.", Space(source, 2));

            Assert.False(denars.IsOffered);
            Assert.Equal(1, denars.CurrentOfferedAmount);
        }

        /// <summary>Round 147, the owner's choice: Space says what was done. A thing there is one of goes by its name.</summary>
        [Fact]
        public void SpaceSaysWhatWasOffered_AndWhatWasTakenBack()
        {
            FakeBarter barter = SimpleDeal();
            ListSource source = KnownScreens.CreateBarterSource(barter, Log)!;

            Assert.Equal("Offered Sumpter Horse.", Space(source, 4));
            Assert.Equal("Took back Sumpter Horse.", Space(source, 4));

            barter.RightItemList[0].Offer = null;
            Assert.Equal("Nothing moved.", Space(source, 4));
        }

        /// <summary>What a press of Space on a row says.</summary>
        private static string Space(ListSource source, int row)
        {
            ActivationResult result = new ListNavigator(source).Activate(row);
            Assert.True(result.Speak);
            return result.Announcement;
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
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);

            Assert.Equal(
                "Up and down browse both sides' offerings and the current offer. "
                    + "Space moves the focused thing in or out of the offer. "
                    + "Left and Right choose how many first, "
                    + "Shift steps by hundreds and Ctrl by thousands. "
                    + "Enter proposes the deal, Escape calls it off.",
                registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterVM")!.AttachHint);
        }

        /// <summary>
        /// "Escape calls it off" holds in a scene too (round 155). There the game's talk, which
        /// is switched off under the barter, still heard the key and opened the pause menu
        /// (MissionGauntletConversationView, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void EscapeIsTheBartersInASceneToo()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);

            Assert.True(registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterVM")!.KeepsEscapeFromTheScene);
        }

        [Fact]
        public void SidesFlattenByOwnerAndCategory_EmptyPoolsSkipped()
        {
            var source = KnownScreens.CreateBarterSource(SimpleDeal(), Log)!;

            Assert.Equal(5, source.Count());
            Assert.Equal("Offer appeal: 40 percent, higher pleases them", source.TextAt(0));
            Assert.Equal("Minarvina, gold", source.TextAt(1));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(1));
            Assert.Equal("Denars, 1 of 1500 to offer", source.TextAt(2));
            Assert.Equal("Polmarc, items", source.TextAt(3));
            Assert.Equal("Sumpter Horse", source.TextAt(4));
        }

        [Fact]
        public void SpaceTransfers_AndLeftRightDriveThePendingAmount()
        {
            var barter = SimpleDeal();
            var source = KnownScreens.CreateBarterSource(barter, Log)!;

            Space(source, 4); // on the horse: into the offer
            Assert.Equal(1, barter.RightItemList[0].Transfers);

            Assert.Equal("1 of 1500 to offer", source.AdjustAt!(2, +1));
            Assert.Equal(1, barter.LeftGoldList[0].Added);
            Assert.Null(source.AdjustAt!(4, +1)); // singles have no amount spinner
        }

        /// <summary>Held, Left and Right go on along an amount (round 149); a single thing has none.</summary>
        [Fact]
        public void TheAmountOfAStackGoesOnWhileHeld()
        {
            ListSource source = KnownScreens.CreateBarterSource(SimpleDeal(), Log)!;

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
            var source = KnownScreens.CreateBarterSource(barter, Log)!;

            Assert.NotNull(source.AdjustAt!(2, +100));
            Assert.Equal(101, barter.LeftGoldList[0].CurrentOfferedAmount);
            Assert.Equal(0, barter.LeftGoldList[0].Added); // direct write, not the spinner

            Assert.NotNull(source.AdjustAt!(2, +1000));
            Assert.Equal(1101, barter.LeftGoldList[0].CurrentOfferedAmount);

            Assert.NotNull(source.AdjustAt!(2, +1000));
            Assert.Equal(1500, barter.LeftGoldList[0].CurrentOfferedAmount); // clamped to the stack

            Assert.NotNull(source.AdjustAt!(2, -1000));
            Assert.Equal(500, barter.LeftGoldList[0].CurrentOfferedAmount);
        }

        [Fact]
        public void OfferedAndUntransferableStatesRead()
        {
            var barter = SimpleDeal();
            barter.RightItemList[0].IsOffered = true;
            barter.RightItemList[0].IsItemTransferrable = false;
            var source = KnownScreens.CreateBarterSource(barter, Log)!;

            Assert.Equal("Sumpter Horse, offered", source.TextAt(4));
            Assert.True(source.IsDisabledAt(4));
        }

        // Round 137: the cases that breaking the moved code on purpose found untested.
        [Fact]
        public void ASidesPools_KeepTheirOrder_GoldBeforeItems()
        {
            var barter = SimpleDeal();
            barter.LeftItemList.Add(new FakeBarterItem("Grain"));
            var source = KnownScreens.CreateBarterSource(barter, Log)!;

            Assert.Equal("Minarvina, gold", source.TextAt(1));
            Assert.Equal("Minarvina, items", source.TextAt(3));
            Assert.Equal("Grain", source.TextAt(4));
        }

        [Fact]
        public void TheTwoOffers_ComeLast_EachUnderWhoOffersIt()
        {
            var barter = SimpleDeal();
            barter.LeftOfferList.Add(new FakeBarterItem("Denars"));
            barter.RightOfferList.Add(new FakeBarterItem("Sumpter Horse"));
            var source = KnownScreens.CreateBarterSource(barter, Log)!;

            Assert.Equal(9, source.Count());
            Assert.Equal("Offered by Minarvina", source.TextAt(5));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(5));
            Assert.Equal("Denars", source.TextAt(6));
            Assert.Equal("Offered by Polmarc", source.TextAt(7));
            Assert.Equal("Sumpter Horse", source.TextAt(8));
        }

        [Fact]
        public void ABareLeft_UsesTheGamesOwnSpinnerToo()
        {
            var barter = SimpleDeal();
            var source = KnownScreens.CreateBarterSource(barter, Log)!;

            Assert.Equal("1 of 1500 to offer", source.AdjustAt!(2, -1));
            Assert.Equal(1, barter.LeftGoldList[0].Removed);
            Assert.Equal(1, barter.LeftGoldList[0].CurrentOfferedAmount); // the spinner's own work
        }

        [Fact]
        public void AMagnifiedStepDown_NeverOffersLessThanOne()
        {
            var barter = SimpleDeal();
            barter.LeftGoldList[0].CurrentOfferedAmount = 500;
            var source = KnownScreens.CreateBarterSource(barter, Log)!;

            Assert.NotNull(source.AdjustAt!(2, -1000));
            Assert.Equal(1, barter.LeftGoldList[0].CurrentOfferedAmount);
        }
    }
}

using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The troop transfer popup of the battle order panel (round 111): the order
    /// "Transfer" opens it over the battle, with a slider for how many troops go and a
    /// row of formations to send them to. Enter and Escape are the game's keys there
    /// (GauntletOrderUIHandler, decompiled v1.5.7); the slider and the target were for
    /// the mouse alone. The fake below has the member names of the game's view models
    /// (MissionOrderTroopControllerVM, OrderTroopItemVM, OrderTroopItemFormationClassVM).
    /// </summary>
    public class OrderTransferSourceTests : ScreenBuilderTests
    {
        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Order.OrderTroopItemFormationClassVM")]
        public sealed class FakeKind
        {
            public int FormationClassValue { get; set; }

            public int TroopCount { get; set; }
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Order.OrderTroopItemVM")]
        public sealed class FakeTarget
        {
            public string FormationName { get; set; } = "1";

            public int CurrentMemberCount { get; set; }

            public bool IsSelected { get; set; }

            public bool IsSelectable { get; set; } = true;

            public List<FakeKind> ActiveFormationClasses { get; } = new List<FakeKind>();
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderTroopControllerVM")]
        public sealed class FakeController
        {
            public bool IsTransferActive { get; set; } = true;

            public bool IsTransferValid { get; set; }

            public string TransferTitleText { get; set; } = "Transfer Troops To 2";

            public string AcceptText { get; set; } = "Accept";

            public string CancelText { get; set; } = "Cancel";

            public int TransferValue { get; set; } = 20;

            public int TransferMaxValue { get; set; } = 20;

            public List<FakeTarget> TransferTargetList { get; } = new List<FakeTarget>();

            [OnlyInTheFake]
            public int Confirmed { get; private set; }

            [OnlyInTheFake]
            public int Canceled { get; private set; }

            public void ExecuteSelectTransferTroop(FakeTarget target)
            {
                foreach (FakeTarget each in TransferTargetList)
                {
                    each.IsSelected = false;
                }

                target.IsSelected = target.IsSelectable;
                IsTransferValid = target.IsSelectable;
                TransferTitleText = "Transfer Troops To " + target.FormationName;
            }

            public void ExecuteConfirmTransfer()
            {
                Confirmed++;
                IsTransferActive = false;
            }

            public void ExecuteCancelTransfer()
            {
                Canceled++;
                IsTransferActive = false;
            }
        }

        [StandsFor("TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderVM")]
        public sealed class FakePanel
        {
            public FakeController TroopController { get; } = new FakeController();
        }

        private readonly FakePanel _panel = new FakePanel();

        public OrderTransferSourceTests()
        {
            FakeController controller = _panel.TroopController;
            var infantry = new FakeTarget { FormationName = "1", CurrentMemberCount = 20, IsSelectable = false };
            infantry.ActiveFormationClasses.Add(new FakeKind { FormationClassValue = 0, TroopCount = 20 });
            var archers = new FakeTarget { FormationName = "2", CurrentMemberCount = 12, IsSelected = true };
            archers.ActiveFormationClasses.Add(new FakeKind { FormationClassValue = 1, TroopCount = 12 });
            var empty = new FakeTarget { FormationName = "3", CurrentMemberCount = 0 };
            controller.TransferTargetList.AddRange(new[] { infantry, archers, empty });
            controller.IsTransferValid = true;
        }

        private ListSource Source() => KnownScreens.CreateOrderTransferSource(_panel, Log)!;

        /// <summary>Round 150: a kind the mod has no word for is counted as troops, and one is one troop.</summary>
        [Fact]
        public void OneTroopOfAKindWithoutAWordIsOneTroop()
        {
            FakeTarget lone = _panel.TroopController.TransferTargetList[2];
            lone.CurrentMemberCount = 1;
            lone.ActiveFormationClasses.Add(new FakeKind { FormationClassValue = 99, TroopCount = 1 });

            Assert.Equal("To formation 3: 1 troop", Rows(Source())[3]);
        }

        [Fact]
        public void TheRowsAreTheAmount_TheFormations_AndTheTwoButtons()
        {
            Assert.Equal(
                new[]
                {
                    "Amount: 20 of 20",
                    "To formation 1: Infantry 20",
                    "To formation 2: Archers 12, selected",
                    "To formation 3: empty",
                    "Accept",
                    "Cancel",
                },
                Rows(Source()));
        }

        /// <summary>The popup's card prints the numbers of the kinds. The game's count without the player stands on no screen.</summary>
        [Fact]
        public void AFormationThatHoldsOnlyThePlayer_IsNotEmpty()
        {
            var own = new FakeTarget { FormationName = "4", CurrentMemberCount = 0 };
            own.ActiveFormationClasses.Add(new FakeKind { FormationClassValue = 2, TroopCount = 1 });
            _panel.TroopController.TransferTargetList.Add(own);

            Assert.Equal("To formation 4: Cavalry 1", Source().TextAt(4));
        }

        [Fact]
        public void AKindTheModHasNoWordFor_IsStillCounted()
        {
            FakeTarget infantry = _panel.TroopController.TransferTargetList[0];
            infantry.ActiveFormationClasses.Add(new FakeKind { FormationClassValue = 9, TroopCount = 3 });

            Assert.Equal("To formation 1: Infantry 20, 3 troops", Source().TextAt(1));
        }

        [Fact]
        public void AFormationTheTroopsComeFrom_CannotBeChosen_AndSaysWhy()
        {
            ListSource source = Source();

            Assert.True(source.IsDisabledAt(1));
            Assert.Contains("come from", source.DisabledReasonAt!(1));
            Assert.False(source.IsDisabledAt(2));
        }

        [Fact]
        public void SpaceOnAFormationChoosesIt_AndSaysWhereTheTroopsGo()
        {
            ListSource source = Source();

            string? result = source.ActivateForResultAt!(3);

            Assert.Equal("Transfer Troops To 3", result);
            Assert.True(_panel.TroopController.TransferTargetList[2].IsSelected);
            Assert.False(_panel.TroopController.TransferTargetList[1].IsSelected);
            Assert.Equal("To formation 3: empty, selected", Source().TextAt(3));
        }

        [Theory]
        [InlineData(-1, 19)]
        [InlineData(-100, 10)]   // Shift: ten at a time
        [InlineData(-1000, 1)]   // Ctrl: all the way
        public void LeftTakesFromTheAmount_NeverBelowOne(int direction, int expected)
        {
            string? spoken = Source().AdjustAt!(0, direction);

            Assert.Equal(expected, _panel.TroopController.TransferValue);
            Assert.Equal($"Amount: {expected} of 20", spoken);
        }

        [Fact]
        public void TheAmountGoesOnWhileHeld() => Assert.Equal(new[] { "Amount: 20 of 20" }, RowsThatGoOn(Source()));

        [Fact]
        public void RightAddsToTheAmount_NeverAboveAllOfThem()
        {
            _panel.TroopController.TransferValue = 5;

            Assert.Equal("Amount: 6 of 20", Source().AdjustAt!(0, 1));
            Assert.Equal("Amount: 16 of 20", Source().AdjustAt!(0, 100));
            Assert.Equal("Amount: 20 of 20", Source().AdjustAt!(0, 100));
            Assert.Equal("Amount: 20 of 20", Source().AdjustAt!(0, 1000));
        }

        [Fact]
        public void TheAcceptRowConfirms_AndSaysWhatWasSent()
        {
            _panel.TroopController.TransferValue = 8;
            ListSource source = Source();

            string? result = source.ActivateForResultAt!(4);

            Assert.Equal(1, _panel.TroopController.Confirmed);
            Assert.Equal("8 sent to formation 2.", result);
        }

        [Fact]
        public void WithNoFormationChosen_TheAcceptRowIsNotAvailable_AndSaysWhy()
        {
            _panel.TroopController.IsTransferValid = false;
            ListSource source = Source();

            Assert.True(source.IsDisabledAt(4));
            Assert.Contains("Choose a formation", source.DisabledReasonAt!(4));
        }

        /// <summary>
        /// Round 164: a formation's own key works while the popup is up. It can choose the very
        /// formation that the troops were to go to, and then none is left to send them to. The
        /// game's Enter does nothing then (MissionOrderTroopControllerVM.OnSelectFormation and
        /// GauntletOrderUIHandler, read from the game's code, v1.5.7). It says what the row of the
        /// same button says.
        /// </summary>
        [Fact]
        public void WithNoFormationChosen_EnterSaysWhatTheAcceptRowSays()
        {
            var play = new ScreenInPlay(Popup(), _panel, Log);
            Assert.Empty(play.SaidAtEnter());

            _panel.TroopController.IsTransferValid = false;

            Assert.Equal(new[] { "Accept, disabled: Choose a formation to send them to first" }, play.SaidAtEnter());
            play.SaidAt(Key.End);
            Assert.Equal(new[] { "Accept, disabled: Choose a formation to send them to first, 5 of 6" }, play.SaidAt(Key.Up));
        }

        [Fact]
        public void TheCancelRowCancels()
        {
            Source().ActivateForResultAt!(5);

            Assert.Equal(1, _panel.TroopController.Canceled);
        }

        [Fact]
        public void TheButtonsHaveTheGamesOwnLabels()
        {
            _panel.TroopController.AcceptText = "Onayla";
            _panel.TroopController.CancelText = "Vazgec";

            string[] rows = Rows(Source());

            Assert.Equal("Onayla", rows[4]);
            Assert.Equal("Vazgec", rows[5]);
        }

        [Fact]
        public void TheScreenIsRegisteredAsTheOrderPanelsSession()
        {
            ScreenDescriptor orders = Orders();

            Assert.True(orders.IsOverlay);
            Assert.NotNull(orders.OverlaySession);
            Assert.Equal("TroopController.IsTransferActive", orders.OverlaySession!.Value.VisibleProperty);
            Assert.Equal("Transfer troops", orders.OverlaySession.Value.Descriptor.ScreenName);
            Assert.Contains("TroopController", orders.ChildViewModelProperties!);
        }

        private static ScreenDescriptor Orders()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find("TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderVM")!;
        }

        private static ScreenDescriptor Popup() => Orders().OverlaySession!.Value.Descriptor;
    }
}

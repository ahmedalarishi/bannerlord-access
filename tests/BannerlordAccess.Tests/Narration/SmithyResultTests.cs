using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The smithy's window with the finished weapon (round 122). The numbers are those of a
    /// Balanced sword, the game's own rules for that quality.
    /// </summary>
    public class SmithyResultTests : SmithyTests
    {
        private readonly FakeCraftingResult _result = new FakeCraftingResult();
        private readonly FakeSmithyGame _game = new FakeSmithyGame();

        private readonly FakeNameDialog _names = new FakeNameDialog();

        public SmithyResultTests()
        {
            Smithy.WeaponDesign.CraftingResultPopup = _result;
            _result.SecondaryUsageSelector.Choose(_result.SecondaryUsageSelector.Add("One Handed"));
            _result.WeaponFlagIconsList.Add(new FakeItemFlag("Civillian"));
            _result.WeaponFlagIconsList.Add(new FakeItemFlag("One Handed"));
            _result.DesignResultPropertyList.Add(new FakeResultProperty("Weight: ", 1.25f) { ShowFloatingPoint = true });
            _result.DesignResultPropertyList.Add(new FakeResultProperty("Thrust Speed: ", 93f, change: 1f));
            _result.DesignResultPropertyList.Add(new FakeResultProperty("Swing Cut Damage: ", 50f, change: 3f));
        }

        private static ScreenDescriptor Window => PopupScreen("WeaponDesign");

        private string Story() => Window.AnnounceBody!(Smithy.WeaponDesign, Log)!;

        private ListSource List() => Window.CustomListSource!(Smithy.WeaponDesign, Log)!;

        /// <summary>The same list with the smithy's side of the game behind it: the test answers its dialog.</summary>
        private ListSource ListWithDialog() => PopupScreenWith(_game, "WeaponDesign", _names).CustomListSource!(Smithy.WeaponDesign, Log)!;

        private void MakeOrder()
        {
            _result.IsInOrderMode = true;
            _result.OrderResultText = "The client is displeased.";
            _result.OrderOwnerRemarkText = "This is not what I ordered.";
            _result.CraftedWeaponFinalWorth = 155;
        }

        [Fact]
        public void AFreeWeapon_OpensWithItsName_AndWhatItsQualityChanged()
        {
            Assert.Equal("Balanced Crafted One Handed Sword. Thrust Speed 94, plus 1. Swing Cut Damage 53, plus 3", Story());
            Assert.Equal(new[] { "CraftingResultPopup.WeaponCraftedText" }, Window.AnnounceProperties);
            Assert.Equal(
                "Up and down browse, H jumps to the name. Space there changes it. Enter or Escape finishes.",
                Window.DynamicAttachHint!(Smithy.WeaponDesign, Log));
        }

        [Fact]
        public void AnOrder_OpensWithTheClientsVerdict()
        {
            MakeOrder();

            Assert.Equal(
                "Balanced Crafted One Handed Sword. The client is displeased. This is not what I ordered. Price 155", Story());
            Assert.Equal(
                "Up and down browse, H jumps to the verdict. Enter or Escape hands the weapon over.",
                Window.DynamicAttachHint!(Smithy.WeaponDesign, Log));
        }

        /// <summary>The numbers are long, and what a player comes for stands behind them.</summary>
        [Fact]
        public void TheHeadingKey_JumpsOverTheNumbers()
        {
            Assert.Equal(new[] { "Name: Balanced Crafted One Handed Sword" }, HeadingStops(List()));

            MakeOrder();
            Assert.Equal(new[] { "The client is displeased." }, HeadingStops(List()));
        }

        /// <summary>The window opens with what the quality changed; F1 reads the rest of the numbers too.</summary>
        [Fact]
        public void F1_ReadsAllNumbersOfTheFinishedWeapon()
        {
            Assert.Equal(
                "Weight 1.25. Thrust Speed 94, plus 1. Swing Cut Damage 53, plus 3", Window.ScreenSummary!(Smithy.WeaponDesign, Log));
        }

        [Fact]
        public void AFreeWeapon_ReadsItsWindow()
        {
            Assert.Equal(
                new[]
                {
                    "One Handed, selected",
                    "Civillian, One Handed",
                    "Weight: 1.25",
                    "Thrust Speed: 94, plus 1",
                    "Swing Cut Damage: 53, plus 3",
                    "Name: Balanced Crafted One Handed Sword",
                    "Done",
                },
                Spoken(List()));
        }

        /// <summary>
        /// The client's number stands in parentheses there. A number the client does not ask
        /// for has none, and the game's mark for it means nothing. Nor is the price wanted.
        /// </summary>
        [Fact]
        public void AnOrder_ReadsWhatTheClientWanted_TheVerdictAndThePrice()
        {
            MakeOrder();
            _result.DesignResultPropertyList.Clear();
            _result.DesignResultPropertyList.Add(Wanted("Weapon Reach: ", 101f, change: 0f, target: 0f, met: false));
            _result.DesignResultPropertyList.Add(Wanted("Swing Cut Damage: ", 50f, change: 3f, target: 55f, met: false));
            _result.DesignResultPropertyList.Add(Wanted("Handling: ", 106f, change: -10f, target: 96f, met: true));
            _result.DesignResultPropertyList.Add(
                new FakeResultProperty("Worth: ", 310f, change: -155f) { TargetValue = 310f });

            Assert.Equal(
                new[]
                {
                    "One Handed, selected",
                    "Civillian, One Handed",
                    "Weapon Reach: 101",
                    "Swing Cut Damage: 53 of 55, not met, plus 3",
                    "Handling: 96 of 96, met, minus 10",
                    "Worth: 155 of 310, minus 155",
                    "The client is displeased.",
                    "This is not what I ordered.",
                    "Price: 155",
                    "Name: Balanced Crafted One Handed Sword",
                    "Done",
                },
                Spoken(List()));
            Assert.Equal(NoAction, Press(List(), "Name"));
        }

        private static FakeResultProperty Wanted(string label, float value, float change, float target, bool met)
        {
            var property = new FakeResultProperty(label, value, change) { TargetValue = target, HasBenefit = met };
            property.OrderRequirementTooltip.HintText = "Order Requirement";
            return property;
        }

        /// <summary>Some clients say nothing about the weapon.</summary>
        [Fact]
        public void AnOrderWithoutARemark_HasNoRowForIt()
        {
            MakeOrder();
            _result.OrderOwnerRemarkText = string.Empty;

            Assert.DoesNotContain(string.Empty, Spoken(List()));
            Assert.EndsWith("The client is displeased. Price 155", Story());
        }

        [Fact]
        public void AnotherUse_SaysWhatTheQualityChangedThere()
        {
            _result.SecondaryUsageSelector.Add("Two Handed").Taken = () =>
            {
                _result.DesignResultPropertyList.Clear();
                _result.DesignResultPropertyList.Add(new FakeResultProperty("Swing Cut Damage: ", 61f, change: 3f));
            };

            Assert.Equal("Two Handed, selected. Swing Cut Damage 64, plus 3", Press(List(), "Two Handed"));
            Assert.Equal("One Handed", Read(List(), "One Handed"));
        }

        /// <summary>The game's own field would hear the mod's keys too, so the name is typed in the game's usual text dialog.</summary>
        [Fact]
        public void TheName_IsTypedInADialog_AndSaidOnceAfterIt()
        {
            ListSource source = ListWithDialog();

            Assert.Null(Press(source, "Name"));
            Assert.Equal(NameKind.Item, _names.AskedKind);
            Assert.Equal("{=2lFwF07j}Change Name", _names.AskedTitle);
            Assert.Equal(string.Empty, _names.AskedStart);
            Assert.Null(source.WhatHappened!());
            _names.Answer!("Oath");

            Assert.Equal("Oath", _result.ItemName);
            Assert.Equal("Name: Oath", source.WhatHappened!());
            Assert.Null(source.WhatHappened!());
        }

        [Fact]
        public void Done_FinishesTheWeapon_AndIsTheRowThatEnterPresses()
        {
            Assert.True(Window.EnterPressesMainRow);

            Assert.Null(PressMain(List()));

            Assert.Equal(1, _result.Finished);
        }

        [Fact]
        public void Done_SaysTheGamesReasonWhileTheNameIsNotAllowed()
        {
            _result.CanConfirm = false;

            Assert.Equal("Done, disabled: Item name should be between 3 and 50 characters", PressMain(List()));
            Assert.Equal(0, _result.Finished);
        }

        /// <summary>After an order the game takes the next one by itself, or goes back to free build.</summary>
        [Fact]
        public void AfterTheWindow_TheScreenSaysWhatIsOnTheAnvilNow()
        {
            string? Left() => Window.PopupClosedText!(Smithy, Log);
            Smithy.CurrentCraftingHero.StaminaPercentage = "78%";

            Assert.Equal("Now: One Handed Sword, stamina 78%", Left());

            Smithy.WeaponDesign.ActiveCraftingOrder = new FakeOrder("Javelin", "Ector", 890);
            Smithy.ForgeReason = "You don't have all required materials!";
            Assert.Equal(
                "Now: Javelin, for Ector, price 890, stamina 78%. Forge, disabled: You don't have all required materials!", Left());
        }

        /// <summary>The flag goes up before the weapon is there, and the second time while the one before still is.</summary>
        [Fact]
        public void TheWindow_OpensWithItsWeapon_AndNotWithTheFlag()
        {
            Assert.Equal("CraftingResultPopup", Window.PopupOpensOnChangeOf);
        }
    }
}

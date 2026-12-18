using System;
using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// BasicTooltipViewModel holds its content as DELEGATES (private _hintProperty /
    /// _tooltipProperties fields, decompile-verified) — the game invokes them on hover.
    /// Invoking the same delegates gives the exact tooltip a sighted player sees
    /// (user parity rule: if they can see it, the mod reads it). This overturns the earlier
    /// "delegate-based, nothing readable" verdicts.
    /// </summary>
    public class TooltipReaderTests
    {
        private readonly LogService _log = new LogService(new FakeLogSink());

        [Fact]
        public void NothingToRead_ComposesNothing()
        {
            Assert.Null(TooltipReader.ReadBasicTooltip(null, _log));
        }

        [Fact]
        public void ASimpleHintDelegate_SpeaksItsText()
        {
            var hint = new FakeBasicTooltip(() => "Loyalty is falling because of the owner's culture.");

            Assert.Equal(
                "Loyalty is falling because of the owner's culture.",
                TooltipReader.ReadBasicTooltip(hint, _log));
        }

        [Fact]
        public void APropertyTooltip_ReadsItsRowsAsDefinitionValuePairs()
        {
            var hint = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow("Loyalty", "54"),
                new FakeTooltipRow("Governor", "+1.5"),
                new FakeTooltipRow("Owner culture", "-3"),
            });

            Assert.Equal(
                "Loyalty: 54. Governor: +1.5. Owner culture: -3",
                TooltipReader.ReadBasicTooltip(hint, _log));
        }

        [Fact]
        public void ExtendedOnlyRowsAndEmptyRows_AreSkippedLikeTheDefaultView()
        {
            var hint = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow(string.Empty, string.Empty),
                new FakeTooltipRow("Hidden math", "42", onlyExtended: true),
                new FakeTooltipRow(string.Empty, "Base value"),
            });

            Assert.Equal("Base value", TooltipReader.ReadBasicTooltip(hint, _log));
        }

        /// <summary>
        /// A smithing piece's hint, as the game writes it (RefreshCraftingPartTooltip,
        /// v1.5.7): some labels bring their colon and a space, some only the space.
        /// </summary>
        [Fact]
        public void ALabelThatBringsItsOwnColon_ReadsWithOne()
        {
            var hint = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow(string.Empty, "Simple Warsword Blade"),
                new FakeTooltipRow("Difficulty: ", "50"),
                new FakeTooltipRow("Swing Damage Factor ", "2.8 C"),
            });

            Assert.Equal(
                "Simple Warsword Blade. Difficulty: 50. Swing Damage Factor: 2.8 C",
                TooltipReader.ReadBasicTooltip(hint, _log));
        }

        /// <summary>Why a smith cannot take an order (GetCraftingOrderDisabledReasonTooltip, v1.5.7): a list, with a dash before each name.</summary>
        [Fact]
        public void AListInATooltip_ReadsAsItsNames()
        {
            var hint = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow("Can not be crafted.", string.Empty),
                new FakeTooltipRow("The following heroes can craft this weapon:", string.Empty),
                new FakeTooltipRow("- Gudra the Shieldmaiden", string.Empty),
                new FakeTooltipRow("- Ira", string.Empty),
            });

            Assert.Equal(
                "Can not be crafted. The following heroes can craft this weapon: Gudra the Shieldmaiden. Ira",
                TooltipReader.ReadBasicTooltip(hint, _log));
        }

        /// <summary>
        /// The game's item tooltip (RefreshItemTooltip, v1.5.7) names the plain item in its
        /// title, also for one with a quality: "Leather Scale Armor" for a "Legendary
        /// Leather Scale Armor". Its numbers have the quality counted in. The trade screen's
        /// own panel shows the full name (ItemMenuVM.ItemName), so the line begins with it.
        /// </summary>
        [Fact]
        public void ANameGivenFromOutside_TakesTheTitleRowsPlace()
        {
            var rows = new List<object>
            {
                FakeTooltipRow.Title("Leather Scale Armor"),
                new FakeTooltipRow("Type", "Body Armor"),
                new FakeTooltipRow("Body Armor", "23"),
            };

            Assert.Equal(
                "Legendary Leather Scale Armor. Type: Body Armor. Body Armor: 23",
                TooltipReader.ComposeRows(rows, _log, "Legendary Leather Scale Armor"));
        }

        [Fact]
        public void WithNoNameFromOutside_TheTitleRowReadsAsItStands()
        {
            var rows = new List<object>
            {
                FakeTooltipRow.Title("Leather Scale Armor"),
                new FakeTooltipRow("Type", "Body Armor"),
            };

            Assert.Equal("Leather Scale Armor. Type: Body Armor", TooltipReader.ComposeRows(rows, _log));
            Assert.Equal("Leather Scale Armor. Type: Body Armor", TooltipReader.ComposeRows(rows, _log, "  "));
        }

        /// <summary>Only the title gives way. A row that merely holds the same words keeps them.</summary>
        [Fact]
        public void ARowThatIsNoTitle_KeepsItsWords()
        {
            var rows = new List<object>
            {
                FakeTooltipRow.Title("Fish Harpoon"),
                new FakeTooltipRow("Class", "Fish Harpoon"),
            };

            Assert.Equal(
                "Cracked Fish Harpoon. Class: Fish Harpoon",
                TooltipReader.ComposeRows(rows, _log, "Cracked Fish Harpoon"));
        }

        /// <summary>
        /// Should the game stop marking the title, the name is not lost without a word: it
        /// is said first, and the rows follow as they stand.
        /// </summary>
        [Fact]
        public void WhereNoRowIsMarkedAsTheTitle_TheNameComesFirst()
        {
            var rows = new List<object>
            {
                new FakeTooltipRow(string.Empty, "Fish Harpoon"),
                new FakeTooltipRow("Type", "Polearm"),
            };

            Assert.Equal(
                "Cracked Fish Harpoon. Fish Harpoon. Type: Polearm",
                TooltipReader.ComposeRows(rows, _log, "Cracked Fish Harpoon"));
        }

        /// <summary>
        /// A picture with no words of its own is called by its tooltip's title (round 152: the
        /// town management screen's consumption icon, whose tooltip the game titles
        /// "Consumption", CampaignUIHelper.GetSettlementConsumptionTooltip, v1.5.7).
        /// </summary>
        [Fact]
        public void ATooltipsTitle_IsReadAlone()
        {
            var tooltip = new FakeBasicTooltip(() => new List<object>
            {
                FakeTooltipRow.Title("Consumption"),
                new FakeTooltipRow("Grain", "3"),
            });

            Assert.Equal("Consumption", TooltipReader.ReadTitle(tooltip, _log));
        }

        [Fact]
        public void ATooltipWithNoTitleRow_HasNoTitle()
        {
            Assert.Null(TooltipReader.ReadTitle(new FakeBasicTooltip(() => new List<object> { new FakeTooltipRow("Grain", "3") }), _log));
            Assert.Null(TooltipReader.ReadTitle(new FakeBasicTooltip(() => "A hint alone"), _log));
            Assert.Null(TooltipReader.ReadTitle(new FakeBasicTooltip(), _log));
            Assert.Null(TooltipReader.ReadTitle(null, _log));
        }

        /// <summary>A tooltip of a title alone reads as the name. One with no row at all stays nothing: a name alone is no detail.</summary>
        [Fact]
        public void ATooltipWithNothingButATitle_ReadsAsTheName()
        {
            var rows = new List<object> { FakeTooltipRow.Title("Fish Harpoon") };

            Assert.Equal("Cracked Fish Harpoon", TooltipReader.ComposeRows(rows, _log, "Cracked Fish Harpoon"));
            Assert.Null(TooltipReader.ComposeRows(new List<object>(), _log, "Cracked Fish Harpoon"));
        }

        /// <summary>
        /// Round 132: a cell loses a full stop at its end, the game's own in Japanese and Chinese
        /// too, also the last one, as it loses a period. The smithy's tooltip on a design's
        /// difficulty is its title and one text (read from the game's code, v1.5.7); the full stop
        /// and the wide marks inside that text stay.
        /// </summary>
        [Fact]
        public void ACellInChinese_LosesTheGamesOwnFullStop()
        {
            var hint = new FakeBasicTooltip(() => new List<object>
            {
                FakeTooltipRow.Title(SmithingDifficulty),
                new FakeTooltipRow(string.Empty, HowDifficultToForge + FullStop),
            });

            Assert.Equal(SmithingDifficulty + ". " + HowDifficultToForge, TooltipReader.ReadBasicTooltip(hint, _log));
        }

        [Fact]
        public void AThrowingDelegate_IsContainedAndReadsAsNothing()
        {
            var hint = new FakeBasicTooltip((Func<string>)(() => throw new InvalidOperationException("boom")));

            Assert.Null(TooltipReader.ReadBasicTooltip(hint, _log));
        }
    }
}

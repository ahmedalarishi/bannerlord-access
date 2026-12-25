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

        /// <summary>
        /// Some rows are worked out by the game, and hold what they said when it last did. So each
        /// is asked to work its words out again before it is read (TooltipProperty.RefreshDefinition
        /// and RefreshValue, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void ARowTheGameWorksOut_SaysWhatItIsNow()
        {
            string name = "Wage", amount = "12";
            var row = FakeTooltipRow.WorkedOut(() => name, () => amount);
            var hint = new FakeBasicTooltip(() => new List<object> { row });

            name = "Daily wage";
            Assert.Equal("Daily wage: 12", TooltipReader.ReadBasicTooltip(hint, _log));

            amount = "15";
            Assert.Equal("Daily wage: 15", TooltipReader.ReadBasicTooltip(hint, _log));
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
        /// Round 163: a row of the siege's list says some of a tooltip's lines and not all, so they
        /// are had one by one, read as the whole tooltip is. The title is left out where the row has
        /// a name of its own.
        /// </summary>
        [Fact]
        public void TheLinesOfATooltip_AreHadOneByOne_AlsoWithoutItsTitle()
        {
            var rows = new List<object>
            {
                FakeTooltipRow.Title("Wall"),
                new FakeTooltipRow(" ", " "),
                new FakeTooltipRow("Hidden math", "42", onlyExtended: true),
                new FakeTooltipRow("Hit Points", "85% (425 / 500)"),
                new FakeTooltipRow("Breached", " "),
            };

            Assert.Equal(new[] { "Wall", "Hit Points: 85% (425 / 500)", "Breached" }, TooltipReader.Lines(rows, _log));
            Assert.Equal(new[] { "Hit Points: 85% (425 / 500)", "Breached" }, TooltipReader.Lines(rows, _log, withoutTitle: true));
            Assert.Equal("Hit Points: 85% (425 / 500). Breached", TooltipReader.ComposeRows(rows, _log, withoutTitle: true));
            Assert.Empty(TooltipReader.Lines(new List<object>(), _log));
        }

        /// <summary>
        /// Round 159: with the game's key for more held, a tooltip shows its further rows, and leaves
        /// out those that only stand in for them. A story notice's button has the clans that would
        /// turn on the player in a short list and in a whole one (SceneNotificationVM, v1.5.7).
        /// </summary>
        [Fact]
        public void TheLongerView_HasTheFurtherRows_AndNotTheOnesTheyReplace()
        {
            var hint = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow(string.Empty, "Relation Changes"),
                new FakeTooltipRow(string.Empty, "dey Tihr: -20, and 1 more", onlyShort: true),
                new FakeTooltipRow(string.Empty, "dey Tihr: -20, dey Meroc: -10", onlyExtended: true),
            });

            Assert.Equal("Relation Changes. dey Tihr: -20, dey Meroc: -10", TooltipReader.ReadBasicTooltip(hint, _log, longerView: true));
            Assert.Equal("Relation Changes. dey Tihr: -20, and 1 more", TooltipReader.ReadBasicTooltip(hint, _log));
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
        /// Round 158: a town far away has "Parties: ???" in the game's tooltip
        /// (RefreshSettlementTooltip, v1.5.7). The encyclopedia had said such a value as "unknown"
        /// for long, and a tooltip had left it to the screen reader.
        /// </summary>
        [Fact]
        public void AValueTheGameWithholds_IsSaidAsUnknown()
        {
            var tooltip = new FakeBasicTooltip(() => new List<object>
            {
                FakeTooltipRow.Title("Poros"),
                new FakeTooltipRow("Parties", "???"),
            });

            Assert.Equal("Poros. Parties: unknown", TooltipReader.ReadBasicTooltip(tooltip, _log));
        }

        /// <summary>
        /// A battle's tooltip has two columns, the attackers' on the left and the defenders' on the
        /// right (AddEncounterParties, v1.5.7): their parties, their kingdoms, their numbers. Read
        /// row by row, "Derthert's Party: Looters", they had made no sense.
        /// </summary>
        [Fact]
        public void TheTwoSidesOfABattle_AreReadOneAfterTheOther()
        {
            var rows = new List<object>
            {
                FakeTooltipRow.Title("Field Battle"),
                new FakeTooltipRow(string.Empty, string.Empty),
                FakeTooltipRow.Marked(FakeTooltipRow.SidesFlag),
                new FakeTooltipRow("Derthert's Party   ", "Temion's Party   "),
                new FakeTooltipRow("Aldric's Party   ", "   "),
                new FakeTooltipRow(string.Empty, string.Empty),
                new FakeTooltipRow("Vlandia   ", "Southern Empire   "),
                new FakeTooltipRow(" Troops (420+12w)", " Troops (?)"),
                FakeTooltipRow.Marked(FakeTooltipRow.SidesOverFlag),
                new FakeTooltipRow("Since", "2 hours"),
            };

            Assert.Equal(
                "Field Battle. Attackers: Derthert's Party, Aldric's Party, Vlandia, Troops 420, 12 wounded. "
                    + "Defenders: Temion's Party, Southern Empire, Troops unknown. Since: 2 hours",
                TooltipReader.ComposeRows(rows, _log, inWords: TroopsAndPrisoners));
        }

        /// <summary>
        /// Round 158, by the owner's word: a hidden number of troops is said with its size, which the
        /// game's question marks tell behind "Troops". Behind "Ships" the same mark is any number
        /// (RefreshMobilePartyTooltip, read from the game's code, v1.5.7). So the label in front of a
        /// cell goes to whoever puts the cell into words.
        /// </summary>
        [Fact]
        public void AHiddenNumberOfTroops_IsSaidWithItsSize_AndHiddenShipsAreUnknown()
        {
            var rows = new List<object>
            {
                FakeTooltipRow.Title("Temion's Party"),
                new FakeTooltipRow("Faction", "Southern Empire"),
                new FakeTooltipRow("Troops", " (?)"),
                new FakeTooltipRow("Prisoners", "??"), // also where a language sets no parentheses
                new FakeTooltipRow("Ships", " (?)"),
            };

            Assert.Equal(
                "Temion's Party. Faction: Southern Empire. Troops: unknown, up to 10. Prisoners: unknown, up to 100. Ships: unknown",
                TooltipReader.ComposeRows(rows, _log, inWords: TroopsAndPrisoners));
        }

        [Fact]
        public void ASideWithNobody_IsLeftOut_AndSidesWithoutTheMarkAfterThem_AreReadAllTheSame()
        {
            var rows = new List<object>
            {
                FakeTooltipRow.Title("Sagora's Raid"),
                FakeTooltipRow.Marked(FakeTooltipRow.SidesFlag),
                new FakeTooltipRow("Looters   ", "   "),
            };

            Assert.Equal("Sagora's Raid. Attackers: Looters", TooltipReader.ComposeRows(rows, _log));
        }

        /// <summary>How a cell is put into words is the caller's: an item's "45+3 damage" is no number of troops.</summary>
        [Fact]
        public void OnlyWhereTheCallerAsksForIt_IsANumberOfTroopsPutIntoWords()
        {
            var rows = new List<object> { new FakeTooltipRow("Troops", " (45+3w)") };

            Assert.Equal("Troops: (45+3w)", TooltipReader.ComposeRows(rows, _log));
            Assert.Equal("Troops: 45, 3 wounded", TooltipReader.ComposeRows(rows, _log, inWords: TroopsAndPrisoners));
        }

        /// <summary>What the map's tooltips are read with, in English.</summary>
        private static string TroopsAndPrisoners(string label, string cell) =>
            new TroopNumbers("Troops", "Prisoners").InWords(label, cell);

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

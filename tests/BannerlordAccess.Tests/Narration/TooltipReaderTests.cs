using System;
using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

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

        [Fact]
        public void AThrowingDelegate_IsContainedAndReadsAsNothing()
        {
            var hint = new FakeBasicTooltip((Func<string>)(() => throw new InvalidOperationException("boom")));

            Assert.Null(TooltipReader.ReadBasicTooltip(hint, _log));
        }
    }
}

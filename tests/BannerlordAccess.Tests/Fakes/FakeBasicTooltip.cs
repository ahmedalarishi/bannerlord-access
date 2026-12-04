using System;
using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// A hover tooltip as the game keeps it: one of two private delegates, a text or a list of
    /// rows, which the game calls when the pointer rests on what the tooltip belongs to. The
    /// mod calls the same delegate. Shared by the tooltip reader's tests and by the screens
    /// that read a number's tooltip on Right.
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.BasicTooltipViewModel")]
    internal sealed class FakeBasicTooltip
    {
#pragma warning disable CS0414 // mirrors the real type: only one delegate is ever set
        private readonly Func<string>? _hintProperty;
        private readonly Func<List<object>>? _tooltipProperties;
#pragma warning restore CS0414

        public FakeBasicTooltip(Func<string> hint)
        {
            _hintProperty = hint;
            _tooltipProperties = null;
        }

        public FakeBasicTooltip(Func<List<object>> rows)
        {
            _hintProperty = null;
            _tooltipProperties = rows;
        }
    }

    /// <summary>One row of a tooltip: its label, its value, and whether it shows only in the tooltip's longer view.</summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.TooltipProperty")]
    internal sealed class FakeTooltipRow
    {
        public FakeTooltipRow(string definition, string value, bool onlyExtended = false)
        {
            DefinitionLabel = definition;
            ValueLabel = value;
            OnlyShowWhenExtended = onlyExtended;
        }

        public string DefinitionLabel { get; }

        public string ValueLabel { get; }

        public bool OnlyShowWhenExtended { get; }
    }
}

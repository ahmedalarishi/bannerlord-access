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

        /// <summary>An empty tooltip, as the game makes one where there is nothing to show.</summary>
        public FakeBasicTooltip()
        {
            _hintProperty = null;
            _tooltipProperties = null;
        }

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

    /// <summary>
    /// One row of a tooltip: its label, its value, whether it shows only in the tooltip's
    /// longer view or only outside of it, and whether it is the tooltip's title.
    /// </summary>
    [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.TooltipProperty")]
    internal sealed class FakeTooltipRow
    {
        /// <summary>The game's mark on a title row: TooltipProperty.TooltipPropertyFlags.Title (v1.5.7).</summary>
        public const int TitleFlag = 0x1000;

        /// <summary>The game's mark on the row before the two sides of a battle: BattleMode (v1.5.7).</summary>
        public const int SidesFlag = 2;

        /// <summary>The game's mark on the row after them: BattleModeOver (v1.5.7).</summary>
        public const int SidesOverFlag = 4;

        private readonly Func<string>? definitionFunc;
        private readonly Func<string>? valueFunc;

        public FakeTooltipRow(
            string definition, string value, bool onlyExtended = false, bool title = false, int mark = 0, bool onlyShort = false)
        {
            DefinitionLabel = definition;
            ValueLabel = value;
            OnlyShowWhenExtended = onlyExtended;
            OnlyShowWhenNotExtended = onlyShort;
            PropertyModifier = title ? TitleFlag : mark;
        }

        private FakeTooltipRow(Func<string> definition, Func<string> value)
        {
            definitionFunc = definition;
            valueFunc = value;
            DefinitionLabel = definition();
            ValueLabel = value();
        }

        /// <summary>
        /// A row whose words the game works out. It works them out once as it makes the row, and
        /// again when it is asked to refresh them (TooltipProperty, read from the game's code,
        /// v1.5.7).
        /// </summary>
        public static FakeTooltipRow WorkedOut(Func<string> definition, Func<string> value) => new FakeTooltipRow(definition, value);

        /// <summary>The row that the game's item tooltip begins with: no label, the item's plain name, marked as the title.</summary>
        public static FakeTooltipRow Title(string name) => new FakeTooltipRow(string.Empty, name, title: true);

        /// <summary>A row without words that only carries a mark, as the game sets one before and after a battle's sides.</summary>
        public static FakeTooltipRow Marked(int mark) => new FakeTooltipRow(string.Empty, string.Empty, mark: mark);

        public string DefinitionLabel { get; private set; }

        public string ValueLabel { get; private set; }

        /// <summary>As the game does, nothing on a row whose words were given as they are.</summary>
        public void RefreshDefinition()
        {
            if (definitionFunc != null)
            {
                DefinitionLabel = definitionFunc();
            }
        }

        public void RefreshValue()
        {
            if (valueFunc != null)
            {
                ValueLabel = valueFunc();
            }
        }

        public bool OnlyShowWhenExtended { get; }

        /// <summary>The row gives way to another one in the longer view, as the short list of a story notice's button does.</summary>
        public bool OnlyShowWhenNotExtended { get; }

        /// <summary>The row's flags, as a number.</summary>
        public int PropertyModifier { get; }
    }
}

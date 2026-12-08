using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The smithy's Forge tab.
    /// </summary>
    internal sealed partial class SmithyScreen
    {
        private void AddForgeRows(List<PanelRow> rows)
        {
        }

        /// <summary>What is on the anvil: "One Handed Sword".</summary>
        private string WorkText() => Text(_smithy, "WeaponDesign.CurrentCraftedWeaponTypeText");

        /// <summary>The window with the finished weapon speaks for this press.</summary>
        private string? Forge()
        {
            Run(_smithy, "ExecuteMainAction");
            return null;
        }
    }
}

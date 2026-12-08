using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The smithy with its three tabs, Smelt, Forge and Refine.
    /// </summary>
    public static partial class KnownScreens
    {
        private static void RegisterSmithy(ScreenDescriptorRegistry registry)
        {
            // The smithy (movie 'Crafting'), from the town menu or the town's blacksmith. Its
            // own Enter would forge, smelt or refine from any row, at once; a patch leaves
            // the key to the mod's rows (Hooks/HarmonyPatches/SmithyEnterPatch.cs), which is
            // the owner's word. Q and E switch the tabs, and Escape leaves. The string
            // MainActionText is the last of a tab's flags and words to change, and the tabs'
            // words differ in every language (CraftingVM, read from the game's code, v1.5.7).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting.CraftingVM",
                new ScreenDescriptor("Smithy")
                {
                    AnnounceBody = (smithy, log) => new SmithyScreen(smithy, log).TabLine(),
                    AttachHint = "The top row switches tabs with Left and Right; Tab works anywhere. "
                        + "Up and down browse, H jumps. Space or Enter acts on the focused row. "
                        + "Shift plus Enter forges, smelts or refines from any row, and that cannot be taken back. "
                        + "F1 reads the weapon's numbers. Escape leaves.",
                    CustomListSource = (smithy, log) => new SmithyScreen(smithy, log).CreateList(),
                    ItemInspect = (details, _) => (details as Func<string?>)?.Invoke(),
                    AdjustMagnitudes = true,
                    ScreenSummary = (smithy, log) => new SmithyScreen(smithy, log).Summary(),
                    TabSwitch = (smithy, log, direction) => new SmithyScreen(smithy, log).SwitchTab(direction),
                    TabSound = (smithy, log) => new SmithyScreen(smithy, log).TabSound,
                    TabAnnounce = (smithy, log) => new SmithyScreen(smithy, log).TabLine(),
                    TabChangeProperty = "MainActionText",
                });
        }
    }
}

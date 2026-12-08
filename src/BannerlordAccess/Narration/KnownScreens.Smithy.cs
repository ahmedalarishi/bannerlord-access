using System;
using BannerlordAccess.Services;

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
                    ItemInspect = ReadSmithyDetails,
                    AdjustMagnitudes = true,
                    ScreenSummary = (smithy, log) => new SmithyScreen(smithy, log).Summary(),
                    TabSwitch = (smithy, log, direction) => new SmithyScreen(smithy, log).SwitchTab(direction),
                    TabSound = (smithy, log) => new SmithyScreen(smithy, log).TabSound,
                    TabShown = (smithy, log) => new SmithyScreen(smithy, log).TabShown(),
                    TabAnnounce = (smithy, log) => new SmithyScreen(smithy, log).TabLine(),
                    TabChangeProperty = "MainActionText",
                    ChildViewModelProperties = new[]
                    {
                        "CraftingHeroPopup",
                        "WeaponDesign",
                        "WeaponDesign.CraftingOrderPopup",
                        "WeaponDesign.WeaponClassSelectionPopup",
                        "WeaponDesign.CraftingHistory",
                    },
                    AutoPopups = new[]
                    {
                        ("CraftingHeroPopup", "IsVisible",
                            SmithyChoice("Smiths", "SelectHeroText", screen => screen.CreateSmithList())),
                        ("WeaponDesign.CraftingOrderPopup", "IsVisible",
                            SmithyChoice("Crafting orders", "OrderCountText", screen => screen.CreateOrderList())),
                        ("WeaponDesign.WeaponClassSelectionPopup", "IsVisible",
                            SmithyChoice("Weapon types", "PopupHeader", screen => screen.CreateTypeList())),
                        ("WeaponDesign.CraftingHistory", "IsVisible",
                            SmithyChoice("Crafting history", "TitleText", screen => screen.CreateHistoryList())),
                        ("WeaponDesign", "IsInFinalCraftingStage", SmithyFinishedWeapon()),
                    },
                });
        }

        /// <summary>
        /// The window with the finished weapon. At the second forging of a visit its flag is
        /// up while it still holds the weapon before: it opens with the weapon.
        /// </summary>
        private static ScreenDescriptor SmithyFinishedWeapon() => new ScreenDescriptor("Finished weapon")
        {
            ScreenNameSpeech = ScreenNameSpeech.Never,
            AnnounceProperties = new[] { "CraftingResultPopup.WeaponCraftedText" },
            AnnounceBody = (design, log) => new SmithyResult(design, log).Story(),
            DynamicAttachHint = (design, log) => new SmithyResult(design, log).Hint(),
            CustomListSource = (design, log) => new SmithyResult(design, log).CreateList(),
            EnterPressesMainRow = true,
            ScreenSummary = (design, log) => new SmithyResult(design, log).Summary(),
            PopupOpensOnChangeOf = "CraftingResultPopup",
            PopupClosedText = (smithy, log) => new SmithyScreen(smithy, log).AfterResult(),
            PopupClosedRow = SmithyScreen.WorkRow,
        };

        /// <summary>
        /// One of the smithy's windows in which something is chosen. On the screen the history
        /// wants a click and then Done; here one press does both, as in the other three.
        /// </summary>
        private static ScreenDescriptor SmithyChoice(string name, string title, Func<SmithyScreen, ListSource> createList) =>
            new ScreenDescriptor(name)
            {
                ScreenNameSpeech = ScreenNameSpeech.Never,
                AnnounceProperties = new[] { title },
                AttachHint = "Up and down browse. Space or Enter chooses. Escape closes.",
                PopupListSource = (_, smithy, log) => createList(new SmithyScreen(smithy, log)),
                ItemInspect = ReadSmithyDetails,
                PopupCanceledAnnouncement = "Canceled.",
            };

        private static string? ReadSmithyDetails(object details, LogService log) => (details as Func<string?>)?.Invoke();
    }
}

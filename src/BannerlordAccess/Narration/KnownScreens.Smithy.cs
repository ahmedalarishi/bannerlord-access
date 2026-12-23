using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The smithy with its three tabs, Smelt, Forge and Refine.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>The smithy's hint; its key to forge at once is the player's (round 153).</summary>
        private static readonly Services.KeySentence[] SmithyHint =
        {
            Services.KeySentence.Plain("Tab switches tabs, {H} jumps between parts. Space or Enter acts on the row."),
            Services.KeySentence.Of(
                Services.SmithyActions.MainRow, "{0} forges, smelts or refines at once.",
                asWritten: "Shift plus Enter forges, smelts or refines at once."),
            Services.KeySentence.Plain("F1 reads the numbers. Escape leaves."),
        };

        /// <param name="game">The smithy's side of the game: Period's hints (round 139).</param>
        /// <param name="names">The game's dialog for a name, which names the finished weapon (rounds 139 and 150).</param>
        /// <param name="keys">The keys the player has: the hint names the player's key to forge at once (round 153).</param>
        private static void RegisterSmithy(ScreenDescriptorRegistry registry, ISmithyGame game, INameDialog names, Services.KeyBindings keys)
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
                    AnnounceBody = (smithy, log) => new SmithyScreen(smithy, log, game).TabLine(),
                    DynamicAttachHint = (smithy, log) => Services.KeySentence.Say(keys, SmithyHint),
                    CustomListSource = (smithy, log) => new SmithyScreen(smithy, log, game).CreateList(),
                    HasMainRow = true,
                    ItemInspect = ScreenRows.ReadDetails,
                    AdjustMagnitudes = true,
                    ScreenSummary = (smithy, log) => new SmithyScreen(smithy, log, game).Summary(),
                    TabSwitch = (smithy, log, direction) => new SmithyScreen(smithy, log, game).SwitchTab(direction),
                    TabSound = (smithy, log) => new SmithyScreen(smithy, log, game).TabSound,
                    TabShown = (smithy, log) => new SmithyScreen(smithy, log, game).TabShown(),
                    TabAnnounce = (smithy, log) => new SmithyScreen(smithy, log, game).TabLine(),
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
                            SmithyChoice("Smiths", "SelectHeroText", game, screen => screen.CreateSmithList())),
                        ("WeaponDesign.CraftingOrderPopup", "IsVisible",
                            SmithyChoice("Crafting orders", "OrderCountText", game, screen => screen.CreateOrderList())),
                        ("WeaponDesign.WeaponClassSelectionPopup", "IsVisible",
                            SmithyChoice("Weapon types", "PopupHeader", game, screen => screen.CreateTypeList())),
                        ("WeaponDesign.CraftingHistory", "IsVisible",
                            SmithyChoice("Crafting history", "TitleText", game, screen => screen.CreateHistoryList())),
                        ("WeaponDesign", "IsInFinalCraftingStage", SmithyFinishedWeapon(game, names)),
                    },
                });
        }

        /// <summary>
        /// The window with the finished weapon. At the second forging of a visit its flag is
        /// up while it still holds the weapon before: it opens with the weapon.
        /// </summary>
        private static ScreenDescriptor SmithyFinishedWeapon(ISmithyGame game, INameDialog names) => new ScreenDescriptor("Finished weapon")
        {
            ScreenNameSpeech = ScreenNameSpeech.Never,
            AnnounceProperties = new[] { "CraftingResultPopup.WeaponCraftedText" },
            AnnounceBody = (design, log) => new SmithyResult(design, log, names).Story(),
            DynamicAttachHint = (design, log) => new SmithyResult(design, log, names).Hint(),
            CustomListSource = (design, log) => new SmithyResult(design, log, names).CreateList(),
            EnterPressesMainRow = true,
            ScreenSummary = (design, log) => new SmithyResult(design, log, names).Summary(),
            PopupOpensOnChangeOf = "CraftingResultPopup",
            PopupClosedText = (smithy, log) => new SmithyScreen(smithy, log, game).AfterResult(),
            PopupClosedRow = SmithyScreen.WorkRow,
        };

        /// <summary>
        /// One of the smithy's windows in which something is chosen. On the screen the history
        /// wants a click and then Done; here one press does both, as in the other three.
        /// </summary>
        private static ScreenDescriptor SmithyChoice(string name, string title, ISmithyGame game, Func<SmithyScreen, ListSource> createList) =>
            new ScreenDescriptor(name)
            {
                ScreenNameSpeech = ScreenNameSpeech.Never,
                AnnounceProperties = new[] { title },
                AttachHint = "Up and down browse. Space or Enter chooses. Escape closes.",
                PopupListSource = (_, smithy, log) => createList(new SmithyScreen(smithy, log, game)),
                ItemInspect = ScreenRows.ReadDetails,
                PopupCanceledAnnouncement = "Canceled.",
            };
    }
}

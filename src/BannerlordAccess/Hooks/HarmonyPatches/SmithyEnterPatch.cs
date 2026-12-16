using System;
using BannerlordAccess.Abstractions;
using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// In the smithy the game's Enter forges, smelts or refines at once, whichever row the
    /// player is reading, and none of the three can be taken back. By the owner's answer of
    /// round 122 the mod's Enter takes its place: it acts on the focused row, and Shift plus
    /// Enter presses the big button. The smithy calls CraftingVM.ExecuteConfirm when Enter
    /// comes up and does nothing more where the answer is "nothing confirmed"
    /// (GauntletCraftingScreen.OnFrameTick, read from the game's code, v1.5.7), so that is
    /// the answer it gets. Only the keyboard's Enter is taken. A controller's confirm stays
    /// the game's, and so does Enter on a smithy the mod does not narrate.
    /// </summary>
    [HarmonyPatch(typeof(CraftingVM), nameof(CraftingVM.ExecuteConfirm))]
    internal static class SmithyEnterPatch
    {

        private static bool Prefix(CraftingVM __instance, ref (bool, bool) __result)
        {
            try
            {
                bool enter = PatchContext.Input.IsKeyReleased(Key.Enter) || PatchContext.Input.IsKeyReleased(Key.NumpadEnter);
                if (enter && PatchContext.Coordinator?.TakesEnterFrom(__instance) == true)
                {
                    __result = (false, false);
                    return false;
                }
            }
            catch (Exception exception)
            {
                PatchContext.Log.ErrorOnce("The smithy's Enter prefix failed (further failures suppressed).", exception);
            }

            return true;
        }
    }
}

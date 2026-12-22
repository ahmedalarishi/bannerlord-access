using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection.Barter;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// Enter on a barter's gold asks for the amount, by the owner's word (round 158), and the
    /// game's own Enter proposes the deal, whichever row is read. Both act as the key comes up,
    /// so the proposal is held back at that press. Both of the game's barters, the one on the
    /// map and the one in a scene, propose with this method (GauntletMapConversationBarterView
    /// and MissionGauntletBarterView, read from the game's code, v1.5.7). On every other row
    /// Enter proposes as ever, and so does the game's button.
    /// </summary>
    [HarmonyPatch(typeof(BarterVM), nameof(BarterVM.ExecuteOffer))]
    internal static class BarterEnterPatch
    {
        private static bool Prefix(BarterVM __instance) => ModsEnter.GoesOnToTheGame(__instance);
    }
}

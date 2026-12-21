using System;
using BannerlordAccess.Services;
using HarmonyLib;
using TaleWorlds.MountAndBlade.View.Screens;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// In a scene, Escape in a barter opened the game's pause menu, and the barter stayed. By
    /// the owner's word it calls the barter off, as on the map (round 155). The barter has an
    /// Escape of its own, which came too late: the talk underneath is switched off, still
    /// counts as the one with the keyboard, and calls MissionScreen.OnEscape before the barter
    /// looks at the key (MissionGauntletConversationView.OnMissionScreenTick, read from the
    /// game's code, v1.5.7). So that call is held back while the barter is open, and the
    /// barter's own Escape acts in the same frame. The pause button of a controller comes the
    /// same way and stays the game's. The pause menu that comes up when the game's window
    /// loses the focus goes another way, and so does one that is open already.
    /// </summary>
    [HarmonyPatch(typeof(MissionScreen), nameof(MissionScreen.OnEscape))]
    internal static class SceneEscapePatch
    {
        private static bool Prefix() => GoesOnToTheScene();

        /// <summary>Whether the scene gets this Escape, as the game means it.</summary>
        internal static bool GoesOnToTheScene()
        {
            try
            {
                return !(PatchContext.Keys.CameUp(ScreenActions.Back) && PatchContext.Coordinator?.KeepsEscapeFromTheScene == true);
            }
            catch (Exception exception)
            {
                PatchContext.Log.ErrorOnce("The scene's Escape prefix failed (further failures suppressed).", exception);
                return true;
            }
        }
    }
}

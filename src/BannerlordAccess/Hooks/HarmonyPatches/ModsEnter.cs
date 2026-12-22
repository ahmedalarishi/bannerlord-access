using System;
using BannerlordAccess.Services;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// What a patch over a screen's own Enter asks (rounds 122 and 158): whether the game goes
    /// on. It does not where the keyboard's Enter comes up now and is the mod's on that screen.
    /// The smithy's patch and the barter's ask it. The mouse on the game's own button, and a
    /// controller's confirm, run the same methods of the game's and stay the game's.
    /// </summary>
    internal static class ModsEnter
    {
        /// <param name="screen">The view model whose method the game is about to run.</param>
        internal static bool GoesOnToTheGame(object screen)
        {
            try
            {
                return !PatchContext.Keys.CameUp(ScreenActions.Confirm) || PatchContext.Coordinator?.TakesEnterFrom(screen) != true;
            }
            catch (Exception exception)
            {
                PatchContext.Log.ErrorOnce("Whose Enter it is could not be told, and it is left to the game (further failures suppressed).", exception);
                return true;
            }
        }
    }
}

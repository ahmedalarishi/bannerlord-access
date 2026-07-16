using System;
using HarmonyLib;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// The one universal ViewModel discovery point: every Gauntlet screen binds its ViewModel
    /// through GauntletLayer.LoadMovie(string, ViewModel) (verified in v1.4.7). One postfix
    /// here narrates any registered screen — no per-screen hooks anywhere.
    /// </summary>
    [HarmonyPatch(typeof(GauntletLayer), "LoadMovie", typeof(string), typeof(ViewModel))]
    internal static class GauntletLayerLoadMoviePatch
    {
        private static void Postfix(GauntletLayer __instance, string movieName, ViewModel dataSource)
        {
            try
            {
                // IsActive gates navigation while another screen covers this one; UIContext
                // goes null when the layer is finalized (including teardown paths that never
                // call ReleaseMovie — Options, GlobalLayers), which marks the context dead.
                // Both are queried live at input time, never cached.
                SubModule.Coordinator?.OnMovieLoaded(
                    movieName,
                    dataSource,
                    isNavigationAvailable: () => __instance.IsActive,
                    isAlive: () => __instance.UIContext != null);
            }
            catch (Exception exception)
            {
                SubModule.Log.Error("LoadMovie postfix failed.", exception);
            }
        }
    }

    [HarmonyPatch(typeof(GauntletLayer), "ReleaseMovie")]
    internal static class GauntletLayerReleaseMoviePatch
    {
        private static void Postfix(GauntletMovieIdentifier identifier)
        {
            try
            {
                SubModule.Coordinator?.OnMovieReleased(identifier?.DataSource);
            }
            catch (Exception exception)
            {
                SubModule.Log.Error("ReleaseMovie postfix failed.", exception);
            }
        }
    }
}

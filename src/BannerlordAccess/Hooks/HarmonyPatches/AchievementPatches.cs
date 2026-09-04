using System;
using System.Reflection;
using BannerlordAccess.Services;
using HarmonyLib;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// Opt-in (settings.txt, EnableAchievements=true): the game turns Steam achievements
    /// off whenever any unofficial module is loaded, and this mod is one. Two prefixes,
    /// applied by hand and only when the player switched them on, so they never ride
    /// the attribute-driven PatchAll:
    ///
    /// 1. SandBox.CampaignBehaviors.DumpIntegrityCampaignBehavior.CheckIfModulesAreDefault
    ///    answers "all default" — the one check skipped. Cheat usage and version
    ///    downgrades are still judged by the game exactly as before, because the caller
    ///    (IsGameIntegrityAchieved) runs them itself.
    /// 2. StoryMode...AchievementsCampaignBehavior.CheckAchievementSystemActivity clears
    ///    the behavior's saved "deactivated" flag before the original runs, so a
    ///    campaign the game flagged earlier is judged afresh; the original then decides
    ///    with its own rules (and re-flags it when cheats were used).
    ///
    /// The campaign's recorded module history is left untouched: switch this off and
    /// the game's own verdict returns. Decompile-verified v1.4.8; type and member names
    /// resolve at runtime, so the mod keeps zero SandBox or StoryMode references.
    /// </summary>
    internal static class AchievementPatches
    {
        private const string IntegrityType = "SandBox.CampaignBehaviors.DumpIntegrityCampaignBehavior";
        private const string ModulesCheck = "CheckIfModulesAreDefault";
        private const string AchievementsType = "StoryMode.GameComponents.CampaignBehaviors.AchievementsCampaignBehavior";
        private const string ActivityCheck = "CheckAchievementSystemActivity";

        /// <summary>True when both prefixes are in place; a miss is logged and nothing is half-applied.</summary>
        public static bool TryApply(Harmony harmony, LogService log)
        {
            try
            {
                MethodInfo? modulesCheck = AccessTools.Method(AccessTools.TypeByName(IntegrityType), ModulesCheck);
                MethodInfo? activityCheck = AccessTools.Method(AccessTools.TypeByName(AchievementsType), ActivityCheck);
                if (modulesCheck == null || activityCheck == null)
                {
                    log.Warn($"Achievement patches not applied: {(modulesCheck == null ? IntegrityType + "." + ModulesCheck : AchievementsType + "." + ActivityCheck)} was not found.");
                    return false;
                }

                harmony.Patch(modulesCheck, prefix: new HarmonyMethod(typeof(AchievementPatches), nameof(ModulesCheckPrefix)));
                harmony.Patch(activityCheck, prefix: new HarmonyMethod(typeof(AchievementPatches), nameof(ActivityCheckPrefix)));
                log.Info("Achievement patches applied: the unofficial-modules check is skipped; cheat and version checks stay the game's.");
                return true;
            }
            catch (Exception exception)
            {
                log.Error("Achievement patches failed.", exception);
                return false;
            }
        }

        /// <summary>The module check reports "all default" without running.</summary>
        private static bool ModulesCheckPrefix(ref bool __result, ref string unofficialModulesCode)
        {
            unofficialModulesCode = "False";
            __result = true;
            return false;
        }

        /// <summary>Clears the saved deactivation flag, then lets the game judge with its own rules.</summary>
        private static bool ActivityCheckPrefix(ref bool ____deactivateAchievements)
        {
            ____deactivateAchievements = false;
            return true;
        }
    }
}

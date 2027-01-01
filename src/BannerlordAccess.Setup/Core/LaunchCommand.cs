using System;
using System.Collections.Generic;

namespace BannerlordAccess.Setup.Core
{
    /// <summary>
    /// How the game gets started with the mod: the official launcher's own argument
    /// shape (decompile-verified: /singleplayer plus _MODULES_*Id*...*_MODULES_),
    /// Harmony first (its module warns when anything loads before it), the official
    /// modules that are actually installed, the expansion War Sails where the player asks
    /// for it, the mod last. And the Steam launch-options
    /// line that makes the Play button run the setup program's play verb instead of
    /// the launcher: "%command%" is what Steam substitutes with its own command, the
    /// same mechanism script extenders use.
    /// </summary>
    public static class LaunchCommand
    {
        public const string SingleplayerFlag = "/singleplayer";

        public const string PlayVerb = "play";

        public const string HarmonyId = "Bannerlord.Harmony";

        public const string ModId = "BannerlordAccess";

        /// <summary>
        /// The paid expansion, which the game calls War Sails. A campaign loads only with the
        /// choice it was started with: the game refuses one from without it where it is added,
        /// and one from with it where it is missing (SandBoxSaveHelper.GetIsDisabledWithReason,
        /// read in v1.5.7). So it is never added by itself.
        /// </summary>
        public const string WarSailsId = "NavalDLC";

        /// <summary>Official modules in load order; absent ones are skipped.</summary>
        private static readonly string[] OfficialOrder =
        {
            "Native", "SandBoxCore", "CustomBattle", "SandBox", "StoryMode", "BirthAndDeath",
        };

        public static string ModulesArgument(IEnumerable<string> moduleIds)
        {
            return "_MODULES_*" + string.Join("*", moduleIds) + "*_MODULES_";
        }

        public static IReadOnlyList<string> LoadOrder(Func<string, bool> modulePresent, bool withWarSails)
        {
            var order = new List<string>();
            if (modulePresent(HarmonyId))
            {
                order.Add(HarmonyId);
            }

            foreach (string id in OfficialOrder)
            {
                if (modulePresent(id))
                {
                    order.Add(id);
                }
            }

            if (withWarSails && modulePresent(WarSailsId))
            {
                order.Add(WarSailsId);
            }

            if (modulePresent(ModId))
            {
                order.Add(ModId);
            }

            return order;
        }

        public static string SteamLaunchOptions(string setupExePath)
        {
            return "\"" + setupExePath + "\" " + PlayVerb + " %command%";
        }

        public static bool IsOurs(string? launchOptions)
        {
            return launchOptions != null
                && launchOptions.IndexOf("BannerlordAccess.Setup.exe", StringComparison.OrdinalIgnoreCase) >= 0
                && launchOptions.IndexOf(" " + PlayVerb + " ", StringComparison.Ordinal) >= 0;
        }
    }
}

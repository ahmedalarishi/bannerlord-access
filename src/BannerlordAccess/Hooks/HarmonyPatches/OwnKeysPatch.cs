using System;
using System.Collections.Generic;
using System.Reflection;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using HarmonyLib;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// Keeps Escape, and the mod's Enter, from a screen of the game's that has an Escape of the
    /// mod's (round 160). The filter in front of the game's keys never takes Escape, so the
    /// method that hears it is passed over in the one frame in which the key comes up, and the
    /// mod acts in its place. An offer of marriage is accepted there by any Enter, whichever row
    /// is read, and what is done cannot be taken back: so Enter is held here as well, and not by
    /// the filter alone.
    /// The screens declare the methods (ScreenEscape.HeardIn), and this class names none: each is
    /// put on by itself, so one that an update of the game's took away costs its own key only.
    /// They are private methods, some of them small, which the runtime may copy into a caller that
    /// it compiles before the patch is on: so they are put on at the start, before the game runs a
    /// screen.
    /// A controller's buttons come the same way and stay the game's: only the keyboard is looked at.
    /// </summary>
    internal static class OwnKeysPatch
    {
        internal static void Apply(Harmony harmony, IEnumerable<(string Type, string Method)> places, LogService log)
        {
            int declared = 0;
            int held = 0;
            foreach ((string type, string method) in places)
            {
                declared++;
                try
                {
                    MethodInfo? target = AccessTools.Method(AccessTools.TypeByName(type), method);
                    if (target == null)
                    {
                        log.Warn($"{type}.{method} was not found: Escape stays the game's there.");
                        continue;
                    }

                    string prefix = target.ReturnType == typeof(bool) ? nameof(BeforeItTellsWhetherItHeard) : nameof(BeforeItHears);
                    harmony.Patch(target, prefix: new HarmonyMethod(typeof(OwnKeysPatch), prefix));
                    held++;
                }
                catch (Exception exception)
                {
                    log.Error($"{type}.{method} could not be patched: Escape stays the game's there.", exception);
                }
            }

            log.Info($"The game's screens with an Escape of the mod's: {held} of {declared} places are held.");
        }

        private static bool BeforeItHears(object __instance) => GoesOnToTheGame(__instance);

        /// <summary>For a method that answers whether the key was the view's: it was, and the map does not open its own menu.</summary>
        private static bool BeforeItTellsWhetherItHeard(object __instance, ref bool __result)
        {
            if (GoesOnToTheGame(__instance))
            {
                return true;
            }

            __result = true;
            return false;
        }

        private static bool GoesOnToTheGame(object view)
        {
            try
            {
                bool isEscape = PatchContext.Keys.CameUp(ScreenActions.Back);
                if ((!isEscape && !PatchContext.Keys.CameUp(ScreenActions.Confirm)) || PatchContext.Coordinator == null)
                {
                    return true;
                }

                object? screen = ReflectionAccess.ReadProperty<object>(view, ScreenEscape.ScreenOfAView, PatchContext.Log);
                if (screen == null)
                {
                    return true;
                }

                // Escape first, and always asked: both keys may come up in one frame, and neither press is lost.
                bool isTheModsEscape = isEscape && PatchContext.Coordinator.NoteEscapeReleasedOn(screen);
                return !isTheModsEscape && ModsEnter.GoesOnToTheGame(screen);
            }
            catch (Exception exception)
            {
                PatchContext.Log.ErrorOnce("Whose key it is on a screen could not be told, and it is left to the game (further failures suppressed).", exception);
                return true;
            }
        }
    }
}

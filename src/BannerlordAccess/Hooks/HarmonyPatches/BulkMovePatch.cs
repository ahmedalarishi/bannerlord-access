using System;
using System.Collections.Generic;
using System.Reflection;
using BannerlordAccess.Services;
using HarmonyLib;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// Has the mod say what one of the game's own moves of everything moved (round 147, the
    /// owner's choice): Q, E, A and D on the party screen, A and D in the inventory, A when
    /// recruiting, and the game's buttons for the same. The game calls the same method of the
    /// screen's view model for the key and for the button, and tells nobody what came of it, so
    /// a patch over that method is the one place where both are met.
    /// The screens declare their methods (ScreenDescriptor.BulkMoves), and this class names
    /// none: each gets the same two steps, one by one, so a method that an update of the game's
    /// took away costs its own words only. Put on by hand at the start, before the game runs a
    /// screen: some of these methods only hand on to another, and the runtime copies so small a
    /// method into a caller that it compiles before the patch is on.
    /// </summary>
    internal static class BulkMovePatch
    {
        internal static void Apply(Harmony harmony, IEnumerable<(string ViewModel, string Method)> moves, LogService log)
        {
            int declared = 0;
            int watched = 0;
            foreach ((string viewModel, string method) in moves)
            {
                declared++;
                try
                {
                    MethodInfo? target = AccessTools.Method(AccessTools.TypeByName(viewModel), method);
                    if (target == null)
                    {
                        log.Warn($"{viewModel}.{method} was not found: what it moves is not said.");
                        continue;
                    }

                    harmony.Patch(
                        target,
                        prefix: new HarmonyMethod(typeof(BulkMovePatch), nameof(BeforeTheMove)),
                        postfix: new HarmonyMethod(typeof(BulkMovePatch), nameof(AfterTheMove)));
                    watched++;
                }
                catch (Exception exception)
                {
                    log.Error($"{viewModel}.{method} could not be patched: what it moves is not said.", exception);
                }
            }

            log.Info($"The game's moves of everything: {watched} of {declared} are watched.");
        }

        /// <summary>The screen is looked at while everything still lies where it did.</summary>
        private static void BeforeTheMove(object __instance, MethodBase __originalMethod, out Action? __state)
        {
            __state = null;
            try
            {
                __state = PatchContext.Coordinator?.WatchBulkMove(__instance, __originalMethod.Name);
            }
            catch (Exception exception)
            {
                PatchContext.Log.ErrorOnce("The look before a move of everything failed (further failures suppressed).", exception);
            }
        }

        /// <summary>The game is done, and what it moved is said.</summary>
        private static void AfterTheMove(Action? __state)
        {
            try
            {
                __state?.Invoke();
            }
            catch (Exception exception)
            {
                PatchContext.Log.ErrorOnce("The words after a move of everything failed (further failures suppressed).", exception);
            }
        }
    }
}

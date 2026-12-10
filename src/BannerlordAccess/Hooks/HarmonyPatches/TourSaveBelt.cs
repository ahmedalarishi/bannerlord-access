using System;
using System.Reflection;
using BannerlordAccess.Services;
using HarmonyLib;
using TaleWorlds.Core;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// The belt of an unattended tour (round 131, rule 3 of docs/UNATTENDED-TOUR.md). While a
    /// tour runs, the one method every save of a campaign passes refuses, and so does the
    /// deletion of a save. Each refusal is counted and written to the log as an error: the
    /// check start fails on it, and the tour's course stops at its next frame. Read from the
    /// game's code, v1.5.7: every save goes from the campaign's save handler through the game's
    /// save class to Game.Save, and a save is deleted through MBSaveLoad.DeleteSaveGame.
    ///
    /// A patch is the last resort, and this one is put on by hand, in a tour only. It carries
    /// no Harmony attribute, so the attribute-driven PatchAll never applies it.
    ///
    /// The start makes one for a tour (round 132). Its prefixes are static, as a patch is, and
    /// find it through the patches' way in; with that way closed they still refuse.
    /// </summary>
    internal sealed class TourSaveBelt
    {
        /// <summary>The one method every save passes; the game has no other of the name.</summary>
        internal const string SaveMethod = nameof(Game.Save);

        /// <summary>The method that deletes a save; the game has no other of the name.</summary>
        internal const string DeleteMethod = nameof(MBSaveLoad.DeleteSaveGame);

        private readonly LogService _log;

        public TourSaveBelt(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>How often the game asked for a save or a deletion since this belt was made.</summary>
        public int Refusals { get; private set; }

        /// <summary>Puts the belt on: both prefixes, or none. A miss is logged as an error, and then there is no tour.</summary>
        public bool TryApply(Harmony harmony)
        {
            try
            {
                MethodInfo? save = AccessTools.Method(typeof(Game), SaveMethod);
                MethodInfo? delete = AccessTools.Method(typeof(MBSaveLoad), DeleteMethod);
                if (save == null || delete == null)
                {
                    _log.Error($"Tour: the belt was not put on, the game has no {(save == null ? "Game." + SaveMethod : "MBSaveLoad." + DeleteMethod)}. There is no tour.");
                    return false;
                }

                harmony.Patch(save, prefix: new HarmonyMethod(typeof(TourSaveBelt), nameof(SavePrefix)));
                harmony.Patch(delete, prefix: new HarmonyMethod(typeof(TourSaveBelt), nameof(DeletePrefix)));
                _log.Info("Tour: the belt is on. While the tour runs, a save and the deletion of a save are refused.");
                return true;
            }
            catch (Exception exception)
            {
                _log.Error("Tour: the belt could not be put on. There is no tour.", exception);
                return false;
            }
        }

        /// <summary>The save is never written: its method does not run.</summary>
        internal static bool SavePrefix()
        {
            PatchContext.Belt?.Refuse("write a save");
            return false;
        }

        /// <summary>The save stays, and the game is told that nothing was deleted.</summary>
        internal static bool DeletePrefix(ref bool __result)
        {
            __result = false;
            PatchContext.Belt?.Refuse("delete a save");
            return false;
        }

        private void Refuse(string what)
        {
            Refusals++;
            _log.Error($"Tour: the game asked to {what}; the belt refused it.");
        }
    }
}

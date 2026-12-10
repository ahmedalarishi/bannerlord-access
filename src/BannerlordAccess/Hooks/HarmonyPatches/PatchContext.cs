using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// The Harmony patches' one way in to the mod (round 132). A patch is a static method that
    /// the game calls, so nothing can be handed to it: it reads its parts here. Every other
    /// class is handed its parts. The start opens this once the parts are made, before the
    /// first patch is put on, and closes it as the mod unloads. What belongs to one scene is
    /// found through the game's scene, never here.
    /// </summary>
    internal static class PatchContext
    {
        private static readonly LogService Silent = new LogService(new NullLogSink());

        /// <summary>Where a patch writes: the mod's log, or one that writes nothing while the way is closed.</summary>
        internal static LogService Log { get; private set; } = Silent;

        /// <summary>The narration of the game's screens; none while the way is closed.</summary>
        internal static NarrationCoordinator? Coordinator { get; private set; }

        /// <summary>The encyclopedia's search box, which the movie patch shows where it lies; none while the way is closed.</summary>
        internal static EncyclopediaSearchFieldFocus? SearchField { get; private set; }

        /// <summary>The tour's belt, which counts what it refused; none outside a tour.</summary>
        internal static TourSaveBelt? Belt { get; private set; }

        /// <summary>Hands the patches their parts: once, at the start, before the first patch is put on.</summary>
        internal static void Open(LogService log, NarrationCoordinator? coordinator, EncyclopediaSearchFieldFocus? searchField, TourSaveBelt? belt)
        {
            Log = log ?? throw new ArgumentNullException(nameof(log));
            Coordinator = coordinator;
            SearchField = searchField;
            Belt = belt;
        }

        /// <summary>Takes the parts back as the mod unloads: a patch that runs after it finds none of them, and writes nothing.</summary>
        internal static void Close()
        {
            Coordinator = null;
            SearchField = null;
            Belt = null;
            Log = Silent;
        }
    }
}

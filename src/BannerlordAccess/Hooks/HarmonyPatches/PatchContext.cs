using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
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
        private static readonly KeyReader NoKeys = new KeyReader(new NoKeyDown(), new KeyBindings(KeyActions.All));

        /// <summary>Where a patch writes: the mod's log, or one that writes nothing while the way is closed.</summary>
        internal static LogService Log { get; private set; } = Silent;

        /// <summary>The keyboard, asked by the catalog's actions (rounds 135 and 146); no key is down while the way is closed.</summary>
        internal static KeyReader Keys { get; private set; } = NoKeys;

        /// <summary>The narration of the game's screens; none while the way is closed.</summary>
        internal static NarrationCoordinator? Coordinator { get; private set; }

        /// <summary>The encyclopedia's search box, which the movie patch shows where it lies; none while the way is closed.</summary>
        internal static EncyclopediaSearchFieldFocus? SearchField { get; private set; }

        /// <summary>The tour's belt, which counts what it refused; none outside a tour.</summary>
        internal static TourSaveBelt? Belt { get; private set; }

        /// <summary>Hands the patches their parts: once, at the start, before the first patch is put on.</summary>
        /// <param name="keys">The keyboard; none gives a keyboard with no key down.</param>
        internal static void Open(
            LogService log, NarrationCoordinator? coordinator, EncyclopediaSearchFieldFocus? searchField, TourSaveBelt? belt, KeyReader? keys = null)
        {
            Log = log ?? throw new ArgumentNullException(nameof(log));
            Coordinator = coordinator;
            SearchField = searchField;
            Belt = belt;
            Keys = keys ?? NoKeys;
        }

        /// <summary>Takes the parts back as the mod unloads: a patch that runs after it finds none of them, and writes nothing.</summary>
        internal static void Close()
        {
            Coordinator = null;
            SearchField = null;
            Belt = null;
            Keys = NoKeys;
            Log = Silent;
        }

        /// <summary>The keyboard while the way is closed: no key is down, none goes down or comes up.</summary>
        private sealed class NoKeyDown : IInputSource
        {
            public IReadOnlyList<Key> Keyboard => Array.Empty<Key>();

            public bool IsKeyPressed(Key key) => false;

            public bool IsKeyReleased(Key key) => false;

            public bool IsKeyDown(Key key) => false;
        }
    }
}

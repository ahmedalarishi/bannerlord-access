using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a player can do with a key in the hearing quiz, beside what every screen has
    /// (round 106): the numpad is its compass.
    /// </summary>
    internal static class QuizActions
    {
        private static readonly KeyActionList Here = new KeyActionList(KeyPlace.Quiz);

        /// <summary>The keys count: each is the digit on it, from 0 to 9.</summary>
        internal static readonly KeyAction Compass = Here.Mod(
            "Compass", "The compass",
            "Says where the sound came from, as on a compass with 8 ahead. 5 plays the sound, and 0 is for one you cannot place.",
            Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9);

        internal static IReadOnlyList<KeyAction> All => Here.All;
    }
}

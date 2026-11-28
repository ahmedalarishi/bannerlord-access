using System;
using BannerlordAccess.Abstractions.Adapters;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The choices of the option "Sound rendering" (round 111), and the device layout
    /// each one stands for. The three renderings were built and measured in round 102:
    ///
    ///  - the sound library's own ear data: the most lifelike, and what the game has
    ///    played since round 100;
    ///  - the mod's own head model (<see cref="HeadModel"/>): simpler on purpose, with
    ///    left and right differing more at small angles (6.8 dB against 3.3 dB for the
    ///    path beacon's tick twenty degrees to one side, round 109);
    ///  - plain stereo, for speakers.
    ///
    /// The choice is read when the sound device is made, at the start of the game: a
    /// device renders one way for as long as it is open. The options screen says so.
    /// </summary>
    internal static class SoundRendering
    {
        public const string Library = "Library";
        public const string HeadModel = "HeadModel";
        public const string Stereo = "Stereo";

        /// <summary>The device layout for a choice; anything that is none of the three is the library's ear data.</summary>
        public static RenderLayout Layout(string? choice)
        {
            if (string.Equals(choice, HeadModel, StringComparison.OrdinalIgnoreCase))
            {
                return RenderLayout.BinauralHeadModel;
            }

            if (string.Equals(choice, Stereo, StringComparison.OrdinalIgnoreCase))
            {
                return RenderLayout.Stereo;
            }

            return RenderLayout.Binaural;
        }
    }
}

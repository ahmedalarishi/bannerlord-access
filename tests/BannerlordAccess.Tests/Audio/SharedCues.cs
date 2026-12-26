using BannerlordAccess.Audio;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// One bank of the mod's cue sounds for every test that only plays them (round 108).
    /// Making a cue's versions takes a tenth of a second and more, and a test class is
    /// made anew for each of its tests; a bank may be shared between threads. A test
    /// about the making itself takes a bank of its own.
    /// </summary>
    internal static class SharedCues
    {
        public static readonly CueBank Bank = new CueBank();

        /// <summary>A cue's recipe as a place at this distance gets it: its pitch and its darkening corner there, by the coding.</summary>
        public static CueSpec RecipeAt(string cue, double meters)
        {
            return Bank.Cue(cue).RecipeAt(Placement.Place(0f, 0f, (float)meters, Bank.Coding).Lowering);
        }
    }
}

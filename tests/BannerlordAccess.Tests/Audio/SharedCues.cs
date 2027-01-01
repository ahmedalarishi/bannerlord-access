using BannerlordAccess.Audio;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// One bank of the mod's cue sounds for every test that plays them or measures them
    /// (round 108). Making a cue in all its versions takes a second and more, and a test class
    /// is made anew for each of its tests; a bank may be shared between threads. It is only
    /// read: <see cref="SharedCuesTests"/> holds that. A test about the making itself takes a
    /// bank of its own, from <see cref="NothingMadeYet"/>.
    /// </summary>
    internal static class SharedCues
    {
        public static readonly CueBank Bank = new CueBank();

        /// <summary>
        /// A bank with nothing made in it yet, for a test about the making: when it is done, on
        /// which thread, and what waits for it. Its coding has one step of pitch in place of
        /// fifteen, so a cue is made in a fifteenth of the time. How the cues sound is no
        /// matter of such a test.
        /// </summary>
        public static CueBank NothingMadeYet() => new CueBank(new CueCoding { PitchSteps = 1 });

        /// <summary>A cue's recipe as a place at this distance gets it: its pitch and its darkening corner there, by the coding.</summary>
        public static CueSpec RecipeAt(string cue, double meters)
        {
            return Bank.Cue(cue).RecipeAt(Placement.Place(0f, 0f, (float)meters, Bank.Coding).Lowering);
        }
    }
}

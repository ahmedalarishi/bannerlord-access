using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// One save on the save and load screen (round 89, from the field log: "saveauto2,
    /// level Level : 2, Day : 1"). The game's own texts carry their labels — SavedGameVM
    /// builds "Level : {PLAYER_LEVEL}" and "Day : {DAY}" (decompile-verified v1.5.7) —
    /// so they are read as they are, without our old "level" prefix. The hero follows the
    /// save's name: the screen shows them beside the selected save (round 117, Q27).
    /// </summary>
    public class SaveLineTests
    {
        [Fact]
        public void TheGamesLabelledTextsReadOnce()
        {
            Assert.Equal(
                "saveauto2, Polmarc, Level: 2, Day: 1, saved 10/09/2026 15:28",
                KnownScreens.ComposeSaveLine("saveauto2", " Polmarc ", "Level : 2", "Day : 1", " 10/09/2026 15:28 ", corrupted: false));
        }

        [Fact]
        public void MissingPartsAreLeftOut_AndACorruptedSaveSaysSo()
        {
            Assert.Equal("Save, corrupted", KnownScreens.ComposeSaveLine(null, " ", " ", null, " ", corrupted: true));
        }
    }
}

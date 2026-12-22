using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>What the portrait of an army's party shows by its look alone, in words (round 160).</summary>
    public class ArmyPanelWordsTests
    {
        [Theory]
        [InlineData(true, true, new[] { "leader" })]
        [InlineData(false, true, new string[0])]
        [InlineData(false, false, new[] { "on the way" })]
        public void APartysFrameAndPicture_AreSaidInWords(bool leads, bool hasReachedTheArmy, string[] marks)
        {
            Assert.Equal(marks, ArmyPanelWords.Marks(leads, hasReachedTheArmy));
        }
    }
}

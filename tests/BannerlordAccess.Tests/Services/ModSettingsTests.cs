using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The settings file the setup program writes and the mod reads: key=value lines,
    /// comments, tolerant booleans, defaults when absent, unknown keys preserved.
    /// </summary>
    public class ModSettingsTests
    {
        [Fact]
        public void TheDefaultIsAchievementsOff()
        {
            Assert.False(ModSettings.Parse(null).EnableAchievements);
            Assert.False(ModSettings.Parse(string.Empty).EnableAchievements);
            Assert.False(ModSettings.Parse("# nothing here\n").EnableAchievements);
        }

        [Theory]
        [InlineData("EnableAchievements=true", true)]
        [InlineData("enableachievements = YES", true)]
        [InlineData("EnableAchievements=1", true)]
        [InlineData("EnableAchievements=false", false)]
        [InlineData("EnableAchievements=maybe", false)]
        public void ReadsTheAchievementSwitchTolerantly(string line, bool expected)
        {
            Assert.Equal(expected, ModSettings.Parse("# comment\n" + line + "\n").EnableAchievements);
        }

        [Fact]
        public void RoundTripsAndKeepsUnknownKeys()
        {
            ModSettings settings = ModSettings.Parse("Future=keep me\nEnableAchievements=false\n");
            settings.EnableAchievements = true;

            string text = settings.Serialize();
            ModSettings again = ModSettings.Parse(text);

            Assert.True(again.EnableAchievements);
            Assert.Contains("Future=keep me", text);
            Assert.StartsWith("#", text);
        }
    }
}

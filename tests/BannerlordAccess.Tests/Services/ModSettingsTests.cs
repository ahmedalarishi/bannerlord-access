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

        /// <summary>
        /// Round 94: the board game says a move once by default; one line in the settings
        /// file brings the earlier, fuller wording back.
        /// </summary>
        /// <summary>
        /// Round 98: in a scene the game's fleet refusal on U is left unspoken by default;
        /// one line in the settings file brings it back.
        /// </summary>
        [Fact]
        public void ThePathBeaconIsOffByDefault_AndRoundTrips()
        {
            Assert.False(new ModSettings().PathBeacon);
            Assert.False(ModSettings.Parse("EnableAchievements=true").PathBeacon);
            Assert.True(ModSettings.Parse("PathBeacon=true").PathBeacon);

            var settings = new ModSettings { PathBeacon = true };
            string text = settings.Serialize();

            Assert.Contains("PathBeacon=true", text);
            Assert.Contains("# PathBeacon:", text);
            Assert.True(ModSettings.Parse(text).PathBeacon);

            settings.PathBeacon = false;
            Assert.False(ModSettings.Parse(settings.Serialize()).PathBeacon);
        }

        [Fact]
        public void TheAttackTimingLogIsOffByDefault_AndRoundTrips()
        {
            Assert.False(ModSettings.Parse(null).LogAttackTiming);
            Assert.True(ModSettings.Parse("LogAttackTiming=true\n").LogAttackTiming);

            ModSettings settings = ModSettings.Parse("EnableAchievements=true\n");
            settings.LogAttackTiming = true;
            ModSettings again = ModSettings.Parse(settings.Serialize());

            Assert.True(again.LogAttackTiming);
            Assert.True(again.EnableAchievements);
            Assert.Contains("LogAttackTiming", settings.Serialize());
        }

        [Fact]
        public void TheFleetRefusalSettingIsOffByDefault_AndRoundTrips()
        {
            Assert.False(ModSettings.Parse(null).SpeakFleetRefusalInScenes);
            Assert.True(ModSettings.Parse("SpeakFleetRefusalInScenes=true\n").SpeakFleetRefusalInScenes);

            ModSettings settings = ModSettings.Parse("BoardGameRepeatsMoves=true\n");
            settings.SpeakFleetRefusalInScenes = true;
            ModSettings again = ModSettings.Parse(settings.Serialize());

            Assert.True(again.SpeakFleetRefusalInScenes);
            Assert.True(again.BoardGameRepeatsMoves);
            Assert.Contains("SpeakFleetRefusalInScenes", settings.Serialize());
        }

        [Fact]
        public void TheBoardGameRepeatSettingIsOffByDefault_AndRoundTrips()
        {
            Assert.False(ModSettings.Parse(null).BoardGameRepeatsMoves);
            Assert.True(ModSettings.Parse("BoardGameRepeatsMoves=true\n").BoardGameRepeatsMoves);

            ModSettings settings = ModSettings.Parse("EnableAchievements=true\n");
            settings.BoardGameRepeatsMoves = true;
            ModSettings again = ModSettings.Parse(settings.Serialize());

            Assert.True(again.BoardGameRepeatsMoves);
            Assert.True(again.EnableAchievements);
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

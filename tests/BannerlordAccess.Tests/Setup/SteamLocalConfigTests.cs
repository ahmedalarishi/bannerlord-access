using BannerlordAccess.Setup.Core;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>
    /// Steam keeps a game's launch options in userdata\{account}\config\localconfig.vdf,
    /// under UserLocalConfigStore/Software/Valve/Steam/apps/{appId}/LaunchOptions. The
    /// setup program edits exactly that one value, adds it when the key is missing,
    /// creates the app block when even that is missing, escapes the way Steam does,
    /// and leaves every other byte of the file alone.
    /// </summary>
    public class SteamLocalConfigTests
    {
        private const string WithOptions =
            "\"UserLocalConfigStore\"\n{\n\t\"Software\"\n\t{\n\t\t\"Valve\"\n\t\t{\n\t\t\t\"Steam\"\n\t\t\t{\n\t\t\t\t\"apps\"\n\t\t\t\t{\n\t\t\t\t\t\"7\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"LaunchOptions\"\t\t\"-old\"\n\t\t\t\t\t}\n\t\t\t\t\t\"261550\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"LastPlayed\"\t\t\"1788509404\"\n\t\t\t\t\t\t\"LaunchOptions\"\t\t\"-windowed\"\n\t\t\t\t\t\t\"cloud\"\n\t\t\t\t\t\t{\n\t\t\t\t\t\t\t\"last_sync_state\"\t\t\"synchronized\"\n\t\t\t\t\t\t}\n\t\t\t\t\t}\n\t\t\t\t}\n\t\t\t}\n\t\t}\n\t}\n}\n";

        private const string WithoutOptions =
            "\"UserLocalConfigStore\"\n{\n\t\"Software\"\n\t{\n\t\t\"Valve\"\n\t\t{\n\t\t\t\"Steam\"\n\t\t\t{\n\t\t\t\t\"apps\"\n\t\t\t\t{\n\t\t\t\t\t\"261550\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"LastPlayed\"\t\t\"1788509404\"\n\t\t\t\t\t}\n\t\t\t\t}\n\t\t\t}\n\t\t}\n\t}\n}\n";

        private const string WithoutAppBlock =
            "\"UserLocalConfigStore\"\n{\n\t\"Software\"\n\t{\n\t\t\"Valve\"\n\t\t{\n\t\t\t\"Steam\"\n\t\t\t{\n\t\t\t\t\"apps\"\n\t\t\t\t{\n\t\t\t\t\t\"7\"\n\t\t\t\t\t{\n\t\t\t\t\t\t\"LaunchOptions\"\t\t\"-old\"\n\t\t\t\t\t}\n\t\t\t\t}\n\t\t\t}\n\t\t}\n\t}\n}\n";

        [Fact]
        public void ReadsTheCurrentOptions_Unescaped()
        {
            Assert.Equal("-windowed", SteamLocalConfig.GetLaunchOptions(WithOptions, "261550"));
            Assert.Null(SteamLocalConfig.GetLaunchOptions(WithoutOptions, "261550"));
            Assert.Null(SteamLocalConfig.GetLaunchOptions(WithoutAppBlock, "261550"));
        }

        [Fact]
        public void ReplacesAnExistingValue_AndTouchesNothingElse()
        {
            string result = SteamLocalConfig.SetLaunchOptions(WithOptions, "261550", "-fullscreen");

            Assert.Equal("-fullscreen", SteamLocalConfig.GetLaunchOptions(result, "261550"));
            Assert.Equal("-old", SteamLocalConfig.GetLaunchOptions(result, "7"));
            Assert.Equal(WithOptions.Replace("\"-windowed\"", "\"-fullscreen\""), result);
        }

        [Fact]
        public void AddsTheKeyWhenTheAppBlockHasNone()
        {
            string result = SteamLocalConfig.SetLaunchOptions(WithoutOptions, "261550", "play");

            Assert.Equal("play", SteamLocalConfig.GetLaunchOptions(result, "261550"));
            Assert.Contains("\"LastPlayed\"\t\t\"1788509404\"", result);
            Assert.Contains("\t\t\t\t\t\t\"LaunchOptions\"\t\t\"play\"\n", result);
        }

        [Fact]
        public void CreatesTheAppBlockWhenSteamNeverWroteOne()
        {
            string result = SteamLocalConfig.SetLaunchOptions(WithoutAppBlock, "261550", "play");

            Assert.Equal("play", SteamLocalConfig.GetLaunchOptions(result, "261550"));
            Assert.Equal("-old", SteamLocalConfig.GetLaunchOptions(result, "7"));
        }

        [Fact]
        public void EscapesBackslashesAndQuotesTheWaySteamDoes()
        {
            string options = "\"E:\\Games\\Setup.exe\" play %command%";
            string result = SteamLocalConfig.SetLaunchOptions(WithoutOptions, "261550", options);

            Assert.Contains("\"\\\"E:\\\\Games\\\\Setup.exe\\\" play %command%\"", result);
            Assert.Equal(options, SteamLocalConfig.GetLaunchOptions(result, "261550"));
        }
    }
}

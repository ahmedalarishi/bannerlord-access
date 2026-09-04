using System.Collections.Generic;
using BannerlordAccess.Setup.Core;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>
    /// The command the game is started with: the launcher's own argument shape
    /// (/singleplayer plus _MODULES_*Id*...*_MODULES_, decompile-verified), Harmony
    /// first, the official modules that are actually installed, the mod last; and the
    /// Steam launch-options line that routes the Play button through the setup program.
    /// </summary>
    public class LaunchCommandTests
    {
        [Fact]
        public void TheModulesArgumentIsTheLaunchersShape()
        {
            Assert.Equal(
                "_MODULES_*Bannerlord.Harmony*Native*BannerlordAccess*_MODULES_",
                LaunchCommand.ModulesArgument(new[] { "Bannerlord.Harmony", "Native", "BannerlordAccess" }));
        }

        [Fact]
        public void TheLoadOrderKeepsHarmonyFirstAndTheModLast_SkippingAbsentModules()
        {
            var present = new HashSet<string> { "Native", "SandBoxCore", "CustomBattle", "SandBox", "StoryMode", "Bannerlord.Harmony", "BannerlordAccess" };

            IReadOnlyList<string> order = LaunchCommand.LoadOrder(id => present.Contains(id));

            Assert.Equal(
                new[] { "Bannerlord.Harmony", "Native", "SandBoxCore", "CustomBattle", "SandBox", "StoryMode", "BannerlordAccess" },
                order);
        }

        [Fact]
        public void TheFullOrderIncludesBirthAndDeathWhenInstalled()
        {
            IReadOnlyList<string> order = LaunchCommand.LoadOrder(_ => true);

            Assert.Equal("Bannerlord.Harmony", order[0]);
            Assert.Contains("BirthAndDeath", order);
            Assert.Equal("BannerlordAccess", order[order.Count - 1]);
        }

        [Fact]
        public void TheSteamLaunchOptionsRouteThePlayButtonThroughTheSetupProgram()
        {
            Assert.Equal(
                "\"E:\\Game\\Modules\\BannerlordAccess\\Setup\\BannerlordAccess.Setup.exe\" play %command%",
                LaunchCommand.SteamLaunchOptions(@"E:\Game\Modules\BannerlordAccess\Setup\BannerlordAccess.Setup.exe"));
        }

        [Fact]
        public void RecognizesItsOwnLaunchOptions()
        {
            string ours = LaunchCommand.SteamLaunchOptions(@"E:\Game\Modules\BannerlordAccess\Setup\BannerlordAccess.Setup.exe");
            Assert.True(LaunchCommand.IsOurs(ours));
            Assert.True(LaunchCommand.IsOurs(@"""D:\other\BannerlordAccess.Setup.exe"" play %command%"));
            Assert.False(LaunchCommand.IsOurs("-windowed"));
            Assert.False(LaunchCommand.IsOurs(null));
        }
    }
}

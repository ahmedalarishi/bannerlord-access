using System.Collections.Generic;
using BannerlordAccess.Setup.Core;
using Xunit;

namespace BannerlordAccess.Tests.Setup
{
    /// <summary>
    /// The command the game is started with: the launcher's own argument shape
    /// (/singleplayer plus _MODULES_*Id*...*_MODULES_, decompile-verified), Harmony
    /// first, the official modules that are actually installed, the expansion War Sails
    /// where it is asked for, the mod last; and the Steam launch-options line that routes
    /// the Play button through the setup program.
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

            IReadOnlyList<string> order = LaunchCommand.LoadOrder(id => present.Contains(id), withWarSails: false);

            Assert.Equal(
                new[] { "Bannerlord.Harmony", "Native", "SandBoxCore", "CustomBattle", "SandBox", "StoryMode", "BannerlordAccess" },
                order);
        }

        [Fact]
        public void TheFullOrderIncludesBirthAndDeathWhenInstalled()
        {
            IReadOnlyList<string> order = LaunchCommand.LoadOrder(_ => true, withWarSails: false);

            Assert.Equal("Bannerlord.Harmony", order[0]);
            Assert.Contains("BirthAndDeath", order);
            Assert.Equal("BannerlordAccess", order[order.Count - 1]);
        }

        [Fact]
        public void WarSails_stays_out_where_nobody_asked_for_it()
        {
            Assert.DoesNotContain("NavalDLC", LaunchCommand.LoadOrder(_ => true, withWarSails: false));
        }

        [Fact]
        public void WarSails_comes_after_the_games_own_modules_and_before_the_mod()
        {
            IReadOnlyList<string> order = LaunchCommand.LoadOrder(_ => true, withWarSails: true);

            Assert.Equal(
                new[]
                {
                    "Bannerlord.Harmony", "Native", "SandBoxCore", "CustomBattle", "SandBox", "StoryMode", "BirthAndDeath", "NavalDLC",
                    "BannerlordAccess",
                },
                order);
        }

        [Fact]
        public void WarSails_that_is_not_installed_is_not_named_however_often_it_was_asked_for()
        {
            Assert.DoesNotContain("NavalDLC", LaunchCommand.LoadOrder(id => id != "NavalDLC", withWarSails: true));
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

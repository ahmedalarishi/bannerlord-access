using System;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The check start's tour (round 131) is held to the mod's side of it: the variable the
    /// mod reads, the two lines the course ends with, the braces before and after, and the
    /// start that continues a save only in a tour. A script is no part of the build, so a
    /// name changed on one side alone would pass every other test and fail in the first run.
    /// </summary>
    public sealed class SmokeStartTourTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static string Script(string name) =>
            File.ReadAllText(Path.Combine(Root, "tools", name)).Replace("\r\n", "\n");

        [Fact]
        public void The_check_start_asks_for_a_tour_by_the_mods_variable_and_takes_it_away_after_the_start()
        {
            string script = Script("smoke-start.ps1");

            Assert.Contains("if ($Tour) { $env:" + TourCourse.StartVariable + " = \"1\" }", script);
            Assert.Contains("    Remove-Item Env:\\" + TourCourse.StartVariable + " -ErrorAction SilentlyContinue\n}", script);
        }

        [Fact]
        public void The_check_start_waits_for_the_lines_the_tour_ends_with()
        {
            string script = Script("smoke-start.ps1");

            Assert.Contains("-match '" + TourCourse.DoneLine + "'", script);
            Assert.Contains("-match '" + TourCourse.StoppedLine + "'", script);
        }

        [Fact]
        public void The_game_files_are_taken_before_the_start_and_held_against_the_same_after_it()
        {
            string script = Script("smoke-start.ps1");

            int snapshot = script.IndexOf("game-files.ps1\") -Snapshot $snapshotFile", StringComparison.Ordinal);
            int start = script.IndexOf("run-bannerlord.ps1\")", StringComparison.Ordinal);
            int close = script.IndexOf("[GameWindows]::AskToClose($game.Id)", StringComparison.Ordinal);
            int compare = script.IndexOf("game-files.ps1\") -Compare $snapshotFile", StringComparison.Ordinal);

            Assert.True(snapshot > 0 && start > snapshot, "The snapshot is not taken before the game starts.");
            Assert.True(close > start && compare > close, "The game's files are not compared after the game has closed.");
            Assert.Contains("-and (($tourDone -and $filesAsTheyWere) -or -not $Tour)) { exit 0 }", script);
        }

        [Fact]
        public void Only_a_tour_continues_the_latest_save()
        {
            string smoke = Script("smoke-start.ps1");
            string run = Script("run-bannerlord.ps1");

            Assert.Single(smoke.Split('\n'), line => line.Contains("run-bannerlord.ps1\")"));
            Assert.Contains("run-bannerlord.ps1\") -GameDir $GameDir -ContinueGame:$Tour | Out-Null", smoke);
            Assert.Contains("if ($ContinueGame) { $arguments += \"/continuegame\" }", run);
        }
    }
}

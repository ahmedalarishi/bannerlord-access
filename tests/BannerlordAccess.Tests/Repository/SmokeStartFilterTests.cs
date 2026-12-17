using System;
using System.IO;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The check start looks for the line the mod writes once its filter stands in front of the
    /// game's keys (round 148). After a game update the filter may find no place: then no key
    /// is kept from the game, and a check that does not ask for it would pass all the same.
    /// Where the settings switch the combat mode off, the filter is left out on purpose, and
    /// the mod's line for that counts as well.
    /// </summary>
    public sealed class SmokeStartFilterTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string Script =
            File.ReadAllText(Path.Combine(Root, "tools", "smoke-start.ps1")).Replace("\r\n", "\n");

        /// <summary>A line of the log as PowerShell's own quotes have it: an apostrophe is written twice.</summary>
        private static string Quoted(string line) => "'" + line.Replace("'", "''") + "'";

        [Fact]
        public void The_check_start_passes_only_when_the_log_says_that_the_filter_is_in_place_or_switched_off()
        {
            Assert.Contains($"$filterInPlace = $text.Contains({Quoted(KeyFilterKeeper.InPlaceLine)})", Script);
            Assert.Contains($"$filterSwitchedOff = $text.Contains({Quoted(ModRoot.CombatModeOffLine)})", Script);
            Assert.Contains("$filterAsWanted = $filterInPlace -or $filterSwitchedOff", Script);
            Assert.Contains("\nif ($reachedMenu -and $warnings -eq 0 -and $private -eq 0 -and $closedCleanly -and $filterAsWanted -and ", Script);
        }

        [Fact]
        public void It_prints_what_the_filter_costs()
        {
            Assert.Contains($"$Show = @($Show) + {Quoted(KeyFilterKeeper.InPlaceLine)} + {Quoted(KeyFilterKeeper.AskedLine)}", Script);
        }
    }
}

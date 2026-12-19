using System;
using System.IO;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The check start looks for the line in which the mod reads one of the game's keys at the
    /// main menu (round 153). The mod follows the game's keys by its own reading of them; an
    /// update that changed how the game lists them would leave every key of the game's on the
    /// key it starts with, and a warning, which the check start counts as well.
    /// </summary>
    public sealed class SmokeStartGameKeysTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string Script =
            File.ReadAllText(Path.Combine(Root, "tools", "smoke-start.ps1")).Replace("\r\n", "\n");

        /// <summary>A line of the log as PowerShell's own quotes have it: an apostrophe is written twice.</summary>
        private static string Quoted(string line) => "'" + line.Replace("'", "''") + "'";

        [Fact]
        public void The_check_start_passes_only_when_the_log_says_that_a_key_of_the_games_was_read_and_prints_it()
        {
            Assert.Contains($"$gameKeysRead = $text.Contains({Quoted(GameKeyCheck.ReadLine)})", Script);
            Assert.Contains($"$Show = @($Show) + {Quoted(GameKeyCheck.ReadLine)}", Script);
            Assert.Contains("\nif ($reachedMenu -and $warnings -eq 0 -and $private -eq 0 -and $closedCleanly -and $filterAsWanted -and $gameKeysRead -and ", Script);
        }

        [Fact]
        public void The_check_start_prints_where_the_mods_keys_meet_the_games()
        {
            Assert.Contains($"$Show = @($Show) + {Quoted(GameKeyClashes.Opening)}", Script);
        }
    }
}

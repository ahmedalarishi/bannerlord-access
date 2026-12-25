using System;
using System.IO;
using System.Linq;
using BannerlordAccess.Audio;
using BannerlordAccess.Narration;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The check start, <c>tools/smoke-start.ps1</c>, is held to the mod's side of it: the
    /// condition it passes with, the lines it looks for in the mod's log, the script that looks
    /// for private things there, and the tour it can ask for. A script is no part of the build,
    /// so a name changed on one side alone would pass every other test and fail in the first
    /// run. The folder a check start's log lies in is held beside its rules, in LogFolderTests.
    /// </summary>
    public sealed class SmokeStartTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string Script = Read("smoke-start.ps1");

        private static string Read(string name) =>
            File.ReadAllText(Path.Combine(Root, "tools", name)).Replace("\r\n", "\n");

        /// <summary>A line of the log as PowerShell's own quotes have it: an apostrophe is written twice.</summary>
        private static string Quoted(string line) => "'" + line.Replace("'", "''") + "'";

        // ---- the condition ----

        /// <summary>
        /// The condition whole, with which the script ends: everything that is looked at in every
        /// start is as it should be, and so is each check that was asked for. Where one of those is
        /// not, the code says that: it is then that a start for one check alone can show more. The
        /// tests below hold what the parts are set by.
        /// </summary>
        [Fact]
        public void The_check_start_passes_only_when_everything_it_looked_at_is_as_it_should_be()
        {
            Assert.EndsWith(
                "\n$askedChecksOk = ($soundPlayed -or -not $SoundCheck)"
                + " -and ($quizPlayed -or -not $Quiz)"
                + " -and ($checksPassed -or -not ($Options -or $Console))"
                + " -and ($optionsOk -or -not $Options)"
                + " -and ($consoleOk -or -not $Console)\n"
                + "if ($reachedMenu -and $askedChecksOk -and $warnings -eq 0 -and $private -eq 0 -and $closedCleanly -and $unloaded -and $filterAsWanted -and $gameKeysRead"
                + " -and (($tourDone -and $filesAsTheyWere) -or -not $Tour)) { exit 0 }\n"
                + "if ($reachedMenu -and -not $askedChecksOk) { exit " + CheckStartScript.ACheckFailed + " }\n"
                + "exit 1\n",
                Script);
        }

        // ---- how the game leaves (round 169) ----

        /// <summary>
        /// The steps that the script hands to Close-Bannerlord.ps1, which decides, and that the
        /// start is judged by what comes back. This is held by reading alone: a test that ran
        /// these lines would ask the game to close that somebody plays on this computer. What
        /// is decided with such steps, CloseBannerlordScriptTests holds with stand-ins. Of the
        /// step that finds the game only the pause before the look is held: a look that finds no
        /// game fails the start by itself.
        /// </summary>
        [Fact]
        public void The_check_start_hands_over_how_the_game_is_closed_and_is_judged_by_what_comes_back()
        {
            Assert.Contains("\n    . (Join-Path $PSScriptRoot \"Close-Bannerlord.ps1\")\n", Script);
            Assert.Contains("\n    $close = Close-Bannerlord `\n        -FindGame { Start-Sleep -Seconds 2; ", Script);
            Assert.Contains(
                "        -AskToClose { param($game) [GameWindows]::AskToClose($game.Id) } `\n"
                + "        -HasLeft { param($game) $game.WaitForExit(45000) } `\n"
                + "        -EndByForce { param($game) $game | Stop-Process -Force }\n"
                + "    Write-Host $close.Says\n"
                + "    $closedCleanly = $close.Cleanly\n"
                + "}\n",
                Script);
        }

        /// <summary>
        /// The mod writes these words as the last of its own, once everything that it opened is
        /// closed; behind them the log only counts its lines. A game that goes down on its way out
        /// leaves a log without them, and the look at the program alone would take it for one that
        /// closed. SubModule writes them; it needs the running game, so its side is read here as text.
        /// </summary>
        [Fact]
        public void The_check_start_looks_for_the_mods_last_words()
        {
            Assert.Contains($"$lastWords = {Quoted(CheckStartScript.LastWords)}\n", Script);
            Assert.Contains("$unloaded = $text.Contains($lastWords)", Script);
            string module = File.ReadAllText(Path.Combine(Root, "src", "BannerlordAccess", "SubModule.cs")).Replace("\r\n", "\n");
            Assert.Contains("_log.Info(\"" + CheckStartScript.LastWords + "\");\n                _fileSink?.Dispose();\n", module);
        }

        // ---- private things in the log (round 127) ----

        /// <summary>
        /// The check start runs the script over the log of the session it started, and hands it
        /// the sound library's own log in the game's folder. While the script finds something,
        /// no line of the log is printed: one of them holds the thing.
        /// </summary>
        [Fact]
        public void The_check_start_looks_for_private_things_in_the_log_and_prints_no_line_of_it_while_there_is_one()
        {
            Assert.Contains("\"Modules\\BannerlordAccess\\Logs\\" + LibrarySettings.LogFileName + "\"", Script);
            Assert.Contains("& (Join-Path $PSScriptRoot \"log-privacy.ps1\") -Log $log -LibraryLog $libraryLog", Script);
            Assert.Contains("$private = $LASTEXITCODE", Script);
            Assert.Contains(
                "    if ($private -ne 0) {\n"
                + "        Write-Host \"  No line of the log is printed here: one of them holds something private.\"\n"
                + "    }\n"
                + "    else {\n"
                + "        $bad | ForEach-Object { Write-Host (\"  \" + $_) }\n"
                + "        foreach ($line in $lines) {\n"
                + "            if ($line -match $isWarning) { continue }\n"
                + "            foreach ($pattern in $Show) {\n"
                + "                if ($line -match $pattern) { Write-Host (\"  \" + $line); break }\n"
                + "            }\n"
                + "        }\n"
                + "    }\n",
                Script);
        }

        // ---- the filter in front of the game's keys (round 148) ----

        /// <summary>
        /// After a game update the filter may find no place: then no key is kept from the game,
        /// and a check that does not ask for it would pass all the same. Where the settings switch
        /// the combat mode off, the filter is left out on purpose, and the mod's line for that
        /// counts as well.
        /// </summary>
        [Fact]
        public void The_filter_is_as_it_should_be_when_the_log_says_that_it_is_in_place_or_switched_off()
        {
            Assert.Contains($"$filterInPlace = $text.Contains({Quoted(KeyFilterKeeper.InPlaceLine)})", Script);
            Assert.Contains($"$filterSwitchedOff = $text.Contains({Quoted(ModRoot.CombatModeOffLine)})", Script);
            Assert.Contains("$filterAsWanted = $filterInPlace -or $filterSwitchedOff", Script);
        }

        [Fact]
        public void The_check_start_prints_what_the_filter_costs()
        {
            Assert.Contains($"$Show = @($Show) + {Quoted(KeyFilterKeeper.InPlaceLine)} + {Quoted(KeyFilterKeeper.AskedLine)}", Script);
        }

        // ---- the game's own keys (round 153) ----

        /// <summary>
        /// The mod follows the game's keys by its own reading of them. An update that changed how
        /// the game lists them would leave every key of the game's on the key it starts with, and
        /// a warning, which the check start counts as well.
        /// </summary>
        [Fact]
        public void The_games_keys_are_read_when_the_log_says_so_and_the_line_is_printed()
        {
            Assert.Contains($"$gameKeysRead = $text.Contains({Quoted(GameKeyCheck.ReadLine)})", Script);
            Assert.Contains($"$Show = @($Show) + {Quoted(GameKeyCheck.ReadLine)}", Script);
        }

        [Fact]
        public void The_check_start_prints_where_the_mods_keys_meet_the_games()
        {
            Assert.Contains($"$Show = @($Show) + {Quoted(GameKeyClashes.Opening)}", Script);
        }

        // ---- the checks that the mod runs by itself ----

        /// <summary>
        /// Each check is asked for by a variable that the mod reads at its start. A name that
        /// changed on one side alone would leave the check out, and the start would wait for
        /// lines that never come. The variable is taken away again right after the start.
        /// </summary>
        [Theory]
        [InlineData("SoundCheck", ModRoot.SoundCheckAtStartVariable)]
        [InlineData("Quiz", ModRoot.QuizAtStartVariable)]
        [InlineData("Options", OptionsCheck.StartVariable)]
        [InlineData("Console", ConsoleCheck.StartVariable)]
        public void The_check_start_asks_for_each_check_by_the_mods_variable_and_takes_it_away_after_the_start(string asked, string variable)
        {
            Assert.Contains("\n    if ($" + asked + ") { $env:" + variable + " = \"1\" }\n", Script);
            Assert.Contains("\n        Remove-Item Env:\\" + variable + " -ErrorAction SilentlyContinue\n", Script);
        }

        /// <summary>
        /// The options' check and the console's run one after another in one start (round 169).
        /// The script waits for the mod's line that all are over, or for one that says what holds
        /// them up.
        /// </summary>
        [Fact]
        public void The_check_start_waits_for_the_mods_line_that_all_checks_are_over()
        {
            Assert.Contains("-cmatch '\\] " + ChecksAtStart.Line + "( are over: |[^\\r\\n]*\\bNOT\\b)'", Script);
            Assert.Contains("Test-AnyLine $checkLines '\\] " + ChecksAtStart.Line + " are over: '", Script);
            Assert.Contains("Test-AnyLine $checkLines '\\] " + ChecksAtStart.Line + ".*\\bNOT\\b'", Script);
        }

        // ---- the tour (round 131) ----

        [Fact]
        public void The_check_start_asks_for_a_tour_by_the_mods_variable_and_takes_it_away_after_the_start()
        {
            Assert.Contains("if ($Tour) { $env:" + TourCourse.StartVariable + " = \"1\" }", Script);
            Assert.Contains("        Remove-Item Env:\\" + TourCourse.StartVariable + " -ErrorAction SilentlyContinue\n    }\n}", Script);
        }

        [Fact]
        public void The_check_start_waits_for_the_lines_the_tour_ends_with()
        {
            Assert.Contains("-match '" + TourCourse.DoneLine + "'", Script);
            Assert.Contains("-match '" + TourCourse.StoppedLine + "'", Script);
        }

        [Fact]
        public void The_game_files_are_taken_before_the_start_and_held_against_the_same_after_it()
        {
            int snapshot = Script.IndexOf("game-files.ps1\") -Snapshot $snapshotFile", StringComparison.Ordinal);
            int start = Script.IndexOf("run-bannerlord.ps1\")", StringComparison.Ordinal);
            int close = Script.IndexOf("[GameWindows]::AskToClose($game.Id)", StringComparison.Ordinal);
            int compare = Script.IndexOf("game-files.ps1\") -Compare $snapshotFile", StringComparison.Ordinal);

            Assert.True(snapshot > 0 && start > snapshot, "The snapshot is not taken before the game starts.");
            Assert.True(close > start && compare > close, "The game's files are not compared after the game has closed.");
        }

        [Fact]
        public void Only_a_tour_continues_the_latest_save()
        {
            Assert.Single(Script.Split('\n'), line => line.Contains("run-bannerlord.ps1\")"));
            Assert.Contains("run-bannerlord.ps1\") -GameDir $GameDir -ContinueGame:$Tour | Out-Null", Script);
            Assert.Contains("if ($ContinueGame) { $arguments += \"/continuegame\" }", Read("run-bannerlord.ps1"));
        }
    }
}

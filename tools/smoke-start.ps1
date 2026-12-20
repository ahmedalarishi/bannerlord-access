<#
.SYNOPSIS
Starts the game with the mod, waits until the mod says "Main menu", reports what its log
holds, and closes the game the way a player does.

.DESCRIPTION
The check after a deploy that the build loads at all: the patches apply, speech starts,
the main menu attaches, the log holds no warning, and it names nothing private.

Two things this script exists for (round 98):

  * A game that is ended by force asks at its next start "Game shut down unexpectedly on
    previous session. Would you like to enable safe mode?" and waits for the answer before
    it loads anything. So the game is closed through its window here, as Alt+F4 does, and
    only ended by force when it does not leave within the time given; the script says so
    when that happens. A safe mode question that is already waiting is answered No (a
    normal start), and the script says that too.

  * The mod's log of the session before holds "Main menu" as well. So the wait first
    looks for a new first line in the log, and only then for the main menu.

  * The mod keeps the logs of two sessions, and a check start is a session. So this
    script names a folder of its own to the mod for the start it makes (round 126), and
    reads the log there. The logs of a player's own sessions stay as they are.

  * The mod's log must never name the person at the computer (round 127): no path into
    a folder of their own, and no sound device. tools\log-privacy.ps1 looks through the
    session's log for both, from outside the mod. While it finds something, this script
    does not pass, and it prints no line of the log: one of them holds the thing.

  * The mod keeps some keys from the game, with a filter in front of the object that the
    game asks for its keys (round 148). After a game update the filter may find no place:
    every key then acts as it does without it. So this script looks for the mod's line that
    the filter is in place, and prints what it costs. Where the mod's settings switch the
    combat mode off, the filter is left out on purpose, and the log's line for that will do.

Exit code 0: the main menu was reached, the filter stood in front of the game's keys or
was switched off, the log holds no warning or error and names nothing private, and the
game closed by itself. 1 otherwise.

With -Tour, the game continues the latest save, and the mod's unattended tour opens the
screens reached from the map and walks their rows into the log (round 131). Every run that
loads a save waits for the owner's word at that time.

.PARAMETER GameDir
The game's folder. Found through Steam when left out.

.PARAMETER TimeoutSeconds
How long to wait for the main menu.

.PARAMETER Show
Extra patterns: log lines that match one of them are printed.

.PARAMETER SoundCheck
Also runs the mod's sound check without a key press: the game is started with the
variable BANNERLORDACCESS_SOUNDCHECK set, the mod then opens the sound device by itself
and plays a tick on the left and one on the right, and this script waits for the log to
say so. It proves that the sound library loads inside the game, that the device opens, and
that the game still closes cleanly with it. Two ticks are heard on this machine's sound
output. Exit code 0 then also needs "Sound check played" in the log.

.PARAMETER Quiz
Also runs the mod's hearing quiz without a key press: the game is started with the
variable BANNERLORDACCESS_QUIZ set, the quiz then opens by itself over the main menu,
plays a sound on the right and one on the left, and closes, and this script waits for
the log to say so. It proves that a screen of the mod's own attaches in the real game,
that it gets the sound output, and that the cue sounds are made and played there. Six
pings are heard on this machine's sound output. Exit code 0 then also needs "Hearing
quiz check played" in the log.

.PARAMETER Options
Also opens the mod's options screen without a key press: the game is started with the
variable BANNERLORDACCESS_OPTIONS set, the screen then opens by itself over the main
menu, takes the keyboard from the game, closes after two seconds and gives the keyboard
back, and this script waits for the log to say so. It proves that the mod's own layer
gets the keyboard in the real game and that the game's layer has it again afterwards.
No setting is changed. Exit code 0 then also needs the log to say that the keyboard is
back where it was.

.PARAMETER Console
Also opens the mod's console without a key press: the game is started with the variable
BANNERLORDACCESS_CONSOLE set, the console then opens by itself over the main menu in the
game's dialog, goes into a group of commands, completes one, runs two that change
nothing, and closes, and this
script waits for the log to say so. It proves that the dialog speaks as the console and
gets the keyboard, that the engine hands out its commands, and that both of them are
answered. What it cannot reach is the key, Alt plus Tilde: the engine reads that one from
Windows. Exit code 0 then also needs the answers in the log, and the keyboard back where
it was.

-Quiz, -Options and -Console each want a start of their own: none of the mod's screens
opens over another, so their checks cannot pass beside each other. The script refuses
two of them.

.PARAMETER Tour
Runs the mod's unattended tour (round 131, docs/UNATTENDED-TOUR.md). Ask the owner first:
every run that loads a save waits for their word at that time. Before the start,
tools\game-files.ps1 takes every save and every settings file of the game. The game is
then started with the variable BANNERLORDACCESS_TOUR set and continues the latest save.
The mod speaks nothing, refuses every save, opens each screen reached from the map, walks
its rows, and closes it the way Escape does. This script waits for the log's last line of
the tour, closes the game through its window, and holds the game's files against what
they were. Exit code 0 then also needs "Tour done:" in the log and the game's files as
they were. In a start of its own: not with -SoundCheck, -Quiz, -Options, -Console or
-PlayersLogFolder.

.PARAMETER TourSeconds
How long to wait for the tour's end once the main menu or the map is reached.

.PARAMETER PlayersLogFolder
Checks the place of a player's log instead. The mod is then given no folder for this
start, so it writes where a player's session does, and this script reads the log from
the folder named here. Such a start pushes the older of the two sessions in that folder
out: copy both aside first.

.EXAMPLE
tools\smoke-start.ps1 -Show 'Runtime:'

.EXAMPLE
tools\smoke-start.ps1 -SoundCheck

.EXAMPLE
tools\smoke-start.ps1 -Tour
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$GameDir,
    [int]$TimeoutSeconds = 240,
    [string[]]$Show = @(),
    [switch]$SoundCheck,
    [switch]$Quiz,
    [switch]$Options,
    [switch]$Console,
    [switch]$Tour,
    [int]$TourSeconds = 480,
    [string]$PlayersLogFolder
)

$ErrorActionPreference = "Stop"
if (@(@($Quiz, $Options, $Console) | Where-Object { $_ }).Count -gt 1) {
    # Each asks for a screen of the mod's own at the main menu, and the mod opens none of
    # them over another. Said here, before the game is started for nothing.
    throw "Ask for -Quiz, -Options and -Console each in a start of its own: none of the mod's screens opens over another, so their checks cannot pass beside each other."
}
if ($Tour -and ($SoundCheck -or $Quiz -or $Options -or $Console -or $PlayersLogFolder)) {
    # The tour continues a save past the main menu, and its log goes into the check
    # start's own folder: it is a start of its own.
    throw "Ask for -Tour in a start of its own: not with -SoundCheck, -Quiz, -Options, -Console or -PlayersLogFolder."
}

. (Join-Path $PSScriptRoot "Find-Bannerlord.ps1")
$GameDir = Resolve-BannerlordFolder $GameDir

if (Get-Process -Name Bannerlord -ErrorAction SilentlyContinue) {
    throw "The game is running. Close it first: this script starts and closes its own."
}

Add-Type @'
using System;
using System.Text;
using System.Runtime.InteropServices;

public static class GameWindows
{
    delegate bool EnumProc(IntPtr window, IntPtr parameter);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr window, StringBuilder text, int max);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder text, int max);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, uint message, IntPtr w, IntPtr l);

    const uint ButtonClick = 0x00F5;   // BM_CLICK
    const uint Close = 0x0010;         // WM_CLOSE
    const string DialogClass = "#32770";

    static string TextOf(IntPtr window)
    {
        var text = new StringBuilder(512);
        GetWindowText(window, text, text.Capacity);
        return text.ToString();
    }

    static string ClassOf(IntPtr window)
    {
        var text = new StringBuilder(256);
        GetClassName(window, text, text.Capacity);
        return text.ToString();
    }

    // Calls visit for each visible top-level window of the process, until it answers false.
    static void EachVisibleWindow(int processId, Func<IntPtr, bool> visit)
    {
        EnumWindows((window, p) =>
        {
            uint owner;
            GetWindowThreadProcessId(window, out owner);
            return owner != (uint)processId || !IsWindowVisible(window) || visit(window);
        }, IntPtr.Zero);
    }

    // Presses the named button of the process's dialog with the given title.
    // False when there is no such dialog.
    public static bool PressDialogButton(int processId, string dialogTitle, string buttonText)
    {
        IntPtr button = IntPtr.Zero;
        EachVisibleWindow(processId, window =>
        {
            if (ClassOf(window) != DialogClass || TextOf(window) != dialogTitle) return true;
            EnumChildWindows(window, (child, q) =>
            {
                if (ClassOf(child) == "Button" && TextOf(child) == buttonText) button = child;
                return button == IntPtr.Zero;
            }, IntPtr.Zero);
            return button == IntPtr.Zero;
        });
        if (button == IntPtr.Zero) return false;
        SendMessage(button, ButtonClick, IntPtr.Zero, IntPtr.Zero);
        return true;
    }

    // Asks every visible top-level window of the process to close, as Alt+F4 does.
    // A dialog is left alone: closing it would answer a question nobody read.
    public static int AskToClose(int processId)
    {
        int asked = 0;
        EachVisibleWindow(processId, window =>
        {
            if (ClassOf(window) != DialogClass && PostMessage(window, Close, IntPtr.Zero, IntPtr.Zero)) asked++;
            return true;
        });
        return asked;
    }
}
'@

# Where this start's log lies (round 126). The check start names a folder of its own to the
# mod, through the variable that the mod reads at its start (Services/LogFolder.cs), and
# reads the log there. A folder that was named is the mod's only choice, so the logs of a
# player's own sessions are never touched. A test holds this script to the mod's side.
# With -PlayersLogFolder nothing is named, and the log is read from that folder.
$ownLogFolder = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) "BannerlordAccess\CheckStart"
$logFolder = if ($PlayersLogFolder) { $PlayersLogFolder } else { $ownLogFolder }
$logPlace = if ($PlayersLogFolder) { "the folder named with -PlayersLogFolder" } else { "the check start's own folder" }
$logPath = Join-Path $logFolder "BannerlordAccess.log"
$firstLineBefore = if (Test-Path -LiteralPath $logPath) { Get-Content -LiteralPath $logPath -TotalCount 1 } else { "" }

# The log of the session that this script starts: none until the file has a new first line.
$log = $null

# The braces of a tour (round 131): every save and every settings file of the game, taken
# before the start and held against the same after the game has closed. Without them no
# tour starts.
$snapshotFile = $null
if ($Tour) {
    $snapshotFile = Join-Path ([System.IO.Path]::GetTempPath()) ("bannerlord-access-tour-" + [Guid]::NewGuid().ToString("N") + ".txt")
    $snapshot = @(& (Join-Path $PSScriptRoot "game-files.ps1") -Snapshot $snapshotFile)
    $snapshotTaken = $LASTEXITCODE -eq 0
    $snapshot | ForEach-Object { Write-Host ("  " + $_) }
    if (-not $snapshotTaken) { throw "No snapshot of the game's files could be taken, so no tour starts." }
}

# The started game inherits this process's variables; the variable is taken away again
# right after the start, so nothing else started from this window gets it.
if ($PlayersLogFolder) { Remove-Item Env:\BANNERLORDACCESS_LOGS -ErrorAction SilentlyContinue }
else { $env:BANNERLORDACCESS_LOGS = $ownLogFolder }
if ($SoundCheck) { $env:BANNERLORDACCESS_SOUNDCHECK = "1" }
if ($Quiz) { $env:BANNERLORDACCESS_QUIZ = "1" }
if ($Options) { $env:BANNERLORDACCESS_OPTIONS = "1" }
if ($Console) { $env:BANNERLORDACCESS_CONSOLE = "1" }
if ($Tour) { $env:BANNERLORDACCESS_TOUR = "1" }
try {
    & (Join-Path $PSScriptRoot "run-bannerlord.ps1") -GameDir $GameDir -ContinueGame:$Tour | Out-Null
}
finally {
    Remove-Item Env:\BANNERLORDACCESS_LOGS -ErrorAction SilentlyContinue
    Remove-Item Env:\BANNERLORDACCESS_SOUNDCHECK -ErrorAction SilentlyContinue
    Remove-Item Env:\BANNERLORDACCESS_QUIZ -ErrorAction SilentlyContinue
    Remove-Item Env:\BANNERLORDACCESS_OPTIONS -ErrorAction SilentlyContinue
    Remove-Item Env:\BANNERLORDACCESS_CONSOLE -ErrorAction SilentlyContinue
    Remove-Item Env:\BANNERLORDACCESS_TOUR -ErrorAction SilentlyContinue
}

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
$state = "the mod's log has no new session"
$sawGame = $false
$answeredSafeMode = $false
$reachedMenu = $false
while ((Get-Date) -lt $deadline) {
    Start-Sleep -Seconds 2
    $game = Get-Process -Name Bannerlord -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $game) {
        if ($sawGame) { $state = "the game ended by itself before the main menu"; break }
        continue
    }
    $sawGame = $true
    if (-not $answeredSafeMode -and [GameWindows]::PressDialogButton($game.Id, "Safe Mode", "&No")) {
        $answeredSafeMode = $true
        Write-Host "The game asked about safe mode: its last session did not end cleanly. Answered No."
    }
    if (-not $log) {
        if ((Test-Path -LiteralPath $logPath) -and ((Get-Content -LiteralPath $logPath -TotalCount 1) -ne $firstLineBefore)) { $log = $logPath }
        if (-not $log) { continue }
    }
    $state = "a new session started, the main menu was not reached"
    if ((Get-Content -LiteralPath $log -Raw) -match 'Spoke \[[A-Za-z]+\]: Main menu') {
        $state = "main menu reached"
        $reachedMenu = $true
        break
    }
    # A tour's game goes on past the main menu by itself, maybe before the menu is spoken.
    if ($Tour -and (Get-Content -LiteralPath $log -Raw) -match 'Spoke \[[A-Za-z]+\]: Campaign map') {
        $state = "the campaign map reached"
        $reachedMenu = $true
        break
    }
}
Write-Host "Result: $state."

# The sound check, when asked for: wait for the log to say that it played, or why not.
$soundPlayed = $false
if ($SoundCheck -and $reachedMenu) {
    $soundDeadline = (Get-Date).AddSeconds(30)
    while ((Get-Date) -lt $soundDeadline) {
        $text = Get-Content -LiteralPath $log -Raw
        if ($text -match 'Sound check played') { $soundPlayed = $true; break }
        if ($text -match 'Sound cues are not available') { break }
        Start-Sleep -Seconds 1
    }
    Write-Host ("Sound check: " + $(if ($soundPlayed) { "played." } else { "did not play; see the log lines below." }))
    $Show = @($Show) + 'Sound'
}

# The hearing quiz, when asked for: wait for the log to say that it played, or why not.
$quizPlayed = $false
if ($Quiz -and $reachedMenu) {
    $quizDeadline = (Get-Date).AddSeconds(40)
    while ((Get-Date) -lt $quizDeadline) {
        $text = Get-Content -LiteralPath $log -Raw
        if ($text -match 'Hearing quiz check played') { $quizPlayed = $true; break }
        if ($text -match 'Sound cues are not available') { break }
        Start-Sleep -Seconds 1
    }
    Write-Host ("Hearing quiz: " + $(if ($quizPlayed) { "opened, played and closed." } else { "did not play; see the log lines below." }))
    $Show = @($Show) + 'Hearing quiz' + 'Sound'
}

# The options screen, when asked for: wait for the log to say that it opened with the
# keyboard, closed, and left the keyboard where it was.
$optionsOk = $false
if ($Options -and $reachedMenu) {
    $optionsDeadline = (Get-Date).AddSeconds(30)
    while ((Get-Date) -lt $optionsDeadline) {
        $text = Get-Content -LiteralPath $log -Raw
        if ($text -match 'Options check: NOT open' -or $text -match 'NOT the same' -or $text -match 'NOT as expected' -or $text -match 'does NOT have the keys' -or $text -match 'could NOT be read') { break }
        # Since round 156 the Controls tab also reads the game's own list of its keys.
        if ($text -match 'Options check: open; .* has the keys' -and $text -match 'Options check: closed; .*, as before' -and $text -match 'has \d+ keys of the game''s; the first reads') { $optionsOk = $true; break }
        Start-Sleep -Seconds 1
    }
    Write-Host ("Options screen: " + $(if ($optionsOk) { "opened with the keyboard, read the game's own keys, closed, and the keyboard is back where it was." } else { "the check did not pass; see the log lines below." }))
    $Show = @($Show) + 'Options' + 'keyboard'
}

# The console, when asked for: wait for the log to say that it closed again, or that
# something is NOT as it should be. The case counts: "the engine is not paused" is right.
$consoleOk = $false
if ($Console -and $reachedMenu) {
    $consoleDeadline = (Get-Date).AddSeconds(40)
    while ((Get-Date) -lt $consoleDeadline) {
        $text = Get-Content -LiteralPath $log -Raw
        if ($text -cmatch 'Console check: .*\bNOT\b') { break }
        if ($text -match 'Console check: closed; ') {
            # One answer of the game's managed code, one of the engine, one command completed,
            # and one group of commands gone into: its first command is said after its name.
            # The field with the keyboard read as the cursor's words read it (round 150): the
            # completed command, with the cursor after its last letter.
            $consoleOk = $text -match 'Spoke \[\w+\]: \.NET' -and $text -match 'Spoke \[\w+\]: Unknown command' -and $text -match 'Spoke \[\w+\]: config\.cheat_mode, 1 of ' -and $text -match '(?s)Spoke \[\w+\]: (\w+), group, 1 of \d+\r?\n.*Spoke \[\w+\]: \1\.\w+, 1 of ' -and $text -match 'Console check: the field with the keyboard holds ''config\.cheat_mode'', its cursor at (\d+) of \1\.' -and $text -match 'Console check: Home put the cursor at 0 of 17\.'
            break
        }
        Start-Sleep -Seconds 1
    }
    Write-Host ("The mod's console: " + $(if ($consoleOk) { "opened, went into a group of commands, completed, read its field, put its cursor at the start, had its commands answered, closed, and the keyboard is back where it was." } else { "the check did not pass; see the log lines below." }))
    $Show = @($Show) + '[Cc]onsole' + 'Spoke \[\w+\]: (\.NET|Unknown command|\S+, (group, )?1 of )'
}

# The tour, when asked for: wait for the log's last line of it, which says that it went
# through or why it stopped. The game is never answered nor played here.
$tourDone = $false
if ($Tour -and $reachedMenu) {
    $tourDeadline = (Get-Date).AddSeconds($TourSeconds)
    $tourState = "it did not end within $TourSeconds seconds"
    while ((Get-Date) -lt $tourDeadline) {
        Start-Sleep -Seconds 2
        $text = Get-Content -LiteralPath $log -Raw
        if ($text -match 'Tour done:') { $tourDone = $true; $tourState = "done"; break }
        if ($text -match 'Tour stopped:') { $tourState = "stopped; see the log lines below"; break }
        if (-not (Get-Process -Name Bannerlord -ErrorAction SilentlyContinue)) { $tourState = "the game ended by itself during it"; break }
    }
    Write-Host "Tour: $tourState."
    $Show = @($Show) + 'Tour (done|stopped):' + 'Tour: .* (opened|skipped)'
}

# Close the game through its window; by force only when it does not leave.
$closedCleanly = $true
$game = Get-Process -Name Bannerlord -ErrorAction SilentlyContinue | Select-Object -First 1
if ($game) {
    Start-Sleep -Seconds 2
    [GameWindows]::AskToClose($game.Id) | Out-Null
    if (-not $game.WaitForExit(45000)) {
        $closedCleanly = $false
        Write-Warning "The game did not close when asked. Ending it by force: its next start will ask about safe mode."
        $game | Stop-Process -Force
    }
    else {
        Write-Host "The game closed by itself when asked."
    }
}

# The braces of a tour: the game's files, held against their snapshot from before the start.
$filesAsTheyWere = $false
if ($Tour) {
    $comparison = @(& (Join-Path $PSScriptRoot "game-files.ps1") -Compare $snapshotFile)
    $filesAsTheyWere = $LASTEXITCODE -eq 0
    Write-Host "The game's files after the tour:"
    $comparison | ForEach-Object { Write-Host ("  " + $_) }
    Remove-Item -LiteralPath $snapshotFile -ErrorAction SilentlyContinue
}

$warnings = 0
$private = 0
$filterAsWanted = $false
if (-not $log) {
    Write-Host "Log: no log of a new session in $logPlace."
}
else {
    $lines = @(Get-Content -LiteralPath $log)
    $bad = @($lines | Where-Object { $_ -match '\[(Warn|Error)' })
    $warnings = $bad.Count
    Write-Host ("Log, in {0}: {1} lines, {2} warnings or errors." -f $logPlace, $lines.Count, $warnings)

    # The filter in front of the game's keys (round 148), by the mod's own line. What it
    # costs is printed below: how long one question takes, and how many the game asks.
    $text = $lines -join "`n"
    $filterInPlace = $text.Contains('The filter in front of the game''s keys is in place.')
    $filterSwitchedOff = $text.Contains('The combat mode is switched off (CombatMode in settings.txt).')
    $filterAsWanted = $filterInPlace -or $filterSwitchedOff
    $Show = @($Show) + 'The filter in front of the game''s keys is in place.' + 'What the game asked of its keys,'
    Write-Host ("The filter in front of the game's keys: " + $(if ($filterInPlace) { "in place." } elseif ($filterSwitchedOff) { "left out, because the settings switch the combat mode off." } else { "NOT in place. No key can be kept from the game." }))

    # The game's own keys (round 153): the mod reads one of them at the main menu, by its own
    # reading of how the game lists them. Where that fails, the log has a warning as well.
    $gameKeysRead = $text.Contains('The game''s keys are read:')
    $Show = @($Show) + 'The game''s keys are read:'
    $Show = @($Show) + 'Where the mod''s keys meet the game''s, beyond the catalog''s own:'
    Write-Host ("The game's keys: " + $(if ($gameKeysRead) { "read." } else { "NOT read. The mod's answers to them stay on the keys they start with." }))

    # What the log must never hold (round 127). The sound library lists the machine's
    # sound devices in its own log, which lies in the game's folder wherever the mod's
    # log lies.
    $libraryLog = Join-Path $GameDir "Modules\BannerlordAccess\Logs\OpenALSoft.log"
    $privacy = @(& (Join-Path $PSScriptRoot "log-privacy.ps1") -Log $log -LibraryLog $libraryLog)
    $private = $LASTEXITCODE
    $privacy | ForEach-Object { Write-Host ("  " + $_) }
    if ($private -ne 0) {
        Write-Host "  No line of the log is printed here: one of them holds something private."
    }
    else {
        $bad | Select-Object -First 10 | ForEach-Object { Write-Host ("  " + $_) }
        foreach ($pattern in $Show) {
            $lines | Where-Object { $_ -match $pattern } | Select-Object -First 10 | ForEach-Object { Write-Host ("  " + $_) }
        }
    }
}

if ($reachedMenu -and $warnings -eq 0 -and $private -eq 0 -and $closedCleanly -and $filterAsWanted -and $gameKeysRead -and ($soundPlayed -or -not $SoundCheck) -and ($quizPlayed -or -not $Quiz) -and ($optionsOk -or -not $Options) -and ($consoleOk -or -not $Console) -and (($tourDone -and $filesAsTheyWere) -or -not $Tour)) { exit 0 }
exit 1

<#
.SYNOPSIS
Starts the game with the mod, waits until the mod says "Main menu", reports what its log
holds, and closes the game the way a player does.

.DESCRIPTION
The check after a deploy that the build loads at all: the patches apply, speech starts,
the main menu attaches, and the log holds no warning.

Two things this script exists for (round 98):

  * A game that is ended by force asks at its next start "Game shut down unexpectedly on
    previous session. Would you like to enable safe mode?" and waits for the answer before
    it loads anything. So the game is closed through its window here, as Alt+F4 does, and
    only ended by force when it does not leave within the time given; the script says so
    when that happens. A safe mode question that is already waiting is answered No (a
    normal start), and the script says that too.

  * The mod's log of the session before holds "Main menu" as well. So the wait first
    looks for a new first line in the log, and only then for the main menu.

Exit code 0: the main menu was reached, the log holds no warning or error, and the game
closed by itself. 1 otherwise.

.PARAMETER GameDir
The game's folder. Found through Steam when left out.

.PARAMETER TimeoutSeconds
How long to wait for the main menu.

.PARAMETER Show
Extra patterns: log lines that match one of them are printed.

.EXAMPLE
tools\smoke-start.ps1 -Show 'Runtime:'
#>
param(
    [string]$GameDir,
    [int]$TimeoutSeconds = 240,
    [string[]]$Show = @()
)

$ErrorActionPreference = "Stop"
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

$log = Join-Path $GameDir "Modules\BannerlordAccess\Logs\BannerlordAccess.log"
$firstLineBefore = if (Test-Path $log) { Get-Content $log -TotalCount 1 } else { "" }

& (Join-Path $PSScriptRoot "run-bannerlord.ps1") -GameDir $GameDir | Out-Null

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
    if (-not (Test-Path $log)) { continue }
    if ((Get-Content $log -TotalCount 1) -eq $firstLineBefore) { continue }
    $state = "a new session started, the main menu was not reached"
    if ((Get-Content $log -Raw) -match 'Spoke \[[A-Za-z]+\]: Main menu') {
        $state = "main menu reached"
        $reachedMenu = $true
        break
    }
}
Write-Host "Result: $state."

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

$warnings = 0
if ($reachedMenu -or (Test-Path $log)) {
    $lines = @(Get-Content $log)
    $bad = @($lines | Where-Object { $_ -match '\[(Warn|Error)' })
    $warnings = $bad.Count
    Write-Host ("Log: {0} lines, {1} warnings or errors." -f $lines.Count, $warnings)
    $bad | Select-Object -First 10 | ForEach-Object { Write-Host ("  " + $_) }
    foreach ($pattern in $Show) {
        $lines | Where-Object { $_ -match $pattern } | Select-Object -First 10 | ForEach-Object { Write-Host ("  " + $_) }
    }
}

if ($reachedMenu -and $warnings -eq 0 -and $closedCleanly) { exit 0 }
exit 1

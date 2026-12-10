<#
.SYNOPSIS
The braces of an unattended tour (round 131, rule 4 of docs/UNATTENDED-TOUR.md): every save
and every settings file of the game, taken before a run and held against the same after it.

.DESCRIPTION
With -Snapshot, writes into the named file one line for each save in the game's folder
"Game Saves", with its size, its time and its checksum, and one line for each file in its
folder "Configs", with its checksum. A save stands there under a name made from the checksum
of its own name, so the file names no save.

With -Compare, takes the same look again and holds it against such a file. A save that changed
in its size, its time or its checksum, a save that is new and a save that is gone fail the
comparison. So does a settings file that is new, that is gone, or whose content changed. A
settings file whose time alone changed passes: the game writes its settings at every end, with
the same content (measured in round 129). It prints kinds and counts, and the names of the
game's settings files, never the name of a save.

Exit 0: nothing changed. Exit 1: something changed, or the look could not be taken.

.EXAMPLE
tools\game-files.ps1 -Snapshot $before
tools\game-files.ps1 -Compare $before
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    # The file the snapshot is written into.
    [string]$Snapshot,
    # A snapshot, to hold the game's files against.
    [string]$Compare,
    # The game's folder under Documents. Left out, the one in the Documents folder that Windows names.
    [string]$Root
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrEmpty($Snapshot) -eq [string]::IsNullOrEmpty($Compare)) {
    Write-Output "Usage: tools\game-files.ps1 -Snapshot <file> before a run, then tools\game-files.ps1 -Compare <the same file> after it."
    Write-Output "Optional: -Root <the game's folder under Documents>."
    exit 1
}

if (-not $Root) {
    $Root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) "Mount and Blade II Bannerlord"
}

if (-not (Test-Path -LiteralPath $Root)) {
    Write-Output "The game's folder under Documents was not found. Nothing was compared."
    exit 1
}

$saveFolder = "Game Saves"
$settingsFolder = "Configs"

function Get-Checksum([string]$path) {
    (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
}

# A save's name, as a name made from its checksum: the same save gets the same mask every time.
function Get-Mask([string]$name) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($name.ToLowerInvariant()))
    }
    finally {
        $sha.Dispose()
    }
    "save-" + (($bytes[0..5] | ForEach-Object { $_.ToString("x2") }) -join "")
}

# One line for each file: its kind, its name, then what is compared. A save keeps its size, its
# time and its checksum; a settings file its checksum alone.
function Get-Look {
    $lines = New-Object System.Collections.Generic.List[string]
    foreach ($kind in @("save", "settings")) {
        $folder = Join-Path $Root $(if ($kind -eq "save") { $saveFolder } else { $settingsFolder })
        if (-not (Test-Path -LiteralPath $folder)) { continue }
        foreach ($file in @(Get-ChildItem -LiteralPath $folder -File -Recurse -Force)) {
            $name = $file.FullName.Substring($folder.Length).TrimStart([char]'\', [char]'/')
            if ($kind -eq "save") {
                $lines.Add(("save|{0}|{1}|{2}|{3}" -f (Get-Mask $name), $file.Length, $file.LastWriteTimeUtc.Ticks, (Get-Checksum $file.FullName)))
            }
            else {
                $lines.Add(("settings|{0}|{1}" -f $name, (Get-Checksum $file.FullName)))
            }
        }
    }
    $lines.ToArray()
}

# The lines of one kind, by name.
function Get-Kind($lines, [string]$kind) {
    $byName = @{}
    foreach ($line in $lines) {
        $parts = $line.Split('|')
        if ($parts[0] -eq $kind) { $byName[$parts[1]] = ($parts[2..($parts.Count - 1)] -join '|') }
    }
    $byName
}

function Get-Names($names) {
    $list = @($names | Sort-Object)
    if ($list.Count -eq 0) { "none" } else { $list -join ", " }
}

if ($Snapshot) {
    $Snapshot = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Snapshot)
    $look = @(Get-Look)
    [System.IO.File]::WriteAllLines($Snapshot, [string[]]$look, (New-Object System.Text.UTF8Encoding($false)))
    $saves = @($look | Where-Object { $_.StartsWith("save|") }).Count
    Write-Output ("Snapshot of the game's files: {0} saves, {1} settings files." -f $saves, ($look.Count - $saves))
    exit 0
}

$Compare = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Compare)
if (-not (Test-Path -LiteralPath $Compare)) {
    Write-Output "The snapshot to compare with was not found. Nothing was compared."
    exit 1
}

$before = @([System.IO.File]::ReadAllLines($Compare))
$after = @(Get-Look)

$savesBefore = Get-Kind $before "save"
$savesAfter = Get-Kind $after "save"
$changed = @($savesBefore.Keys | Where-Object { $savesAfter.ContainsKey($_) -and $savesAfter[$_] -ne $savesBefore[$_] }).Count
$new = @($savesAfter.Keys | Where-Object { -not $savesBefore.ContainsKey($_) }).Count
$gone = @($savesBefore.Keys | Where-Object { -not $savesAfter.ContainsKey($_) }).Count
Write-Output ("Saves: {0} before, {1} after; changed {2}, new {3}, gone {4}." -f $savesBefore.Count, $savesAfter.Count, $changed, $new, $gone)

$settingsBefore = Get-Kind $before "settings"
$settingsAfter = Get-Kind $after "settings"
$differ = @($settingsBefore.Keys | Where-Object { $settingsAfter.ContainsKey($_) -and $settingsAfter[$_] -ne $settingsBefore[$_] })
$added = @($settingsAfter.Keys | Where-Object { -not $settingsBefore.ContainsKey($_) })
$removed = @($settingsBefore.Keys | Where-Object { -not $settingsAfter.ContainsKey($_) })
Write-Output ("Settings files: {0} before, {1} after; content changed: {2}; new: {3}; gone: {4}." -f $settingsBefore.Count, $settingsAfter.Count, (Get-Names $differ), (Get-Names $added), (Get-Names $removed))

if ($changed + $new + $gone + $differ.Count + $added.Count + $removed.Count -eq 0) {
    Write-Output "Result: nothing changed."
    exit 0
}

Write-Output "Result: the game's files changed; see above."
exit 1

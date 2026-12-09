<#
.SYNOPSIS
Looks through a log of the mod for what names the person at this computer: a folder of
their own by its path, and a sound device by its name.

.DESCRIPTION
The mod writes a path into a folder of the user's own by a short name, and it names no
sound device (round 127). This script is the check from outside. It asks Windows for the
folders, in three ways that the mod does not all use, and it takes the sound devices from
the sound library's own log, where the library lists them. Then it looks for each of them
in the mod's log. It shares no code with the mod.

It prints the number of each line that holds such a thing, and what kind of thing it is.
It never prints the thing itself, nor the line.

A folder is found in either case of its letters, with slashes of either kind, and with
one slash or several between two names.

Exit code 0: nothing found. 1: at least one line holds something, or the log could not be
read.

.PARAMETER Log
The mod's log.

.PARAMETER LibraryLog
The sound library's own log. Left out, or not there: no sound device is looked for, and
the script says so.

.EXAMPLE
tools\log-privacy.ps1 -Log $log -LibraryLog $libraryLog
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Mandatory = $true)][string]$Log,
    [string]$LibraryLog
)

$ErrorActionPreference = "Stop"

# A path as it is compared: small letters, backslashes, and one of them between two names.
function Get-PlainPath([string]$Text) {
    return ($Text.ToLowerInvariant() -replace '/', '\') -replace '\\+', '\'
}

# The lines of a file that another program may still hold open.
function Read-Lines([string]$Path) {
    $stream = New-Object IO.FileStream($Path, [IO.FileMode]::Open, [IO.FileAccess]::Read, ([IO.FileShare]'ReadWrite, Delete'))
    try {
        $reader = New-Object IO.StreamReader($stream, [Text.Encoding]::UTF8)
        $text = $reader.ReadToEnd()
    }
    finally {
        $stream.Dispose()
    }
    return @($text -split "`r?`n")
}

# The folders that Windows keeps for the person at this computer, asked in three ways: the
# environment's variables, Windows' own call, and the registry's word on Documents. A
# folder that is no more than a drive is left out: every path on that drive begins with it.
$named = @(
    $env:USERPROFILE, $env:APPDATA, $env:LOCALAPPDATA,
    [Environment]::GetFolderPath('UserProfile'), [Environment]::GetFolderPath('ApplicationData'),
    [Environment]::GetFolderPath('LocalApplicationData'), [Environment]::GetFolderPath('MyDocuments'))
$kept = Get-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders' -Name Personal -ErrorAction SilentlyContinue
if ($kept -and $kept.Personal) { $named += [Environment]::ExpandEnvironmentVariables($kept.Personal) }
$folders = @()
foreach ($one in $named) {
    if (-not $one) { continue }
    $plain = (Get-PlainPath $one).TrimEnd('\')
    if ($plain.Length -gt 2 -and $folders -notcontains $plain) { $folders += $plain }
}

# The sound devices, from the lines in which the library lists them. A name ends where the
# rest of such a line begins: a number in braces, or the word GUID, or the word ID.
$devices = @()
if ($LibraryLog -and (Test-Path -LiteralPath $LibraryLog)) {
    foreach ($line in (Read-Lines $LibraryLog)) {
        if ($line -match 'Got device "(.+?)", (?:"\{|GUID "|ID \d)' -and $devices -notcontains $Matches[1]) { $devices += $Matches[1] }
    }
}
else {
    Write-Output "No sound device was looked for: the sound library's log is not there."
}

$found = 0
$number = 0
foreach ($line in (Read-Lines $Log)) {
    $number++
    $what = @()
    $plain = Get-PlainPath $line
    foreach ($folder in $folders) {
        if ($plain.Contains($folder)) { $what += "a path into a folder of the user's own"; break }
    }
    foreach ($device in $devices) {
        if ($line.Contains($device)) { $what += "a sound device's name"; break }
    }
    if ($what.Count -gt 0) {
        $found++
        Write-Output ("Private: line {0} holds {1}." -f $number, ($what -join " and "))
    }
}

if ($found -gt 0) {
    Write-Output ("Result: {0} {1} something private. The lines are not printed here: read the log itself." -f $found, $(if ($found -eq 1) { "line holds" } else { "lines hold" }))
    exit 1
}
Write-Output ("Result: nothing private. Looked for {0} folders of the user's own and {1} sound devices." -f $folders.Count, $devices.Count)
exit 0

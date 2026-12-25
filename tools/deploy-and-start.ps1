<#
.SYNOPSIS
Puts the build into the game, makes the one check start, and keeps what both said in one
folder.

.DESCRIPTION
The check after a change of the mod's code (round 169): tools\deploy.ps1, then
tools\smoke-start.ps1 -Options -Console. What each of them said goes into a file of the
folder named with -Out, and the log of the start lies beside it, where the start left one.
Before anything else, what an older run of this script left in that folder is taken away, by
the names of the files it writes. A file of any other name stays.

Where a check of the start did not pass or did not begin, each of the two gets a start of its
own afterwards, so that the folder shows which of them fails by itself. That is a diagnosis
and never a second try: the result stays "not passed" whatever those two starts bring. Where
the start failed for something else, as a warning in the log or a game that did not close,
no further start is made: it could say nothing of that.

While the game runs, nothing is put into it and no start is made: the deploy refuses then.

Exit code 0: the deploy went through and the one start passed. 1 otherwise.

.PARAMETER Out
The folder for what was said and for the logs. A name that is not a whole path counts from
the folder you stand in; the result names the folder whole. It has to lie outside the
repository: a log is never committed.

.PARAMETER GameDir
The game's folder. Found through Steam when left out.

.EXAMPLE
tools\deploy-and-start.ps1 -Out $env:TEMP\bannerlord-access-check
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Mandatory = $true)][string]$Out,
    [string]$GameDir
)

$ErrorActionPreference = "Stop"
$repository = [System.IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot)).TrimEnd('\')
# From where the caller stands, as PowerShell reads a name. .NET alone would count from the
# folder that the process began in.
$folder = [System.IO.Path]::GetFullPath($PSCmdlet.GetUnresolvedProviderPathFromPSPath($Out)).TrimEnd('\')
if (($folder + '\').StartsWith($repository + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw "Name a folder outside the repository with -Out: a log is never committed."
}
New-Item -ItemType Directory -Force -Path $folder | Out-Null

# Every file that this script can write there: what a step said, what went to its error stream,
# and the log of a start. An older run's would lie beside this run's and be read as one of them.
$written = foreach ($step in "deploy", "start", "start-Options", "start-Console") {
    "$step.txt"
    "$step.errors.txt"
    if ($step -ne "deploy") { "$step.log" }
}
foreach ($name in $written) {
    $older = Join-Path $folder $name
    if (-not (Test-Path -LiteralPath $older -PathType Leaf)) { continue }
    try { Remove-Item -LiteralPath $older -ErrorAction Stop }
    catch { throw "$name, which an older run left in $folder, could not be taken away: $($_.Exception.Message) Nothing was put into the game. Name another folder with -Out." }
}
$where = "The files are in $folder"

# Runs one of the two scripts in a PowerShell of its own, as a person does, and keeps what
# it said: in a file by the step's name, and what went to its error stream in a second
# file beside it. The files are written by Windows and not through this script: a line on
# the error stream of a program that PowerShell itself redirects ends a script that stops
# at errors, as this one does. Gives back the script's exit code.
function Invoke-Step([string]$Name, [string]$Script, [string[]]$Arguments) {
    $said = Join-Path $folder ($Name + ".txt")
    $errors = Join-Path $folder ($Name + ".errors.txt")
    $line = @(@("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", (Join-Path $PSScriptRoot $Script)) + $Arguments | ForEach-Object {
            # An argument with a space goes in quotes, and a backslash at its end is doubled: alone it would take the quote for itself.
            if ($_ -match '\s') { '"' + ($_ -replace '(\\+)$', '$1$1') + '"' } else { $_ }
        })
    # Only the script itself is waited for. With -Wait, Start-Process waits for every program
    # that the script started as well, and a build leaves the compiler's server behind, which
    # stays for ten minutes where nothing asks it again. The handle is taken at once: without
    # it the exit code of a process that has ended cannot be read.
    $process = Start-Process -FilePath "powershell.exe" -ArgumentList $line -NoNewWindow -PassThru -RedirectStandardOutput $said -RedirectStandardError $errors
    $null = $process.Handle
    $process.WaitForExit()
    $hadErrors = (Get-Item -LiteralPath $errors).Length -gt 0
    if (-not $hadErrors) {
        # A program that the script left behind can still hold the empty file. Then it stays, and what Windows said of it is written here.
        try { Remove-Item -LiteralPath $errors -ErrorAction Stop }
        catch { Write-Host ("{0}.errors.txt is empty and could not be taken away: {1}" -f $Name, $_.Exception.Message) }
    }
    Write-Host ("{0}: exit {1}; what it said is in {0}.txt{2}." -f $Name, $process.ExitCode, $(if ($hadErrors) { ", and its errors in $Name.errors.txt" } else { "" }))
    return $process.ExitCode
}

# An array in every case: an "if" that gives back nothing leaves no empty array behind, and
# the missing value would be handed on as an argument.
$game = @(if ($GameDir) { "-GameDir"; $GameDir })
if ((Invoke-Step "deploy" "deploy.ps1" $game) -ne 0) {
    Write-Host "Result: the build was NOT put into the game, and no start was made. $where"
    exit 1
}

$start = Invoke-Step "start" "smoke-start.ps1" (@("-Options", "-Console", "-CopyLogTo", (Join-Path $folder "start.log")) + $game)
if ($start -eq 0) {
    Write-Host "Result: the build is in the game, and the check start passed. $where"
    exit 0
}

# With 2 the start says that a check of it did not pass or did not begin (tools\smoke-start.ps1).
if ($start -eq 2) {
    Write-Host "A check of the start did not pass. Each check now gets a start of its own, to show which one fails by itself. The result stays as it is."
    foreach ($check in @("Options", "Console")) {
        Invoke-Step ("start-" + $check) "smoke-start.ps1" (@(("-" + $check), "-CopyLogTo", (Join-Path $folder ("start-" + $check + ".log"))) + $game) | Out-Null
    }
}
else {
    Write-Host "The start failed for something else than its two checks. What it said names the cause, and no further start is made."
}
Write-Host "Result: the check start did NOT pass. $where"
exit 1

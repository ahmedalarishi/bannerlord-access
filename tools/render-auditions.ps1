<#
.SYNOPSIS
    Writes the sound auditions: the cue scenes as sound files with spoken labels.

.DESCRIPTION
    The mod's cue sounds can be judged by ear without starting the game. This script
    renders the audition scenes (tests\BannerlordAccess.Tests\Audio\Auditions.cs) through
    the real sound library into sound files:

        <Into>\binaural\     for headphones, with the sound library's own ear data
        <Into>\head model\   for headphones, with the mod's own head model
        <Into>\stereo\       the same scenes as plain left and right
        <Into>\compare\      one scene played two ways in one file, not saying which is which
        <Into>\index.txt     what each file holds and what to judge in it

    Each file says in words what comes next ("Ahead.", "Behind.") and then plays it. The
    words come from a voice Windows brings; the cue sounds are made by the mod's own code.

    A scene is written only when it is fit to be heard: in every rendering it sounds, and it
    stays below full scale. One that is not is refused by its name, and the script fails.
    The tests of what the scenes play, and of the mod's codes as they leave the library,
    run beside the writing.

.PARAMETER Into
    The folder to write into. Default: dist\sound-auditions in the repository (dist is
    not committed).

.EXAMPLE
    tools\render-auditions.ps1
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Into
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
if (-not $Into) {
    $Into = Join-Path $root 'dist\sound-auditions'
}

New-Item -ItemType Directory -Force -Path $Into | Out-Null
$Into = (Resolve-Path -LiteralPath $Into).Path

# The test that writes the files looks for this variable; without it, it writes nothing.
$env:BANNERLORDACCESS_AUDITIONS = $Into
try {
    $project = Join-Path $root 'tests\BannerlordAccess.Tests\BannerlordAccess.Tests.csproj'
    dotnet test $project --nologo -v q --filter 'FullyQualifiedName~AuditionFilesTests|FullyQualifiedName~AuditionTests|FullyQualifiedName~RenderedCodesTests'
    if ($LASTEXITCODE -ne 0) {
        throw 'The audition scenes did not pass their tests. No file from this run is to be trusted.'
    }
}
finally {
    Remove-Item Env:\BANNERLORDACCESS_AUDITIONS -ErrorAction SilentlyContinue
}

$files = Get-ChildItem -LiteralPath $Into -Recurse -File | Sort-Object FullName
Write-Host ''
Write-Host "Written into $Into :"
foreach ($file in $files) {
    $relative = $file.FullName.Substring($Into.Length + 1)
    Write-Host ('  {0}  ({1:N0} KB)' -f $relative, ($file.Length / 1KB))
}

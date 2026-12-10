<#
.SYNOPSIS
Starts Bannerlord with the accessibility mod enabled, bypassing the launcher UI entirely.
The argument format (/singleplayer + _MODULES_*Id*..*_MODULES_) is exactly what the official
launcher passes to Bannerlord.exe (verified from the decompiled launcher, v1.4.7; re-verified on v1.4.8 in round 80).
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    # The game's folder. Left out, Steam's own records say where the game is.
    [string]$GameDir,
    # Continues the latest save once the main menu is reached, by the game's own word
    # for it, the way the menu's "Continue Campaign" does (round 131, the unattended tour).
    [switch]$ContinueGame
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "Find-Bannerlord.ps1")
$GameDir = Resolve-BannerlordFolder $GameDir
$exe = Join-Path $GameDir "bin\Win64_Shipping_Client\Bannerlord.exe"

# Load order: Harmony FIRST (the BUTR convention its module enforces with a
# load-order warning: it must load before anything it may patch), then the
# official modules, then us.
$modules = @(
    "Bannerlord.Harmony",
    "Native", "SandBoxCore", "CustomBattle", "SandBox", "StoryMode", "BirthAndDeath",
    "BannerlordAccess"
)

if (-not (Test-Path (Join-Path $GameDir "Modules\BannerlordAccess\SubModule.xml"))) {
    throw "BannerlordAccess is not deployed. Run tools\deploy.ps1 first."
}

# Workshop modules are discovered by the LAUNCHER via SteamUGC (IPlatformModuleExtension);
# a direct Bannerlord.exe launch only scans <game>\Modules. So mirror Harmony from the
# Workshop folder into Modules\ (identical to a manual install) and keep it in sync.
function Get-ModuleVersion($manifestPath) {
    try { ([xml](Get-Content $manifestPath)).Module.Version.value } catch { $null }
}

$harmonyDest = Join-Path $GameDir "Modules\Bannerlord.Harmony"
$workshopRoot = Join-Path (Split-Path (Split-Path $GameDir -Parent) -Parent) "workshop\content\261550"
$workshopHarmony = $null
if (Test-Path $workshopRoot) {
    $workshopHarmony = Get-ChildItem $workshopRoot -Directory | Where-Object {
        $manifest = Join-Path $_.FullName "SubModule.xml"
        (Test-Path $manifest) -and (Select-String -Path $manifest -Pattern 'Id\s+value\s*=\s*"Bannerlord\.Harmony"' -Quiet)
    } | Select-Object -First 1
}

function ConvertTo-ComparableVersion($text) {
    # "v2.4.2.227" -> [version]2.4.2.227; anything unparsable compares as 0.0.
    try { [version](($text -replace '^[vV]', '') -replace '[^0-9.].*$', '') } catch { [version]"0.0" }
}

if ($workshopHarmony) {
    $sourceVersion = Get-ModuleVersion (Join-Path $workshopHarmony.FullName "SubModule.xml")
    $destManifest = Join-Path $harmonyDest "SubModule.xml"
    $destVersion = if (Test-Path $destManifest) { Get-ModuleVersion $destManifest } else { $null }
    # Only a NEWER Workshop copy replaces the installed one: the same rule the setup
    # program applies, so a bundled newer Harmony is never downgraded here.
    if (-not $destVersion -or ((ConvertTo-ComparableVersion $sourceVersion) -gt (ConvertTo-ComparableVersion $destVersion))) {
        if (Test-Path $harmonyDest) { Remove-Item $harmonyDest -Recurse -Force }
        Copy-Item $workshopHarmony.FullName $harmonyDest -Recurse -Force
        Write-Host "Synced Bannerlord.Harmony $sourceVersion from the Workshop into Modules\."
    }
}

if (-not (Test-Path (Join-Path $harmonyDest "SubModule.xml"))) {
    Write-Warning "Bannerlord.Harmony was not found in Modules\ and could not be synced from the Workshop."
    Write-Warning "Subscribe to 'Harmony Updated' (Workshop id 3740878109), let Steam download it, then rerun."
    Write-Warning "Launching anyway - the game will report the missing dependency if it is truly absent."
}

$moduleArg = "_MODULES_*" + ($modules -join "*") + "*_MODULES_"
$arguments = @("/singleplayer")
if ($ContinueGame) { $arguments += "/continuegame" }
$arguments += $moduleArg
Write-Host "Starting Bannerlord with: $($arguments -join ' ')"
Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -ArgumentList $arguments

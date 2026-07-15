<#
.SYNOPSIS
Starts Bannerlord with the accessibility mod enabled, bypassing the launcher UI entirely.
The argument format (/singleplayer + _MODULES_*Id*..*_MODULES_) is exactly what the official
launcher passes to Bannerlord.exe (verified from the decompiled launcher, v1.4.7).
#>
param(
    [string]$GameDir = "E:\Games\steamapps\common\Mount & Blade II Bannerlord"
)

$ErrorActionPreference = "Stop"
$exe = Join-Path $GameDir "bin\Win64_Shipping_Client\Bannerlord.exe"
if (-not (Test-Path $exe)) { throw "Bannerlord.exe not found at '$exe'. Pass -GameDir." }

# Load order: official modules, then Harmony, then us (we depend on both).
$modules = @(
    "Native", "SandBoxCore", "CustomBattle", "SandBox", "StoryMode", "BirthAndDeath",
    "Bannerlord.Harmony", "BannerlordAccess"
)

if (-not (Test-Path (Join-Path $GameDir "Modules\BannerlordAccess\SubModule.xml"))) {
    throw "BannerlordAccess is not deployed. Run tools\deploy.ps1 first."
}

# Harmony can live in Modules\ (manual install) or in the Steam Workshop content folder.
$harmonyInModules = Test-Path (Join-Path $GameDir "Modules\Bannerlord.Harmony\SubModule.xml")
$workshopRoot = Join-Path (Split-Path (Split-Path $GameDir -Parent) -Parent) "workshop\content\261550"
$harmonyInWorkshop = $false
if (Test-Path $workshopRoot) {
    $harmonyInWorkshop = @(Get-ChildItem $workshopRoot -Directory | Where-Object {
        $manifest = Join-Path $_.FullName "SubModule.xml"
        (Test-Path $manifest) -and (Select-String -Path $manifest -Pattern 'Id\s+value\s*=\s*"Bannerlord\.Harmony"' -Quiet)
    }).Count -gt 0
}
if (-not ($harmonyInModules -or $harmonyInWorkshop)) {
    Write-Warning "Bannerlord.Harmony was not found in Modules\ or the Steam Workshop folder."
    Write-Warning "Subscribe to 'Harmony Updated' on the Workshop, let Steam download it, then rerun."
    Write-Warning "Launching anyway - the game will report the missing dependency if it is truly absent."
}

$moduleArg = "_MODULES_*" + ($modules -join "*") + "*_MODULES_"
Write-Host "Starting Bannerlord with: $moduleArg"
Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -ArgumentList "/singleplayer", $moduleArg

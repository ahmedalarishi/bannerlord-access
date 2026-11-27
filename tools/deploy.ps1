<#
.SYNOPSIS
Builds the mod and copies it into the Bannerlord install.
This script is the ONLY thing that ever writes into the Steam install —
the game folder is a deploy target, never a source of truth.
#>
param(
    [string]$Configuration = "Release",
    # The game's folder. Left out, Steam's own records say where the game is.
    [string]$GameDir
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot "Find-Bannerlord.ps1")
$GameDir = Resolve-BannerlordFolder $GameDir

Write-Host "Building ($Configuration)..."
dotnet build (Join-Path $repoRoot "BannerlordAccess.sln") -c $Configuration --nologo -v minimal
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$moduleDir = Join-Path $GameDir "Modules\BannerlordAccess"
$binDir = Join-Path $moduleDir "bin\Win64_Shipping_Client"
New-Item -ItemType Directory -Force $binDir | Out-Null

Copy-Item (Join-Path $repoRoot "_Module\SubModule.xml") $moduleDir -Force
$buildOut = Join-Path $repoRoot "src\BannerlordAccess\bin\$Configuration"
Copy-Item (Join-Path $buildOut "BannerlordAccess.dll") $binDir -Force
if (Test-Path (Join-Path $buildOut "BannerlordAccess.pdb")) {
    Copy-Item (Join-Path $buildOut "BannerlordAccess.pdb") $binDir -Force
}
Copy-Item (Join-Path $repoRoot "libs\tolk\x64\*.dll") $binDir -Force
# The sound library (OpenAL Soft, LGPL) under the mod's own file name, with its license texts.
Copy-Item (Join-Path $repoRoot "libs\openal\x64\*.dll") $binDir -Force
$licenseDir = Join-Path $moduleDir "Licenses\OpenAL Soft"
New-Item -ItemType Directory -Force $licenseDir | Out-Null
Copy-Item (Join-Path $repoRoot "libs\openal\*.txt"), (Join-Path $repoRoot "libs\openal\README.md") $licenseDir -Force
# The speech libraries' license texts, and the list of everything made by others.
$tolkLicenseDir = Join-Path $moduleDir "Licenses\Tolk"
New-Item -ItemType Directory -Force $tolkLicenseDir | Out-Null
Copy-Item (Join-Path $repoRoot "libs\tolk\*.txt") $tolkLicenseDir -Force
Copy-Item (Join-Path $repoRoot "THIRD-PARTY-NOTICES.md") (Join-Path $moduleDir "Licenses") -Force

Write-Host "Deployed to $moduleDir"
Get-ChildItem $binDir | ForEach-Object { Write-Host ("  {0}  ({1} KB)" -f $_.Name, [int]($_.Length / 1KB)) }

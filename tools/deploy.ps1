<#
.SYNOPSIS
Builds the mod and copies it into the Bannerlord install.
This script is the ONLY thing that ever writes into the Steam install —
the game folder is a deploy target, never a source of truth.
#>
param(
    [string]$Configuration = "Release",
    [string]$GameDir = "E:\Games\steamapps\common\Mount & Blade II Bannerlord"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path $PSScriptRoot -Parent

if (-not (Test-Path (Join-Path $GameDir "bin\Win64_Shipping_Client\Bannerlord.exe"))) {
    throw "Bannerlord not found at '$GameDir'. Pass -GameDir."
}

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

Write-Host "Deployed to $moduleDir"
Get-ChildItem $binDir | ForEach-Object { Write-Host ("  {0}  ({1} KB)" -f $_.Name, [int]($_.Length / 1KB)) }

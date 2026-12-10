<#
.SYNOPSIS
Builds the mod and copies it into the Bannerlord install.
The game's folder is a deploy target, never a source of truth. Only two scripts write
into it: this one puts the mod there, and run-bannerlord.ps1 keeps the game's copy of
Harmony current.
#>
[CmdletBinding(PositionalBinding = $false)]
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
# The mod's language files (round 129): the game finds every language_data.xml under the
# module's ModuleData\Languages by itself.
Copy-Item (Join-Path $repoRoot "_Module\ModuleData") $moduleDir -Recurse -Force
$buildOut = Join-Path $repoRoot "src\BannerlordAccess\bin\$Configuration"
Copy-Item (Join-Path $buildOut "BannerlordAccess.dll") $binDir -Force
if (Test-Path (Join-Path $buildOut "BannerlordAccess.pdb")) {
    Copy-Item (Join-Path $buildOut "BannerlordAccess.pdb") $binDir -Force
}
Copy-Item (Join-Path $repoRoot "libs\tolk\x64\*.dll") $binDir -Force
# A library the mod no longer carries (round 104: the old System Access client, a build
# without a license text). The copy an earlier deploy left is removed. A file of the same
# name that someone put there themselves, such as the makers' newer build, is not the
# same bytes and stays.
$retired = @{ 'SAAPI64.dll' = '5E7256DE486FA91F5FD7D3D3650E7F6E60B75B6A60B09525AD8CAC0D4BCE29AB' }
foreach ($name in $retired.Keys) {
    $old = Join-Path $binDir $name
    if ((Test-Path -LiteralPath $old) -and (Get-FileHash -LiteralPath $old -Algorithm SHA256).Hash -eq $retired[$name]) {
        Remove-Item -LiteralPath $old -Force
        Write-Host "Removed $name (no longer carried)."
    }
}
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
# The mod's own license (MIT): its text stays with every copy.
Copy-Item (Join-Path $repoRoot "LICENSE") (Join-Path $moduleDir "Licenses\LICENSE.txt") -Force

Write-Host "Deployed to $moduleDir"
Get-ChildItem $binDir | ForEach-Object { Write-Host ("  {0}  ({1} KB)" -f $_.Name, [int]($_.Length / 1KB)) }

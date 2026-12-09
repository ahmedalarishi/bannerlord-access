<#
.SYNOPSIS
Builds the two files of a release into dist\:

  BannerlordAccess.Setup.exe         the setup program, one file, the same name in every
                                     release, so one address always fetches the newest:
                                     .../releases/latest/download/BannerlordAccess.Setup.exe
  BannerlordAccess-v<version>.zip    the mod's package: Modules\BannerlordAccess, and
                                     Modules\Bannerlord.Harmony when it can be fetched from
                                     BUTR's public GitHub release (MIT).

The setup program downloads the package itself when a player presses Install, so the
package holds no setup program (round 95). Unpacked beside the setup program, the package
also serves an offline install.

.PARAMETER SkipHarmony
Leaves Harmony out of the package (no download during packaging). The setup program then
mirrors Harmony from the Steam Workshop, or keeps the copy already installed.
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Configuration = "Release",
    [string]$HarmonyReleaseUrl = "https://github.com/BUTR/Bannerlord.Harmony/releases/latest/download/Bannerlord.Harmony.7z",
    [switch]$SkipHarmony
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path $PSScriptRoot -Parent

Write-Host "Building ($Configuration)..."
dotnet build (Join-Path $repoRoot "BannerlordAccess.sln") -c $Configuration --nologo -v minimal
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$manifest = Join-Path $repoRoot "_Module\SubModule.xml"
$version = ([xml](Get-Content $manifest)).Module.Version.value
$distRoot = Join-Path $repoRoot "dist"
$stage = Join-Path $distRoot "BannerlordAccess-$version"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null

# The mod.
$modDir = Join-Path $stage "Modules\BannerlordAccess"
$modBin = Join-Path $modDir "bin\Win64_Shipping_Client"
New-Item -ItemType Directory -Force $modBin | Out-Null
Copy-Item $manifest $modDir -Force
# The mod's language files (round 129): the game finds every language_data.xml under the
# module's ModuleData\Languages by itself.
Copy-Item (Join-Path $repoRoot "_Module\ModuleData") $modDir -Recurse -Force
$buildOut = Join-Path $repoRoot "src\BannerlordAccess\bin\$Configuration"
Copy-Item (Join-Path $buildOut "BannerlordAccess.dll") $modBin -Force
if (Test-Path (Join-Path $buildOut "BannerlordAccess.pdb")) { Copy-Item (Join-Path $buildOut "BannerlordAccess.pdb") $modBin -Force }
Copy-Item (Join-Path $repoRoot "libs\tolk\x64\*.dll") $modBin -Force
# The sound library (OpenAL Soft, LGPL) under the mod's own file name, with its license texts.
Copy-Item (Join-Path $repoRoot "libs\openal\x64\*.dll") $modBin -Force
$licenseDir = Join-Path $modDir "Licenses\OpenAL Soft"
New-Item -ItemType Directory -Force $licenseDir | Out-Null
Copy-Item (Join-Path $repoRoot "libs\openal\*.txt"), (Join-Path $repoRoot "libs\openal\README.md") $licenseDir -Force
# The speech libraries' license texts, and the list of everything made by others.
$tolkLicenseDir = Join-Path $modDir "Licenses\Tolk"
New-Item -ItemType Directory -Force $tolkLicenseDir | Out-Null
Copy-Item (Join-Path $repoRoot "libs\tolk\*.txt") $tolkLicenseDir -Force
Copy-Item (Join-Path $repoRoot "THIRD-PARTY-NOTICES.md") (Join-Path $modDir "Licenses") -Force
# The mod's own license (MIT): its text stays with every copy.
Copy-Item (Join-Path $repoRoot "LICENSE") (Join-Path $modDir "Licenses\LICENSE.txt") -Force

# The setup program: one file, beside the package, never inside it.
$setupName = "BannerlordAccess.Setup.exe"
$setupExe = Join-Path $distRoot $setupName
Copy-Item (Join-Path $repoRoot "src\BannerlordAccess.Setup\bin\$Configuration\$setupName") $setupExe -Force

# Harmony from BUTR's public release (MIT), when 7-Zip is available to unpack it.
if ($SkipHarmony) {
    Write-Host "Harmony left out of the package (-SkipHarmony)."
} else {
    $sevenZip = "C:\Program Files\7-Zip\7z.exe"
    $harmonyDir = Join-Path $stage "Modules\Bannerlord.Harmony"
    try {
        $archive = Join-Path $distRoot "Bannerlord.Harmony.7z"
        Write-Host "Fetching Harmony from $HarmonyReleaseUrl"
        Invoke-WebRequest -Uri $HarmonyReleaseUrl -OutFile $archive -UseBasicParsing
        if (-not (Test-Path $sevenZip)) { throw "7-Zip is not installed at $sevenZip; Harmony is not bundled." }
        $unpack = Join-Path $distRoot "harmony-unpacked"
        if (Test-Path $unpack) { Remove-Item $unpack -Recurse -Force }
        & $sevenZip x $archive "-o$unpack" -y | Out-Null
        $harmonyManifest = Get-ChildItem $unpack -Recurse -Filter SubModule.xml | Where-Object {
            (Select-String -Path $_.FullName -Pattern 'Id\s+value\s*=\s*"Bannerlord\.Harmony"' -Quiet)
        } | Select-Object -First 1
        if (-not $harmonyManifest) { throw "The Harmony archive has no Bannerlord.Harmony module." }
        Copy-Item $harmonyManifest.Directory.FullName $harmonyDir -Recurse -Force
        $harmonyVersion = ([xml](Get-Content $harmonyManifest.FullName)).Module.Version.value
        Write-Host "Bundled Harmony $harmonyVersion."
    } catch {
        Write-Warning "Harmony was not bundled: $($_.Exception.Message) The setup program will mirror it from the Steam Workshop instead."
    }
}

# A short text for whoever opens the package by hand. Its line ends are written as
# Windows ones on purpose: left alone they would follow this script's own, and a
# package must not depend on how its script happened to be checked out.
$readmeText = @"
Bannerlord Access $version, the mod's package.

The easy way: download BannerlordAccess.Setup.exe from the same page and run it. It is a
window of buttons that a screen reader reads; "Install or repair the mod" fetches this
package by itself and puts it into your Steam copy of Bannerlord.

By hand: copy the folders inside Modules into the Modules folder of the game.

Without an internet connection: unpack this package, put BannerlordAccess.Setup.exe beside
the Modules folder, and run it. It then installs from here.

Keys inside the game are described in PLAYING.md on the project page.
"@
($readmeText -replace "`r?`n", "`r`n") | Set-Content (Join-Path $stage "README.txt") -Encoding UTF8

$zip = Join-Path $distRoot "BannerlordAccess-$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
Write-Host "Packaged:"
Write-Host ("  " + $setupExe + "  (" + (Get-Item $setupExe).Length + " bytes)")
Write-Host ("  " + $zip + "  (" + (Get-Item $zip).Length + " bytes)")
Get-ChildItem $stage -Recurse -File | ForEach-Object { Write-Host ("    " + $_.FullName.Substring($stage.Length + 1)) }

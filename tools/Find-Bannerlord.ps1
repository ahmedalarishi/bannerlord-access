<#
.SYNOPSIS
Finds the Bannerlord install through Steam, for the scripts that put a build into the game
and start it. Dot-source it and call Find-BannerlordFolder.

No folder is written into these scripts (round 98): Steam's own records say where the game
is. Steam's folder comes from the registry, its other libraries from its
steamapps\libraryfolders.vdf, and the game is the library that holds
steamapps\common\Mount & Blade II Bannerlord with the game's program in it. The setup
program finds the game the same way (src\BannerlordAccess.Setup\SteamClient.cs).
#>

function Find-BannerlordFolder {
    $steam = $null
    foreach ($key in @("HKCU:\Software\Valve\Steam", "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam", "HKLM:\SOFTWARE\Valve\Steam")) {
        $values = Get-ItemProperty -Path $key -ErrorAction SilentlyContinue
        if ($values) {
            if ($values.SteamPath) { $steam = $values.SteamPath }
            elseif ($values.InstallPath) { $steam = $values.InstallPath }
        }
        if ($steam) { break }
    }
    if (-not $steam) { return $null }

    $libraries = @($steam -replace '/', '\')
    # A plain file check, as in Test-BannerlordFolder: Steam's own drive may not be there.
    $list = $libraries[0].TrimEnd('\') + "\steamapps\libraryfolders.vdf"
    if ([System.IO.File]::Exists($list)) {
        # One line per library: "path" and the folder, its backslashes doubled.
        foreach ($line in Get-Content -LiteralPath $list -Encoding UTF8) {
            if ($line -match '^\s*"path"\s+"(.+)"\s*$') {
                $libraries += ($Matches[1] -replace '\\\\', '\')
            }
        }
    }

    foreach ($library in ($libraries | Select-Object -Unique)) {
        $game = $library.TrimEnd('\') + "\steamapps\common\Mount & Blade II Bannerlord"
        if (Test-BannerlordFolder $game) {
            return $game
        }
    }
    return $null
}

# True when the folder holds the game's program. Plain file checks: a folder on a drive
# that is not there is simply not the game, with no error of its own.
function Test-BannerlordFolder([string]$Folder) {
    if (-not $Folder) { return $false }
    return [System.IO.File]::Exists($Folder.TrimEnd('\') + "\bin\Win64_Shipping_Client\Bannerlord.exe")
}

# The game's folder: the one that was passed, else the one Steam knows. Stops with a
# sentence that says what to do when neither holds the game.
function Resolve-BannerlordFolder([string]$GameDir) {
    if (-not $GameDir) { $GameDir = Find-BannerlordFolder }
    if (-not $GameDir) {
        throw "Bannerlord was not found through Steam. Pass -GameDir with the game's folder."
    }
    if (-not (Test-BannerlordFolder $GameDir)) {
        throw "Bannerlord is not at '$GameDir'. Pass -GameDir with the game's folder."
    }
    return $GameDir
}

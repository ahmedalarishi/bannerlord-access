<#
.SYNOPSIS
Holds the mod's translations to the game's own text engine (round 129, docs/TRANSLATION.md).

The tests hold the language files to their rules and run the mod's translator over a fake
engine. What a translation becomes in the game, only the game's engine says. This script
builds the mod, loads the game's two text libraries and the mod's library, reads the game's
languages and the module's language files the way the game does at its start, and says
every text of the mod's through the mod's own translator and its adapter to the engine.

Each text is said twice in each language the module declares: with every value a number of
its own, then with every value a text of its own that holds a brace, which the engine would
cut short if it ever saw one. A finding is:
- what the translator found: the engine failed, or gave an empty line or its error text;
- a value that is not in the line;
- where a language has no translation of a text, a line that is not the mod's English;
- a translated id that no text of the mod's has.
In English the translator never asks the engine. There the engine's own reading of each
text's English is held to the mod's, so that a language without the text says the same.

It prints the findings and their count, every line with -Lines, and ends with exit code 1
when there is a finding. Folders of the computer are printed by short names. It writes
nothing into the game's folder and changes nothing there.
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Configuration = "Debug",
    # The game's folder. Left out, Steam's own records say where the game is.
    [string]$GameDir,
    # The module folder whose ModuleData\Languages holds the translations. Left out, the
    # repository's own: a translator can point it at a copy of their own.
    [string]$ModuleDir,
    # Print every line said, not only the findings.
    [switch]$Lines
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot "Find-Bannerlord.ps1")
$GameDir = Resolve-BannerlordFolder $GameDir
if (-not $ModuleDir) { $ModuleDir = Join-Path $repoRoot "_Module" }
$languagesDir = Join-Path $ModuleDir "ModuleData\Languages"
if (-not (Test-Path $languagesDir)) { throw "The module folder holds no ModuleData\Languages." }

# A line as it may be printed: the game's folder, the repository and the user's own folder
# by short names, the most particular first.
function Hide-Folders([string]$line) {
    foreach ($folder in @(@($GameDir, "<game>"), @($repoRoot, "<repository>"), @($env:USERPROFILE, "%USERPROFILE%"))) {
        if ($folder[0]) { $line = [regex]::Replace($line, [regex]::Escape($folder[0]), $folder[1], "IgnoreCase") }
    }
    return $line
}

# PowerShell wraps an exception that a method or a property throws: the one that was thrown
# lies inside.
function Find-Thrown($exception, [type]$type) {
    while ($exception) {
        if ($type.IsInstanceOfType($exception)) { return $exception }
        $exception = $exception.InnerException
    }
    return $null
}

Write-Host "Building the mod ($Configuration)..."
$build = & dotnet build (Join-Path $repoRoot "src\BannerlordAccess\BannerlordAccess.csproj") -c $Configuration --nologo -v quiet 2>&1
if ($LASTEXITCODE -ne 0) {
    $build | ForEach-Object { Write-Host (Hide-Folders ([string]$_)) }
    throw "The build failed."
}

# The game's two text libraries, read only. The mod's library asks for them by name; the
# build does not copy the game's libraries beside it, so they are handed over from here.
# Every other library of the game stays unloaded: a type of the mod's that needs one cannot
# be loaded, and it holds no text of the mod's.
$gameBin = Join-Path $GameDir "bin\Win64_Shipping_Client"
$library = [Reflection.Assembly]::LoadFrom((Join-Path $gameBin "TaleWorlds.Library.dll"))
$localization = [Reflection.Assembly]::LoadFrom((Join-Path $gameBin "TaleWorlds.Localization.dll"))
$handOver = @{ "TaleWorlds.Library" = $library; "TaleWorlds.Localization" = $localization }
[AppDomain]::CurrentDomain.add_AssemblyResolve([ResolveEventHandler]{
    param($sender, $request)
    $name = (New-Object Reflection.AssemblyName $request.Name).Name
    return $handOver[$name]
}.GetNewClosure())

$mod = [Reflection.Assembly]::LoadFrom((Join-Path $repoRoot "src\BannerlordAccess\bin\$Configuration\BannerlordAccess.dll"))
$modTextType = $mod.GetType("BannerlordAccess.Services.ModText", $true)
try {
    $types = $mod.GetTypes()
}
catch {
    # The types that need another of the game's libraries are left out; none holds a text.
    $partial = Find-Thrown $_.Exception ([Reflection.ReflectionTypeLoadException])
    if (-not $partial) { throw }
    $types = $partial.Types | Where-Object { $_ }
}

$texts = New-Object System.Collections.Generic.List[object]
$statics = [Reflection.BindingFlags]"Static, Public, NonPublic, DeclaredOnly"
foreach ($type in $types) {
    foreach ($field in $type.GetFields($statics)) {
        $holdsText = $false
        try {
            $holdsText = $field.FieldType -eq $modTextType
        }
        catch {
            # A field of one of the game's types cannot name its type here. It is no text.
            if (-not (Find-Thrown $_.Exception ([IO.FileNotFoundException]))) { throw }
        }
        if ($holdsText) { $texts.Add($field.GetValue($null)) }
    }
}
if ($texts.Count -eq 0) { throw "The mod's library holds no text of the mod's own: nothing to check." }
$ids = @{}
foreach ($text in $texts) { $ids[$text.Id] = $true }

$engine = New-Object BannerlordAccess.Abstractions.Adapters.GameTextLanguage
$translator = [BannerlordAccess.Services.Translator]::new($engine, $null)
$textManager = [TaleWorlds.Localization.MBTextManager]
[TaleWorlds.Localization.LocalizedTextManager]::LoadLocalizationXmls([string[]]@((Join-Path $GameDir "Modules\Native"), $ModuleDir))

# The languages the module declares, and the ids each one translates, from its own files.
$translated = @{}
foreach ($declaration in Get-ChildItem $languagesDir -Recurse -Filter "language_data.xml") {
    [xml]$xml = Get-Content $declaration.FullName -Raw -Encoding UTF8
    $id = $xml.LanguageData.id
    if (-not $translated.ContainsKey($id)) { $translated[$id] = @{} }
    foreach ($file in @($xml.LanguageData.LanguageFile)) {
        [xml]$strings = Get-Content (Join-Path $languagesDir $file.xml_path) -Raw -Encoding UTF8
        foreach ($entry in @($strings.base.strings.string)) { $translated[$id][$entry.id] = $true }
    }
}

$findings = New-Object System.Collections.Generic.List[string]
function Add-Finding([string]$where, [string]$what) {
    $line = Hide-Folders "${where}: $what"
    $findings.Add($line)
    Write-Host "  FINDING $line"
}

function Get-Names($text) {
    return @([regex]::Matches($text.English, "\{([A-Z][A-Z0-9_]*)\}") | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
}

# A value of its own for each name, so that a value that goes missing cannot hide behind
# another: numbers of three digits; texts with a brace for the translator, which keeps them
# from the engine; plain words for the engine itself.
function New-Values([string[]]$names, [string]$kind) {
    $values = New-Object System.Collections.Generic.List[BannerlordAccess.Services.TextValue]
    for ($i = 0; $i -lt $names.Count; $i++) {
        if ($kind -eq "number") { $value = [int](100 + 37 * $i) }
        elseif ($kind -eq "brace") { $value = "V" + $i + "{W" }
        else { $value = "Value" + $i }
        $values.Add([BannerlordAccess.Services.TextValue]::Of($names[$i], $value))
    }
    return ,$values
}

function New-EnginePairs($values) {
    $pairs = New-Object "System.Collections.Generic.List[System.Collections.Generic.KeyValuePair[string,object]]"
    foreach ($value in $values) {
        if ($null -ne $value.Number) { $given = [object][int]$value.Number } else { $given = [object]$value.Text }
        $pairs.Add((New-Object "System.Collections.Generic.KeyValuePair[string,object]" -ArgumentList $value.Name, $given))
    }
    return ,$pairs
}

$gameVersion = ([xml](Get-Content (Join-Path $gameBin "Version.xml") -Raw)).Version.Singleplayer.Value
Write-Host ("The game's engine, {0}. {1} texts of the mod's. Languages declared: {2}." -f $gameVersion, $texts.Count, (($translated.Keys | Sort-Object) -join ", "))

# English: the mod's own line, and the engine's reading of the same English beside it.
[void]$textManager::ChangeLanguage("English")
foreach ($text in $texts) {
    $names = Get-Names $text
    foreach ($kind in @("number", "word")) {
        $values = New-Values $names $kind
        $own = $translator.Translate($text, $values)
        foreach ($problem in $own.Problems) { Add-Finding "English $($text.Id)" $problem }
        $read = $engine.Resolve($text.Template, (New-EnginePairs $values))
        if ($read -cne $own.Text) { Add-Finding "English $($text.Id)" "the engine reads the English as `"$read`", the mod says `"$($own.Text)`"." }
        if ($Lines) { Write-Host "  English $($text.Id): $($own.Text)" }
    }
}

foreach ($language in ($translated.Keys | Sort-Object)) {
    foreach ($id in ($translated[$language].Keys | Sort-Object)) {
        if (-not $ids.ContainsKey($id)) { Add-Finding "$language $id" "the language translates an id that no text of the mod's has." }
    }

    [void]$textManager::ChangeLanguage($language)
    if ($textManager::ActiveTextLanguage -ne $language) {
        Add-Finding $language "the game does not take the language: its texts stay in $($textManager::ActiveTextLanguage)."
        continue
    }

    $count = 0
    foreach ($text in $texts) {
        $names = Get-Names $text
        $where = "$language $($text.Id)"
        $isTranslated = $translated[$language].ContainsKey($text.Id)
        if ($isTranslated) { $count++ }
        foreach ($kind in @("number", "brace")) {
            $values = New-Values $names $kind
            $line = $translator.Translate($text, $values)
            foreach ($problem in $line.Problems) { Add-Finding $where $problem }
            if (-not $line.FromTheEngine) { continue }
            foreach ($value in $values) {
                if (-not $line.Text.Contains($value.Written)) { Add-Finding $where "the value {$($value.Name)} ($($value.Written)) is not in the line `"$($line.Text)`"." }
            }
            if (-not $isTranslated) {
                $english = [BannerlordAccess.Services.Translator]::InEnglish.Translate($text, $values).Text
                if ($line.Text -cne $english) { Add-Finding $where "the language has no translation, and the line `"$($line.Text)`" is not the English `"$english`"." }
            }
            if ($Lines) { Write-Host "  ${where}: $($line.Text)" }
        }
    }
    Write-Host ("{0}: {1} of {2} texts translated." -f $language, $count, $texts.Count)
}

Write-Host ("{0} findings." -f $findings.Count)
if ($findings.Count -gt 0) { exit 1 }

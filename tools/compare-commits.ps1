<#
.SYNOPSIS
    Compares the commits of one piece of work with each other, to catch repeats.

.DESCRIPTION
    A round's work goes into several commits, one per concern. This script reads a set
    of commits and reports where they overlap:

      1. Files changed by more than one of the commits.
      2. Runs of identical added lines that appear in more than one place, in the same
         commit or in different ones: the same code or text written twice.

    It reads only what the commits add, and it changes nothing. Run it before a push.

    Lines that would match everywhere are not counted: blank lines, lines with fewer
    than four letters or digits (a brace, "try"), and a C# file's using and namespace
    lines.

.PARAMETER Range
    A git revision range, for example "origin/main..HEAD" or "HEAD~5..HEAD".
    Default: the commits not pushed yet. Those are the ones that the branch does not have
    which the branch here follows, and the remote itself is asked for it.

.PARAMETER Round
    Compare all commits whose message starts with "Round <N>:" instead of a range.

.PARAMETER MinLines
    How many identical counted lines in a row make a repeat (default 4).

.PARAMETER RepositoryPath
    The repository to read. Default: the one this script lives in.

.EXAMPLE
    tools\compare-commits.ps1

.EXAMPLE
    tools\compare-commits.ps1 -Round 96

.EXAMPLE
    tools\compare-commits.ps1 -Range "HEAD~5..HEAD" -MinLines 6
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Range,
    [int]$Round = 0,
    [int]$MinLines = 4,
    [string]$RepositoryPath
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
if (-not $RepositoryPath) {
    $RepositoryPath = Split-Path -Parent $PSScriptRoot
}

if ($MinLines -lt 2) {
    throw "MinLines must be 2 or more."
}

function Invoke-Git {
    param([string[]]$Arguments)
    $output = & git -C $RepositoryPath -c core.quotepath=false @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
    return $output
}

# A line every file of its kind carries says nothing about a repeat.
$boilerplate = '^(using\s+(static\s+)?[\w.]+(\s*=\s*[\w.<>, ]+)?;|namespace\s+[\w.]+;?)$'

function Test-CountedLine {
    param([string]$Text)
    if (($Text -replace '[^\p{L}\p{Nd}]', '').Length -lt 4) { return $false }
    return $Text -notmatch $boilerplate
}

# --- Which commits ---------------------------------------------------------------------
if ($Round -gt 0) {
    $what = "the commits of round $Round"
    $hashes = @(Invoke-Git @('log', '--reverse', '--format=%H', '--extended-regexp', "--grep=^Round ${Round}:"))
}
else {
    $what = "the commits in $Range"
    if (-not $Range) {
        # Asked through for-each-ref, which answers with nothing where a branch has no
        # upstream; "rev-parse @{upstream}" answers on the error stream instead.
        $branch = & git -C $RepositoryPath symbolic-ref -q --short HEAD
        $remote, $followed = $null, $null
        if ($branch) {
            $remote, $followed = (Invoke-Git @('for-each-ref', '--format=%(upstream:remotename) %(upstream:remoteref)', "refs/heads/$branch")) -split ' '
        }
        if (-not $followed) {
            throw "This branch has no upstream to compare against. Pass -Range or -Round."
        }

        # The remote itself says where its branch stands. What this folder remembers of it can
        # be old, or be of another repository that had the same name.
        $answer = @(& git -C $RepositoryPath ls-remote $remote $followed)
        if ($LASTEXITCODE -ne 0) {
            throw "$remote did not say what it has. Pass -Range or -Round."
        }
        $short = $followed -replace '^refs/heads/', ''
        $there = $answer | Where-Object { $_.EndsWith("`t$followed") } | ForEach-Object { $_.Split("`t")[0] }
        if (-not $there) {
            throw "$remote has no branch $short yet. Pass -Range or -Round."
        }

        # A point is git's name for this repository itself.
        $who = if ($remote -eq '.') { $short } else { "$short at $remote" }
        if (-not (Invoke-Git @('rev-list', '--no-walk', '--ignore-missing', $there))) {
            throw "$who has a commit that is not here. Fetch it first, or pass -Range or -Round."
        }
        $Range = "$there..HEAD"
        $what = "the commits that $who does not have"
    }
    $hashes = @(Invoke-Git @('rev-list', '--reverse', $Range))
}

$hashes = @($hashes | Where-Object { $_ })
if ($hashes.Count -eq 0) {
    Write-Output "No commits to compare ($what)."
    return
}

# --- Read what each commit adds --------------------------------------------------------
# A hunk is one run of added lines in one file of one commit, with only its counted
# lines kept (each with its line number in the file).
$commits = New-Object System.Collections.Generic.List[object]
$hunks = New-Object System.Collections.Generic.List[object]
$filesByPath = New-Object 'System.Collections.Generic.Dictionary[string, System.Collections.Generic.List[int]]'

$commitNumber = 0
foreach ($hash in $hashes) {
    $commitNumber++
    $subject = (Invoke-Git @('log', '-1', '--format=%s', $hash)) | Select-Object -First 1
    $commits.Add([pscustomobject]@{ Number = $commitNumber; Hash = $hash.Substring(0, 7); Subject = $subject })

    $file = $null
    $lineNumber = 0
    $current = $null
    $inHeader = $false  # between "diff --git" and the file's first hunk
    $touched = New-Object 'System.Collections.Generic.HashSet[string]'
    foreach ($line in (Invoke-Git @('show', '--format=', '--unified=0', '--no-color', '--no-ext-diff', '-M', $hash))) {
        if ($line.StartsWith('diff --git ')) {
            $file = $null
            $current = $null
            $inHeader = $true
        }
        elseif ($inHeader -and $line.StartsWith('+++ ')) {
            $path = $line.Substring(4).Trim('"')
            if ($path -eq '/dev/null') {
                $file = $null
            }
            else {
                if ($path.StartsWith('b/')) { $path = $path.Substring(2) }
                $file = $path
                [void]$touched.Add($file)
            }
        }
        elseif ($inHeader -and $line.StartsWith('--- ')) {
            # A deleted file has no "+++ b/" path; it still counts as changed by this commit.
            $path = $line.Substring(4).Trim('"')
            if ($path -ne '/dev/null') {
                if ($path.StartsWith('a/')) { $path = $path.Substring(2) }
                [void]$touched.Add($path)
            }
        }
        elseif ($line.StartsWith('@@')) {
            # From here on a line starting with "---" or "+++" is content, not a header.
            $inHeader = $false
            $current = $null
            if ($line -match '^@@ -\d+(?:,\d+)? \+(\d+)') {
                $lineNumber = [int]$Matches[1]
                if ($file) {
                    $current = [pscustomobject]@{
                        Commit = $commitNumber
                        File   = $file
                        Texts  = New-Object System.Collections.Generic.List[string]
                        Lines  = New-Object System.Collections.Generic.List[int]
                        Marked = $null
                    }
                    $hunks.Add($current)
                }
            }
        }
        elseif ($current -and $line.StartsWith('+')) {
            $text = $line.Substring(1).Trim()
            if (Test-CountedLine $text) {
                $current.Texts.Add($text)
                $current.Lines.Add($lineNumber)
            }
            $lineNumber++
        }
    }

    foreach ($path in $touched) {
        if (-not $filesByPath.ContainsKey($path)) {
            $filesByPath[$path] = New-Object System.Collections.Generic.List[int]
        }
        $filesByPath[$path].Add($commitNumber)
    }
}

# --- Find runs that appear in more than one place --------------------------------------
# Every window of MinLines counted lines in a row is looked up; a window found in two
# places marks its lines in both. Two windows of one hunk only count as two places when
# they do not overlap (five identical lines in a row are one place, not two).
$windows = New-Object 'System.Collections.Generic.Dictionary[string, System.Collections.Generic.List[object]]'
for ($h = 0; $h -lt $hunks.Count; $h++) {
    $hunk = $hunks[$h]
    $hunk.Marked = New-Object 'bool[]' $hunk.Texts.Count
    for ($i = 0; $i + $MinLines -le $hunk.Texts.Count; $i++) {
        $key = [string]::Join("`n", $hunk.Texts.GetRange($i, $MinLines))
        if (-not $windows.ContainsKey($key)) {
            $windows[$key] = New-Object System.Collections.Generic.List[object]
        }
        $windows[$key].Add(@($h, $i))
    }
}

foreach ($places in $windows.Values) {
    if ($places.Count -lt 2) { continue }
    $distinct = $false
    for ($a = 0; $a -lt $places.Count -and -not $distinct; $a++) {
        for ($b = $a + 1; $b -lt $places.Count; $b++) {
            if ($places[$a][0] -ne $places[$b][0] -or [Math]::Abs($places[$a][1] - $places[$b][1]) -ge $MinLines) {
                $distinct = $true
                break
            }
        }
    }
    if (-not $distinct) { continue }
    foreach ($place in $places) {
        $marked = $hunks[$place[0]].Marked
        for ($i = $place[1]; $i -lt $place[1] + $MinLines; $i++) { $marked[$i] = $true }
    }
}

# Marked lines next to each other form one run. Each run remembers the windows inside
# it, so a run whose copy elsewhere is longer or shorter can still name that copy.
$runs = New-Object System.Collections.Generic.List[object]
$runsByWindow = New-Object 'System.Collections.Generic.Dictionary[string, System.Collections.Generic.List[int]]'
foreach ($hunk in $hunks) {
    $i = 0
    while ($i -lt $hunk.Texts.Count) {
        if (-not $hunk.Marked[$i]) { $i++; continue }
        $start = $i
        while ($i -lt $hunk.Texts.Count -and $hunk.Marked[$i]) { $i++ }
        $count = $i - $start
        $runIndex = $runs.Count
        $keys = New-Object System.Collections.Generic.List[string]
        for ($w = $start; $w + $MinLines -le $i; $w++) {
            $key = [string]::Join("`n", $hunk.Texts.GetRange($w, $MinLines))
            $keys.Add($key)
            if (-not $runsByWindow.ContainsKey($key)) {
                $runsByWindow[$key] = New-Object System.Collections.Generic.List[int]
            }
            if (-not $runsByWindow[$key].Contains($runIndex)) { $runsByWindow[$key].Add($runIndex) }
        }
        $runs.Add([pscustomobject]@{
                Commit = $hunk.Commit
                File   = $hunk.File
                First  = $hunk.Lines[$start]
                Last   = $hunk.Lines[$i - 1]
                Count  = $count
                Text   = [string]::Join("`n", $hunk.Texts.GetRange($start, $count))
                Keys   = $keys
            })
    }
}

function Format-Place {
    param($Run)
    return "commit $($Run.Commit), $($Run.File), lines $($Run.First) to $($Run.Last)"
}

# Runs with the same text are one repeat, listed once with all its places.
$groups = New-Object 'System.Collections.Generic.Dictionary[string, System.Collections.Generic.List[int]]'
$groupOrder = New-Object System.Collections.Generic.List[string]
for ($r = 0; $r -lt $runs.Count; $r++) {
    $text = $runs[$r].Text
    if (-not $groups.ContainsKey($text)) {
        $groups[$text] = New-Object System.Collections.Generic.List[int]
        $groupOrder.Add($text)
    }
    $groups[$text].Add($r)
}

# --- Report ----------------------------------------------------------------------------
Write-Output "Comparing $($commits.Count) commit$(if ($commits.Count -ne 1) { 's' }) ($what):"
foreach ($commit in $commits) {
    Write-Output "  $($commit.Number). $($commit.Hash) $($commit.Subject)"
}

Write-Output ""
$shared = @($filesByPath.Keys | Where-Object { $filesByPath[$_].Count -gt 1 } | Sort-Object)
if ($shared.Count -eq 0) {
    Write-Output "No file is changed by more than one commit."
}
else {
    Write-Output "Files changed by more than one commit: $($shared.Count)"
    foreach ($path in $shared) {
        Write-Output "  ${path}: commits $($filesByPath[$path] -join ', ')"
    }
}

Write-Output ""
if ($groupOrder.Count -eq 0) {
    Write-Output "No repeated added lines (runs of $MinLines or more)."
}
else {
    Write-Output "Repeated added lines (runs of $MinLines or more): $($groupOrder.Count)"
    $number = 0
    foreach ($text in $groupOrder) {
        $number++
        $members = $groups[$text]
        $first = ($text -split "`n")[0]
        if ($first.Length -gt 100) { $first = $first.Substring(0, 100) + '...' }
        $lineCount = $runs[$members[0]].Count
        if ($members.Count -gt 1) {
            Write-Output "  Repeat ${number}: $lineCount lines, in $($members.Count) places"
            foreach ($member in $members) {
                Write-Output "    $(Format-Place $runs[$member])"
            }
        }
        else {
            # Its copy elsewhere has different edges: name the runs that share its lines.
            $run = $runs[$members[0]]
            Write-Output "  Repeat ${number}: $lineCount lines"
            Write-Output "    $(Format-Place $run)"
            $partners = New-Object System.Collections.Generic.List[int]
            foreach ($key in $run.Keys) {
                foreach ($other in $runsByWindow[$key]) {
                    if ($other -ne $members[0] -and -not $partners.Contains($other)) { $partners.Add($other) }
                }
            }
            foreach ($partner in $partners) {
                Write-Output "    shares lines with: $(Format-Place $runs[$partner])"
            }
        }
        Write-Output "    starts: $first"
    }
}

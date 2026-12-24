<#
.SYNOPSIS
Builds the privacy tool and runs it to its end, for the scripts that start it. Dot-source it
and call Invoke-PrivacyTool; the tool's own exit code then stands in $LASTEXITCODE.

A scan once ended after a second with the exit code 0 and without a word, and its program ran
on unheard (round 166). Windows PowerShell waits for no program that has windows, and it can
take another one for such a program where something holds its file at that moment, as a second
build does. $LASTEXITCODE then keeps what the program before it left there, the build's 0. So
  - an earlier exit code is taken away first, and a program that leaves none of its own stops
    the script;
  - one build waits for another: two scans that are started together build into one folder.
#>

# Runs a script block while nobody else on this machine runs one under the same name.
function Invoke-InTurn {
    param([Parameter(Mandatory = $true)][string]$Name, [Parameter(Mandatory = $true)][scriptblock]$Do)

    $turn = New-Object System.Threading.Mutex($false, $Name)
    $mine = $false
    try {
        # Whoever had the turn may have been ended in the middle of it: it is ours then.
        try { $mine = $turn.WaitOne([TimeSpan]::FromMinutes(5)) }
        catch [System.Threading.AbandonedMutexException] { $mine = $true }
        if (-not $mine) { throw "Something else has been busy with '$Name' for five minutes." }
        & $Do
    }
    finally {
        if ($mine) { $turn.ReleaseMutex() }
        $turn.Dispose()
    }
}

# Runs a program, and stops the script where nobody knows how it ended.
function Invoke-ToItsEnd {
    param([Parameter(Mandatory = $true)][string]$Program, [string[]]$Arguments = @())

    $global:LASTEXITCODE = $null
    & $Program @Arguments
    if ($null -eq $global:LASTEXITCODE) {
        throw "$(Split-Path $Program -Leaf) did not run to its end as far as this script can tell, so there is no result. Start it again."
    }
}

function Invoke-PrivacyTool {
    param([Parameter(Mandatory = $true)][string[]]$Arguments)

    Invoke-InTurn -Name "BannerlordAccess.PrivacyTool" -Do {
        # Quiet unless the build fails: the tool's own text is what matters.
        $global:LASTEXITCODE = $null
        $buildOutput = dotnet build (Join-Path $PSScriptRoot "PrivacyScan\PrivacyScan.csproj") -c Release --nologo -v quiet
        if ($global:LASTEXITCODE -ne 0) {
            $buildOutput | Write-Host
            throw "The privacy tool did not build."
        }
    }

    Invoke-ToItsEnd -Program (Join-Path $PSScriptRoot "PrivacyScan\bin\Release\BannerlordAccess.PrivacyScan.exe") -Arguments $Arguments
}

<#
.SYNOPSIS
Makes a scrubbed copy of this repository in a new folder, and proves it. The repository
itself is only read.

A scrub takes private texts out of every version of every file and out of every commit
message, and drops whole files from the history. What goes is named in a plan, a text
file that lives where git cannot commit it, because it names the private things:

    .git\info\privacy-scrub.txt

    # a comment
    find: the text as it stands
    with: the text to put there
    remove: path/of/a/file

Replacements are plain text, applied in order, each over the result of the one before.

What the script does, in a folder that must not exist yet:
  1. clones the chosen branch there, sharing no file with the original, and cuts the
     copy loose (no remote);
  2. rewrites the copy's history through the plan: every file version, every folder,
     every commit, every tag. Authors, dates and everything else of a commit stay as
     they are, to the byte;
  3. deletes from the copy everything the rewrite replaced;
  4. compares the copy with the original, commit by commit: the same commits in the
     same order, the same files less the removed ones, every file version either the
     same object or exactly the original through the plan, every message the original
     through the plan; and searches the whole copy for each text the plan looks for;
  5. runs the privacy scan over the copy.

The copy has one branch, main, and no remote. What happens to it next is a decision for
the owner: comparing it, pushing it somewhere, or deleting it. Every commit of the copy
has a new id.

Exit code 0: proven, and the scan of the copy found nothing open. 1: proven, and the scan
still has findings. 2: not proven, or something could not be done.

.PARAMETER Into
The new folder for the copy. It must not exist, or be empty.

.PARAMETER Branch
The branch whose history becomes the copy's. Default: the branch that is checked out.

.PARAMETER Plan
The plan file. Default: .git\info\privacy-scrub.txt

.EXAMPLE
tools\privacy-scrub.ps1 -Into ..\bannerlord-access-scrubbed
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Mandatory = $true)]
    [string]$Into,
    [string]$Branch,
    [string]$Plan
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path $PSScriptRoot -Parent
$project = Join-Path $PSScriptRoot "PrivacyScan\PrivacyScan.csproj"

$buildOutput = dotnet build $project -c Release --nologo -v quiet
if ($LASTEXITCODE -ne 0) {
    $buildOutput | Write-Host
    throw "The privacy tool did not build."
}

$arguments = @("scrub", "--repo", $repoRoot, "--into", $Into)
if ($Branch) { $arguments += @("--branch", $Branch) }
if ($Plan) { $arguments += @("--plan", $Plan) }

& (Join-Path $PSScriptRoot "PrivacyScan\bin\Release\BannerlordAccess.PrivacyScan.exe") @arguments
exit $LASTEXITCODE

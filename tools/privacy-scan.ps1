<#
.SYNOPSIS
Looks for private things in the repository and changes nothing.

What it looks for:
  - credentials, by the shapes their issuers publish: GitHub, Anthropic, OpenAI, AWS,
    Google, Slack, Stripe and NuGet keys, private key blocks, signed web tokens, a
    password inside a web address, a value assigned to a name that says password,
    secret, token or key, and files that normally hold keys (.env, .pfx, .pem ...);
  - this machine's own names, read when the scan runs and never stored in the
    repository: the Windows account name, its folder, the computer's name, and the
    private terms listed one per line in .git\info\privacy-terms.txt;
  - personal data of anyone: account names in folder paths, e-mail addresses, Steam
    account ids, Windows account identifiers, local settings files;
  - one machine's layout: folders on its drives, cloud-synced folders, network shares
    and addresses.

Where it looks:
  - every file in the working folder that git tracks or would add;
  - every version of every file that any branch, tag or remote branch can reach;
  - every commit and tag message, and the names and addresses commits are signed with;
  - the repository's local git settings (.git\config);
  - with -Built, built files: programs, libraries, debug files, and zip packages
    (read from the inside).

Findings that were looked at and accepted are listed, each with its reason, in
tools\privacy-allow.txt; the scan prints the short id to put there.

Exit code 0: nothing open. 1: findings to decide on. 2: something could not be examined.

.PARAMETER Built
A folder or a file that was built from the repository, to read as well: -Built dist
For two files, run the scan once for each. Started with "powershell -File", a list after
-Built is not read as a list; the script stops at the second name and reads nothing.

.PARAMETER Details
Line numbers and every file, instead of the short lists.

.PARAMETER Report
Also writes the detailed list to this file. Keep it outside the repository: it names
what was found.

.PARAMETER ShowValues
Shows this machine's names in full. Secrets are never shown in full.

.PARAMETER NoHistory
Only the files as they are now.

.PARAMETER Unpushed
Only what a push would send: the commits that no remote has yet, with their file
versions, messages and signatures. The hook before every push runs the scan this way
(tools\hooks\pre-push). It takes seconds where the whole scan takes most of a minute.

.PARAMETER FailOn
What makes the exit code 1: secret, identity, personal (the default) or review.

.EXAMPLE
tools\privacy-scan.ps1
tools\privacy-scan.ps1 -Built dist -Details
#>

# Every parameter has to be named. Without this line a plain word that belongs to no
# parameter is handed to the next one in line: a second file after -Built became the file
# that the report is written to, and the report would have been written over it. A
# misspelled switch was passed over without a word; now it stops the script too.
[CmdletBinding(PositionalBinding = $false)]
param(
    [string[]]$Built = @(),
    [switch]$Details,
    [string]$Report,
    [switch]$ShowValues,
    [switch]$NoHistory,
    [switch]$Unpushed,
    [ValidateSet("secret", "identity", "personal", "review")]
    [string]$FailOn = "personal"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path $PSScriptRoot -Parent
$project = Join-Path $PSScriptRoot "PrivacyScan\PrivacyScan.csproj"

# Quiet unless the build fails: the scan's own text is what matters.
$buildOutput = dotnet build $project -c Release --nologo -v quiet
if ($LASTEXITCODE -ne 0) {
    $buildOutput | Write-Host
    throw "The privacy scan did not build."
}

$arguments = @("--repo", $repoRoot, "--fail-on", $FailOn)
foreach ($path in $Built) { $arguments += @("--built", $path) }
if ($Details) { $arguments += "--details" }
if ($Report) { $arguments += @("--report", $Report) }
if ($ShowValues) { $arguments += "--show-values" }
if ($NoHistory) { $arguments += "--no-history" }
if ($Unpushed) { $arguments += "--unpushed" }

& (Join-Path $PSScriptRoot "PrivacyScan\bin\Release\BannerlordAccess.PrivacyScan.exe") @arguments
exit $LASTEXITCODE

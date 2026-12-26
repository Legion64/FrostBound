# Make a private copy of the check sources for one session. The normal
# VisualChecks/Run.ps1 still builds the mod from the current working tree.
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath "$PSScriptRoot\..\..\..\..").Path
$source = Join-Path $root 'VisualChecks'
$case = Join-Path $root ('Output\VisualChecks\Cases\' + [guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $case -Force)
foreach ($name in 'Scenario.cs', 'Probe', 'Runner') {
    Copy-Item -LiteralPath (Join-Path $source $name) -Destination $case -Recurse
}
$case

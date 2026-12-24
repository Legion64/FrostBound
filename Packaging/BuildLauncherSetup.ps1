param([string]$Compiler = "$PSScriptRoot\..\stage\inno673\tools\ISCC.exe")
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Compiler)) {
    $Compiler = (Get-Command ISCC.exe).Source
}
& "$PSScriptRoot\BuildLauncher.ps1"
& "$PSScriptRoot\BuildLauncher.ps1" -Installed
& $Compiler /Qp "$PSScriptRoot\LauncherSetup.iss"
if ($LASTEXITCODE) { throw 'Launcher setup build failed' }
Get-FileHash "$PSScriptRoot\..\Output\FrostBound-Setup.exe"

param([string]$Compiler = "$PSScriptRoot\..\stage\inno673\tools\ISCC.exe")
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
[void][Reflection.Assembly]::LoadFile("$pwd\Output\installed\FrostBound-Launcher.exe")
$bundle = [Release]::Bundled()
$bundle.Verify($bundle.ReadBundle())
if ($bundle.Package.digest -ne "sha256:$((Get-FileHash "Output/FrostBound-$($bundle.tag_name.Substring(1))-Full-Windows-x64.exe").Hash)") {
    throw 'Installed edition contains the wrong mod'
}
$data = [IO.File]::ReadAllBytes("$pwd\Output\FrostBound-Setup.exe")
$digest = (Get-FileHash Output/FrostBound-Setup.exe).Hash.ToLowerInvariant()
$asset = @{ name='FrostBound-Setup.exe'; size=$data.Length; digest="sha256:$digest" }
$ignored = @(
    @{ tag_name='v99.0.0' }
    @{ tag_name='frostbound-v99.0.0'; prerelease=$true }
    @{ tag_name='frostbound-v99.0.1'; draft=$true }
    @{ tag_name='frostbound-v99.0.2-beta' }
    @{ tag_name='frostbound-v1.2.0' }
    @{ tag_name="frostbound-v$([Release]::Display([Release]::LauncherVersion))"; prerelease=$true }
)
if ([Release]::LauncherUpdate((ConvertTo-Json -InputObject $ignored))) { throw 'Unexpected update' }
$list = $ignored + @(
    @{ tag_name='frostbound-v0.99.0-alpha.9'; prerelease=$true; assets=@($asset) }
    @{ tag_name='frostbound-v0.99.0-alpha.10'; prerelease=$true; assets=@($asset) }
    @{ tag_name='frostbound-v0.99.0-alpha.8'; prerelease=$true; assets=@($asset) }
)
$json = ConvertTo-Json -InputObject $list -Depth 5
$update = [Release]::LauncherUpdate($json)
if ($update.Version -ne [version]'0.99.0.10') { throw 'Wrong version' }
$update.Verify($data)
$data[0] = $data[0] -bxor 1
try { $update.Verify($data); throw 'Corrupt setup accepted' } catch [IO.InvalidDataException] {}
foreach ($bad in @($json.Replace($digest,'bad'), $json.Replace('FrostBound-Setup.exe','Other.exe'))) {
    try { [Release]::LauncherUpdate($bad); throw 'Invalid package accepted' } catch [IO.InvalidDataException] {}
}
Write-Output 'Version selection, asset and integrity checks passed.'

# Compile a disposable installer with the production [Run] logic and a marker executable.
$test = (New-Item -ItemType Directory -Path "stage/update-$([guid]::NewGuid())").FullName
$null = New-Item -ItemType Directory -Path "$test\Packaging","$test\Output","$test\app"
Copy-Item Packaging/FrostBound.ico "$test\Packaging"
$script = Get-Content Packaging/LauncherSetup.iss -Raw
$script = $script -replace '(?ms)^AppId=.*?^AppName=', "AppId=Test-$([guid]::NewGuid())`r`nAppName="
$script = $script -replace '(?m)^DefaultDirName=.*', "DefaultDirName={src}\..\app`r`nUninstallable=no`r`nUsePreviousAppDir=no"
$script = $script -replace '(?ms)^\[Icons\].*?^\[Run\]', '[Run]'
Set-Content "$test\Packaging\LauncherSetup.iss" $script -Encoding UTF8
$null = New-Item -ItemType Directory -Path "$test\Output\installed"
Add-Type -OutputAssembly "$test\Output\installed\FrostBound-Launcher.exe" -OutputType WindowsApplication -TypeDefinition @'
[assembly: System.Reflection.AssemblyVersion("2.0.0.0")]
class Marker {
    static void Main() {
        System.IO.File.AppendAllText(System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "started.txt"), "1");
    }
}
'@
& $Compiler /Q "$test\Packaging\LauncherSetup.iss"
if ($LASTEXITCODE) { throw 'Test build failed' }
Set-Content "$test\app\FrostBound-Launcher.exe" 'old'
$setup = "$test\Output\FrostBound-Setup.exe"
foreach ($mode in @('', '/FROSTBOUNDUPDATE=1')) {
    $process = Start-Process -WindowStyle Hidden -Wait -PassThru -FilePath $setup -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=""$test\app"" $mode"
    if ($process.ExitCode) { throw "Setup failed with exit code $($process.ExitCode)" }
    if (!$mode -and (Test-Path "$test\app\started.txt")) { throw 'Normal silent install restarted' }
}
if ((Get-Content "$test\app\started.txt" -Raw) -ne '1') { throw 'Expected one restart' }
Write-Output 'Silent replacement and restart checks passed.'

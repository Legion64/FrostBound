$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
$version = [regex]::Match((Get-Content FrostBoundClient/Properties/AssemblyInfo.cs -Raw),'ModVersion = "([0-9]+\.[0-9]+\.[0-9]+-alpha\.[1-9][0-9]*)"').Groups[1].Value
if (!$version -or ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$version")) { throw "Version mismatch" }
if ((Get-FileHash Packaging/Runtime.zip).Hash -ne '33788E0C63DEC1304878331019424BD6BC318B7F7622DE716ADAC74D692ABFD2') { throw "Unexpected runtime" }
dotnet build FrostBoundClient -c Release -p:NuGetAudit=false
if ($LASTEXITCODE) { throw 'Build failed' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$work = Join-Path "$pwd\stage" ([guid]::NewGuid().ToString())
$payload = "$work\payload"
[IO.Compression.ZipFile]::ExtractToDirectory("$pwd/Packaging/Runtime.zip",$payload)
Copy-Item ModAssets/Mods/* "$payload/Mods" -Recurse
Copy-Item Output/Release/FrostBoundClient.dll,Output/Release/FrostBoundServer.dll "$payload/Mods"
foreach ($name in 'FrostBoundClient','FrostBoundServer') {
    $file = "$payload/Mods/$name.dll"
    $assembly = [Reflection.AssemblyName]::GetAssemblyName($file)
    if ($assembly.Name -cne $name -or $assembly.Version.ToString() -ne $version.Replace('-alpha.','.') -or [Diagnostics.FileVersionInfo]::GetVersionInfo($file).ProductVersion -cne $version) { throw "Wrong assembly: $name" }
    if ((Get-Content "$name/Properties/AssemblyInfo.cs" -Raw) -notmatch 'Filigrani & REDcat') { throw "Missing attribution: $name" }
}
Rename-Item "$payload/SkyCoop-Licenses" 'FrostBound-Licenses'
Copy-Item LICENSE "$payload/FrostBound-Licenses/LICENSE.txt"
Copy-Item Packaging/Credits.txt "$payload/FrostBound-Licenses"
if (Get-ChildItem $payload -Recurse -Force -Include FrostBound.txt,*Room.txt) { throw 'Private config' }
[IO.Compression.ZipFile]::CreateFromDirectory($payload,"$work/full.zip")
$exe = "$pwd\Output\FrostBound-$version-Full-Windows-x64.exe"
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /reference:System.IO.Compression.dll "/resource:$work\full.zip,payload" "/out:$exe" Packaging\Setup.cs
if ($LASTEXITCODE) { throw 'Installer failed' }
if ([Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductVersion -cne $version) { throw 'Wrong installer version' }
# Exercise the install routine in an isolated directory, then verify an upgrade.
$install = [Reflection.Assembly]::LoadFile($exe).GetType('Setup').GetMethod('Install')
$test = "$work\test"
$null = $install.Invoke($null,@($test,$null,$null))
if (Test-Path "$test/FrostBound.txt") { throw 'Unexpected config' }
Set-Content "$test/SkyRoom.txt" 'keep'
Set-Content "$test/Mods/FrostBoundRelayProbe.dll" 'legacy'
Set-Content "$test/Mods/SkyCoopClient.dll" 'legacy'
Set-Content "$test/Mods/SkyCoopServer.dll" 'legacy'
Set-Content "$test/Mods/SkyCoop.modcomponent" 'legacy'
Set-Content "$test/Mods/FrostBoundClient.dll" 'old'
$backup = $install.Invoke($null,@($test,$null,$null))
if ((Test-Path "$test/FrostBound.txt") -or (Get-Content "$test/SkyRoom.txt") -ne 'keep' -or (Get-Content "$backup/Mods/FrostBoundClient.dll") -ne 'old') { throw 'Upgrade failed' }
foreach ($legacy in 'SkyCoopClient.dll','SkyCoopServer.dll','SkyCoop.modcomponent','FrostBoundRelayProbe.dll') {
    if ((Test-Path "$test/Mods/$legacy") -or (Get-Content "$backup/Mods/$legacy") -ne 'legacy') { throw "Legacy migration failed: $legacy" }
}
foreach ($file in Get-ChildItem $payload -Recurse -File) {
    $target = $test + $file.FullName.Substring($payload.Length)
    if ((Get-FileHash $file.FullName).Hash -ne (Get-FileHash $target).Hash) { throw "Mismatch $target" }
}
Write-Output "Verified $exe"
Get-FileHash $exe

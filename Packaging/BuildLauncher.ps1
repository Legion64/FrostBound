param([switch]$Installed)
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
$folder = if ($Installed) { 'Output/installed' } else { 'Output' }
$null = New-Item -ItemType Directory -Force $folder
$exe = "$pwd\$folder\FrostBound-Launcher.exe"
$mode = if ($Installed) { '/define:INSTALLED' } else { '/define:PORTABLE' }
$version = (Get-Item Output/Release/FrostBoundClient.dll).VersionInfo.ProductVersion
$bundle = Get-Item "Output/FrostBound-$version-Full-Windows-x64.exe"
if (!$version -or $bundle.VersionInfo.ProductVersion -cne $version) { throw 'Run Packaging/Build.ps1 first' }
$hash = (Get-FileHash $bundle.FullName).Hash.ToLowerInvariant()
@($version, $bundle.Length, "sha256:$hash") | Set-Content Output/Bundle.txt -Encoding ASCII
# Offline removal uses these fingerprints to distinguish shared dependencies.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead("$pwd/Packaging/Runtime.zip")
try {
    $manifest = foreach ($entry in $archive.Entries) {
        if ($entry.FullName -match '^(winhttp\.dll|(?:Mods|Plugins|UserLibs)/[^/]+\.dll)$') {
            $stream = $entry.Open()
            try { (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash + ' ' + $entry.FullName }
            finally { $stream.Dispose() }
        }
    }
    $manifest | Set-Content Output/LauncherRuntime.txt -Encoding ASCII
} finally { $archive.Dispose() }
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" $mode /nologo /target:winexe /win32icon:Packaging\FrostBound.ico /platform:x64 /codepage:65001 /reference:System.Web.Extensions.dll "/out:$exe" "/resource:$($bundle.FullName),mod" /resource:Output\Bundle.txt,bundle /resource:Packaging\Aurora.png,aurora /resource:Packaging\FrostboundLogo.png,logo /resource:Output\LauncherRuntime.txt,runtime Packaging\ModRemoval.cs Packaging\Launcher.cs Packaging\Scene.cs Packaging\SnowSign.cs Packaging\RelayCheck.cs
if ($LASTEXITCODE) { throw 'Launcher build failed' }
Get-FileHash $exe

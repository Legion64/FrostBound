$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
$null = New-Item -ItemType Directory -Force Output
$exe = "$pwd\Output\FrostBound-Launcher.exe"
# Embed fingerprints only, so offline uninstall can distinguish bundled dependencies.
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
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:winexe /win32icon:Packaging\FrostBound.ico /platform:x64 /codepage:65001 /reference:System.Web.Extensions.dll "/out:$exe" /resource:Packaging\Aurora.png,aurora /resource:Packaging\FrostboundLogo.png,logo /resource:Output\LauncherRuntime.txt,runtime Packaging\ModRemoval.cs Packaging\Launcher.cs Packaging\Scene.cs Packaging\SnowSign.cs Packaging\RelayCheck.cs
if ($LASTEXITCODE) { throw 'Launcher build failed' }
Get-FileHash $exe

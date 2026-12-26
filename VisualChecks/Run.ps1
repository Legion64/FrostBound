# Windows PowerShell 5.1 or PowerShell 7. Run from an interactive Steam session.
[CmdletBinding(DefaultParameterSetName = 'Play')]
param(
    [Parameter(ParameterSetName = 'Play')]
    [string]$Game = (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Steam\steamapps\common\TheLongDark'),
    [Parameter(ParameterSetName = 'Play')][switch]$Live,
    [Parameter(Mandatory, ParameterSetName = 'Verify')][string]$Verify,
    [Parameter(Mandatory, ParameterSetName = 'SelfTest')][switch]$SelfTest,
    [string]$DotNet = 'dotnet',
    [string]$Packages,
    [string]$ChecksSource
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!$PSBoundParameters.ContainsKey('ChecksSource')) { $ChecksSource = $PSScriptRoot }
$checks = (Get-Item -LiteralPath $ChecksSource).FullName.TrimEnd('\')
foreach ($file in 'Scenario.cs', 'Probe\VisualProbe.csproj', 'Runner\VisualChecks.csproj') {
    if (!(Test-Path -LiteralPath (Join-Path $checks $file) -PathType Leaf)) {
        throw "Missing $file in the visual check source folder $checks"
    }
}
$id = [guid]::NewGuid().ToString('N')
$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$lab = Join-Path $temp "FrostBound-Visual-$id"
$marker = Join-Path $lab '.visual-check'
$src = Join-Path $lab 'src'
$play = $PSCmdlet.ParameterSetName -eq 'Play'
$created = $false
$settings = Join-Path $root 'Output\VisualChecks\local.json'
if (Test-Path -LiteralPath $settings) {
    $local = Get-Content -LiteralPath $settings -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($local.dotnet -and !$PSBoundParameters.ContainsKey('DotNet')) { $DotNet = $local.dotnet }
    if ($local.packages -and !$PSBoundParameters.ContainsKey('Packages')) { $Packages = $local.packages }
}
$DotNet = (Get-Command $DotNet -CommandType Application | Select-Object -First 1).Source
if (![Environment]::Is64BitProcess -or [Environment]::OSVersion.Platform -ne 'Win32NT') {
    throw 'Use 64-bit PowerShell on Windows.'
}
if (!(& $DotNet --list-sdks | Select-String '^10\.' -Quiet)) {
    throw 'The .NET 10 SDK is required. Supply -DotNet with the path to its dotnet.exe.'
}
$restore = @()
if ($Packages) {
    $cache = (Resolve-Path -LiteralPath $Packages).Path
    $restore = @("-p:RestoreSources=$cache", "-p:RestorePackagesPath=$cache", '-p:NuGetAudit=false')
}
if ($play) {
    if (!$Live -and (Get-Process tld -ErrorAction SilentlyContinue)) { throw 'Close the running game first.' }
    if (!(Get-Process steam -ErrorAction SilentlyContinue)) { throw 'Sign in to Steam first.' }
    $Game = (Resolve-Path -LiteralPath $Game).Path
    $generator = 'MelonLoader\Dependencies\Il2CppAssemblyGenerator'
    foreach ($name in 'tld.exe', 'GameAssembly.dll', 'tld_Data\boot.config', 'steam_appid.txt',
        'MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll', "$generator\Config.cfg", "$generator\Cpp2IL\Cpp2IL.exe",
        "$generator\Cpp2IL\Plugins\Cpp2IL.Plugin.StrippedCodeRegSupport.dll", "$generator\UnityDependencies\UnityEngine.CoreModule.dll") {
        if (!(Test-Path -LiteralPath "$Game\$name" -PathType Leaf)) {
            throw "Missing $Game\$name. Start the supported game with FrostBound once before testing."
        }
    }
    $assemblyHash = (Get-FileHash -LiteralPath "$Game\GameAssembly.dll" -Algorithm SHA512).Hash
    if (!(Select-String -LiteralPath "$Game\$generator\Config.cfg" -Pattern ('^GameAssemblyHash\s*=\s*"' + $assemblyHash + '"\s*$') -Quiet)) {
        throw 'The installed MelonLoader cache is stale. Start the supported game once to refresh it.'
    }
    $out = Join-Path $root ("Output\VisualChecks\" + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + $id.Substring(0, 8))
} elseif ($Verify) {
    $Verify = (Resolve-Path -LiteralPath $Verify).Path
}

function Build-CheckProject([string]$Name) {
    $log = Join-Path $lab "$Name-build.log"
    $ErrorActionPreference = 'Continue'
    & $DotNet build "$src\VisualChecks\$Name" -c Release --disable-build-servers --verbosity quiet @restore *> $log
    if ($LASTEXITCODE -ne 0) {
        Get-Content -LiteralPath $log -Tail 20 | Write-Host
        throw "$Name build failed."
    }
}

function Copy-CheckSources([string]$Name, [string]$Source = (Join-Path $root $Name)) {
    Get-ChildItem -LiteralPath $source -File -Recurse | ForEach-Object {
        $relative = $_.FullName.Substring($source.Length + 1)
        if ($relative -match '(^|\\)(obj|bin)\\' -or $_.Extension -notin '.cs', '.csproj', '.json') { return }
        $destination = Join-Path "$src\$Name" $relative
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
        [IO.File]::Copy($_.FullName, $destination)
    }
}

function Copy-CheckGame([string]$Role) {
    $dest = Join-Path $lab $Role
    [void][IO.Directory]::CreateDirectory("$dest\QA")
    foreach ($file in 'tld.exe', 'GameAssembly.dll', 'UnityPlayer.dll', 'UnityCrashHandler64.exe', 'baselib.dll', 'steam_appid.txt', 'tld_Data') {
        Copy-Item -LiteralPath "$Game\$file" -Destination $dest -Recurse
    }
    # Use the repository's loader, libraries and mods, plus the matching
    # offline generator cache. Never load arbitrary user mods or plugins.
    foreach ($file in 'winhttp.dll', 'MelonLoader', 'UserLibs', 'Mods') {
        Copy-Item -LiteralPath "$lab\runtime\$file" -Destination $dest -Recurse
    }
    Copy-Item -LiteralPath "$Game\MelonLoader\Il2CppAssemblies" -Destination "$dest\MelonLoader" -Recurse
    [void][IO.Directory]::CreateDirectory("$dest\$generator\Cpp2IL")
    Copy-Item -LiteralPath "$Game\$generator\Config.cfg", "$Game\$generator\UnityDependencies" -Destination "$dest\$generator" -Recurse
    Copy-Item -LiteralPath "$Game\$generator\Cpp2IL\Cpp2IL.exe" -Destination "$dest\$generator\Cpp2IL"
    [void][IO.Directory]::CreateDirectory("$dest\$generator\Cpp2IL\Plugins")
    Copy-Item -LiteralPath "$Game\$generator\Cpp2IL\Plugins\Cpp2IL.Plugin.StrippedCodeRegSupport.dll" -Destination "$dest\$generator\Cpp2IL\Plugins"
    [void][IO.Directory]::CreateDirectory("$dest\UserData")
    [IO.File]::WriteAllLines("$dest\UserData\Loader.cfg", @(
        '[loader]', 'disable_start_screen = true', '[console]', 'hide_console = true',
        '[unityengine]', 'force_offline_generation = true'
    ))
    if ((Get-FileHash -LiteralPath "$dest\tld_Data\boot.config").Hash -ne $boot) { throw 'boot.config mismatch' }
}

$previousHome = $env:DOTNET_CLI_HOME
$previousTools = $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH
try {
    [void](New-Item -ItemType Directory -Path $lab)
    [IO.File]::WriteAllText($marker, $id)
    $created = $true
    $env:DOTNET_CLI_HOME = Join-Path $lab 'cli'
    $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
    Copy-CheckSources 'FrostBoundServer'
    Copy-CheckSources 'VisualChecks' $checks
    Build-CheckProject 'Runner'
    $runner = "$src\VisualChecks\Runner\bin\Release\net10.0-windows\VisualChecks.dll"
    if ($play -or $SelfTest) {
        Copy-CheckSources 'FrostBoundClient'
        [void][IO.Directory]::CreateDirectory("$src\dependencies")
        Copy-Item -LiteralPath "$root\dependencies\ModSettings.dll" -Destination "$src\dependencies"
        Build-CheckProject 'Probe'
    }
    if ($SelfTest) {
        & $DotNet $runner --self-test
    } elseif (!$play) {
        & $DotNet $runner --verify $Verify
    } else {
        [void][IO.Directory]::CreateDirectory($out)
        Write-Host "Visual check results in $out"
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [IO.Compression.ZipFile]::ExtractToDirectory("$root\Packaging\Runtime.zip", "$lab\runtime")
        $mods = "$lab\runtime\Mods"
        Get-ChildItem -LiteralPath "$root\ModAssets\Mods" | Copy-Item -Destination $mods -Recurse
        Copy-Item -LiteralPath "$src\Output\Release\FrostBoundClient.dll", "$src\Output\Release\FrostBoundServer.dll",
            "$src\VisualChecks\Probe\bin\Release\net6.0\VisualProbe.dll" -Destination $mods
        $boot = (Get-FileHash -LiteralPath "$Game\tld_Data\boot.config").Hash
        Copy-CheckGame A
        Copy-CheckGame B
        if ($Live) { & $DotNet $runner --live $id $out }
        else { & $DotNet $runner --run $id $out }
    }
    $code = $LASTEXITCODE
} finally {
    $env:DOTNET_CLI_HOME = $previousHome
    $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = $previousTools
    # Never remove a caller-supplied path or follow directory junctions.
    if ($created) {
        $dir = Get-Item -LiteralPath $lab
        if ($dir.FullName -ne [IO.Path]::GetFullPath((Join-Path $temp "FrostBound-Visual-$id")) -or
            ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
            [IO.File]::ReadAllText($marker) -ne $id -or
            (Get-ChildItem -LiteralPath $lab -Force -Recurse -Attributes ReparsePoint | Select-Object -First 1)) {
            throw "Unable to verify the temporary directory. Preserved $lab"
        }
        Remove-Item -LiteralPath $dir.FullName -Force -Recurse
    }
}
exit $code

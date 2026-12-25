#requires -Version 7
# Run in a fresh copy. Packaging scripts write binaries and load assemblies in-process.
param([string]$Compiler)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$root = Split-Path $PSScriptRoot
if (!$Compiler) {
    $Compiler = @("$root/stage/inno673/tools/ISCC.exe", "${env:ProgramFiles(x86)}/Inno Setup 6/ISCC.exe") |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if (!$Compiler) { $Compiler = (Get-Command ISCC.exe).Source }
}
$Compiler = (Resolve-Path $Compiler).Path
$work = Join-Path $root "Output/tools-$([guid]::NewGuid().ToString('N'))"
$ps = @('-NoProfile','-NonInteractive','-ExecutionPolicy','Bypass','-File')

function Invoke-Checked([string]$command, [string[]]$arguments, [string]$expected) {
    $log = & $command @arguments 2>&1
    if ($LASTEXITCODE -eq 0) { return $false }
    if ($expected -and ($log -join "`n") -match $expected) { return $true }
    throw "Unexpected failure running $command $arguments`n$($log | Select-Object -Last 25 | Out-String)"
}

function Build-Package([string]$script, [string[]]$options = @()) {
    $null = Invoke-Checked powershell.exe ($ps + "Packaging/$script.ps1" + $options)
}

New-Item -ItemType Directory -Path $work | Out-Null
Push-Location $work
try {
    foreach ($dir in 'FrostBoundServer','FrostBoundClient','RelayProbe','RelayProbe/Tests') {
        New-Item -ItemType Directory $dir | Out-Null
        Copy-Item "$root/$dir/*.cs","$root/$dir/*.csproj" $dir
        Get-ChildItem "$root/$dir" -Directory -Exclude bin,obj,Tests | Copy-Item -Destination $dir -Recurse
    }
    Copy-Item "$root/Packaging","$root/ModAssets","$root/dependencies","$root/LICENSE" . -Recurse
    New-Item -ItemType Directory Checks | Out-Null
    Copy-Item "$root/Checks/Localization.ps1" Checks
    Copy-Item "$root/.github/scripts" scripts -Recurse
    Write-Host 'Building isolated packaging baseline'
    Build-Package Build
    Build-Package BuildLauncherSetup @('-Compiler', $Compiler)
    # Use the same commands for clean baselines and mutants. Only the expected
    # assertion counts, so missing dependencies or compilation failures abort.
    $suites = [ordered]@{
        'Repository.Quality' = { Invoke-Checked node @('--test','--test-reporter=tap','scripts/quality.test.mjs') $expected }
        'Repository.SteamWatch' = { Invoke-Checked node @('--test','--test-reporter=tap','scripts/steam-watch.test.mjs') $expected }
        'RelayProbe.Tests' = {
            $null = Invoke-Checked dotnet @('build','RelayProbe/Tests','-c','Release','-clp:ErrorsOnly')
            Invoke-Checked dotnet @('RelayProbe/Tests/bin/Release/net10.0/Tests.dll') $expected
        }
        'Client.Localization' = {
            if ($expected) { $null = Invoke-Checked dotnet @('build','FrostBoundClient','-c','Release','--no-restore','-clp:ErrorsOnly') }
            Invoke-Checked pwsh ($ps + 'Checks/Localization.ps1') $expected
        }
        'Launcher.Portable' = {
            if ($expected) { Build-Package BuildLauncher }
            Invoke-Checked powershell.exe ($ps + 'Packaging/TestLauncher.ps1' + '-Local') $expected
        }
        'Launcher.Relay' = {
            if ($expected) { Build-Package BuildLauncher }
            Invoke-Checked powershell.exe ($ps + 'Packaging/TestRelayCheck.ps1') $expected
        }
        'Launcher.Removal' = {
            if ($expected) { Build-Package BuildLauncher }
            Invoke-Checked powershell.exe ($ps + 'Packaging/TestModRemoval.ps1') $expected
        }
        'Launcher.Update' = {
            if ($expected) { Build-Package BuildLauncher @('-Installed') }
            Invoke-Checked powershell.exe ($ps + 'Packaging/TestLauncherUpdate.ps1' + '-Compiler' + $Compiler) $expected
        }
        'Packaging.Upgrade' = {
            # Build.ps1 already tested the clean installer before building the launchers.
            if ($expected) { Invoke-Checked powershell.exe ($ps + 'Packaging/Build.ps1') $expected }
        }
    }
    $cases = @(
        @('Repository.Quality', 'scripts/conventions.mjs', '|| blank ||', '|| false ||', 'not ok \d+ - malformed messages'),
        @('Repository.Quality', 'scripts/changelog.mjs', "if (scope === 'launcher')", "if (scope === 'mod')", 'not ok \d+ - shared, scoped'),
        @('Repository.Quality', 'scripts/changelog.mjs', "if (change.breaking)", "if (!change.breaking)", 'not ok \d+ - Conventional Commits'),
        @('Repository.Quality', 'scripts/changelog.mjs', "tag.startsWith('setup-')", "tag.startsWith('mod-')", 'not ok \d+ - independent release'),
        @('Repository.SteamWatch', 'scripts/steam-watch.mjs', 'id === baseline', 'id !== baseline', 'not ok \d+ - baseline and beta'),
        @('Repository.SteamWatch', 'scripts/steam-watch.mjs', '[1-9]', '[0-9]', 'not ok \d+ - invalid data'),
        @('Repository.SteamWatch', 'scripts/steam-watch.mjs', 'if (test)', 'if (!test)', 'not ok \d+ - manual test'),
        @('Repository.SteamWatch', 'scripts/steam-watch.mjs', 'sent.includes(receipt)', '!sent.includes(receipt)', 'not ok \d+ - retry delivery'),
        @('Repository.SteamWatch', 'scripts/steam-watch.mjs', 'if (!result.ok)', 'if (result.ok)', 'not ok \d+ - Discord errors'),
        @('RelayProbe.Tests', 'RelayProbe/Probe.cs', 'Input.GetKeyDown(KeyCode.Home)', 'Input.GetKeyDown(KeyCode.F8)', 'System.Exception: F8 leaves panel closed'),
        @('Client.Localization', 'FrostBoundClient/ModText.cs', 'return english.GetValueOrDefault(key, key);', 'return key;', 'Fallback failed'),
        @('Launcher.Portable', 'Packaging/Launcher.cs', 'const string LauncherAsset = "FrostBound-Launcher.exe";', 'const string LauncherAsset = "FrostBound-Setup.exe";', 'Portable update selected the wrong file'),
        @('Launcher.Relay', 'Packaging/RelayCheck.cs', 'status <= -100', 'status < -100', 'Unexpected result for -100'),
        @('Launcher.Removal', 'Packaging/ModRemoval.cs', '"Mods/skycoop",', '', 'Clean install not recognized'),
        @('Launcher.Update', 'Packaging/Launcher.cs', 'version <= best.Version', 'version >= best.Version', 'Wrong version'),
        @('Launcher.Update', 'Packaging/LauncherSetup.iss', 'WizardSilent and', 'WizardSilent or', 'Normal silent install restarted'),
        @('Packaging.Upgrade', 'Packaging/Setup.cs', ', "FrostBoundRelayProbe.dll"', '', 'Legacy migration failed: FrostBoundRelayProbe.dll')
    )
    $mapped = @($cases | ForEach-Object { $_[0] } | Sort-Object -Unique)
    $missing = Compare-Object @($suites.Keys) $mapped -CaseSensitive
    if ($missing) { throw "Suite and mutation lists differ: $($missing.InputObject -join ', ')" }
    $expected = $null
    foreach ($name in $suites.Keys) {
        Write-Host "Baseline $name"
        $null = & $suites[$name]
    }
    foreach ($case in $cases) {
        $name, $file, $before, $after, $expected = $case
        $path = (Resolve-Path $file).Path
        $source = [IO.File]::ReadAllText($path)
        if ([regex]::Matches($source, [regex]::Escape($before)).Count -ne 1) {
            throw "Update stale or ambiguous mutation in ${file}: $before"
        }
        [IO.File]::WriteAllText($path, $source.Replace($before, $after))
        $detected = & $suites[$name]
        [IO.File]::WriteAllText($path, $source)
        $result = if ($detected) { 'Killed' } else { 'Survived' }
        Write-Host "$result $name ($before -> $after)"
        [pscustomobject]@{ Name=$name; File=$file; Before=$before; After=$after; Result=$result }
    }
} finally {
    Pop-Location
    Remove-Item -LiteralPath $work -Recurse -Force
}

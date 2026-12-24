param([switch]$Local)
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
[void][Reflection.Assembly]::LoadFile("$pwd\Output\FrostBound-Launcher.exe")
if ($Local) {
    if ([Release]::LauncherUpdate('[]')) { throw 'Empty feed returned an update' }
    $portable = Get-Item Output/FrostBound-Launcher.exe
    $binary = [IO.File]::ReadAllBytes($portable.FullName)
    $package = @{ name=$portable.Name; size=$binary.Length; digest="sha256:$((Get-FileHash $portable.FullName).Hash.ToLowerInvariant())" }
    $setup = $package.Clone()
    $setup.name = 'FrostBound-Setup.exe'
    $feed = @(@{ tag_name='frostbound-v0.99.0-alpha.1'; prerelease=$true; assets=@($package,$setup) })
    $update = [Release]::LauncherUpdate((ConvertTo-Json -InputObject $feed -Depth 5))
    if ($update.Package.name -cne $portable.Name) { throw 'Portable update selected the wrong file' }
    $update.Verify($binary)
    $feed[0].assets = @($setup)
    try { [Release]::LauncherUpdate((ConvertTo-Json -InputObject $feed -Depth 5)); throw 'Portable accepted setup' } catch [IO.InvalidDataException] {}
}
$release = [Release]::Bundled()
$data = $release.ReadBundle()
$release.Verify($data)
if ($Local) {
    $file = Get-Item "Output/FrostBound-$($release.tag_name.Substring(1))-Full-Windows-x64.exe"
    if ("sha256:$((Get-FileHash $file.FullName).Hash)" -ne $release.Package.digest) { throw "Bundled mod differs from build" }
}
Write-Output $release.tag_name
Write-Output "Verified $($data.Length) bytes"
$test = (New-Item -ItemType Directory -Path "stage/launcher-$([guid]::NewGuid())" -Force).FullName
$null = $release.Install($data,$test)
Set-Content "$test/FrostBound.txt" 'keep'
Set-Content "$test/Mods/FrostBoundClient.dll" 'old'
$backup = $release.Install($data,$test)
if ((Get-Content "$test/FrostBound.txt") -ne 'keep' -or (Get-Content "$backup/Mods/FrostBoundClient.dll") -ne 'old') { throw 'Repair failed' }
$data[0] = 0
try { $release.Verify($data); throw 'Corrupted download accepted' } catch [IO.InvalidDataException] {}
Write-Output 'Install, repair, backup, config preservation and corrupt download checks passed.'
# Exercise the actual form states without launching the game or changing user preferences.
$type = [Release].Assembly.GetType('Launcher')
$form = [Activator]::CreateInstance($type,$true)
try {
    $flags = [Reflection.BindingFlags]'NonPublic,Instance'
    $type.GetField('root',$flags).SetValue($form,$test)
    $type.GetField('latest',$flags).SetValue($form,$release)
    $render = $type.GetMethod('Render',$flags)
    $button = $type.GetField('install',$flags).GetValue($form)
    Set-Content "$test/tld.exe" 'dummy'
    $null = $render.Invoke($form,$null)
    if (!$button.Enabled -or $button.Text -ne 'Repair') { throw 'Repair state failed' }
    $release.tag_name = 'v0.99.0-alpha.1'
    $null = $render.Invoke($form,$null)
    if (!$button.Enabled -or $button.Text -ne 'Update') { throw 'Update state failed' }
    $release.tag_name = 'v0.0.1-alpha.1'
    $null = $render.Invoke($form,$null)
    if ($button.Enabled) { throw 'Downgrade permitted' }
    Rename-Item "$test/Mods" 'DisabledMods'
    $null = $render.Invoke($form,$null)
    if (!$button.Enabled -or $button.Text -ne 'Install') { throw 'Install state failed' }
    Write-Output 'Launcher state checks passed.'
} finally { $form.Dispose() }

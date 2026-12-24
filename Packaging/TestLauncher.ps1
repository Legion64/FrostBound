param([switch]$Local)
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
[void][Reflection.Assembly]::LoadFile("$pwd\Output\FrostBound-Launcher.exe")
if ($Local) {
    if ([Release]::LauncherUpdate('[]') -or [Release]::SelectAlpha('[]',$false)) { throw 'Empty feed returned an update' }
    $portable = Get-Item Output/FrostBound-Launcher.exe
    $binary = [IO.File]::ReadAllBytes($portable.FullName)
    $package = @{ name=$portable.Name; size=$binary.Length; digest="sha256:$((Get-FileHash $portable.FullName).Hash.ToLowerInvariant())" }
    $setup = $package.Clone()
    $setup.name = 'FrostBound-Setup.exe'
    $feed = @(@{ tag_name='setup-v0.99.0-alpha.1'; prerelease=$true; assets=@($package,$setup) })
    $update = [Release]::LauncherUpdate((ConvertTo-Json -InputObject $feed -Depth 5))
    if ($update.Package.name -cne $portable.Name) { throw 'Portable update selected the wrong file' }
    $update.Verify($binary)
    $feed[0].assets = @($setup)
    try { [Release]::LauncherUpdate((ConvertTo-Json -InputObject $feed -Depth 5)); throw 'Portable accepted setup' } catch [IO.InvalidDataException] {}
    $version = (Get-Item Output/Release/FrostBoundClient.dll).VersionInfo.ProductVersion
    $file = Get-Item "Output/FrostBound-$version-Full-Windows-x64.exe"
    $data = [IO.File]::ReadAllBytes($file.FullName)
    $asset = @{ name=$file.Name; size=$data.Length; digest="sha256:$((Get-FileHash $file.FullName).Hash.ToLowerInvariant())" }
    $list = @(@{tag_name='v1.1.3'}, @{tag_name="v$version"; prerelease=$true; assets=@($asset)})
    $release = [Release]::SelectAlpha((ConvertTo-Json -InputObject $list -Depth 5), $false)
} else {
    $release = [Release]::Latest().GetAwaiter().GetResult()
    if (!$release) { throw 'No published mod alpha available' }
    $data = $release.Download($null).GetAwaiter().GetResult()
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
    $type.GetField('checkedMod',$flags).SetValue($form,$true)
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

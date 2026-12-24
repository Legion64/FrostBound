$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
[void][Reflection.Assembly]::LoadFile("$pwd\Output\FrostBound-Launcher.exe")
Add-Type -AssemblyName System.IO.Compression.FileSystem
$test = (New-Item -ItemType Directory -Path "stage/removal-$([guid]::NewGuid())" -Force).FullName
$zip = [IO.Compression.ZipFile]::OpenRead("$pwd/Packaging/Runtime.zip")
try {
    foreach ($entry in $zip.Entries) {
        if ($entry.FullName -match '^(Mods/|Plugins/|UserLibs/|winhttp.dll$)') {
            $path = Join-Path $test $entry.FullName
            $null = New-Item -ItemType Directory -Force (Split-Path $path)
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$path)
        }
    }
} finally { $zip.Dispose() }
foreach ($dir in 'MelonLoader','Mods/_ModComponentTemp/FrostBound','Mods/SkyModData','UserData') {
    $null = New-Item -ItemType Directory -Force "$test/$dir"
}
foreach ($file in 'tld.exe','SkyRoom.txt','UserData/settings','Mods/ModComponent.json','Mods/FrostBoundClient.json','Mods/SkyCoopClient.json','MelonLoader/test') {
    Set-Content "$test/$file" 'keep'
}
function Install-TestMod {
    foreach ($file in 'FrostBoundClient.dll','FrostBoundServer.dll','FrostBound.modcomponent','skycoop') {
        Set-Content "$test/Mods/$file" 'mod'
    }
}
Install-TestMod
if (![ModRemoval]::CanRemoveLoader($test)) { throw 'Clean install not recognized' }
foreach ($file in 'Mods/Another.dll','Mods/another.modcomponent','Plugins/Other.dll','UserLibs/Other.dll','winhttp.dll') {
    $path = "$test/$file"
    if ($file -eq 'winhttp.dll') { Move-Item $path "$test/original" }
    Set-Content $path 'other'
    if ([ModRemoval]::CanRemoveLoader($test)) { throw "Missed $file" }
    try { [ModRemoval]::Run($test,$true); throw 'Unsafe removal permitted' } catch [Management.Automation.MethodInvocationException] {}
    $backup = [ModRemoval]::Run($test,$false)
    if ([ModRemoval]::Present($test) -or (Get-Content $path) -ne 'other' -or !(Test-Path "$test/Mods/ModSettings.dll") -or !(Test-Path "$test/MelonLoader/test") -or !(Test-Path "$test/winhttp.dll")) { throw "Failed shared install $file" }
    Move-Item $path "$backup/other"
    if ($file -eq 'winhttp.dll') { Move-Item "$test/original" $path }
    Install-TestMod
}
$lock = [IO.File]::OpenRead("$test/Mods/FrostBoundServer.dll")
try {
    try { [ModRemoval]::Run($test,$true); throw 'Lock ignored' } catch [Management.Automation.MethodInvocationException] {
        if ($_.Exception.Message -notmatch 'rolled back') { throw }
    }
    if ((Get-Content "$test/Mods/FrostBoundClient.dll") -ne 'mod') { throw 'Rollback failed' }
} finally { $lock.Dispose() }
$backup = [ModRemoval]::Run($test,$true)
foreach ($file in 'Mods/FrostBoundClient.dll','Mods/FrostBoundServer.dll','Mods/skycoop','Mods/FrostBound.modcomponent','MelonLoader','winhttp.dll','Mods/ModComponent.dll','Plugins/AudioCore.dll','UserLibs/NAudio.Core.dll','Mods/SkyModData') {
    if ((Test-Path "$test/$file") -or !(Test-Path "$backup/$file")) { throw "Failed removal $file" }
}
foreach ($file in 'tld.exe','SkyRoom.txt','UserData/settings') {
    if ((Get-Content "$test/$file") -ne 'keep') { throw "Changed $file" }
}
Write-Output 'Solo, shared, modified proxy, recheck, rollback and preservation checks passed.'

# Exercise the Windows uninstaller decision without changing the registered game directory.
Add-Type -AssemblyName System.Windows.Forms
$ask = [ModRemoval].Assembly.GetType('Launcher').GetMethod('AskToRemove',[Reflection.BindingFlags]'NonPublic,Static')
$unexpected = [Func[string,Windows.Forms.DialogResult]]{ throw 'Unexpected prompt' }
if ($ask.Invoke($null,@($test,$true,$unexpected)) -ne 0) { throw 'Missing mod blocked launcher removal' }
Install-TestMod
$cancel = [Func[string,Windows.Forms.DialogResult]]{ param($message)
    if (!$message.Contains($test) -or !$message.Contains('FrostBound modunu')) { throw 'Wrong Turkish prompt' }
    return [Windows.Forms.DialogResult]::Cancel
}
$no = [Func[string,Windows.Forms.DialogResult]]{ param($message)
    if (!$message.Contains('Do you also')) { throw 'Wrong English prompt' }
    return [Windows.Forms.DialogResult]::No
}
$yes = [Func[string,Windows.Forms.DialogResult]]{ return [Windows.Forms.DialogResult]::Yes }
if ($ask.Invoke($null,@($test,$true,$cancel)) -ne 1 -or ![ModRemoval]::Present($test)) { throw 'Cancel failed' }
if ($ask.Invoke($null,@($test,$false,$no)) -ne 0 -or ![ModRemoval]::Present($test)) { throw 'No failed' }
Move-Item "$backup/MelonLoader" "$test/MelonLoader"
Set-Content "$test/Mods/Other.dll" 'keep'
if ($ask.Invoke($null,@($test,$true,$yes)) -ne 0 -or [ModRemoval]::Present($test) -or !(Test-Path "$test/MelonLoader/test")) { throw 'Shared Yes failed' }
Move-Item "$test/Mods/Other.dll" "$backup/Other.dll"
Install-TestMod
if ($ask.Invoke($null,@($test,$false,$yes)) -ne 0 -or [ModRemoval]::Present($test) -or (Test-Path "$test/MelonLoader")) { throw 'Solo Yes failed' }
Write-Output 'Windows uninstall prompt checks passed.'

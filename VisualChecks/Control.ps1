[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateSet('status','screenshot','viewer-shot','give-flashlight','night','day','match','hold','match-off','match-on','empty','flare-off','flare-on',
        'torch-off','torch-on','lantern-off','lantern-on','flashlight-off','flashlight-on','flashlight-high','stop',
        'rifle','revolver','bow','flaregun','stone','noisemaker','spray','spray-glyph','stim','hatchet','hatchet-improvised',
        'knife','knife-improvised','jeremiah-knife','scrap-knife','hammer','prybar','rabbit',
        'pack-matches','blue-flare','long-flashlight','spelunker','bow-shot','bow-loop')]
    [string]$Action = 'status',
    [string]$Run
)
$ErrorActionPreference = 'Stop'
$folder = Join-Path (Split-Path -Parent $PSScriptRoot) 'Output\VisualChecks'
$rooms = @(Get-ChildItem -LiteralPath $folder -Directory -Filter '20*' |
    Where-Object { (!$Run -or $_.Name -eq $Run) -and (Test-Path -LiteralPath (Join-Path $_.FullName 'active')) })
if ($rooms.Count -ne 1) {
    $rooms | ForEach-Object { Write-Host $_.Name }
    throw 'Select one running local preview with -Run. Start a room with VisualChecks\Run.ps1 -Live.'
}
$path = $rooms[0].FullName
if ($Action -eq 'status') {
    Get-Content -LiteralPath (Join-Path $path 'host.log') -Tail 8
} elseif ($Action -eq 'give-flashlight') {
    [IO.File]::WriteAllText((Join-Path $path 'give-flashlight'), '1')
    Write-Host "Requested a charged flashlight for the viewer in $($rooms[0].Name)"
} elseif ($Action -in 'screenshot','viewer-shot') {
    $id = [guid]::NewGuid().ToString('N')
    $role = if ($Action -eq 'viewer-shot') { 'A' } else { 'B' }
    $image = Join-Path $path "$role\camera-$id.png"
    $temp = Join-Path $path "$id.tmp"
    [IO.File]::WriteAllText($temp, $id)
    [IO.File]::Move($temp, (Join-Path $path $Action.ToLowerInvariant()))
    for ($i = 0; $i -lt 150; $i++) {
        if ([IO.File]::Exists($image)) { Write-Output $image; return }
        if (![IO.File]::Exists((Join-Path $path 'active'))) { break }
        Start-Sleep -Milliseconds 100
    }
    throw 'No screenshot received. Check the live room and host.log.'
} elseif ($Action -eq 'stop') {
    [IO.File]::WriteAllText((Join-Path $path 'stop'), '1')
} else {
    $nonce = [guid]::NewGuid().ToString('N')
    $lighting = $Action -in 'night','day'
    $file = if ($lighting) { Join-Path $path 'lighting.txt' } else { Join-Path $path 'command.txt' }
    $temp = Join-Path $path "$nonce.tmp"
    $value = $Action.ToLowerInvariant()
    if (!$lighting) { $value += " $nonce" }
    [IO.File]::WriteAllText($temp, $value)
    if ([IO.File]::Exists($file)) { [IO.File]::Replace($temp, $file, [System.Management.Automation.Language.NullString]::Value) }
    else { [IO.File]::Move($temp, $file) }
    Write-Host "Requested $Action in $($rooms[0].Name)"
}

#requires -Version 7
param(
    [ValidateRange(0, 100)][int]$MinimumScore = 90,
    [string]$Compiler,
    [switch]$IntegrationOnly
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$root = Split-Path $PSScriptRoot
$runtime = Join-Path $root 'runtime/MelonLoader/Dependencies/dotnet/dotnet.exe'
$report = Join-Path $root 'Output/mutation-results.md'
$scratch = Join-Path ([IO.Path]::GetTempPath()) "FrostBound-mutation-$([guid]::NewGuid().ToString('N'))"
$summary = $env:GITHUB_STEP_SUMMARY
if ($Compiler) { $Compiler = (Resolve-Path $Compiler).Path }

# Each replacement must match exactly once in the production source linked by Checks.
$cases = @(
    @('WorkTiming', 'Client.WorkTiming', 'hours > 0', 'hours >= 0'),
    @('WorkTiming', 'Client.WorkTiming', 'duration > 0', 'duration >= 0'),
    @('WorkTiming', 'Client.WorkTiming', 'elapsed >= 0', 'elapsed > 0'),
    @('WorkTiming', 'Client.WorkTiming', 'elapsed / duration', 'elapsed * duration'),
    @('WorkTiming', 'Client.WorkTiming', 'Duration - Elapsed', 'Duration + Elapsed'),
    @('WorkTiming', 'Client.WorkTiming', 'Math.Min(after, Duration)', 'after'),
    @('ExitSave', 'Client.ExitSaving', 'now >= deadline', 'now > deadline'),
    @('ExitSave', 'Client.ExitSaving', 'now + 30_000', 'now - 30_000'),
    @('ExitSave', 'Client.ExitSaving', 'Phase.Saved && !busy', 'Phase.Saved || !busy'),
    @('ExitSave', 'Client.ExitSaving', 'Phase.Queued || busy', 'Phase.Queued && busy'),
    @('ExitSave', 'Client.ExitSaving', 'if (phase == Phase.Saving)', 'if (phase != Phase.Saving)'),
    @('PickupReservations', 'Inventory.Reservations', 'string.IsNullOrEmpty(gear)', 'false'),
    @('PickupReservations', 'Inventory.Reservations', 'p.Scene == scene &&', 'p.Scene == scene ||'),
    @('PickupReservations', 'Inventory.Reservations', 'p.Peer != peer', 'p.Peer == peer'),
    @('PickupReservations', 'Inventory.Reservations', 'p.Scene != scene', 'p.Scene == scene'),
    @('PickupReservations', 'Inventory.Reservations', 'pending.Remove(token);', ''),
    @('PickupReservations', 'Inventory.Reservations', 'x.Value.Peer == peer', 'x.Value.Peer != peer'),
    @('Packet', 'Client.ClothingPackets', '(appearance & 2) != 0', '(appearance & 1) != 0'),
    @('MatchMotion', 'Client.MatchMotion', 'lit && elapsed >= .09f', 'lit && elapsed >= 0f'),
    @('BowMotion', 'Network.Bow', 'FollowThrough = Draw;', 'FollowThrough = 0;'),
    @('TransitionIdentity', 'Network.CabinTeleport', '? returnRegion : destination', '? destination : destination'),
    @('RunCycle', 'Client.Running', 'Speed - 3.6f', 'Speed + 3.6f'),
    @('RosterState', 'Client.TabPointer', 'Open && host', 'Open != host'),
    @('TransitionIdentity', 'Scenes.CabinIdentity', 'value * 10f', 'value / 10f'),
    @('DataStr', 'World.Wildlife', 'saveData.NextRespawnAllowed = m_NextRespawnAllowed;', 'saveData.NextRespawnAllowed = 0;'),
    @('DataStr', 'World.Persistence', 'm_ElapsedInGameHours < Harvestable.m_RespawnIn', 'm_ElapsedInGameHours > Harvestable.m_RespawnIn'),
    @('FilesManager', 'World.CharacterIdentity', 'slot, label, StringComparison.OrdinalIgnoreCase', 'slot, label, StringComparison.Ordinal'),
    @('Server', 'World.CharacterIdentity', 'data.WorldName = m_Config.m_WorldName;', 'data.WorldName = m_Config.m_ServerName;'),
    @('ServerHandle', 'Inventory.ConcurrentPickup', 'server.Pickups.Reserve(client.Id, scene, guid)', 'server.Pickups.Reserve(client.Id, scene, guid + client.Id)'),
    @('Server', 'Inventory.DisconnectAndRejoin', 'Pickups.Cancel(peer.Id);', ''),
    @('PlayerCommands', 'Network.RosterAndTeleport', 'p.m_PlayerName.Equals(name, StringComparison.OrdinalIgnoreCase)', 'p.m_PlayerName.Equals(name, StringComparison.Ordinal)'),
    @('DataStr', 'Network.SandboxPve', 'Inst.m_PVP = PVP;', 'Inst.m_PVP = !PVP;'),
    @('TransitionIdentity', 'Network.CabinTeleport', 'direct = true;', 'direct = false;'),
    @('PlayerCommands', 'Network.RegionTeleport', 'w.Put(target.m_Scene);', 'w.Put(me.m_Scene);'),
    @('HeldGear', 'Network.FlareLight', 'next == previous', 'next.Name == previous.Name'),
    @('HeldGear', 'Network.MatchLight', '=> HandLight.Match,', '=> HandLight.None,'),
    @('HeldGear', 'Network.TorchAndLantern', '=> HandLight.Torch,', '=> HandLight.None,'),
    @('HeldGear', 'Network.Flashlight', 'Variant == 2', 'Variant == 3'),
    @('HeldGear', 'Network.HeldPoses', '93 - pitch', '93 + pitch'),
    @('ServerHandle', 'Network.StoveDoor', 'stoveGuid: stoveGuid', 'stoveGuid: ""'),
    @('HeldGear', 'Network.HeldPoses', '? GearHandPose.GenericHold', '? GearHandPose.None'),
    @('PlayerCommands', 'Network.ReliableDelivery', "w.Put(connection.Peer.RoundTripTime);`n        peer.Send(w, DeliveryMethod.ReliableOrdered);", "w.Put(connection.Peer.RoundTripTime);`n        peer.Send(w, DeliveryMethod.Unreliable);"),
    @('WorkTiming', 'Time.BreakdownDisplay', 'SecondsLeft % 60', 'SecondsLeft / 60'),
    @('BreakdownIdentity', 'Time.BreakdownDisplay', 'x * 100', 'x * 10'),
    @('Timeline', 'Time.SharedSleep', 'TimeScale = DataStr.c_SpeedUpTimeScale;', 'TimeScale = 1;'),
    @('SteamInvite', 'Steam.Invites', 'players < RoomTransport.Capacity', 'players <= RoomTransport.Capacity'),
    @('SteamInvite', 'Steam.InviteResolution', 'row.Id == id', 'row.Id != id'),
    @('RoomTransport', 'Steam.Room', 'code.Replace("-", "")', 'code')
)

function Invoke-Scenario([string]$name) {
    $xmlPath = 'Output/integration-results.xml'
    if (Test-Path $xmlPath) { Remove-Item -LiteralPath $xmlPath }
    $filters = @()
    if ($name) { $filters += $name }
    $log = & $runtime 'Checks/bin/Release/net6.0/FrostBound.IntegrationTests.dll' @filters 2>&1
    $code = $LASTEXITCODE
    if ($code -notin 0,1 -or !(Test-Path $xmlPath)) { throw "$name failed to run: $log" }
    $suite = ([xml](Get-Content $xmlPath -Raw)).testsuite
    if (!$name) {
        if ($code -or $suite.failures -ne '0') { throw "Baseline failed: $log" }
        return $suite.testcase | ForEach-Object { $_.name }
    }
    if ($suite.tests -ne '1' -or $suite.testcase.name -cne $name -or
        $suite.failures -ne "$code" -or [bool]$suite.testcase.failure -ne [bool]$code) {
        throw "Unexpected test result for $name on exit $code"
    }
    if ($code) { return "FAIL $name $($suite.testcase.failure.message)" }
}

New-Item -ItemType Directory -Force (Split-Path $report) | Out-Null
if (Test-Path $report) { Remove-Item -LiteralPath $report }
New-Item -ItemType Directory -Path "$scratch/Checks" | Out-Null
Push-Location $scratch
try {
    # Keep expected failures out of the real JUnit report and Actions annotations.
    $actions = $env:GITHUB_ACTIONS
    $env:GITHUB_ACTIONS = $null
    $env:GITHUB_STEP_SUMMARY = $null
    New-Item -ItemType Directory FrostBoundServer,FrostBoundClient,runtime/Mods | Out-Null
    Copy-Item "$root/runtime/Mods/SkyModData" runtime/Mods -Recurse
    Copy-Item "$PSScriptRoot/*.cs","$PSScriptRoot/*.csproj" Checks
    Copy-Item "$root/FrostBoundServer/*.cs","$root/FrostBoundServer/*.csproj" FrostBoundServer
    Copy-Item "$root/FrostBoundServer/Properties" FrostBoundServer -Recurse
    Copy-Item "$root/FrostBoundClient/*.cs" FrostBoundClient
    dotnet build Checks -c Release -p:UseSharedCompilation=false -clp:ErrorsOnly
    if ($LASTEXITCODE) { throw 'Baseline build failed' }
    $scenarios = @(Invoke-Scenario)
    $mapped = @($cases | ForEach-Object { $_[1] } | Sort-Object -Unique)
    $missing = Compare-Object $scenarios $mapped -CaseSensitive
    if ($missing) {
        throw "Scenario and mutation lists differ: $($missing.InputObject -join ', ')"
    }

    $results = foreach ($case in $cases) {
        $file, $scenario, $before, $after = $case
        $path = (Resolve-Path "FrostBound*/$file.cs").Path
        $source = [IO.File]::ReadAllText($path).Replace("`r`n", "`n")
        if ([regex]::Matches($source, [regex]::Escape($before)).Count -ne 1) {
            throw "Update stale or ambiguous mutation in ${file}.cs: $before"
        }
        [IO.File]::WriteAllText($path, $source.Replace($before, $after))
        $build = dotnet build Checks -c Release --no-restore -p:UseSharedCompilation=false -clp:ErrorsOnly
        if ($LASTEXITCODE) { throw "Mutation failed to compile: $before $build" }
        $failure = Invoke-Scenario $scenario
        [IO.File]::WriteAllText($path, $source)
        $result = if ($failure) { 'Killed' } else { 'Survived' }
        Write-Host "$result $scenario ($before -> $after)"
        [pscustomobject]@{ Name=$scenario; File="$file.cs"; Before=$before; After=$after; Result=$result }
    }
    if (!$IntegrationOnly) {
        $results += & "$PSScriptRoot/ToolMutations.ps1" -Compiler $Compiler
    }
    $killed = @($results | Where-Object Result -eq 'Killed').Count
    $score = 100 * $killed / $results.Count
    $title = "Mutation score: $([Math]::Round($score, 2))% ($killed/$($results.Count) killed, minimum $MinimumScore%)"
    Write-Host $title
    $lines = @(
        "### $title"
        ''
        "Integration scenarios covered: $($mapped.Count)/$($scenarios.Count)"
        if ($IntegrationOnly) { 'Integration only' }
        ''
        '| Group | Killed | Total | Score |'
        '|---|---:|---:|---:|'
        foreach ($group in ($results | Group-Object { $_.Name.Split('.')[0] })) {
            $hits = @($group.Group | Where-Object Result -eq 'Killed').Count
            "| $($group.Name) | $hits | $($group.Count) | $([Math]::Round(100 * $hits / $group.Count, 2))% |"
        }
        ''
        '| Scenario or suite | Source | Original | Replacement | Result |'
        '|---|---|---|---|---|'
        foreach ($row in $results) {
            $before = $row.Before.Replace('|','\|') -replace '\n +', ' '
            $after = $row.After.Replace('|','\|') -replace '\n +', ' '
            '| {0} | {1} | `{2}` | `{3}` | {4} |' -f $row.Name, $row.File, $before, $after, $row.Result
        }
    )
    Set-Content $report $lines
    if ($summary) { Add-Content $summary $lines }
    if ($score -lt $MinimumScore) { throw $title }
}
finally {
    $env:GITHUB_STEP_SUMMARY = $summary
    $env:GITHUB_ACTIONS = $actions
    Pop-Location
    Remove-Item -LiteralPath $scratch -Recurse -Force
}
# Actions checks LASTEXITCODE even when the last mutant failed as expected.
exit 0

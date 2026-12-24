param([string]$GameFolder)
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
$assembly = [Reflection.Assembly]::LoadFile("$pwd\Output\FrostBound-Launcher.exe")
$relay = $assembly.GetType('RelayCheck',$true)
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$classify = $relay.GetMethod('Classify',$flags)
$run = $relay.GetMethod('Run',$flags)
$label = $relay.GetMethod('Label',$flags)
foreach ($n in -102,-101,-100,-10,0,1,2,3,100) {
    $expected = if ($n -eq 100) { 'Ready' } elseif ($n -le -100) { 'Unavailable' } else { 'Checking' }
    $actual = $classify.Invoke($null,@($n))
    if ($actual.ToString() -ne $expected) { throw "Unexpected result for $n" }
}
$token = [Threading.CancellationToken]::None
$test = New-Item -ItemType Directory -Path ("stage\"+[guid]::NewGuid().ToString('N')+' check')
$state = $run.Invoke($null,@($test.FullName,$token))
if ($state.ToString() -ne 'NoGame') { throw "Expected NoGame, got $state" }
Set-Content -LiteralPath "$test\tld.exe" -Value 'placeholder'
if (!(Get-Process tld -ErrorAction SilentlyContinue)) {
    $dir = New-Item -ItemType Directory -Path "$test\tld_Data\Plugins\x86_64"
    Set-Content -LiteralPath "$dir\steam_api64.dll" -Value 'placeholder'
    $state = $run.Invoke($null,@($test.FullName,$token))
    if ($state.ToString() -ne 'Unsupported') { throw "Expected Unsupported, got $state" }
}
$state = $run.Invoke($null,@($test.FullName,[Threading.CancellationToken]::new($true)))
if ($state.ToString() -ne 'Unknown') { throw 'Cancelled check unexpectedly completed' }
Write-Output 'Relay status mapping, missing game, cancellation and helper checks passed.'
if ($GameFolder) {
    $state = $run.Invoke($null,@($GameFolder,$token))
    Write-Output $label.Invoke($null,@($state))
    if ($state.ToString() -in 'Unknown','Checking','NoGame','Unsupported') { throw "Could not verify helper on game folder ($state)" }
}

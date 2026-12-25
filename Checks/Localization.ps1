# Run with PowerShell 7 after building the client. No Steam or game process required.
param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$client = "$PSScriptRoot/../Output/$Configuration/FrostBoundClient.dll"
$assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($client))
$resolve = $assembly.GetType('FrostBound.ModTranslations').GetMethod(
    'Resolve', [Reflection.BindingFlags]'NonPublic,Static')

foreach ($language in 'English','Turkish','German','Russian','French') {
    $stream = $assembly.GetManifestResourceStream("FrostBound.Localization.$language.json")
    $reader = [IO.StreamReader]::new($stream)
    try { $entries = $reader.ReadToEnd() | ConvertFrom-Json -AsHashtable }
    finally { $reader.Dispose() }
    if ($language -eq 'English') { $source = $entries }
    if (!$entries.Count -or $entries.Count -ne $source.Count) { throw "Incorrect entry count for $language" }
    foreach ($key in $source.Keys) {
        $value = $entries[$key]
        if ([string]::IsNullOrWhiteSpace($value)) { throw "Missing $language translation for $key" }
        $gameLanguage = if ($language -eq 'French') { 'French (France)' } else { $language }
        if ($resolve.Invoke($null, @($key, $gameLanguage)) -cne $value) { throw "Lookup failed for $language / $key" }
        if ($source[$key].Contains('{0}') -and !([string]::Format($value, 'Player42')).Contains('Player42')) {
            throw "Missing substitution for $language / $key"
        }
    }
    Write-Output "$language passed ($($entries.Count) entries)"
}
if ($resolve.Invoke($null, @('GAMEPLAY_Host','Unsupported')) -cne $source['GAMEPLAY_Host'] -or
    $resolve.Invoke($null, @('Unknown message','Turkish')) -cne 'Unknown message') {
    throw 'Fallback failed'
}

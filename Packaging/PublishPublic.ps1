# Mirror the selected alpha installer and its player-facing release notes.
[CmdletBinding(SupportsShouldProcess)]
param([Parameter(Mandatory)][ValidatePattern('^v0\.\d+\.\d+-alpha\.[1-9]\d*$')][string]$Tag)

$ErrorActionPreference = 'Stop'
$source = 'Legion64/FrostBound'
$target = 'Legion64/FrostBound-Releases'
function Get-ReleaseData([string]$Path) {
    $result = gh api $Path
    if ($LASTEXITCODE) { throw "Cannot read $Path" }
    $result | ConvertFrom-Json
}

$release = Get-ReleaseData "repos/$source/releases/tags/$Tag"
if ($release.tag_name -cne $Tag -or $release.draft -or !$release.prerelease) {
    throw 'Expected an alpha prerelease'
}
$name = "FrostBound-$($tag.Substring(1))-Full-Windows-x64.exe"
$assets = @($release.assets | Where-Object name -CEQ $name)
if ($assets.Count -ne 1 -or $assets[0].digest -notmatch '^sha256:[a-f0-9]{64}$') {
    throw "Missing installer or digest for $tag"
}
$digest = $assets[0].digest
$existing = Get-ReleaseData "repos/$target/releases?per_page=100" | Where-Object tag_name -eq $tag
if ($existing) {
    if ($existing.draft -or !($existing.assets | Where-Object { $_.name -ceq $name -and $_.digest -eq $digest })) {
        throw "Inspect the existing public repository release for $tag"
    }
    Write-Output $existing.html_url
    return
}
if (!$PSCmdlet.ShouldProcess($target, "Publish $name and release notes")) { return }
$dir = (New-Item -ItemType Directory -Path "$PSScriptRoot/../stage/public-$([guid]::NewGuid())" -Force).FullName
gh release download $tag -R $source -p $name -D $dir
if ($LASTEXITCODE) { throw 'Download failed' }
$file = Join-Path $dir $name
if ("sha256:$((Get-FileHash $file).Hash)" -ne $digest) { throw 'Digest mismatch' }
Add-Type -AssemblyName System.IO.Compression
$assembly = [Reflection.Assembly]::LoadFile($file)
$zip = [IO.Compression.ZipArchive]::new($assembly.GetManifestResourceStream('payload'))
try {
    if (!$zip.Entries.Count -or ($zip.Entries.FullName -match '(FrostBound|[^/]*Room)\.txt|\.pem$|\.key$|\.env$')) {
        throw 'Empty payload or private configuration detected'
    }
} finally { $zip.Dispose() }
$notes = Join-Path $dir 'Release.md'
Set-Content -LiteralPath $notes -Value $release.body -Encoding utf8
gh release create $tag -R $target $file --notes-file $notes --title "FrostBound $tag | Full installer" --prerelease --latest=false
if ($LASTEXITCODE) { throw 'Publication failed' }
$published = Get-ReleaseData "repos/$target/releases/tags/$tag"
if (!($published.assets | Where-Object { $_.name -ceq $name -and $_.digest -eq $digest })) {
    throw 'Public installer verification failed'
}

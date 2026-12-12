param([switch]$DevelopmentHarness)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -version '[17.0,18.0)' -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\Current\Bin\MSBuild.exe' | Select-Object -First 1
if (!$msbuild) { throw 'Install VS 2022 with UWP tools and SDK 22621' }
$out = Join-Path $PSScriptRoot "src\Probe\AppPackages\$([guid]::NewGuid())"
$harness = $DevelopmentHarness.IsPresent.ToString().ToLowerInvariant()
& $msbuild src\Probe\Probe.csproj /restore /t:Rebuild /p:Platform=x64 /p:Configuration=Release /p:AppxPackageSigningEnabled=false /p:GenerateAppxPackageOnBuild=true "/p:DevelopmentHarness=$harness" "/p:AppxPackageDir=$out\" /verbosity:minimal
if ($LASTEXITCODE) { throw "MSBuild failed ($LASTEXITCODE)" }
$package = Get-ChildItem $out -Recurse -Filter 'Probe_*_x64.msix' | Where-Object { $_.FullName -notmatch '\\Dependencies\\' } | Select-Object -First 1
if (!$package) { throw 'No fresh MSIX package found' }
$zip = [IO.Compression.ZipFile]::OpenRead($package.FullName)
try {
    foreach ($entry in 'AppxManifest.xml','Probe.exe','fixtures/index.html','fixtures/pattern.mp4','LICENSE.txt','Microsoft.Web.WebView2.Core.dll') {
        if (!$zip.GetEntry($entry)) { $zip.Entries.FullName | Write-Host; throw "Missing $entry" }
    }
    if (!$DevelopmentHarness) {
        if (!$zip.GetEntry('fixtures/playback.js') -or $zip.GetEntry('fixtures/popup.html')) {
            throw 'Candidate payload contains the wrong HTML fixture set'
        }
    } elseif (!$zip.GetEntry('fixtures/popup.html') -or $zip.GetEntry('fixtures/playback.js')) {
        throw 'Development harness payload contains the wrong HTML fixture set'
    }
    if ($zip.GetEntry('AppxSignature.p7x')) { throw 'Unexpected signature' }
    # Identify bundled code separately from Store-resolved frameworks for license review.
    $reader = [IO.StreamReader]::new($zip.GetEntry('AppxManifest.xml').Open())
    try { [xml] $manifest = $reader.ReadToEnd() } finally { $reader.Dispose() }
    if ($manifest.Package.Identity.ProcessorArchitecture -ne 'x64') { throw 'Expected x64' }
    if ($manifest.SelectNodes("//*[local-name()='Capabilities']/*").Count) { throw 'Unexpected capability' }
    foreach ($framework in $manifest.Package.Dependencies.PackageDependency) {
        Write-Host "Framework $($framework.Name) >= $($framework.MinVersion)"
    }
    foreach ($binary in $zip.Entries.FullName | Where-Object { $_ -match '\.(dll|exe|winmd)$' }) {
        Write-Host "Bundled $binary"
    }
    Write-Host "Verified unsigned x64 probe at $($package.FullName)"
} finally { $zip.Dispose() }

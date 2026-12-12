# Local validation only. This script signs a temporary copy for this test machine.
param([switch]$RunWack)
$ErrorActionPreference = 'Stop'
$probe = Get-ChildItem "$PSScriptRoot\..\src\Probe\AppPackages" -Recurse -Filter 'Probe_*_x64.msix' |
    Where-Object { $_.FullName -notmatch '\\Dependencies\\' } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (!$probe) { throw 'Build the unsigned x64 candidate first.' }
if (Get-AppxPackage -Name CouchBrowse.LocalProbe) { throw 'Remove the existing local probe before testing.' }
$kit = "${env:ProgramFiles(x86)}\Windows Kits\10"
$signTool = Join-Path $kit 'bin\10.0.22621.0\x64\signtool.exe'
$scratch = Join-Path $env:TEMP ("couchbrowse-test-" + [Guid]::NewGuid())
New-Item -ItemType Directory $scratch | Out-Null
$msix = Join-Path $scratch 'CouchBrowseLocal.msix'
Copy-Item $probe.FullName $msix
$certificate = $null
$smoke = 'Blocked before launch'
$wack = 'Not requested'
try {
    Write-Host "Windows $([Environment]::OSVersion.Version) | session $([Diagnostics.Process]::GetCurrentProcess().SessionId) | interactive $([Environment]::UserInteractive)"
    $certificate = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=CouchBrowseLocalProbe' -CertStoreLocation 'Cert:\CurrentUser\My' -NotAfter (Get-Date).AddDays(1)
    Export-Certificate -Cert $certificate -FilePath (Join-Path $scratch 'local.cer') | Out-Null
    Import-Certificate -FilePath (Join-Path $scratch 'local.cer') -CertStoreLocation 'Cert:\LocalMachine\TrustedPeople' | Out-Null
    & $signTool sign /fd SHA256 /sha1 $certificate.Thumbprint $msix
    if ($LASTEXITCODE) { throw "Local signing failed ($LASTEXITCODE)" }
    $deps = @(Get-ChildItem (Join-Path $probe.DirectoryName 'Dependencies') -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Extension -in '.appx', '.msix' -and $_.FullName -notmatch '\\(x86|arm|arm64)\\' -and $_.Name -notmatch '_(x86|arm|arm64)\.' } |
        Select-Object -ExpandProperty FullName)
    Write-Host "Local dependency packages $($deps.Count)"
    if ($deps.Count) { Add-AppxPackage -Path $msix -DependencyPath $deps }
    else { Add-AppxPackage -Path $msix }
    $package = Get-AppxPackage -Name CouchBrowse.LocalProbe
    if (!$package) { throw 'AppX deployment returned no installed candidate.' }
    Write-Host "Installed $($package.PackageFullName)"
    try {
        $smoke = 'Failed during execution'
        & "$PSScriptRoot\smoke-uwp.ps1" -Aumid "$($package.PackageFamilyName)!App"
        $smoke = 'Passed'
    } catch { Write-Warning "UWP smoke: $($_.Exception.Message)" }

    if ($RunWack) {
        $wack = 'Unavailable'
        $appcert = Join-Path $kit 'App Certification Kit\appcert.exe'
        if (Test-Path $appcert) {
            $wack = 'Failed or incomplete'
            $report = Join-Path $scratch 'cert.xml'
            & $appcert reset
            $certJob = Start-Process -FilePath $appcert -ArgumentList @('test', '-packagefullname', $package.PackageFullName, '-reportoutputpath', "`"$report`"") -PassThru
            if (!$certJob.WaitForExit(420000)) {
                Stop-Process -Id $certJob.Id
                Write-Warning 'WACK exceeded seven minutes'
            }
            if (Test-Path $report) {
                [xml]$xml = Get-Content -LiteralPath $report -Raw
                foreach ($test in $xml.SelectNodes("//*[local-name()='TEST']")) {
                    Write-Host ("WACK {0} {1}" -f $test.NAME, $test.RESULT)
                }
                $overall = $xml.SelectSingleNode("//*[local-name()='OVERALL_RESULT']")
                Write-Host "WACK overall $($overall.InnerText), exit code $($certJob.ExitCode)"
                if ($overall.InnerText -match '^PASS(ED)?$' -and $certJob.ExitCode -eq 0) { $wack = 'Passed' }
            } else { Write-Warning "WACK did not emit a report. Exit code $($certJob.ExitCode)" }
        }
    }
} catch {
    Write-Warning $_.Exception.Message
} finally {
    $localPackage = Get-AppxPackage -Name CouchBrowse.LocalProbe
    if ($localPackage) { Remove-AppxPackage -Package $localPackage.PackageFullName -ErrorAction Continue }
    if ($certificate) {
        Remove-Item "Cert:\LocalMachine\TrustedPeople\$($certificate.Thumbprint)" -ErrorAction SilentlyContinue
        Remove-Item "Cert:\CurrentUser\My\$($certificate.Thumbprint)" -ErrorAction SilentlyContinue
    }
    Remove-Item -LiteralPath $scratch -Recurse -Force
    Write-Host "UWP runtime smoke = $smoke"
    Write-Host "WACK = $wack"
}
if ($smoke -ne 'Passed' -or ($RunWack -and $wack -ne 'Passed')) { exit 1 }

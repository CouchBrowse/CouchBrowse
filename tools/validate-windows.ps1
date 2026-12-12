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
$package = $null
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
    $smoke = 'Failed during execution'
    $smokeOut = Join-Path $scratch 'smoke.txt'
    $smokeErrors = Join-Path $scratch 'smoke-errors.txt'
    $smokeJob = Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -PassThru -NoNewWindow `
        -ArgumentList @('-NoProfile', '-File', "`"$PSScriptRoot\smoke-uwp.ps1`"", '-Aumid', "$($package.PackageFamilyName)!App") `
        -RedirectStandardOutput $smokeOut -RedirectStandardError $smokeErrors
    $null = $smokeJob.Handle
    if (!$smokeJob.WaitForExit(85000)) {
        Stop-Process -Id $smokeJob.Id -Force -ErrorAction SilentlyContinue
        $smoke = 'Timed out'
    }
    $smokeLines = @(Get-Content -LiteralPath $smokeOut)
    $smokeLines | Write-Host
    Get-Content -LiteralPath $smokeErrors | Write-Host
    Write-Host "UWP smoke process exit code $($smokeJob.ExitCode)"
    if ($smokeJob.HasExited -and $smokeJob.ExitCode -eq 0 -and
        $smokeLines -contains 'UWP runtime verified: local page, advancing media, fullscreen controls, secondary and end session') {
        $smoke = 'Passed'
    }
} catch {
    Write-Warning "Local install or UWP launch: $($_.Exception.Message)"
}

try {
    if ($RunWack) {
        $wack = 'Unavailable'
        $appcert = Join-Path $kit 'App Certification Kit\appcert.exe'
        if (Test-Path $appcert) {
            $wack = 'Failed or incomplete'
            $report = Join-Path $scratch 'cert.xml'
            & $appcert reset
            if ($package) { $target = @('-packagefullname', $package.PackageFullName) }
            else { $target = @('-appxpackagepath', "`"$msix`"") }
            $certJob = Start-Process -FilePath $appcert -ArgumentList (@('test') + $target +
                @('-reportoutputpath', "`"$report`"")) -PassThru
            if (!$certJob.WaitForExit(420000)) {
                Stop-Process -Id $certJob.Id -Force -ErrorAction SilentlyContinue
                $wack = 'Timed out'
            }
            if (Test-Path $report) {
                [xml]$xml = Get-Content -LiteralPath $report -Raw
                $results = @(
                    foreach ($test in $xml.SelectNodes("//*[local-name()='TEST']")) {
                        $result = $test.SelectSingleNode("./*[local-name()='RESULT']")
                        $node = if ($result) { $result } else { $test }
                        $status = ''
                        foreach ($name in 'STATUS', 'RESULT', 'VALUE', 'OUTCOME') {
                            if ($node.HasAttribute($name)) { $status = $node.GetAttribute($name); break }
                        }
                        if (!$status -and $result) { $status = $result.InnerText.Trim() }
                        if (!$status) { $status = 'UNKNOWN' }
                        Write-Host "WACK $($test.GetAttribute('NAME')) [$status]"
                        if ($status -notmatch '^(PASS(ED)?|SKIP(PED)?|N/A|NOT APPLICABLE|NOTAPPLICABLE)$' -and $result) {
                            Write-Host "WACK result $($result.OuterXml.Substring(0, [Math]::Min(800, $result.OuterXml.Length)))"
                        }
                        $status
                    }
                )
                $overall = $xml.SelectSingleNode("//*[local-name()='OVERALL_RESULT']")
                if ($overall) { Write-Host "WACK explicit overall $($overall.OuterXml)" }
                $passed = @($results | Where-Object { $_ -match '^PASS(ED)?$' }).Count
                $other = @($results | Where-Object {
                    $_ -notmatch '^(PASS(ED)?|SKIP(PED)?|N/A|NOT APPLICABLE|NOTAPPLICABLE)$'
                }).Count
                Write-Host "WACK results $passed passed, $other failed or unrecognized, $($results.Count) total. Exit code $($certJob.ExitCode)"
                if ($wack -ne 'Timed out' -and $certJob.ExitCode -eq 0 -and $passed -gt 0 -and $other -eq 0 -and
                    (!$overall -or $overall.InnerText -match '^PASS(ED)?$' -or $overall.GetAttribute('STATUS') -match '^PASS(ED)?$')) {
                    $wack = 'Passed'
                }
            } else { Write-Warning "WACK did not emit a report. Exit code $($certJob.ExitCode)" }
        }
    }
} catch {
    Write-Warning "Windows App Certification Kit: $($_.Exception.Message)"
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

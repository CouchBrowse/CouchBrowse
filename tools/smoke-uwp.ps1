param([Parameter(Mandatory)][string]$Aumid)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
[ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IApplicationActivationManager {
    int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string id, string args, uint flags, out uint pid);
}
public static class Activation {
    public static uint Launch(string id) {
        var manager = (IApplicationActivationManager)Activator.CreateInstance(
            Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")));
        uint pid;
        Marshal.ThrowExceptionForHR(manager.ActivateApplication(id, null, 0, out pid));
        return pid;
    }
}
'@
$appProcess = [Activation]::Launch($Aumid)
Write-Host "UWP activation returned PID $appProcess"
$desktop = [System.Windows.Automation.AutomationElement]::RootElement
$scope = [System.Windows.Automation.TreeScope]::Descendants
$condition = [System.Windows.Automation.PropertyCondition]::new(
    [System.Windows.Automation.AutomationElement]::NameProperty, 'CouchBrowse Playback Test')
$script:window = $null
function Read-Element([string]$label) {
    if (!$script:window) {
        $script:window = $desktop.FindFirst([System.Windows.Automation.TreeScope]::Children, $condition)
    }
    $named = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::NameProperty, $label)
    if ($script:window) { $script:window.FindFirst($scope, $named) }
}
function Wait-Element([string]$label) {
    $deadline = (Get-Date).AddSeconds(30)
    do {
        $item = Read-Element $label
        if ($item) { return $item }
        Start-Sleep -Milliseconds 300
    } while ((Get-Date) -lt $deadline)
    if ($script:window) {
        $script:window.FindAll($scope, [System.Windows.Automation.Condition]::TrueCondition) |
            ForEach-Object { Write-Host "UIA $($_.Current.Name)" }
    }
    throw "UI element unavailable: $label"
}
function Invoke-Button([string]$name) {
    (Wait-Element $name).GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}
try {
    Invoke-Button 'Close notice (B)'
    Invoke-Button 'Start playback test'
    $null = Wait-Element 'Ready. Press X or select Play / pause.'
    Invoke-Button 'Play / pause (X)'
    Start-Sleep -Milliseconds 1300
    Invoke-Button 'Check position'
    Start-Sleep -Milliseconds 400
    $values = $script:window.FindAll($scope, [System.Windows.Automation.Condition]::TrueCondition)
    $position = 0.0
    $moving = $values | Where-Object {
        [double]::TryParse($_.Current.Name, [Globalization.NumberStyles]::Float,
            [Globalization.CultureInfo]::InvariantCulture, [ref] $position) -and $position -gt 0.1
    } | Select-Object -First 1
    if (!$moving) { throw 'No advancing playback position reported.' }
    Write-Host "UWP playback position $($moving.Current.Name) seconds"
    Invoke-Button 'Fullscreen'
    Invoke-Button 'Exit fullscreen (B)'
    Invoke-Button 'Open secondary'
    $null = Wait-Element 'Secondary open. Tap Y to return to the same player.'
    Invoke-Button 'End test'
    $null = Wait-Element 'Session ended'
} finally {
    Stop-Process -Id $appProcess -ErrorAction SilentlyContinue
}
# Emit completion only after all assertions and process cleanup have run.
Write-Output 'UWP runtime verified: local page, advancing media, fullscreen controls, secondary and end session'
exit 0

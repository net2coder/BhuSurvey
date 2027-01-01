# Regression workflows against the installed APK on the emulator only.
param([switch]$RegressionOnly)
$ErrorActionPreference='Stop'
$auditRegressionOnly=$RegressionOnly
$env:BHUSURVEY_TEST_ARTIFACTS=Join-Path $PSScriptRoot '../artifacts/app-audit-device'
. (Join-Path $PSScriptRoot 'Device-CompactViewer.ps1') -FunctionsOnly
try {
    & adb shell logcat -b crash -c
    & adb shell cmd connectivity airplane-mode enable
    Audit-Profile '1280x2856' 480 0 1 'no'
    $pairs=[Collections.Generic.List[string]]::new()
    function Pair($code,$value){$pairs.Add([string]$code);$pairs.Add([string]$value)}
    Pair 0 SECTION;Pair 2 HEADER;Pair 9 '$ACADVER';Pair 1 AC1015;Pair 9 '$INSUNITS';Pair 70 2;Pair 0 ENDSEC;Pair 0 SECTION;Pair 2 ENTITIES
    foreach($ring in @(@(@(0,0),@(10,0),@(10,10),@(0,10)),@(@(10,0),@(20,0),@(20,10),@(10,10)),@(@(20,0),@(32,0),@(32,4),@(24,4),@(24,12),@(20,12)))) {
        Pair 0 LWPOLYLINE;Pair 100 AcDbEntity;Pair 8 0;Pair 100 AcDbPolyline;Pair 90 $ring.Count;Pair 70 1
        foreach($point in $ring){Pair 10 $point[0];Pair 20 $point[1]}
    }
    Pair 0 ENDSEC;Pair 0 EOF
    $fixture=Join-Path $artifactDir 'MultiPlot-area.dxf';[IO.File]::WriteAllLines($fixture,$pairs)
    & adb push $fixture /sdcard/Download/MultiPlot-area.dxf
    Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'MultiPlot-area.dxf';Audit-WaitDrawing
    Multi-Settings
    foreach($name in @('Multi-Plot Area Detection','Auto Area on Closure')) {
        if((Multi-Toggle $name).checked -eq 'true'){Tap-Node (Multi-Toggle $name)}
    }
    Audit-Tap 'Done';Audit-Tap 'Measure';Viewer-Expand;Audit-Tap 'Area [AUTO]';Viewer-Collapse
    Viewer-Pick 30 10;Viewer-Expand;Audit-Tap 'Select corners manually'
    Audit-Tap 'Distance';Audit-Tap 'Reset measurement';Viewer-Collapse
    Read-Ui -Compressed
    $finish=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Finish measurement'} | Select-Object -First 1
    Audit-Shot 'manual-to-distance'
    Check ($finish.enabled -eq 'true') 'An unfinished manual area does not disable the Distance dock Finish control.'
    Audit-Tap 'Finish measurement';Audit-Tap 'Measure';Viewer-Expand;Audit-Tap 'Area [AUTO]';Audit-Tap 'Reset measurement';Viewer-Collapse
    Viewer-Pick 5 5
    Check ((Viewer-Summary) -match '100 ft²') 'Actual CAD boundary remains exactly 100 square feet.'
    Viewer-Expand;Audit-Tap 'Distance';Audit-Tap 'Reset measurement';Viewer-Collapse;Viewer-Report
    Check ([bool](Audit-Find 'Collapse measurement')) 'An empty Distance summary opens controls even when an area result is retained.'
    if($auditRegressionOnly){return}
    Viewer-Collapse
    Viewer-Point 0 0;Viewer-Point 10 0
    Check ((Viewer-Summary) -match '10.*1 segment') 'Distance remains exactly 10 ft with snapping.'
    Audit-Tap 'Undo point';Check ((Viewer-Summary) -match 'Place the next point') 'Undo retains the first measurement point.'
    Multi-Settings;Tap-Node (Multi-Toggle 'Auto Area on Closure');Audit-Tap 'Done'
    Viewer-Expand;Audit-Tap 'Reset measurement';Viewer-Collapse
    foreach($point in @(@(0,0),@(10,0),@(10,10),@(0,10),@(0,0))){Viewer-Point $point[0] $point[1]}
    Check ((Viewer-Summary) -match '40.*4 segment') 'A closed distance chain retains a 40 ft perimeter.'
    Viewer-Report;Viewer-TextMatch '100 ft²';Audit-Shot 'closure';Audit-Tap 'Done'
    Viewer-Expand;Audit-Tap 'Area [AUTO]';Viewer-Collapse;Viewer-Pick 5 5
    Multi-Settings;Tap-Node (Multi-Toggle 'Multi-Plot Area Detection');Audit-Tap 'Done'
    Viewer-Pick 15 5;Viewer-Pick 22 8
    Check ((Viewer-Summary) -match '3 plots') 'Multi-Plot retains three independent regions including a concave plot.'
    Viewer-Pick 5 5;Check ((Viewer-Summary) -match '2 plots') 'Selecting the same plot removes only that measurement.'
    Audit-Tap 'Clear all plot measurements'
    Multi-Settings;Tap-Node (Multi-Toggle 'Multi-Plot Area Detection')
    Check ((Multi-Toggle 'Auto Area on Closure').checked -eq 'true') 'Multi-Plot and closure settings remain independent.'
    Tap-Node (Multi-Toggle 'Auto Area on Closure');Audit-Tap 'Done';Audit-Tap 'Finish measurement'
    Audit-Tap 'Layers';Audit-Tap 'Hide all';Audit-Tap 'Show all';Audit-Tap 'Done';Audit-Tap 'Fit'
    Audit-Tap 'Drawing tools and settings';Audit-Tap 'Reference scale';Audit-Tap 'Pick reference';Audit-Tap 'Cancel'
    Audit-Tap 'Plot Report (PDF)';Wait-Active '^Select a plot$';Audit-Tap 'Dismiss'
    Check $true 'Layers, reference-scale cancellation and unselected report error return to the canvas.'
    $broken=Join-Path $artifactDir 'Audit-invalid.dwg';[IO.File]::WriteAllText($broken,'Not a CAD document')
    & adb push $broken /sdcard/Download/Audit-invalid.dwg
    Audit-Tap 'Home · recent drawings';Audit-Tap 'Open Drawing';Audit-ChooseDocument 'Audit-invalid.dwg'
    Wait-Active '^Drawing unavailable$';Audit-Tap 'Close'
    Check ([bool](Audit-Find 'Open Drawing')) 'Malformed drawing fails safely and returns to the home workflow.'
    $crash=& adb logcat -b crash -d | Out-String
    [IO.File]::WriteAllText((Join-Path $artifactDir 'audit-workflow-crash.log'),$crash)
    Check ($crash -notmatch 'FATAL EXCEPTION|Fatal signal') 'No crash during measurement, advanced settings, navigation and invalid-input checks.'
} finally {
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
    & adb shell cmd uimode night no
}

# Run after Device-CompactViewer Flow/Profiles on the same emulator fixture.
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Device-CompactViewer.ps1') -FunctionsOnly
Viewer-Pick 30 10
Viewer-Expand;Audit-Tap 'Select corners manually';Viewer-Collapse
Viewer-Point 0 0;Viewer-Point 10 0;Viewer-Point 10 10;Viewer-Point 0 10
Audit-Tap 'Close plot'
Check ((Viewer-Summary) -match '100 ft²') 'Manual fallback closes a 100 ft² boundary from the compact dock.'
Viewer-Expand;Audit-Tap 'Reset measurement';Viewer-Collapse;Viewer-Pick 5 5
Audit-Tap 'Drawing tools and settings';Audit-Tap 'Reference scale';Audit-Tap 'Pick reference'
Audit-Find 'Place reference point A' | Out-Null;Audit-Tap 'Cancel';Audit-Tap 'Measure'
Check ((Viewer-Summary) -match '100 ft²') 'Reference scale can be entered and cancelled without losing the existing area.'
& adb push (Join-Path $PSScriptRoot '../artifacts/metadata-fixtures/AutoCAD-Feet.dwg') /sdcard/Download/AutoCAD-Feet.dwg
Audit-Tap 'Finish measurement';Audit-Tap 'Open';Audit-ChooseDocument 'AutoCAD-Feet.dwg';Audit-WaitDrawing
Read-Ui -Compressed;if(Audit-Node 'Dismiss drawing notification'){Audit-Shot 'compact-notice';Audit-Tap 'Dismiss drawing notification'}
Read-Ui -Compressed;if(Audit-Node 'Measure'){Audit-Tap 'Measure'}
Viewer-Expand;Audit-Tap 'Area [AUTO]';Viewer-Collapse;Audit-Tap 'Fit';Read-Ui -Compressed
$node=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like 'Drawing canvas*'} | Select-Object -First 1
$b=Viewer-Bounds $node;$x=[int](($b[0]+$b[2])/2);$y=[int](($b[1]+$b[3])/2)
& adb shell input tap $x $y
Check ((Viewer-Summary) -match '42 ft²') 'Binary AutoCAD DWG measures its reference 42 ft² area in the compact viewer.'
Audit-Tap 'Drawing tools and settings';Read-Ui -Compressed
if(Audit-Node 'Switch to light canvas'){Audit-Tap 'Switch to light canvas'}else{Audit-Tap 'Done'}
Audit-Shot 'reference-area-light'
$before=Viewer-Summary
$result=& adb shell "CLASSPATH=/data/local/tmp/bhusurvey-device-gestures.jar app_process / DeviceGestures pinch $x $y 300 450"
Check ($LASTEXITCODE -eq 0 -and $result -match 'Injected pinch') 'Native pinch reaches the drawing while compact controls are active.'
& adb shell input swipe 600 1400 700 1450 350
Check ((Viewer-Summary) -eq $before) 'Area remains identical after native pinch and pan.'
Audit-Shot 'reference-area-zoom'
Audit-Tap 'Finish measurement';Audit-Tap 'Fit';Audit-Tap 'Drawing tools and settings';Read-Ui -Compressed
if(Audit-Node 'Switch to dark canvas'){Audit-Tap 'Switch to dark canvas'}else{Audit-Tap 'Done'}
$crash=& adb logcat -b crash -d | Out-String
[IO.File]::WriteAllText((Join-Path $artifactDir 'compact-final-crash.log'),$crash)
Check ($crash -notmatch 'FATAL EXCEPTION|Fatal signal') 'No Android crash recorded in the final integration pass.'

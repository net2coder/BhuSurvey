# Native Android regression checks at Pixel 9 Pro dimensions (1280x2856, density 480).
# Uses the public field sketch and Area-workflow.dxf; no user drawing is packaged.
param([switch]$SkipInstall,[switch]$AreaOnly)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
function Tap-Description([string]$description) {
    Read-Ui; Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq $description } | Select-Object -First 1)
}
function Menu-Action([string]$pattern) {
    Tap-Description 'Drawing tools and settings'; Wait-Text '^Drawing tools$'
    Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.text -match $pattern } | Select-Object -First 1)
}
function Capture([string]$name) { & adb exec-out screencap -p > (Join-Path $artifactDir "$name.png") }
if(!$SkipInstall) { & adb install -r (Join-Path $artifactDir 'BhuSurvey-Release.apk'); if($LASTEXITCODE){throw 'Install failed'} }
& adb shell wm size reset
& adb shell wm density reset
& adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
& adb shell cmd connectivity airplane-mode enable
& adb push (Join-Path $artifactDir 'Area-workflow.dxf') /sdcard/Download/Area-workflow.dxf | Out-Null
Restart-App
if(!$AreaOnly) {
& adb push (Join-Path $PSScriptRoot '../src/BhuSurvey.Android/Assets/Field-sketch.dxf') /sdcard/Download/BhuSurvey-reference.dxf | Out-Null
Open-DeviceFile 'BhuSurvey-reference.dxf'; Wait-Text '^Drawing units$'; Tap-Text 'Feet'; Tap-Text 'Apply'
Menu-Action '^Reference scale'; Tap-Text 'Reset to 1.0'
Tap-Text 'Measure'; Tap-Text 'Distance'; Tap-Description 'Reset measurement'; Tap-Text 'Fit'
& adb shell input tap 280 1718
& adb shell input tap 459 1718
Read-Ui
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Distance' -or $_.text -eq 'Area [AUTO]' }).Count -eq 2) 'Exactly two primary measurement modes'
Menu-Action '^Reference scale'; Tap-Text 'Pick reference'; Tap-Text 'Fit'
& adb shell input tap 280 1790
& adb shell input tap 459 1790
Wait-Text '^Known reference distance$'
Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.EditText' } | Select-Object -First 1)
& adb shell input text 126
& adb shell input keyevent 4
Tap-Text 'Apply scale'; Tap-Text 'Measure'; Wait-Text '^10'' 6"'
Check ($script:ui.OuterXml -match '15.909 kadi' -and $script:ui.OuterXml -match '×0.66') 'Reference calibrates to 10 feet 6 inches with kadi conversion'
& adb shell input tap 280 1718
Wait-Text '21'' 0"'
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.text -match '21'' 0"' }).Count -gt 0) 'Distance chain preserves running total'
Tap-Description 'Undo point'; Wait-Text '^10'' 6"'
Check ($script:ui.OuterXml -notmatch 'SEGMENT 2') 'Undo removes the last segment'
& adb shell cmd uimode night yes | Out-Null
Wait-Text '^10'' 6"'; Capture 'ui-distance-dark'
Check ($script:ui.OuterXml -match 'Distance') 'Theme recreation preserves active measurement'
Tap-Text 'Finish'
}
Open-DeviceFile 'Area-workflow.dxf'; Wait-Text '^Drawing units$'; Tap-Text 'Kadi · 0.66 feet'; Tap-Text 'Apply'
Tap-Text 'Measure'; Tap-Text 'Area [AUTO]'; Tap-Description 'Reset measurement'; Tap-Text 'Fit'
& adb shell input tap 140 1300
Wait-Text '^2300$'
Check ($script:ui.OuterXml -match '1 enclosed hole') 'Automatic area subtracts nested hole from plot'
Capture 'ui-auto-area-dark'
Tap-Text 'kadi²'; Wait-Text '^Area display unit$'; Tap-Text 'ft²'; Tap-Text 'Done'
Wait-Text '^1001.88$'
Check ($script:ui.OuterXml -match '1001.88') 'Area conversion squares the kadi-to-feet factor'
Tap-Text 'ft²'; Tap-Text 'kadi²'; Tap-Text 'Done'
& adb shell input tap 790 1390
Wait-Text '^1256.63706144'
Check ($script:ui.OuterXml -match 'Closed boundary detected') 'Circle uses analytic area, not its display polygon'
& adb shell input tap 1140 1390
Wait-Text '^Select corners manually$'
Check ($script:ui.OuterXml -match 'No closed boundary') 'Open boundary is rejected with manual fallback'
Tap-Text 'Select corners manually'; Tap-Text 'Fit'
& adb shell input tap 1046 1710
& adb shell input tap 1248 1710
& adb shell input tap 1248 1406
& adb shell input tap 1046 1406
Tap-Text 'Close plot'; Wait-Text '^2400$'
Check ($script:ui.OuterXml -match 'Manual boundary') 'Manual corner selection closes and measures the intended plot'
Capture 'ui-manual-dark'
& adb shell cmd uimode night no | Out-Null
Wait-Text '^2400$'; Capture 'ui-manual-light'
Check ($script:ui.OuterXml -match 'Manual boundary') 'Manual result survives theme recreation'
Tap-Text 'Finish'; Tap-Text 'Layers'; Wait-Text '^Drawing layers$'; Tap-Text 'Hide all'; Read-Ui
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.CheckBox' -and $_.checked -eq 'true' }).Count -eq 0) 'Hide all disables all layers'
Tap-Text 'Show all'; Read-Ui
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.CheckBox' -and $_.checked -eq 'false' }).Count -eq 0) 'Show all restores all layers'
Tap-Text 'Done'; Menu-Action '^Settings$'; Wait-Text '^Settings$'; Capture 'ui-settings-light'; Tap-Text 'Done'
Menu-Action '^Drawing properties'; Wait-Text '^Drawing properties$'
& adb shell input swipe 650 2200 650 950 400
Wait-Text '^Detailed geometry diagnostics$'; Tap-Text 'Detailed geometry diagnostics'; Wait-Text '^Drawing details & diagnostics$'
Check ($script:ui.OuterXml -match 'geometry items') 'Technical diagnostics are available in the dedicated details sheet'
Tap-Text 'Done'; Read-Ui
Check ($script:ui.OuterXml -notmatch 'geometry items') 'Primary workspace omits technical geometry counts'
& adb logcat -d -s BhuSurvey:E AndroidRuntime:E > (Join-Path $artifactDir 'ui-polish-errors.log')
'UI and measurement checks completed.'

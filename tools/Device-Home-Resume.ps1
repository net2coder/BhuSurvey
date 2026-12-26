# Checks exact delivered APK navigation: cold Open-with, recreation, and home scroll restoration.
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
function Description([string]$value) { Read-Ui; Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq $value } | Select-Object -First 1) }
& adb shell wm size reset; & adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
Restart-App
Start-Sleep -Seconds 1
for($attempt=0;$attempt -lt 4;$attempt++) {
    Description 'Search drawings'; Read-Ui
    if($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'All Drawings' }){break}
    Start-Sleep -Seconds 1
}
Wait-Text '^All Drawings$'
& adb shell input keyevent 123
& adb shell input keyevent --longpress 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67
& adb shell input text BhuSurvey-reference
& adb shell input keyevent 4
for($i=0;$i -lt 20;$i++) {
    Read-Ui
    $option=$script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Options for BhuSurvey-reference.dxf' } | Select-Object -First 1
    if(!$option){break}
    Tap-Node $option; Wait-Text '^Remove from recents$'; Tap-Text 'Remove from recents'
}
Description 'Back to home'
Open-DeviceFile 'BhuSurvey-reference.dxf'; Wait-Text '^Drawing units$'; Tap-Text 'Keep current'
Description 'Home · recent drawings'; Wait-Text '^Open Drawing$'
$row=& adb shell content query --uri content://media/external/file --projection _id:_display_name | Select-String '_display_name=BhuSurvey-reference.dxf' | Select-Object -Last 1
if(!$row -or $row -notmatch '_id=(\d+)'){throw 'The reference drawing must be in Downloads; run Device-Polish first.'}
$mediaId=$Matches[1]
& adb shell am force-stop app.bhusurvey.viewer
& adb shell am start -n app.bhusurvey.viewer/.MainActivity -a android.intent.action.VIEW -d "content://media/external/file/$mediaId" -t application/dxf -f 1 | Out-Null
Wait-Text '^(Drawing units|FIELD WORKSPACE)$'
Read-Ui
if($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Drawing units' }) { Tap-Text 'Keep current' }
Wait-Text '^FIELD WORKSPACE$'
Check ($script:ui.OuterXml -match 'BhuSurvey-reference.dxf') 'Cold Open-with intent imports a granted content URI'
Tap-Text 'Layers'; Wait-Text '^Drawing layers$'; Tap-Text 'Hide all'; Tap-Text 'Done'
Description 'Home · recent drawings'; Wait-Text '^Open Drawing$'
& adb shell cmd uimode night yes | Out-Null
Wait-Text '^Open Drawing$'
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'FIELD WORKSPACE' }).Count -eq 0) 'Theme recreation on Home does not replay the original Open-with intent'
Tap-Text 'BhuSurvey-reference.dxf'; Wait-Text '^FIELD WORKSPACE$'; Tap-Text 'Layers'; Wait-Text '^Drawing layers$'
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.CheckBox' -and $_.checked -eq 'true' }).Count -eq 0) 'Hidden layer state survives recreation and reopening'
Tap-Text 'Show all'; Tap-Text 'Done'; Description 'Home · recent drawings'; Wait-Text '^Open Drawing$'
& adb shell wm size 960x1920; & adb shell settings put system font_scale 1.3
Wait-Text '^Open Drawing$'
& adb shell input swipe 480 1500 480 1280 400
Read-Ui
$before=($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Recent drawings' } | Select-Object -First 1).bounds
if(!$before){throw 'Recent heading not visible in compact scrolled home'}
Tap-Text 'BhuSurvey-reference.dxf'; Wait-Text '^FIELD WORKSPACE$'
Description 'Home · recent drawings'; Wait-Text '^Open Drawing$'
$after=($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Recent drawings' } | Select-Object -First 1).bounds
Check ($before -eq $after) 'Home preserves its scroll position when the featured drawing returns'
& adb exec-out screencap -p > (Join-Path $artifactDir 'home-scroll-restored.png')
& adb shell wm size reset; & adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
Wait-Text '^Open Drawing$'
Description 'Search drawings'; Wait-Text '^All Drawings$'
& adb shell input text zz-no-result
& adb shell input keyevent 4
Wait-Text '^No matching drawings'
Check ($script:ui.OuterXml -match 'No matching drawings') 'The final phone APK searches the persisted library'
Description 'Back to home'; Wait-Text '^Open Drawing$'
Description 'Search drawings'; Wait-Text '^All Drawings$'
& adb shell input keyevent 123
& adb shell input keyevent --longpress 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67
& adb shell input text BhuSurvey-reference
& adb shell input keyevent 4
Wait-Text '^1 drawing'
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'BhuSurvey-reference.dxf' }).Count -eq 1) 'Picker and Open-with URIs share one recent entry for the same local file'
Description 'Back to home'; Wait-Text '^Open Drawing$'

# Home/recent-file lifecycle checks. Only the Home-Test-* fixtures created here are moved/deleted.
param([switch]$SkipInstall)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
function Description([string]$value) { Read-Ui; Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq $value } | Select-Object -First 1) }
function Home { Description 'Home · recent drawings'; Wait-Text '^CONTINUE WORKING$' }
function Restart-Home { & adb shell am force-stop app.bhusurvey.viewer; & adb shell am start -n app.bhusurvey.viewer/.MainActivity | Out-Null; Wait-Text '^Open Drawing$' }
function Choose-Document([string]$name) {
    Read-Ui
    if($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Show roots' }) { Description 'Show roots'; Wait-Text '^Downloads$'; Tap-Text 'Downloads' }
    Read-Ui
    if(!($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq $name })) {
        Description 'Search'; & adb shell input text ($name.Replace('.dxf','')); & adb shell input keyevent 66
    }
    Wait-Text ('^'+[regex]::Escape($name)+'$'); Tap-Text $name
    Wait-Text '^(Drawing units|FIELD WORKSPACE)$'
    Read-Ui
    if($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Drawing units' }) {
        if($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Keep current' }) { Tap-Text 'Keep current' }
        else { Tap-Text 'Kadi · 0.66 feet'; Tap-Text 'Apply' }
    }
    Wait-Text '^FIELD WORKSPACE$'
}
function Open-HomeFile([string]$name) { Tap-Text 'Open Drawing'; Choose-Document $name }
function Search-Library([string]$query) {
    Description 'Search drawings'; Wait-Text '^All Drawings$'
    Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.EditText' } | Select-Object -First 1)
    & adb shell input keyevent 123
    & adb shell input keyevent --longpress 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67
    & adb shell input text $query
    & adb shell input keyevent 4
    Read-Ui
}
if(!$SkipInstall) { & adb install -r --abi x86_64 (Join-Path $artifactDir 'BhuSurvey-Release.apk'); if($LASTEXITCODE){throw 'Install failed'} }
& adb shell wm size reset; & adb shell wm density reset; & adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
& adb shell cmd connectivity airplane-mode enable
Restart-Home
# Prior runs can leave distinct provider IDs after ADB replaces a fixture. Remove only
# this harness's history first; production/user drawings and settings are untouched.
Search-Library 'Home-Test-'
for($i=0;$i -lt 40;$i++) {
    Read-Ui
    $option=$script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -like 'Options for Home-Test-*' } | Select-Object -First 1
    if(!$option){break}
    Tap-Node $option; Wait-Text '^Remove from recents$'; Tap-Text 'Remove from recents'
}
Description 'Back to home'
& adb push (Join-Path $PSScriptRoot '../src/BhuSurvey.Android/Assets/Field-sketch.dxf') /sdcard/Download/Home-Test-A.dxf | Out-Null
& adb push (Join-Path $artifactDir 'Area-workflow.dxf') /sdcard/Download/Home-Test-B.dxf | Out-Null
Restart-Home
Open-HomeFile 'Home-Test-A.dxf'
Tap-Text 'Measure'; Tap-Text 'Fit'
& adb shell input tap 280 1718; & adb shell input tap 459 1718
Read-Ui
$measurement=($script:ui.SelectNodes('//node') | Where-Object { $_.text -match 'kadi$' } | Select-Object -First 1).text
Check (![string]::IsNullOrWhiteSpace($measurement)) 'Fixture has a real measured distance'
Home; Restart-Home
Wait-Text '^Home-Test-A.dxf$'
Check ($script:ui.OuterXml -match 'CONTINUE WORKING') 'Restart identifies the last drawing in the featured card'
Tap-Text 'Home-Test-A.dxf'; Wait-Text '^Distance$'
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq $measurement }).Count -gt 0) 'One tap restores measurement and tool state after process restart'
Home
Open-HomeFile 'Home-Test-B.dxf'; Home
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Home-Test-A.dxf' }).Count -eq 1) 'Opening a second drawing retains the first recent row'
& adb exec-out screencap -p > (Join-Path $artifactDir 'home-recent-light.png')
Search-Library 'Home-Test-A'
Check ($script:ui.OuterXml -match '1 drawing') 'Library search filters real persisted records'
Tap-Text 'Home-Test-A.dxf'; Wait-Text '^Distance$'; Home
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Home-Test-A.dxf' }).Count -eq 1) 'Reopening updates ordering without creating duplicates'
Search-Library 'Home-Test-B'
Description 'Options for Home-Test-B.dxf'; Wait-Text '^Remove from recents$'; Tap-Text 'Remove from recents'
Wait-Text '^No matching drawings'
& adb shell test -f /sdcard/Download/Home-Test-B.dxf
Check ($LASTEXITCODE -eq 0) 'Remove from recents preserves the original drawing file'
Description 'Back to home'
# Delete only our disposable A fixture, then verify unavailable state and recovery.
& adb shell rm /sdcard/Download/Home-Test-A.dxf
Restart-Home
Wait-Text 'Unavailable'
Tap-Text 'Home-Test-A.dxf'; Wait-Text '^Drawing unavailable$'
Check ($script:ui.OuterXml -match 'Locate drawing') 'Deleted file exposes a clear recovery action'
& adb push (Join-Path $PSScriptRoot '../src/BhuSurvey.Android/Assets/Field-sketch.dxf') /sdcard/Download/Home-Test-Moved.dxf | Out-Null
Tap-Text 'Locate drawing'; Choose-Document 'Home-Test-Moved.dxf'; Wait-Text '^Distance$'
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq $measurement }).Count -gt 0) 'Locating identical moved bytes reconnects saved measurements'
Home
Check ($script:ui.OuterXml -notmatch 'Home-Test-A.dxf') 'Reconnected file replaces the stale URI record'
Open-HomeFile 'Home-Test-B.dxf'; Home
& adb shell cmd uimode night yes | Out-Null
Wait-Text '^CONTINUE WORKING$'
& adb exec-out screencap -p > (Join-Path $artifactDir 'home-recent-dark.png')
Search-Library 'zz-no-drawing'
Wait-Text '^No matching drawings'
Check ($script:ui.OuterXml -match 'No matching drawings') 'Search has a clear no-results state'
Description 'Back to home'
& adb shell wm size 960x1920; & adb shell settings put system font_scale 1.3
Wait-Text '^Open Drawing$'
& adb exec-out screencap -p > (Join-Path $artifactDir 'home-compact-320dp.png')
Check ($script:ui.OuterXml -match 'Search drawings' -and $script:ui.OuterXml -match 'Home settings') 'Compact layout retains search, settings and primary open action'
& adb shell wm size reset; & adb shell settings put system font_scale 1.0; & adb shell cmd uimode night no | Out-Null
Restart-Home

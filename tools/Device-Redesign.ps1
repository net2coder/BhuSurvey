# Native redesign regression: real AutoCAD fixtures, 1280x2856 emulator, density 480.
param([switch]$SkipInstall,[switch]$PanelsOnly)
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
function Shot([string]$name) { & adb exec-out screencap -p > (Join-Path $artifactDir "redesign-$name.png") }
function Menu([string]$name) { Tap-Text 'Drawing tools and settings'; Wait-Text '^Drawing Tools$'; Tap-Text $name }
function Assert-Text([string]$pattern,[string]$message) { Wait-Text $pattern; Check $true $message }
if(!$SkipInstall) { & adb install -r --abi arm64-v8a (Join-Path $artifactDir 'BhuSurvey-Phone-ARM64-Release.apk'); if($LASTEXITCODE){throw 'Install failed'} }
& adb shell wm size reset; & adb shell wm density reset; & adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
& adb shell cmd connectivity airplane-mode enable
Restart-App; Start-Sleep -Seconds 3; Shot 'home-final'
if(!$PanelsOnly) {
foreach($name in @('Feet','Metres','Millimetres')) {
    $file="AutoCAD-$name.dwg"
    & adb push (Join-Path $artifactDir "metadata-fixtures/$file") "/sdcard/Download/$file" | Out-Null
    Open-DeviceFile $file -AutomaticUnits
    Check (!($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Drawing units' })) "$name source units applied without an invented prompt"
    Tap-Text 'Measure'; Tap-Text 'Distance'; Tap-Text 'Reset measurement'; Tap-Text 'Fit'
    & adb shell input tap 40 1540; & adb shell input tap 1240 1540
    $expected=switch($name){ 'Feet' { '10'' 6"' } 'Metres' { '34'' 5 3/8"' } 'Millimetres' { '0'' 0 7/16"' } }
    Assert-Text ('^'+[regex]::Escape($expected)+'$') "$name snapped distance matches the AutoCAD reference"
    Shot "$name-distance"
    if($name -eq 'Feet') {
        & adb shell input tap 40 1540
        Assert-Text 'TOTAL 21'' 0"' 'Distance chain has the correct running total'
        Tap-Text 'Undo point'; Assert-Text '^DISTANCE · FEET' 'Undo removes the last segment'
        Tap-Text 'Collapse measurement'; Tap-Text 'Measure'; Assert-Text '^10'' 6"$' 'Collapse retains measured points'
    }
    Tap-Text 'Area [AUTO]'; Tap-Text 'Fit'; & adb shell input tap 600 1100
    Assert-Text '^42.00$' "$name automatic area matches the 42-square-unit CAD boundary"
    $symbol=switch($name){'Feet'{'ft²'}'Metres'{'m²'}'Millimetres'{'mm²'}}
    Check ([bool]($script:ui.SelectNodes('//node')|Where-Object {$_.text -eq $symbol})) "$name area retains its original squared unit"
    Shot "$name-area"
    Tap-Text 'Finish'; Menu 'Drawing details & diagnostics'; Wait-Text '^Drawing details & diagnostics$'; Shot "$name-diagnostics"
    # Properties is at the end of the full diagnostics page, above the pinned return button.
    & adb shell input swipe 650 2250 650 800 400
    Wait-Text '^Drawing properties$'; Tap-Text 'Drawing properties'; Wait-Text '^Drawing properties$'
    Check ($script:ui.OuterXml -match 'LUPREC 6' -and $script:ui.OuterXml -match '0.01 paper units per model unit' -and $script:ui.OuterXml -match 'Source INSUNITS') "$name properties retain precision, viewport ratio and source provenance"
    Shot "$name-properties"; Tap-Text 'Done'; Tap-Text 'Return to Canvas'
}
} else { Open-DeviceFile 'AutoCAD-Millimetres.dwg' -AutomaticUnits }
Tap-Text 'Layers'; Wait-Text '^Drawing Layers$'; Tap-Text 'Hide all'; Read-Ui
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.CheckBox' -and $_.checked -eq 'true' }).Count -eq 0) 'Hide all disables real layers'
Tap-Text 'Show all'; Read-Ui
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.CheckBox' -and $_.checked -eq 'false' }).Count -eq 0) 'Show all restores real layers'
Shot 'layers-final'; Tap-Text 'Done'
Tap-Text 'Object snap options'; Wait-Text '^Object Snap Options$'; Shot 'snaps-final'
Tap-Text 'Endpoint'; Read-Ui; Check ([bool]($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.Switch' -and $_.'content-desc' -eq 'Endpoint' -and $_.checked -eq 'false' })) 'Snap type switch updates its state'
Tap-Text 'Endpoint'; Tap-Text 'Done'
Menu 'Settings'; Wait-Text '^Settings$'; Shot 'settings-final'; Tap-Text 'Done'
Menu 'Drawing fonts'; Wait-Text '^Drawing Fonts$'; Shot 'fonts-final'; Tap-Text 'Back'
Tap-Text 'Home · recent drawings'; Wait-Text '^Continue Working$'; Shot 'home-recents-final'
Tap-Text 'Search drawings'; Wait-Text '^All Drawings$'
Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.EditText' } | Select-Object -First 1)
& adb shell input text AutoCAD-Feet; & adb shell input keyevent 4
Assert-Text '^1 drawing' 'Library search filters real recent drawings'; Shot 'library-final'
Tap-Text 'AutoCAD-Feet.dwg'; Wait-Text '^Field Workspace$'
Menu 'Reference scale'; Tap-Text 'Reset to 1.0'; Menu 'Reference scale'; Tap-Text 'Pick reference'; Tap-Text 'Fit'
# Reference card is shorter: fit shifts the rectangle down by about 80 px.
& adb shell input tap 40 1630; & adb shell input tap 1240 1630
Wait-Text '^Known reference distance$'
Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.EditText' } | Select-Object -First 1)
& adb shell input text 126; & adb shell input keyevent 4; Tap-Text 'Apply scale'
Tap-Text 'Measure'; Tap-Text 'Distance'; Tap-Text 'Reset measurement'; Tap-Text 'Fit'
& adb shell input tap 40 1540; & adb shell input tap 1240 1540
Assert-Text '^10'' 6"$' 'Known 10-foot-6 reference measures correctly after calibration'; Shot 'calibration-final'
& adb shell cmd uimode night yes | Out-Null
Assert-Text '^10'' 6"$' 'Active measurement survives dark-theme recreation'; Shot 'measure-dark-final'
Tap-Text 'Finish'; Tap-Text 'Home · recent drawings'; Wait-Text '^Continue Working$'; Shot 'home-dark-final'
& adb logcat -d -b crash > (Join-Path $artifactDir 'redesign-device-crash.log')
& adb logcat -d -s BhuSurvey:E > (Join-Path $artifactDir 'redesign-device-renderer.log')
'Native redesign regression completed.'

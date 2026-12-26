# Field workflows on Pixel 9 Pro API 36, using the AutoCAD-authored public test rectangle.
param([switch]$SkipGeometry)
. (Join-Path $PSScriptRoot 'Device-FeatureHelpers.ps1')
& adb shell wm size reset
& adb shell wm density reset
& adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
Restart-App
if(!$SkipGeometry) {
    Open-DeviceFile 'AutoCAD-Feet.dwg' -AutomaticUnits
    Tap-Active 'Home · recent drawings'
    Tap-Active 'Field'; Tap-Active 'Plot Calculator'
    Field-Input 'Length / base' '126'
    Field-Input 'Width / perpendicular height' '48'
    Tap-Active 'Calculate area'; Wait-Active '42.00 ft²'
    Check $true 'Rectangle calculator converts 126 × 48 inches to 42 square feet'
    Feature-Shot 'calculator-final'
    Tap-Active 'Select plot in drawing'; Tap-Active 'Fit'
    & adb shell input tap 600 1250
    Wait-Active 'Save Plot'
    $name='Field-check-'+(Get-Date -Format 'HHmmss')
    Field-Input 'Plot name / number' $name
    Tap-Active 'Save plot'; Wait-Active '^42 ft²$'
    Tap-Active 'Divide / Bantwara'; Tap-Active 'Calculate division'
    Wait-Active '2 allocated parts'
    Check (@($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^21 ft²'}).Count -eq 2) 'Equal division produces two 21 square foot parts'
    Feature-Shot 'equal-final'
    Tap-Active 'Divide / Bantwara'; Tap-Active 'Required area from a side'
    Field-Input 'Required area' '12'
    Tap-Active 'Calculate division'; Wait-Active '2 allocated parts'
    Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^12 ft²'})) 'Required-area cut allocates 12 square feet'
    Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^30 ft²'})) 'Required-area cut retains 30 square feet'
    Tap-Active 'Work on Remainder'; Wait-Active '^30 ft²$'
    Tap-Active 'Divide / Bantwara'; Tap-Active 'Named shares (Bantwara)'
    Read-Ui -Compressed
    Tap-Node ($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'One name = share per line'} | Select-Object -First 1)
    & adb shell input text 'Anita%s=%s1'; & adb shell input keyevent 66
    & adb shell input text 'Sunil%s=%s2'; & adb shell input keyevent 4
    Tap-Active 'Calculate division'; Wait-Active '2 allocated parts'
    Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^10 ft²'})) 'Named share 1 receives 10 square feet'
    Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^20 ft²'})) 'Named share 2 receives 20 square feet'
    Feature-Shot 'shares-final'
    Restart-App; Tap-Active 'Field'; Tap-Active 'Find Plot'
    Field-Input 'Plot name, number or original drawing text' $name
    Tap-Active 'Find plot'; Wait-Active '2 matches'
    Check $true 'Find Plot retrieves parent and remainder after process restart'
    Feature-Shot 'find-final'
}
& adb shell wm size 960x2130
& adb shell settings put system font_scale 1.3
& adb shell cmd uimode night yes | Out-Null
Restart-App; Tap-Active 'Field'
Feature-Shot 'field-320dp-dark'
Tap-Active 'Plot Calculator'; Wait-Active 'Length / base'
Feature-Shot 'calculator-320dp-dark'
& adb shell input swipe 480 1700 480 650 350
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Calculate area'})) 'Calculator actions remain reachable at 320 dp and 1.3 font scale'
& adb shell wm size reset
& adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
& adb logcat -b crash -d > (Join-Path $artifactDir 'features-device-crash.log')
Check (!(Select-String -Path (Join-Path $artifactDir 'features-device-crash.log') -Pattern 'FATAL EXCEPTION|Fatal signal' -Quiet)) 'No Android crash in the feature test run'

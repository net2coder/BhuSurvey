# Uses AutoCAD-authored fixtures and SAF on the Pixel 9 Pro emulator.
param([switch]$SkipInstall)
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
function Description([string]$value) { Read-Ui; Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq $value } | Select-Object -First 1) }
function Properties { Description 'Drawing tools and settings'; Wait-Text '^Drawing tools$'; Tap-Text 'Drawing properties'; Wait-Text '^Drawing properties$' }
function Screen([string]$name) { & adb exec-out screencap -p > (Join-Path $artifactDir "$name.png") }
if(!$SkipInstall) { & adb install -r --abi x86_64 (Join-Path $artifactDir 'BhuSurvey-Release.apk'); if($LASTEXITCODE){throw 'Install failed'} }
& adb shell wm size reset; & adb shell wm density reset; & adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
& adb shell cmd connectivity airplane-mode enable
Restart-App
foreach($name in @('Feet','Metres','Millimetres')) {
    $file="AutoCAD-$name.dwg"
    & adb push (Join-Path $artifactDir "metadata-fixtures/$file") "/sdcard/Download/$file" | Out-Null
    Open-DeviceFile $file -AutomaticUnits
    Check (!($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Drawing units' })) "$name opens without a unit-selection prompt"
    Tap-Text 'Measure'; Tap-Text 'Distance'; Description 'Reset measurement'; Tap-Text 'Fit'
    & adb shell input tap 40 1651; & adb shell input tap 1240 1651
    $expected=switch($name){ 'Feet' { '10'' 6"' } 'Metres' { '34'' 5 3/8"' } 'Millimetres' { '0'' 0 7/16"' } }
    Wait-Text ('^'+[regex]::Escape($expected)); Check $true "$name snapped distance matches AutoCAD after unit conversion"
    Screen "metadata-$name-distance"
    Tap-Text 'Area [AUTO]'; Tap-Text 'Fit'; & adb shell input tap 600 1250
    Wait-Text '^42$'; $symbol=switch($name){'Feet'{'ft²'}'Metres'{'m²'}'Millimetres'{'mm²'}}
    Check ([bool]($script:ui.SelectNodes('//node')|Where-Object {$_.text -eq $symbol})) "$name area is 42 $symbol"
    Tap-Text 'Finish'; Properties
    Check ($script:ui.OuterXml -match 'LUPREC 6' -and $script:ui.OuterXml -match '0.01 paper units per model unit' -and $script:ui.OuterXml -match 'Source INSUNITS') "$name Properties retains precision, original viewport ratio and measurement provenance"
    Screen "metadata-$name-properties"; Tap-Text 'Done'
}
foreach($name in @('Unitless','Conflict')) {
    $file="Seed-$name.dxf"
    # A new, harmless DXF comment gives this test copy a fresh fingerprint without
    # clearing anyone's preferences. The source fixture and all coordinates are untouched.
    $seed=Get-Content -LiteralPath (Join-Path $artifactDir "metadata-fixtures/$file") -Raw
    $copy=Join-Path $artifactDir "metadata-fixtures/Device-$name.dxf"
    Set-Content -LiteralPath $copy -Value ("999`nBhuSurvey device test "+[guid]::NewGuid()+"`n"+$seed)
    & adb push $copy "/sdcard/Download/$file" | Out-Null
    Open-DeviceFile $file -AutomaticUnits; Wait-Text '^Drawing units$'
    Check (@($script:ui.SelectNodes('//node')|Where-Object {$_.class -eq 'android.widget.RadioButton' -and $_.checked -eq 'true'}).Count -eq 0) "$name has no invented preselected unit"
    Screen "metadata-$name-units"
    Tap-Text 'View only'; Wait-Text '^UNITS\?$'; Tap-Text 'Measure'; Wait-Text '^Drawing units$'
    Check $true "$name view-only mode requires confirmation before measuring"
    Tap-Text 'Kadi · 0.66 feet'; Tap-Text 'Apply'; Wait-Text '^KADI$'
    Restart-App; Open-DeviceFile $file -AutomaticUnits
    Check ([bool]($script:ui.SelectNodes('//node')|Where-Object {$_.text -eq 'KADI'})) "$name explicit kadi choice survives restart"
    Properties
    Check ($script:ui.OuterXml -match 'User confirmed' -and $script:ui.OuterXml -match $(if($name -eq 'Unitless'){'INSUNITS 0'}else{'INSUNITS 2'})) "$name original unit metadata survives the override"
    Tap-Text 'Done'
}
& adb logcat -d -b crash > (Join-Path $artifactDir 'metadata-device-crash.log')
& adb logcat -d -s BhuSurvey:E > (Join-Path $artifactDir 'metadata-device-renderer.log')
'Metadata device checks completed.'

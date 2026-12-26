param([Parameter(Mandatory)][string]$Drawing,[Parameter(Mandatory)][string]$Font)
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
$drawingName=Split-Path $Drawing -Leaf
$fontName=Split-Path $Font -Leaf
& adb push $Drawing "/sdcard/Download/$drawingName" | Out-Null
& adb push $Font "/sdcard/Download/$fontName" | Out-Null
Restart-App
Open-DeviceFile $drawingName
Wait-Text '^Drawing units$'; Tap-Text 'Keep current'
Read-Ui; Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Drawing tools and settings' } | Select-Object -First 1)
Wait-Text '^Drawing tools$'; Tap-Text 'Drawing properties'; Wait-Text '^Drawing properties$'
& adb shell input swipe 650 2200 650 950 400
Wait-Text '^Detailed geometry diagnostics$'; Tap-Text 'Detailed geometry diagnostics'; Wait-Text '^Drawing details & diagnostics$'
Check ($script:ui.OuterXml -notmatch 'Entry not found') 'Optional view-style dictionaries resolve'
Tap-Text 'Drawing fonts'; Wait-Text '^Drawing fonts$'
Tap-Text 'Import font'; Read-Ui
Tap-Node ($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Search'} | Select-Object -First 1)
& adb shell input text krutidev
& adb shell input keyevent 66
Wait-Text ([regex]::Escape($fontName)); Tap-Text $fontName
Wait-Text 'Imported'
Check ($script:ui.OuterXml -match 'Imported.*Kruti Dev 010') 'Android resolves the imported Kruti Dev family'
Copy-Item (Join-Path $artifactDir 'device-ui.xml') (Join-Path $artifactDir 'fonts-after-import.xml')
& adb exec-out screencap -p > (Join-Path $artifactDir 'fonts-imported.png')
Tap-Text 'Done'; Wait-Text '^Fit$'
Start-Sleep -Seconds 2
& adb exec-out screencap -p > (Join-Path $artifactDir 'dumri-android-font.png')
Restart-App; Open-DeviceFile $drawingName; Wait-Text '^Drawing units$'; Tap-Text 'Keep current'
Read-Ui; Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Drawing tools and settings' } | Select-Object -First 1)
Wait-Text '^Drawing tools$'
Tap-Text 'Drawing fonts'; Wait-Text 'Imported'
Check ($script:ui.OuterXml -match 'Imported.*Kruti Dev 010') 'Imported font survives process restart'
Tap-Text 'Done'; Wait-Text '^Fit$'

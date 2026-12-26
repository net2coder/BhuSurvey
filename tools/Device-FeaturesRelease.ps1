# Final phone-package smoke check on the connected Android Studio emulator.
param([Parameter(Mandatory)][string]$Drawing,[switch]$FontsOnly)
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
if(!$FontsOnly) {
$apk=Join-Path $artifactDir 'BhuSurvey-Phone-ARM64-Release.apk'
& adb -e install -r $apk | Tee-Object (Join-Path $artifactDir 'features-phone-install.log')
if($LASTEXITCODE -ne 0){throw 'Final phone APK did not install'}
$package=& adb -e shell dumpsys package app.bhusurvey.viewer
$package | Select-String 'versionName=|versionCode=|primaryCpuAbi=' | ForEach-Object {$_.Line} | Add-Content (Join-Path $artifactDir 'features-phone-install.log')
Check ([bool]($package -match 'primaryCpuAbi=arm64-v8a')) 'Final phone APK runs as ARM64 on the emulator native bridge'
Check ([bool]($package -match 'versionName=1.2.0')) 'Installed app reports release 1.2.0'
& adb logcat -b crash -c
& adb shell cmd uimode night no | Out-Null
$name=Split-Path $Drawing -Leaf
& adb push $Drawing "/sdcard/Download/$name" | Out-Null
Restart-App; Open-DeviceFile $name -AutomaticUnits
Read-Ui
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq $name})) 'Supplied DWG opens in the final phone APK'
Tap-Text 'Fit'; Start-Sleep -Seconds 2
& adb exec-out screencap -p > (Join-Path $artifactDir 'features-dumri-final.png')
Tap-Text 'Object snap options'; Wait-Text '^Closest point on a straight edge$'
Read-Ui; $before=($script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Switch' -and $_.'content-desc' -eq 'Endpoint'} | Select-Object -First 1).checked
Tap-Text 'Endpoint'; Read-Ui; $after=($script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Switch' -and $_.'content-desc' -eq 'Endpoint'} | Select-Object -First 1).checked
Check ($before -in 'true','false' -and $after -in 'true','false' -and $before -ne $after) 'Endpoint setting row changes the actual switch state'
Tap-Text 'Endpoint'
& adb exec-out screencap -p > (Join-Path $artifactDir 'features-snaps-final.png')
Tap-Text 'Done'
Tap-Text 'Drawing tools and settings'; Wait-Text '^Drawing Tools$'; Tap-Text 'Drawing fonts'; Wait-Text '^Drawing Fonts$'
}
for($attempt=0;$attempt -lt 4;$attempt++) {
    Read-Ui; if($script:ui.OuterXml -match 'Imported.*Kruti Dev 010'){break}
    & adb shell input swipe 640 2300 640 1000 400
}
Read-Ui; Check ($script:ui.OuterXml -match 'Imported.*Kruti Dev 010') 'Original Kruti Dev font association resolves after the APK update'
& adb exec-out screencap -p > (Join-Path $artifactDir 'features-dumri-fonts-final.png')
Tap-Text 'Done'
Tap-Text 'Drawing tools and settings'; Wait-Text '^Drawing Tools$'; Tap-Text 'Drawing details & diagnostics'; Wait-Text '^Drawing details & diagnostics$'
Read-Ui; Check ($script:ui.OuterXml -match '67,608') 'Supplied DWG retains all 67,608 supported geometry items'
& adb exec-out screencap -p > (Join-Path $artifactDir 'features-dumri-diagnostics-final.png')
& adb shell input swipe 640 2300 640 850 400
Read-Ui; Check ($script:ui.OuterXml -match 'ACDBDETAILVIEWSTYLE' -and $script:ui.OuterXml -notmatch 'Entry not found') 'Diagnostics retain honest unsupported-object notes without missing dictionary entries'
Tap-Text 'Back'; Tap-Text 'Home · recent drawings'; Wait-Text '^Open Drawing$'
& adb exec-out screencap -p > (Join-Path $artifactDir 'features-home-delivery-final.png')
& adb logcat -d -b crash > (Join-Path $artifactDir 'features-final-crash.log')
& adb logcat -d -s BhuSurvey:E > (Join-Path $artifactDir 'features-final-renderer.log')
'Final phone-package smoke checks completed.'

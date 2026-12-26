# Resume the lifecycle/error checks after the full offline conversion smoke test.
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Device-Converter.ps1') -FunctionsOnly
& adb logcat -b crash -c
Check ((& adb shell settings get global airplane_mode_on).Trim() -eq '1') 'Recovery checks remain in airplane mode.'
& adb shell am force-stop com.google.android.documentsui
Restart-App
Tap-Active 'Field'; Tap-Active 'PDF to DWG Converter'
Wait-Active 'BhuSurvey-offline-scan.pdf'
Converter-ScrollDown
Converter-ScrollDown
Tap-Active 'View saved drawing'; Wait-Active '^Converted drawing preview$'
& adb shell input keyevent 4
Wait-Active '^PDF to DWG Converter$'
Check $true 'Back from a restored converted preview returns safely to the converter.'
Converter-ScrollUp
Converter-Pick 'BhuSurvey-offline-stress.pdf'
Tap-Active 'Convert to DWG'
Converter-ScrollDown
Tap-Active 'Cancel conversion'
Wait-Active '^Conversion cancelled'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Convert to DWG' -and $_.enabled -eq 'true'})) 'Cancelled 100-page scan conversion is ready for retry without reporting success.'
Converter-ScrollUp
Converter-Pick 'BhuSurvey-offline-invalid.pdf'
Converter-ScrollDown
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match 'This file is not a PDF|This PDF could not be converted'})) 'Invalid PDF gets a recoverable error without conversion success.'
Converter-Shot 'invalid'
& adb shell cmd uimode night yes
Start-Sleep -Seconds 1
Restart-App
Tap-Active 'Field'; Tap-Active 'PDF to DWG Converter'
Wait-Active 'BhuSurvey-offline-stress.pdf'
Converter-Shot 'dark'
Check $true 'Last valid selection survives process restart and dark-theme change.'
& adb shell cmd uimode night no
Check ((& adb shell settings get global airplane_mode_on).Trim() -eq '1') 'All recovery checks ran in airplane mode.'
$crashes=& adb logcat -d -b crash
Check (!($crashes -match 'FATAL EXCEPTION|Fatal signal')) 'No Android crash was recorded during preview-back, cancellation, invalid-input and restart checks.'

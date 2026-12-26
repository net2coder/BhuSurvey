param([string]$Apk=(Join-Path $PSScriptRoot '../artifacts/BhuSurvey-Release.apk'))
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Device-Converter.ps1') -FunctionsOnly
& adb install -r $Apk
if($LASTEXITCODE){throw 'Emulator install failed'}
& adb logcat -b crash -c
& adb push (Join-Path $PSScriptRoot '../engine/samples/clip-nesting.pdf') /sdcard/Download/BhuSurvey-clip-nesting.pdf
Check ((& adb shell settings get global airplane_mode_on).Trim() -eq '1') 'Clip-warning regression runs offline in airplane mode.'
& adb shell am force-stop com.google.android.documentsui
Restart-App
Tap-Active 'Field'; Tap-Active 'PDF to DWG Converter'
Converter-Pick 'BhuSurvey-clip-nesting.pdf'
Tap-Active 'Convert to DWG'; Converter-WaitSaved
Converter-Shot 'clip-converted'
Tap-Active 'Conversion notes'
Wait-Active 'invalid marked content sequence / clip nesting'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '2 editable entities'})) 'The real nesting-warning PDF converted to two editable entities.'
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match 'PDF warning: invalid marked content sequence / clip nesting'})) 'Recoverable MuPDF warning is retained in Conversion Notes.'
Converter-Shot 'clip-notes'
& adb shell input keyevent 4
Wait-Active '^Converted Drawing$'
Tap-Active 'Open Drawing'; Wait-Active '^FT$'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Fit' -and $_.enabled -eq 'true'})) 'Verified DWG opens in the existing offline viewer in feet.'
Converter-Shot 'clip-viewer'
$crashes=& adb logcat -d -b crash
Check (!($crashes -match 'FATAL EXCEPTION|Fatal signal')) 'No Android crash was recorded during the warning regression.'

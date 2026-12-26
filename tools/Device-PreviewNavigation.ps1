. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
Restart-App; Tap-Text 'Store'; Wait-Text '^Browse by Geography$'
Tap-Text 'All States'; Wait-Text '^Select Mouza$'
Check $true 'A reference link opens the mapped local geography screen'
& adb shell input keyevent 4
Wait-Text '^Browse by Geography$'
Check $true 'Android Back restores the previous preview in its history'
Tap-Text 'Close design preview'; Wait-Text '^Open Drawing$'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Button' -and $_.text -eq 'Open Drawing'})) 'Closing preview history restores the live accessible launcher'

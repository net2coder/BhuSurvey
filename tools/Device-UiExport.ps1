. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
# Run after Device-UiConverterLayout: the selected public two-page PDF has a
# genuine saved result. Export it via Android SAF without replacing any file.
Restart-App;Audit-Tap 'Field';Audit-Tap 'PDF to DWG Converter'
Audit-Tap 'View saved drawing';Wait-Active 'Converted drawing preview'
Audit-Tap 'Save a DWG copy';Wait-Active '^Save$'
Read-Ui -Compressed
$editor=$script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.EditText'} | Select-Object -First 1
$name='BhuSurvey-UI-Export-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.dwg'
Tap-Node $editor
& adb shell input keycombination 113 29
& adb shell input keyevent 67
& adb shell input text $name
Audit-Back;Audit-Tap 'Save'
Wait-Active '^Converted Drawing$'
$target=Join-Path $artifactDir 'ui-audit-export.dwg'
& adb pull "/sdcard/Download/$name" $target
if($LASTEXITCODE){throw 'The exported DWG was not present in Downloads'}
$bytes=[IO.File]::ReadAllBytes($target)
Check ($bytes.Length -gt 6 -and [Text.Encoding]::ASCII.GetString($bytes,0,6) -eq 'AC1015') 'Save a DWG copy exports an actual binary R2000 DWG through Android SAF.'
Audit-Tap 'Open Drawing';Audit-WaitDrawing
Check $true 'The app-owned original still opens after exporting a copy.'

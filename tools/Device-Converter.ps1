param([switch]$FunctionsOnly,[string]$Apk=(Join-Path $PSScriptRoot '../artifacts/BhuSurvey-Release.apk'))
$ErrorActionPreference='Stop'
$converterFunctionsOnly=$FunctionsOnly
$script:AdbBinary="$env:LOCALAPPDATA/Android/Sdk/platform-tools/adb.exe"
# Always address the test emulator, never a connected physical phone.
function adb { & $script:AdbBinary -e @args }
. (Join-Path $PSScriptRoot 'Device-FeatureHelpers.ps1')
function Converter-EntityLabel([ValidateSet('plan','scan')][string]$Kind) {
    $fixture=Get-Content (Join-Path $PSScriptRoot "../tests/Fixtures/OfflineConversion/offline-precise-$Kind.json") -Raw | ConvertFrom-Json
    return ('{0:N0} editable entities' -f $fixture.entities)
}
function Converter-ScrollDown { & adb shell input swipe 620 2180 620 1000 400; Start-Sleep -Milliseconds 300 }
function Converter-ScrollUp { & adb shell input swipe 620 1050 620 2300 400; Start-Sleep -Milliseconds 300 }
function Converter-Shot([string]$name) {
    & adb shell screencap -p /sdcard/bhu-offline.png
    & adb pull /sdcard/bhu-offline.png (Join-Path $artifactDir "offline-$name.png") 2>$null | Out-Null
}
function Converter-Pick([string]$name) {
    Tap-Active 'Browse PDF files'
    Read-Ui -Compressed
    if(!($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq $name})) {
        # DocumentsUI retains the last search when a new picker is opened.
        # Replace it explicitly instead of appending to that previous query.
        $clear=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Clear query'} | Select-Object -First 1
        if(!$clear){Tap-Active 'Search'; Read-Ui -Compressed}
        $clear=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Clear query'} | Select-Object -First 1
        if($clear){Tap-Node $clear}
        Read-Ui -Compressed
        $query=$script:ui.SelectNodes('//node') | Where-Object {$_.'resource-id' -like '*:id/search_src_text'} | Select-Object -First 1
        if($query){Tap-Node $query; & adb shell input keycombination 113 29; & adb shell input keyevent 67}
        & adb shell input text ([IO.Path]::GetFileNameWithoutExtension($name))
        # Results update as text changes. Enter can accept a stale query-history
        # suggestion in DocumentsUI instead of the requested filename.
    }
    Wait-Active ('^'+[regex]::Escape($name)+'$'); Tap-Active $name
    Wait-Active '^DWG filename$'
    Converter-ScrollDown
    Wait-Active 'Ready to convert|This file is not a PDF|could not be converted'
}
function Converter-WaitSaved {
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do {
        Read-Ui -Compressed
        if($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Converted drawing preview'}) {
            "PASS: real conversion and CAD preview completed in $([math]::Round($watch.Elapsed.TotalSeconds,1)) seconds (includes UI polling)."; return
        }
        if($watch.Elapsed.TotalSeconds -gt 120){throw 'Offline conversion failed or timed out'}
        Start-Sleep -Milliseconds 400
    } while($true)
}
if($converterFunctionsOnly){return}
& adb install -r $Apk
if($LASTEXITCODE){throw 'Emulator APK install failed'}
& adb logcat -b all -c
& adb shell svc wifi disable
& adb shell svc data disable
& adb shell cmd connectivity airplane-mode enable
Check ((& adb shell settings get global airplane_mode_on).Trim() -eq '1') 'Airplane mode is enabled.'
& adb shell cmd uimode night no
& adb push (Join-Path $PSScriptRoot '../engine/samples/sample_plan.pdf') /sdcard/Download/BhuSurvey-offline-plan.pdf
& adb push (Join-Path $PSScriptRoot '../engine/samples/sample_scan.pdf') /sdcard/Download/BhuSurvey-offline-scan.pdf
& adb push (Join-Path $PSScriptRoot '../tests/Fixtures/PdfImport/invalid.pdf') /sdcard/Download/BhuSurvey-offline-invalid.pdf
& node (Join-Path $PSScriptRoot 'Generate-OfflineStress.mjs')
if($LASTEXITCODE){throw 'Synthetic stress fixture generation failed'}
& adb push (Join-Path $PSScriptRoot '../artifacts/offline-stress.pdf') /sdcard/Download/BhuSurvey-offline-stress.pdf
Restart-App
Tap-Active 'Field'; Tap-Active 'PDF to DWG Converter'
Converter-Pick 'BhuSurvey-offline-plan.pdf'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '2 pages'})) 'PDF metadata has the actual two pages.'
Check (!($script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Spinner' -or $_.class -eq 'android.widget.RadioButton'})) 'No page, unit or scale selector.'
Converter-ScrollDown
$runName='Offline-QA-'+(Get-Date -Format 'HHmmss')
Field-Input 'DWG filename' $runName
Converter-Shot 'selected'
Tap-Active 'Convert to DWG'; Converter-WaitSaved
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq "$runName.dwg"})) 'Renamed DWG saved under requested basename.'
Converter-Shot 'converted'
Tap-Active 'Conversion notes'; Wait-Active ([regex]::Escape((Converter-EntityLabel 'plan')))
Check $true 'Both PDF pages produce the verified precise-fixture entity count.'
& adb shell input keyevent 4
Tap-Active 'Open Drawing'
Wait-Active '^FT$'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Fit' -and $_.enabled -eq 'true'})) 'Existing offline DWG viewer is ready with feet units and tools.'
Converter-Shot 'viewer'
Tap-Active 'Home · recent drawings'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq "$runName.dwg" -or $_.'content-desc' -like "*$runName.dwg*"})) 'Saved result appears in Recent Drawings.'
Tap-Active 'Field'; Tap-Active 'PDF to DWG Converter'
Converter-Pick 'BhuSurvey-offline-plan.pdf'; Converter-ScrollDown
Field-Input 'DWG filename' $runName
Tap-Active 'Convert to DWG'; Converter-WaitSaved
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq "$runName (1).dwg"})) 'Duplicate names receive a numbered suffix.'
& adb shell input keyevent 4
Wait-Active '^PDF to DWG Converter$'
Converter-ScrollUp
Converter-Pick 'BhuSurvey-offline-scan.pdf'
Tap-Active 'Convert to DWG'; Converter-WaitSaved
Converter-Shot 'scan'
Tap-Active 'Conversion notes'; Wait-Active ([regex]::Escape((Converter-EntityLabel 'scan')))
Check $true 'Scanned PDF produces real traced geometry offline.'
& adb shell input keyevent 4
Wait-Active '^Converted Drawing$'
& adb shell input keyevent 4
Wait-Active '^PDF to DWG Converter$'
Converter-ScrollUp
Converter-Pick 'BhuSurvey-offline-stress.pdf'
Tap-Active 'Convert to DWG'
# Progress updates can prevent UiAutomator from obtaining an idle accessibility
# tree. Back is a native cancellation path and does not wait for that tree.
& adb shell input keyevent 4
Wait-Active '^Field Toolkit$|^Open Drawing$'
Read-Ui -Compressed
if($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Open Drawing'}) { Tap-Active 'Field' }
Tap-Active 'PDF to DWG Converter'
Wait-Active 'BhuSurvey-offline-stress.pdf'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Convert to DWG' -and $_.enabled -eq 'true'}) -and !($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'View saved drawing'})) 'Back cancels real 100-page processing and returns to retry without a saved result.'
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
Converter-Shot 'dark'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match 'BhuSurvey-offline-stress.pdf'})) 'Last valid selection survives process restart and dark-theme change.'
& adb shell cmd uimode night no
Check ((& adb shell settings get global airplane_mode_on).Trim() -eq '1') 'All conversion tests ran in airplane mode.'
$crashes=& adb logcat -d -b crash
Check (!($crashes -match 'FATAL EXCEPTION|Fatal signal')) 'No Android crash was recorded.'

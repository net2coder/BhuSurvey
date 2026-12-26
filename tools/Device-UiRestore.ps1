. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
try {
    Audit-Profile '1280x2856' 480 0
    Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'AutoCAD-Feet.dwg';Audit-WaitDrawing
    Audit-Tap 'Measure';Audit-Tap 'Distance';Audit-Tap 'Reset measurement';Audit-Tap 'Fit'
    & adb shell input tap 300 950
    & adb shell input tap 600 950
    Read-Ui -Compressed
    $value=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like '*. Tap for precise values.'} | Select-Object -First 1
    if(!$value){throw 'Measurement result was not exposed'}
    $measurement=$value.text
    Check ($measurement -match "[0-9]'") 'A real measurement exists before recreation.'
    Audit-Profile '1600x2560' 320 1 1 'yes'
    Audit-WaitDrawing;Read-Ui -Compressed
    Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq $measurement})) 'Measurement and drawing survive consecutive size, density and theme changes.'
    Audit-Tap 'Fit';Audit-Shot 'viewer-tablet'
    Audit-Profile '1280x2856' 480 0 1 'no'
    Audit-WaitDrawing;Read-Ui -Compressed
    Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq $measurement})) 'Drawing and measurement restore again when returning to the phone profile.'
    & adb shell wm user-rotation lock 1
    Audit-Tap 'Fit';Audit-Shot 'viewer-landscape'
    Audit-Tap 'Finish'
    & adb shell wm user-rotation lock 0
    Audit-Tap 'Drawing tools and settings';Audit-Tap 'Drawing fonts';Audit-Shot 'fonts';Audit-Tap 'Done'
} finally {
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
    & adb shell cmd uimode night no
}

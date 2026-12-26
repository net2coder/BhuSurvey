. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
try {
    Audit-Profile '1280x2856' 480 0
    & adb shell cmd connectivity airplane-mode enable
    Restart-App;Audit-Tap 'Field';Audit-Tap 'PDF to DWG Converter'
    Converter-Pick 'BhuSurvey-offline-plan.pdf'
    Converter-ScrollUp;Converter-Pick 'BhuSurvey-offline-invalid.pdf'
    Wait-Active 'Your previous PDF is still selected'
    Wait-Active '^BhuSurvey-offline-plan\.pdf'
    Check (!($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'View saved drawing'})) 'Selecting a new PDF hides the previous result action.'
    Check $true 'Invalid replacement keeps the valid PDF and explains which file remains selected.'
    Audit-Shot 'converter-invalid'
    Audit-Tap 'Convert to DWG';Converter-WaitSaved
    $savedName=($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^BhuSurvey-offline-plan.*\.dwg$'} | Select-Object -First 1).text
    Check (![string]::IsNullOrWhiteSpace($savedName)) 'The successful result exposes its saved filename.'
    & adb shell wm user-rotation lock 1
    Audit-Tap 'Conversion notes';Wait-Active ([regex]::Escape((Converter-EntityLabel 'plan')));Audit-Back
    Audit-Tap 'Fit drawing'
    Audit-Find 'Converted drawing preview' | Out-Null
    Audit-Scroll | Out-Null
    Audit-Shot 'converter-landscape'
    Audit-Back
    Audit-Tap 'View saved drawing'
    Wait-Active 'Converted drawing preview'
    Wait-Active ('^'+[regex]::Escape($savedName)+'$')
    Check $true 'Returning from a successful conversion can reopen its current saved result.'
    Audit-Tap 'Open Drawing';Audit-WaitDrawing
    Check $true 'Landscape converted preview, notes, Fit drawing and Open Drawing remain usable.'
    Check ((& adb shell settings get global airplane_mode_on).Trim() -eq '1') 'Layout/recovery checks use real conversion in airplane mode.'
} finally {
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
    & adb shell cmd uimode night no
}

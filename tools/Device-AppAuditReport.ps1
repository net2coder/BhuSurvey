# Real PDF generation/save through the installed APK and Android's document picker.
# Uses the synthetic DWG from BhuSurvey.Smoke --plot-report-proof.
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Device-PlotReport.ps1') -FunctionsOnly -ReportArtifactDirectory (Join-Path $PSScriptRoot '../artifacts/app-audit-device')
try {
    Audit-Profile '1280x2856' 480 0 1 'no'
    & adb shell cmd connectivity airplane-mode enable
    & adb push (Join-Path $PSScriptRoot '../artifacts/plot-report-audit/Report-reference.dwg') /sdcard/Download/Report-reference.dwg
    Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'Report-reference.dwg';Audit-WaitDrawing
    Report-Select '356';Wait-Active 'Full Plot.*356'
    $name='BhuSurvey-Audit-Report-'+(Get-Date -Format 'yyyyMMdd-HHmmss')
    Audit-Input 'PDF filename' $name
    foreach($copy in 0..1) {
        Audit-Tap 'Save PDF';Wait-Active '^Save$';Audit-Tap 'Save'
        Wait-Active 'Page 1 of 1'
        $suffix=if($copy){' (1)'}else{''}
        $target=Join-Path $artifactDir "audit-report-$copy.pdf"
        & adb pull "/sdcard/Download/$name$suffix.pdf" $target
        if($LASTEXITCODE){throw 'The PDF export was not present in Downloads'}
        $bytes=[IO.File]::ReadAllBytes($target)
        Check ($bytes.Length -gt 100 -and [Text.Encoding]::ASCII.GetString($bytes,0,5) -eq '%PDF-') "Report copy $copy is a real PDF saved through the system picker."
    }
    Check ((Get-FileHash (Join-Path $artifactDir 'audit-report-0.pdf')).Hash -eq (Get-FileHash (Join-Path $artifactDir 'audit-report-1.pdf')).Hash) 'Saving the same report name creates a separate intact copy.'
    Audit-Tap 'Fit page';Audit-Shot 'report-saved'
    & adb shell wm user-rotation lock 1
    Audit-Tap 'Fit page';Audit-Shot 'report-landscape'
    foreach($action in @('Save PDF','Share PDF','Open in PDF app','Print','Return to drawing')) {Audit-Find $action | Out-Null}
    Audit-Tap 'Return to drawing';Audit-Tap 'Close drawing search';Audit-Tap 'Fit'
    Check $true 'Report actions stay reachable in landscape and return to the current drawing.'
} finally {
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
    & adb shell cmd uimode night no
}

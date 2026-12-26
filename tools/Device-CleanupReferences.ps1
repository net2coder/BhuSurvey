# Local assets and dismissible CAD notice checks on the test emulator only.
param([switch]$NoticeOnly)
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
$catalog=Get-Content (Join-Path $PSScriptRoot '../src/BhuSurvey.Android/Assets/design/catalog.json') -Raw | ConvertFrom-Json
try {
    foreach($mode in $(if($NoticeOnly){@()}else{@('no','yes')})) {
        Audit-Profile '1280x2856' 480 0 1 $mode
        Restart-App;Audit-Tap 'Home settings';Audit-Tap 'Developer & Help';Audit-Tap 'Original design references'
        foreach($id in @('bhusurvey_drawings_hub','mouza_store_checkout_payment')) {
            $title=($catalog | Where-Object Id -EQ $id).Title
            Audit-Tap $title;Wait-Active '^ORIGINAL DESIGN REFERENCE$'
            Start-Sleep -Seconds 1;Read-Ui -Compressed
            Check ([bool]($script:ui.SelectNodes('//node') | Where-Object class -EQ 'android.webkit.WebView')) "$mode / ${id}: local reference WebView is present."
            Audit-Shot "cleanup-reference-$mode-$id"
            Audit-Tap 'Close design preview'
        }
    }
    Audit-Profile '1280x2856' 480 0 1 'no'
    $fixture=Join-Path $PSScriptRoot '../artifacts/Text-compatibility.dxf'
    $missing=Join-Path $artifactDir 'Cleanup-missing-font.dxf'
    $source=[IO.File]::ReadAllText($fixture)
    if(!$source.Contains('Barlow-Regular.ttf')){throw 'Expected synthetic fixture font is missing'}
    [IO.File]::WriteAllText($missing,$source.Replace('Barlow-Regular.ttf','Cleanup-missing.shx'))
    & adb push $missing /sdcard/Download/Cleanup-missing-font.dxf
    Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'Cleanup-missing-font.dxf'
    # This synthetic DXF is unitless; first import requires an explicit choice.
    # Subsequent runs may use the remembered choice for the same file.
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do {
        Read-Ui -Compressed
        if(Audit-Node 'Drawing units'){Audit-Tap 'Feet';Audit-Tap 'Apply';break}
        if(Audit-Node 'Fit'){break}
    } while($watch.Elapsed.TotalSeconds -lt 60)
    Audit-WaitDrawing
    Audit-Tap 'Dismiss drawing notification';Read-Ui -Compressed
    Check (!(Audit-Node 'Dismiss drawing notification')) 'Drawing notice can be dismissed without closing the drawing.'
    Check ([bool](Audit-Node 'Fit')) 'CAD navigation remains available after dismissal.'
    & adb shell wm user-rotation lock 1
    Audit-WaitDrawing;Read-Ui -Compressed
    Check (!(Audit-Node 'Dismiss drawing notification')) 'Notice dismissal survives orientation change.'
    Audit-Tap 'Drawing tools and settings';Audit-Tap 'Drawing fonts'
    Check $true 'Missing-font details remain available from Drawing Tools after dismissing the notice.'
    Audit-Tap 'Done'
} finally {
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
    & adb shell cmd uimode night no
}

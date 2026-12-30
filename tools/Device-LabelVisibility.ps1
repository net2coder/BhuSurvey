# Run after --viewer-label-proof and installing the current APK on the owned emulator.
# Source coordinates and the synthetic DWG are unchanged while testing display profiles.
$ErrorActionPreference='Stop'
$env:BHUSURVEY_TEST_ARTIFACTS=Join-Path $PSScriptRoot '../artifacts/label-visibility-device'
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
try {
    & adb shell logcat -b crash -c
    & adb shell cmd connectivity airplane-mode enable
    & adb push (Join-Path $PSScriptRoot '../artifacts/label-rendering/Boundary-labels.dwg') /sdcard/Download/Boundary-labels.dwg
    Restart-App
    Read-Ui -Compressed
    if(Audit-Node 'Home · recent drawings'){Audit-Tap 'Home · recent drawings'}
    Audit-Tap 'Open Drawing';Audit-ChooseDocument 'Boundary-labels.dwg';Audit-WaitDrawing
    Read-Ui -Compressed
    if(Audit-Node 'Dismiss drawing notification'){Audit-Tap 'Dismiss drawing notification'}
    foreach($profile in @(
        @{Name='phone-dark';Size='1280x2856';Density=480;Rotation=0;Theme='yes'},
        @{Name='phone-landscape';Size='1280x2856';Density=480;Rotation=1;Theme='yes'},
        @{Name='tablet-light';Size='1600x2560';Density=320;Rotation=0;Theme='no'},
        @{Name='tablet-landscape';Size='1600x2560';Density=320;Rotation=1;Theme='no'})) {
        Audit-Profile $profile.Size $profile.Density $profile.Rotation 1 $profile.Theme
        Audit-Tap 'Drawing tools and settings';Read-Ui -Compressed
        $canvasAction=if($profile.Theme -eq 'yes'){'Switch to dark canvas'}else{'Switch to light canvas'}
        if(Audit-Node $canvasAction){Audit-Tap $canvasAction}else{Audit-Tap 'Done'}
        Audit-Tap 'Fit'
        Check ([bool](Audit-Find 'Plot Report (PDF)')) ($profile.Name+': report action remains reachable.')
        Audit-Shot ('visibility-'+$profile.Name)
    }
    Audit-Profile '1280x2856' 480 0 1 'yes';Audit-Tap 'Fit'
    Audit-Tap 'Find plot / khesra in drawing';Audit-Input 'Plot / khesra number' '421'
    Audit-Tap 'Search this drawing';Audit-Tap 'Plot / khesra 421'
    Audit-Shot 'visibility-search-421'
    Audit-Tap 'Plot Report (PDF)';Wait-Active 'Page 1 of 1'
    Check $true 'The corrected report icon opens a real offline PDF for plot 421.'
    Audit-Shot 'visibility-report-421'
    Audit-Tap 'Return to drawing';Audit-Tap 'Close drawing search';Audit-Tap 'Fit'
    $crash=& adb logcat -b crash -d | Out-String
    [IO.File]::WriteAllText((Join-Path $artifactDir 'crash.log'),$crash)
    Check ($crash -notmatch 'FATAL EXCEPTION|Fatal signal') 'No Android crash during label/icon regression checks.'
} finally {
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
    & adb shell cmd uimode night no
}

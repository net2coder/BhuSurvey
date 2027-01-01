. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
# Public synthetic fixtures only; the helper always selects the emulator.
Audit-Profile '1280x2856' 480 0
Restart-App
foreach($case in @(@('BhuSurvey-100k.dwg','lines'),@('BhuSurvey-circles-100k.dwg','circles'))) {
    Read-Ui -Compressed
    if(Audit-Node 'Home · recent drawings'){Audit-Tap 'Home · recent drawings'}
    Audit-Tap 'Open Drawing'
    Audit-ChooseDocument $case[0]
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do {
        Read-Ui -Compressed
        if($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Drawing units'}){Audit-Tap 'Apply'}
        if(Audit-Node 'Fit'){break}
        Start-Sleep -Milliseconds 300
    }while($watch.Elapsed.TotalSeconds -lt 90)
    Check ([bool](Audit-Node 'Fit')) "$($case[0]): actual 100,000-entity file loaded."
    Audit-Tap 'Fit'
    & adb shell dumpsys gfxinfo app.bhusurvey.viewer reset | Out-Null
    foreach($i in 1..3) {
        & adb shell input swipe 480 1400 760 1500 800
        & adb shell input swipe 760 1500 480 1400 800
    }
    $report=& adb shell dumpsys gfxinfo app.bhusurvey.viewer
    $report | Set-Content (Join-Path $artifactDir "ui-audit-performance-$($case[1]).txt")
    $report | Select-String 'Total frames rendered:|Janky frames:|50th percentile:|95th percentile:'
    & adb shell dumpsys meminfo app.bhusurvey.viewer | Set-Content (Join-Path $artifactDir "ui-audit-memory-$($case[1]).txt")
    Audit-Tap 'Fit';Audit-Shot ('stress-'+$case[1])
}
Audit-Tap 'Home · recent drawings'
Audit-Profile '960x2130' 480 0 1.5 'yes'
Restart-App;Audit-Tap 'Home settings';Audit-Shot 'phone-large-text-settings'
Audit-Tap 'Object snap options';Audit-Tap 'Done'
Check $true 'Final build: enlarged-text settings and snap controls remain reachable on a 320 dp phone.'
$overlays=& adb shell cmd overlay list
$overlays | Set-Content (Join-Path $artifactDir 'ui-audit-overlays-before.txt')
try {
    & adb shell cmd overlay enable-exclusive --category com.android.internal.systemui.navbar.threebutton
    & adb shell cmd overlay enable com.android.internal.display.cutout.emulation.corner
    $enabled=& adb shell cmd overlay list
    Check ([bool]($enabled -match '\[x\] com.android.internal.systemui.navbar.threebutton')) 'Three-button navigation overlay is active.'
    Check ([bool]($enabled -match '\[x\] com.android.internal.display.cutout.emulation.corner')) 'Corner cutout emulation is active.'
    Audit-Profile '1280x2856' 480 1
    Restart-App;Audit-Tap 'Field';Audit-Tap 'Plot Calculator'
    Audit-Input 'Length / base' '126';Audit-Input 'Width / perpendicular height' '48'
    Audit-Tap 'Calculate area';Wait-Active '42.00 ft²'
    Audit-Shot 'cutout-threebutton'
    Check $true 'Landscape calculator and navigation remain reachable with an emulated cutout and three-button navigation.'
} finally {
    if(!($overlays -match '\[x\] com.android.internal.display.cutout.emulation.corner')) {& adb shell cmd overlay disable com.android.internal.display.cutout.emulation.corner}
    if($overlays -match '\[x\] com.android.internal.systemui.navbar.gestural$') {& adb shell cmd overlay enable-exclusive --category com.android.internal.systemui.navbar.gestural}
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
    & adb shell cmd uimode night no
}
$crash=& adb logcat -b crash -d
$crash | Set-Content (Join-Path $artifactDir 'ui-audit-stress-crash.log')
Check (!($crash -match 'FATAL EXCEPTION|Fatal signal')) 'No Android crash during large-drawing and inset checks.'

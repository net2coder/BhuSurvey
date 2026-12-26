# Use the same emulator configuration as Device-Smoke.ps1. Generate/push both 100k DWGs first.
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
& adb wait-for-device
$bootWatch=[Diagnostics.Stopwatch]::StartNew()
while((& adb shell getprop sys.boot_completed) -ne '1') { if($bootWatch.Elapsed.TotalSeconds -gt 90){throw 'Emulator did not boot'}; Start-Sleep -Seconds 1 }
Restart-App
foreach($case in @(@('BhuSurvey-circles-100k.dwg','circles'),@('BhuSurvey-100k.dwg','lines')))
{
    Open-DeviceFile $case[0]
    Wait-Text '^Drawing units$'; Tap-Text 'Apply'; Wait-Text ('^'+[regex]::Escape($case[0])+'$')
    & adb shell dumpsys gfxinfo app.bhusurvey.viewer reset | Out-Null
    & adb shell input swipe 480 1400 760 1500 1200
    & adb shell input swipe 760 1500 480 1400 1200
    & adb shell input swipe 480 1400 760 1500 1200
    & adb shell input swipe 760 1500 480 1400 1200
    $report=& adb shell dumpsys gfxinfo app.bhusurvey.viewer
    $report | Set-Content (Join-Path $artifactDir "performance-android-final-$($case[1]).txt")
    "$($case[0]):"
    $report | Select-String 'Total frames rendered:|Janky frames:|50th percentile:|95th percentile:'
    & adb exec-out screencap -p > (Join-Path $artifactDir "release-100k-$($case[1]).png")
}
Open-DeviceFile 'BhuSurvey-reference.dxf'
Wait-Text '^Drawing units$'; Tap-Text 'Keep current'; Wait-Text '^BhuSurvey-reference.dxf$'
Tap-Text 'Measure'
& adb shell input tap 280 1776
& adb shell input tap 459 1776
Wait-Text '^10'' 6"'
Check ($script:ui.OuterXml -match '15.909 kadi') 'Measurement remains correct after loading and navigating both stress drawings'
& adb exec-out screencap -p > (Join-Path $artifactDir 'release-final.png')

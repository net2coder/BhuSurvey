# Smoke-check the exact ARM64 delivery APK after the dialog-window contrast fix.
. (Join-Path $PSScriptRoot 'Device-FeatureHelpers.ps1')
Add-Type -AssemblyName System.Drawing
function Capture-Theme([string]$name,[switch]$Dark) {
    Start-Sleep -Milliseconds 500
    $path=Join-Path $artifactDir "light-theme-final-$name.png"
    & adb exec-out screencap -p > $path
    $bitmap=[Drawing.Bitmap]::new($path)
    try {
        $foreground=0
        # Clock region on the 1280 x 2856 emulator: checks actual rendered icons,
        # including a floating dialog's window, rather than only the background.
        for($y=55;$y -lt 100;$y+=2){for($x=80;$x -lt 230;$x+=2){
            $c=$bitmap.GetPixel($x,$y)
            if(($Dark -and $c.R -gt 220 -and $c.G -gt 220 -and $c.B -gt 220) -or (!$Dark -and $c.R -lt 150 -and $c.G -lt 150 -and $c.B -lt 150)){$foreground++}
        }}
        Check ($foreground -gt 20) "$name status-bar clock contrasts with its background"
    } finally {$bitmap.Dispose()}
}
& adb shell wm size reset
& adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
& adb logcat -b crash -c
$package=& adb shell dumpsys package app.bhusurvey.viewer
Check ([bool]($package -match 'versionName=1.2.1')) 'Final phone package is version 1.2.1'
Check ([bool]($package -match 'primaryCpuAbi=arm64-v8a')) 'Final package runs its ARM64 build'
Restart-App
Capture-Theme 'home'
Tap-Active 'Home settings'; Wait-Active '^Settings$'; Capture-Theme 'settings'
Tap-Active 'Done'
Read-Ui -Compressed
Tap-Node ($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like 'Continue working on AutoCAD-Feet.dwg*'} | Select-Object -First 1)
Wait-Active '^10'' 6"$'; Capture-Theme 'measure'
Check $true 'Saved 10 ft 6 in CAD measurement survives the package update'
Tap-Active 'Layers'; Wait-Active 'Drawing Layers'; Capture-Theme 'layers'; Tap-Active 'Done'
Tap-Active 'Home · recent drawings'; Wait-Active 'Open Drawing'
& adb shell cmd uimode night yes | Out-Null
Wait-Active 'Open Drawing'; Capture-Theme 'home-dark' -Dark
Tap-Active 'Home settings'; Wait-Active '^Settings$'; Capture-Theme 'settings-dark' -Dark
Tap-Active 'Done'
& adb shell cmd uimode night no | Out-Null
Wait-Active 'Open Drawing'
& adb logcat -b crash -d > (Join-Path $artifactDir 'light-theme-final-crash.log')
Check (!(Select-String -Path (Join-Path $artifactDir 'light-theme-final-crash.log') -Pattern 'FATAL EXCEPTION|Fatal signal' -Quiet)) 'Final ARM64 theme smoke check has no Android crash'

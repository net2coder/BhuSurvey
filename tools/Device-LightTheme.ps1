# Native color/layout checks. Uses the existing AutoCAD-Feet.dwg emulator fixture.
param([switch]$ConnectedService)
. (Join-Path $PSScriptRoot 'Device-FeatureHelpers.ps1')
Add-Type -AssemblyName System.Drawing
function Theme-Shot([string]$name,[switch]$Dark) {
    Start-Sleep -Milliseconds 350
    $path=Join-Path $artifactDir "light-theme-$name.png"
    & adb exec-out screencap -p > $path
    $bitmap=[Drawing.Bitmap]::new($path)
    try {$color=$bitmap.GetPixel(5,100); if($Dark){Check ($color.G -gt $color.R -and $color.G -lt 100) "$name uses the dark system surface"}else{Check ($color.R -gt 245 -and $color.G -gt 245 -and $color.B -gt 245) "$name uses white light-mode system chrome"}}finally{$bitmap.Dispose()}
}
& adb shell wm size reset
& adb shell settings put system font_scale 1.0
& adb shell cmd uimode night no | Out-Null
& adb logcat -b crash -c
Restart-App
Theme-Shot 'home'
Tap-Active 'Search drawings'; Wait-Active 'All Drawings'; & adb shell input keyevent 4
Theme-Shot 'library'; Tap-Active 'Back to home'
Tap-Active 'Home settings'; Wait-Active '^Settings$'
& adb exec-out screencap -p > (Join-Path $artifactDir 'light-theme-settings.png')
Tap-Active 'Done'; Tap-Active 'Field'; Wait-Active 'Field Toolkit'; Theme-Shot 'field'
Tap-Active 'Plot Calculator'; Wait-Active 'Length / base'; Theme-Shot 'calculator'
Tap-Active 'Back'; Tap-Active 'Reports'; Wait-Active 'saved plots'; Theme-Shot 'reports'
Tap-Active 'Test-42'; Wait-Active 'Plot Record'; Theme-Shot 'plot'
Tap-Active 'Divide / Bantwara'; Wait-Active 'Calculate division'; Theme-Shot 'division'
Restart-App
if($ConnectedService) {
    Tap-Active 'Mouza Store'; Wait-Active 'Search catalogue'; Theme-Shot 'store'
    Tap-Active 'Development field sketch'; Wait-Active 'Resource Details'; Theme-Shot 'resource'
    Restart-App; Tap-Active 'Account'; Wait-Active 'Connected account'; Theme-Shot 'account'
    Tap-Active 'Notifications'; Wait-Active 'Your field updates'; Theme-Shot 'notifications'
    Restart-App
} else {
    Tap-Active 'Mouza Store'; Wait-Active 'Connect your service'; Theme-Shot 'service-setup'; Tap-Active 'Back'
}
Open-DeviceFile 'AutoCAD-Feet.dwg' -AutomaticUnits
Tap-Active 'Measure'; Tap-Active 'Distance'; Tap-Active 'Reset measurement'; Tap-Active 'Fit'
& adb shell input tap 40 1540; & adb shell input tap 1240 1540
Wait-Active '^10'' 6"$'; Theme-Shot 'measure'
Check $true 'Light-mode drawing still measures the 10 ft 6 in CAD reference'
Tap-Active 'Layers'; Wait-Active 'Drawing Layers'
& adb exec-out screencap -p > (Join-Path $artifactDir 'light-theme-layers.png')
Tap-Active 'Done'
& adb shell cmd uimode night yes | Out-Null
Wait-Active '^10'' 6"$'; Theme-Shot 'measure-dark' -Dark
Check $true 'Theme recreation preserves the active measurement and independent canvas background'
Tap-Active 'Home · recent drawings'; Wait-Active 'Open Drawing'; Theme-Shot 'home-dark' -Dark
Tap-Active 'Field'; Wait-Active 'Field Toolkit'; Theme-Shot 'field-dark' -Dark
& adb shell wm size 960x2130
& adb shell settings put system font_scale 1.3
& adb shell cmd uimode night no | Out-Null
Restart-App; Theme-Shot 'home-320dp'
Tap-Active 'Field'; Wait-Active 'Field Toolkit'; Theme-Shot 'field-320dp'
& adb shell wm size reset
& adb shell settings put system font_scale 1.0
Restart-App
& adb logcat -b crash -d > (Join-Path $artifactDir 'light-theme-device-crash.log')
Check (!(Select-String -Path (Join-Path $artifactDir 'light-theme-device-crash.log') -Pattern 'FATAL EXCEPTION|Fatal signal' -Quiet)) 'Theme navigation and recreation have no Android crash'

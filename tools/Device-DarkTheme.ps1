# Applies the supplied dark design to live native flows; preserves app data.
param([switch]$FunctionsOnly)
$runDarkChecks=-not $FunctionsOnly
. (Join-Path $PSScriptRoot 'Device-LocationSearch.ps1') -FunctionsOnly
Add-Type -AssemblyName System.Drawing
function Dark-Shot([string]$name,[switch]$Sheet) {
    $path=Join-Path $artifactDir "dark-theme-$name.png"
    & adb exec-out screencap -p > $path
    $bitmap=[Drawing.Bitmap]::new($path)
    try {
        $lime=0;$surface=0;$paper=0
        for($y=120;$y -lt $bitmap.Height-100;$y+=5){for($x=10;$x -lt $bitmap.Width-10;$x+=5){
            $c=$bitmap.GetPixel($x,$y)
            if($c.R -eq 138 -and $c.G -eq 232 -and $c.B -eq 92){$lime++}
            if(($c.R -eq 23 -and $c.G -eq 27 -and $c.B -eq 30) -or ($c.R -eq 19 -and $c.G -eq 22 -and $c.B -eq 24) -or ($c.R -eq 30 -and $c.G -eq 35 -and $c.B -eq 39)){$surface++}
            if($c.R -eq 242 -and $c.G -eq 245 -and $c.B -eq 243){$paper++}
        }}
        Check ($surface -gt 100 -and $paper -gt 10) "$name uses charcoal surfaces and the supplied text color"
        if(!$Sheet){$c=$bitmap.GetPixel(5,100);Check ($c.R -eq 19 -and $c.G -eq 22 -and $c.B -eq 24) "$name system chrome uses #131618"}
    } finally {$bitmap.Dispose()}
}
if(!$runDarkChecks){return}
& adb shell wm size reset
& adb shell settings put system font_scale 1.0
& adb shell cmd uimode night yes | Out-Null
& adb logcat -b crash -c
$package=& adb shell dumpsys package app.bhusurvey.viewer
Check ([bool]($package -match 'versionName=1.2.4')) 'Installed release is 1.2.4'
Restart-App
Dark-Shot 'home-before-refresh'
Tap-Active 'Home settings';Wait-Active '^Settings$';Dark-Shot 'settings' -Sheet
Read-Ui -Compressed
$toggle=$script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Switch' -and $_.'content-desc' -eq 'Dark canvas'} | Select-Object -First 1
if($toggle.checked -ne 'true'){Tap-Node $toggle}
Tap-Active 'Done'
Open-CadFile 'AutoCAD-Feet.dwg'
Tap-Active 'Measure';Tap-Active 'Distance';Tap-Active 'Reset measurement';Tap-Active 'Fit'
& adb shell input tap 40 1540
& adb shell input tap 1240 1540
Wait-Active '^10'' 6"$'
Check $true 'Reference line still measures 10 ft 6 in with the dark sheet'
Dark-Shot 'measurement'
Tap-Active 'Measurement result. Tap for precise values.';Wait-Active '^Measurement details$';Dark-Shot 'measurement-details' -Sheet;Tap-Active 'Done'
Tap-Active 'Layers';Wait-Active '^Drawing Layers$';Dark-Shot 'layers' -Sheet;Tap-Active 'Hide all';Tap-Active 'Show all';Tap-Active 'Done'
Tap-Active 'Drawing tools and settings';Wait-Active '^Drawing Tools$';Dark-Shot 'tools' -Sheet;Tap-Active 'Settings';Tap-Active 'Object snap options';Wait-Active '^Object Snap Options$';Dark-Shot 'snap' -Sheet;Tap-Active 'Done'
Tap-Active 'Drawing tools and settings';Tap-Active 'Drawing details & diagnostics';Wait-Active 'Coordinate & File Metadata';Dark-Shot 'diagnostics'
& adb shell input swipe 650 2300 650 900 300
Tap-Active 'Drawing properties';Wait-Active '^Drawing properties$';Dark-Shot 'properties';Tap-Active 'Done';Tap-Active 'Return to Canvas'
Tap-Active 'Home · recent drawings';Wait-Active '^Open Drawing$';Dark-Shot 'home'
Read-Ui -Compressed
Check ($script:ui.OuterXml -notmatch 'Open drawing to refresh preview') 'Imported drawing supplies its real dark thumbnail'
Tap-Active 'Search drawings';Wait-Active '^All Drawings$';& adb shell input keyevent 4;Dark-Shot 'library';Tap-Active 'Back to home'
Tap-Active 'Field';Wait-Active '^Field Toolkit$';Dark-Shot 'field'
Tap-Active 'Plot Calculator';Wait-Active 'Length / base';Dark-Shot 'calculator';Tap-Active 'Back'
Tap-Active 'Reports';Wait-Active 'saved plots';Dark-Shot 'reports';Tap-Active 'Back';Tap-Active 'Back'
Tap-Active 'Store';Wait-Active 'Connect your service';Dark-Shot 'service-setup';Tap-Active 'Back'
& adb shell cmd uimode night no | Out-Null
Wait-Active '^Open Drawing$'
& adb exec-out screencap -p > (Join-Path $artifactDir 'dark-theme-light-regression.png')
$bitmap=[Drawing.Bitmap]::new((Join-Path $artifactDir 'dark-theme-light-regression.png'))
try {$c=$bitmap.GetPixel(5,100);Check ($c.R -eq 255 -and $c.G -eq 255 -and $c.B -eq 255) 'Light theme retains white system chrome'}finally{$bitmap.Dispose()}
& adb shell cmd uimode night yes | Out-Null
Wait-Active '^Open Drawing$'
& adb shell wm size 960x1920
& adb shell settings put system font_scale 1.3
Restart-App;Dark-Shot 'compact-home'
Tap-Active 'Home settings';Wait-Active '^Settings$';Dark-Shot 'compact-settings' -Sheet;Tap-Active 'Done'
& adb shell wm size reset
& adb shell settings put system font_scale 1.0
Restart-App
& adb logcat -b crash -d > (Join-Path $artifactDir 'dark-theme-crash.log')
Check (!(Select-String -Path (Join-Path $artifactDir 'dark-theme-crash.log') -Pattern 'FATAL EXCEPTION|Fatal signal' -Quiet)) 'Dark/light navigation and recreation have no Android crash'

param([switch]$AfterNavigation,[switch]$PreviewOnly)
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
function Shot([string]$name) { Start-Sleep -Milliseconds 800; $p=Join-Path $artifactDir "redesign-$name.png"; & adb exec-out screencap -p > $p; return $p }
function Menu([string]$name) { Tap-Text 'Drawing tools and settings'; Wait-Text '^Drawing Tools$'; Tap-Text $name }
Add-Type -AssemblyName System.Drawing
function Difference([string]$a,[string]$b) {
    $first=[Drawing.Bitmap]::new($a); $second=[Drawing.Bitmap]::new($b); $different=0
    try { for($y=550;$y -lt 2400;$y+=4) { for($x=16;$x -lt 1264;$x+=4) { if($first.GetPixel($x,$y).ToArgb() -ne $second.GetPixel($x,$y).ToArgb()){$different++} } } }
    finally {$first.Dispose();$second.Dispose()}; return $different
}
if(!$PreviewOnly) {
& adb shell cmd uimode night no | Out-Null; Restart-App
Open-DeviceFile 'AutoCAD-Feet.dwg' -AutomaticUnits
Read-Ui; if($script:ui.OuterXml -match 'Collapse measurement'){Tap-Text 'Collapse measurement'}
Tap-Text 'Layers'; Tap-Text 'Show all'; Tap-Text 'Done'
Tap-Text 'Fit'; $fit=Shot 'canvas-final'
if(!$AfterNavigation) {
& adb shell input swipe 480 1400 760 1500 600; $pan=Shot 'pan-final'
Check ((Difference $fit $pan) -gt 100) 'Pan changes rendered geometry in the redesigned canvas'
& adb shell 'CLASSPATH=/data/local/tmp/bhusurvey-device-gestures.jar app_process / DeviceGestures doubletap 640 1400 300 750' | Out-Null
$restored=Shot 'doubletap-final'; Check ((Difference $fit $restored) -lt 5) 'Double tap restores the fitted view'
& adb shell 'CLASSPATH=/data/local/tmp/bhusurvey-device-gestures.jar app_process / DeviceGestures pinch 640 1400 300 750' | Out-Null
$pinch=Shot 'pinch-final'; Check ((Difference $fit $pinch) -gt 100) 'Pinch zoom changes the drawing scale'
}
Tap-Text 'Fit'; Tap-Text 'Layers'; Tap-Text 'Hide all'; Tap-Text 'Done'; $hidden=Shot 'layers-hidden-final'
Check ((Difference $fit $hidden) -gt 100) 'Layer toggles remove rendered geometry'
Tap-Text 'Layers'; Tap-Text 'Show all'; Tap-Text 'Done'; $shown=Shot 'layers-shown-final'
Check ((Difference $fit $shown) -lt 5) 'Showing layers restores the unchanged geometry'
Menu 'Settings'; Tap-Text 'Dark canvas'; Tap-Text 'Done'; $dark=Shot 'canvas-dark-final'
Check ((Difference $fit $dark) -gt 1000) 'Canvas background toggle redraws the canvas'; Menu 'Settings'; Tap-Text 'Dark canvas'; Tap-Text 'Done'
Open-DeviceFile 'Text-compatibility.dxf' -AutomaticUnits
Read-Ui; if($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Drawing units'}) {Tap-Text 'View only'}
Menu 'Drawing fonts'; Wait-Text '^Drawing Fonts$'; Tap-Text 'Import TTF / OTF Font'
Read-Ui; Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Search' } | Select-Object -First 1)
& adb shell input text krutidev; & adb shell input keyevent 66
Wait-Text '^krutidev-010-hindi-font-download.ttf$'; Tap-Text 'krutidev-010-hindi-font-download.ttf'
Wait-Text 'Imported.*Kruti Dev 010'; Check $true 'Redesigned font import resolves the original Kruti Dev 010 family'; $null=Shot 'kruti-font-final'
Tap-Text 'Done'; Tap-Text 'Fit'; $null=Shot 'kruti-text-final'
Tap-Text 'Home · recent drawings'; Wait-Text '^Continue Working$'
& adb shell wm size 960x1920; & adb shell settings put system font_scale 1.3
Restart-App; Start-Sleep -Seconds 2; $null=Shot 'compact-home-final'; Tap-Text 'Search drawings'; Wait-Text '^All Drawings$'; & adb shell input keyevent 4
$null=Shot 'compact-library-final'; Tap-Text 'Back to home'
Open-DeviceFile 'AutoCAD-Feet.dwg' -AutomaticUnits; Tap-Text 'Measure'; Tap-Text 'Distance'; Tap-Text 'Fit'; $null=Shot 'compact-measure-final'
Read-Ui; Check ([bool]($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Collapse measurement' -and $_.enabled -eq 'true' })) '320dp with 1.3 font scale retains measurement controls'
Tap-Text 'Object snap options'; Wait-Text '^Object Snap Options$'; $null=Shot 'compact-snaps-final'; Tap-Text 'Done'
Menu 'Settings'; $null=Shot 'compact-settings-final'; Tap-Text 'Done'
& adb shell wm size reset; & adb shell settings put system font_scale 1.0
}
Restart-App; Tap-Text 'Store'; Wait-Text '^UPCOMING · DESIGN PREVIEW$'; $null=Shot 'store-final'
# The uncompressed UIAutomator tree deliberately includes accessibility-hidden views.
Read-Ui -Compressed
Check (@($script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Button' -and $_.text -eq 'Open Drawing'}).Count -eq 0) 'Preview hides underlying native content from accessibility focus'
Tap-Text 'Close design preview'; Wait-Text '^Open Drawing$'; Check $true 'Closing the preview restores accessible home controls'
& adb logcat -d -b crash > (Join-Path $artifactDir 'redesign-interaction-crash.log')
'Interaction, font and compact checks completed.'

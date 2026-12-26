# Pixel 9 Pro API 36 emulator: native multi-touch, pixel comparisons and layer/snap checks.
param([string]$AndroidSdkDirectory="$env:LOCALAPPDATA/Android/Sdk",[string]$JavaSdkDirectory='C:/Program Files/Android/Android Studio/jbr')
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
$env:JAVA_HOME=$JavaSdkDirectory
$buildTools=Get-ChildItem (Join-Path $AndroidSdkDirectory 'build-tools') -Directory | Sort-Object Name -Descending | Select-Object -First 1
$platform=Join-Path $AndroidSdkDirectory 'platforms/android-36/android.jar'
$classes=Join-Path $artifactDir 'device-gestures'
$jar=Join-Path $artifactDir 'device-gestures.jar'
New-Item -ItemType Directory -Force $classes | Out-Null
& "$JavaSdkDirectory/bin/javac.exe" -cp $platform -d $classes (Join-Path $PSScriptRoot 'DeviceGestures.java')
if($LASTEXITCODE){throw 'Gesture helper compilation failed'}
& (Join-Path $buildTools.FullName 'd8.bat') --lib $platform --output $jar (Join-Path $classes 'DeviceGestures.class')
if($LASTEXITCODE){throw 'Gesture helper dex conversion failed'}
& adb push $jar /data/local/tmp/bhusurvey-device-gestures.jar | Out-Null
& adb shell chmod 444 /data/local/tmp/bhusurvey-device-gestures.jar
function Gesture([string]$kind) {
    $result=& adb shell "CLASSPATH=/data/local/tmp/bhusurvey-device-gestures.jar app_process / DeviceGestures $kind 640 1400 300 750"
    if($LASTEXITCODE -ne 0 -or $result -notmatch "Injected $kind"){throw "Gesture injection failed: $result"}
}
function Snapshot([string]$name) {
    Start-Sleep -Milliseconds 700
    $path=Join-Path $artifactDir "check-$name.png"
    & adb exec-out screencap -p > $path
    return $path
}
Add-Type -AssemblyName System.Drawing
function Difference([string]$a,[string]$b) {
    $first=[Drawing.Bitmap]::new($a); $second=[Drawing.Bitmap]::new($b); $different=0
    try {
        for($y=500;$y -lt 2400;$y+=8) { for($x=64;$x -lt 1216;$x+=8) {
            if($first.GetPixel($x,$y).ToArgb() -ne $second.GetPixel($x,$y).ToArgb()){$different++}
        }}
    } finally {$first.Dispose();$second.Dispose()}
    return $different
}
Restart-App
& adb push (Join-Path $PSScriptRoot '../src/BhuSurvey.Android/Assets/Field-sketch.dxf') /sdcard/Download/BhuSurvey-reference.dxf | Out-Null
Open-DeviceFile 'BhuSurvey-reference.dxf'; Wait-Text '^Drawing units$'; Tap-Text 'Keep current'; Wait-Text '^Fit$'
Read-Ui; Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Drawing tools and settings' } | Select-Object -First 1); Wait-Text '^Drawing tools$'; Tap-Text 'Settings'; Wait-Text '^Settings$'
$dark=$script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Dark canvas' } | Select-Object -First 1
if($dark.checked -eq 'false'){Tap-Node $dark}
Tap-Text 'Done'; Tap-Text 'Fit'
$baseline=Snapshot 'navigation-fit'
Tap-Text 'Layers'; Wait-Text '^Drawing layers$'; Tap-Text 'Hide all'; Read-Ui
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.CheckBox' -and $_.checked -eq 'true' }).Count -eq 0) 'Hide all clears every layer toggle'
Tap-Text 'Done'; $hidden=Snapshot 'layers-hidden'
Check ((Difference $baseline $hidden) -gt 100) 'Hidden layers disappear from the rendered canvas'
Tap-Text 'Layers'; Wait-Text '^Drawing layers$'; Tap-Text 'Show all'; Read-Ui
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.CheckBox' -and $_.checked -eq 'false' }).Count -eq 0) 'Show all restores every layer toggle'
Tap-Text 'Done'; $shown=Snapshot 'layers-shown'
Check ((Difference $baseline $shown) -lt 3) 'Layer restoration reproduces the original drawing'
& adb shell input swipe 480 1400 760 1500 600
$panned=Snapshot 'pan'; Check ((Difference $baseline $panned) -gt 100) 'One-finger pan moves the rendered drawing'
Gesture 'doubletap'
$fit=Snapshot 'doubletap-fit'; Check ((Difference $baseline $fit) -lt 3) 'Double tap restores the fitted camera'
Gesture 'pinch'
$pinched=Snapshot 'pinch'; Check ((Difference $baseline $pinched) -gt 100) 'Two-pointer pinch changes the drawing scale'
Gesture 'doubletap'
$fit=Snapshot 'pinch-fit'; Check ((Difference $baseline $fit) -lt 3) 'Fit remains exact after a pinch gesture'
Tap-Text 'Measure'
& adb shell input motionevent DOWN 280 1718
$null=Snapshot 'endpoint-loupe'
& adb shell input motionevent UP 280 1718
& adb shell input tap 459 1718
Wait-Text '^10'' 6"'
Check ($script:ui.OuterXml -match '15.909 kadi') 'Endpoint OSNAP measures the reference after navigation'
& adb shell input tap 280 1718
Wait-Text '21'' 0"'
Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.text -match '21'' 0"' }).Count -gt 0) 'Measurement chain totals two reference segments correctly'
$null=Snapshot 'measurement-chain'
'Navigation checks completed.'


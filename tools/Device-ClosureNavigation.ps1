# Run after Device-ClosureArea. Reinstalls the final APK and reopens the actual
# saved test workspace, then checks light canvas, pinch and pan without adding points.
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
& adb install -r (Join-Path $PSScriptRoot '../artifacts/BhuSurvey-1.6.0-Release.apk')
if($LASTEXITCODE){throw 'Final APK install failed'}
$jdk='C:/Program Files/Android/Android Studio/jbr'
$sdk="$env:LOCALAPPDATA/Android/Sdk";$env:JAVA_HOME=$jdk
$buildTools=Get-ChildItem (Join-Path $sdk 'build-tools') -Directory | Sort-Object Name -Descending | Select-Object -First 1
$classes=Join-Path $artifactDir 'device-gestures';$jar=Join-Path $artifactDir 'device-gestures.jar';$platform=Join-Path $sdk 'platforms/android-36/android.jar'
New-Item -ItemType Directory -Force $classes | Out-Null
& "$jdk/bin/javac.exe" -cp $platform -d $classes (Join-Path $PSScriptRoot 'DeviceGestures.java')
if($LASTEXITCODE){throw 'Gesture helper compile failed'}
& (Join-Path $buildTools.FullName 'd8.bat') --lib $platform --output $jar (Join-Path $classes 'DeviceGestures.class')
if($LASTEXITCODE){throw 'Gesture helper dex failed'}
& adb push $jar /data/local/tmp/bhusurvey-device-gestures.jar
& adb shell chmod 444 /data/local/tmp/bhusurvey-device-gestures.jar
Add-Type -AssemblyName System.Drawing
function Closure-PixelDifference([string]$first,[string]$second) {
    $a=[Drawing.Bitmap]::new($first);$b=[Drawing.Bitmap]::new($second);$count=0
    try {for($y=500;$y -lt 2000;$y+=8){for($x=64;$x -lt 1216;$x+=8){if($a.GetPixel($x,$y).ToArgb() -ne $b.GetPixel($x,$y).ToArgb()){$count++}}}}
    finally {$a.Dispose();$b.Dispose()};return $count
}
function Closure-ExactReport {
    Read-Ui -Compressed
    $value=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like '*. Tap for precise values.'} | Select-Object -First 1
    Tap-Node $value;Audit-Tap 'Show full precision'
    $report=$null
    for($attempt=0;$attempt -lt 12;$attempt++) {
        Read-Ui -Compressed
        $report=($script:ui.SelectNodes('//node') | Where-Object {$_.text -like 'Segment:*' -and $_.text -match 'Region 2:'} | Select-Object -First 1).text
        if($report){break}
        if(!(Audit-Scroll)){break}
    }
    if(!$report -or ([regex]::Matches($report,'Perimeter:')).Count -ne 2){throw 'Both full-precision region perimeters are required'}
    Audit-Tap 'Done'
    return $report
}
Audit-Profile '1280x2856' 480 0 1 'no'
Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'Closure-area.dxf';Audit-WaitDrawing
Audit-Tap 'Drawing tools and settings';Audit-Tap 'Settings';Audit-Tap 'Advanced Settings'
Read-Ui -Compressed
$toggle=$script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Switch' -and $_.'content-desc' -eq 'Auto Area on Closure'} | Select-Object -First 1
Check ($toggle.checked -eq 'false') 'Final APK retains the explicitly disabled setting.'
Tap-Node $toggle;Audit-Tap 'Done';Audit-Tap 'Measure';Audit-Tap 'Distance';Wait-Active 'Area 2 · 84 ft²'
Check $true 'Final APK restores real measured points and recalculates both closed regions.'
Audit-Tap 'Drawing tools and settings';Read-Ui -Compressed
$wasDark=[bool](Audit-Node 'Switch to light canvas')
if($wasDark){Audit-Tap 'Switch to light canvas'}else{Audit-Tap 'Done'}
$exactBefore=Closure-ExactReport
Audit-Tap 'Finish';Audit-Tap 'Fit';Audit-Shot 'closure-light-canvas'
$before=Join-Path $artifactDir 'ui-audit-closure-light-canvas.png'
$result=& adb shell 'CLASSPATH=/data/local/tmp/bhusurvey-device-gestures.jar app_process / DeviceGestures pinch 640 1400 300 750'
Check ($LASTEXITCODE -eq 0 -and $result -match 'Injected pinch') 'Native two-pointer pinch was delivered.'
Audit-Shot 'closure-pinch';$pinch=Join-Path $artifactDir 'ui-audit-closure-pinch.png'
Check ((Closure-PixelDifference $before $pinch) -gt 100) 'Pinch changes the rendered drawing/overlay scale.'
& adb shell input swipe 480 1200 700 1320 500
Audit-Shot 'closure-pan';$pan=Join-Path $artifactDir 'ui-audit-closure-pan.png'
Check ((Closure-PixelDifference $pinch $pan) -gt 100) 'Pan moves the rendered drawing/overlays.'
Audit-Tap 'Measure';Wait-Active 'Area 2 · 84 ft²'
$exactAfter=Closure-ExactReport
Check ($exactBefore -ceq $exactAfter) 'Full-precision segment, chain, angles, both areas and both perimeters remain unchanged after native pinch/pan.'
Write-Output $exactAfter
Audit-Tap 'Drawing tools and settings';Audit-Tap 'Settings';Audit-Tap 'Advanced Settings'
Audit-Tap 'Auto Area on Closure';Audit-Tap 'Done'
if($wasDark){Audit-Tap 'Drawing tools and settings';Audit-Tap 'Switch to dark canvas'}
Audit-Tap 'Finish';Audit-Tap 'Fit';Audit-Shot 'closure-final-off'
$crash=& adb logcat -b crash -d;$crash | Set-Content (Join-Path $artifactDir 'closure-final-crash.log')
Check (!($crash -match 'FATAL EXCEPTION|Fatal signal')) 'Final APK recorded no Android crash.'

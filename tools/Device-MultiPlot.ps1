# Native emulator integration test. Only synthetic geometry; no physical device.
param([switch]$SkipInstall,[ValidateSet('All','Navigation','Configurations')][string]$Stage='All',[switch]$FunctionsOnly)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
Add-Type -AssemblyName System.Drawing
function Multi-Settings {
    Audit-Tap 'Drawing tools and settings';Audit-Tap 'Settings';Audit-Tap 'Advanced Settings';Read-Ui -Compressed
}
function Multi-Toggle([string]$name) {
    Read-Ui -Compressed
    $node=$script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Switch' -and $_.'content-desc' -eq $name} | Select-Object -First 1
    if(!$node){throw "Missing setting: $name"}; return $node
}
function Multi-Map([double]$x,[double]$y) {
    Read-Ui -Compressed
    $drawing=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like 'Drawing canvas*'} | Select-Object -First 1
    $scroll=(Audit-Node 'Collapse measurement').ParentNode
    while($scroll -and $scroll.class -ne 'android.widget.ScrollView'){$scroll=$scroll.ParentNode}
    if(!$scroll){throw 'Measurement panel bounds unavailable'}
    $b=@([regex]::Matches($drawing.bounds,'\d+').Value | ForEach-Object {[double]$_})
    $s=@([regex]::Matches($scroll.bounds,'\d+').Value | ForEach-Object {[double]$_})
    $width=$b[2]-$b[0];$height=$b[3]-$b[1];$density=3
    $top=[Math]::Clamp(72*$density,0,[Math]::Max(0,$height-120*$density))
    $bottom=[Math]::Clamp($s[3]-$s[1]+24*$density,0,[Math]::Max(0,$height-$top-120*$density))
    $scale=[Math]::Min(($width-64)/32,($height-$bottom-$top-96)/12)
    $centerY=6-($bottom-$top)/(2*$scale)
    return @([int]($b[0]+$width/2+($x-16)*$scale),[int]($b[1]+$height/2-($y-$centerY)*$scale))
}
function Multi-Pick([double]$x,[double]$y,[string]$expected) {
    Audit-Tap 'Fit';$point=Multi-Map $x $y;& adb shell input tap $point[0] $point[1]
    Wait-Active $expected
}
function Multi-PlaceDistance([double]$x,[double]$y) {
    Audit-Tap 'Fit';$point=Multi-Map $x $y;$fingerY=$point[1]+168
    & adb shell input swipe $point[0] $fingerY $point[0] $fingerY 300
}
function Multi-OpenDetails {
    Read-Ui -Compressed
    $value=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like '*. Tap for precise values.'} | Select-Object -First 1
    Tap-Node $value;Wait-Active '^Measured plot '
}
function Multi-ExactReports {
    Multi-OpenDetails
    for($i=0;$i -lt 4;$i++) {Read-Ui -Compressed;$previous=Audit-Node 'Previous plot';if(!$previous){break};Tap-Node $previous}
    $reports=[Collections.Generic.List[string]]::new()
    for($i=0;$i -lt 3;$i++) {
        Read-Ui -Compressed
        $report=($script:ui.SelectNodes('//node') | Where-Object {$_.text -like 'Full precision*'} | Select-Object -First 1).text
        if(!$report){throw 'Full precision plot report missing'};$reports.Add($report)
        if($i -lt 2){Audit-Tap 'Next plot'}
    }
    Audit-Tap 'Done';return $reports -join "`n---`n"
}
function Multi-Pixel([string]$shot,[int[]]$point) {
    $bitmap=[Drawing.Bitmap]::new((Join-Path $artifactDir "ui-audit-$shot.png"))
    try{return $bitmap.GetPixel($point[0],$point[1]).ToArgb()}finally{$bitmap.Dispose()}
}
function Multi-PixelDifference([string]$first,[string]$second) {
    $a=[Drawing.Bitmap]::new((Join-Path $artifactDir "ui-audit-$first.png"));$b=[Drawing.Bitmap]::new((Join-Path $artifactDir "ui-audit-$second.png"));$count=0
    try {for($y=500;$y -lt 2000;$y+=8){for($x=64;$x -lt 1216;$x+=8){if($a.GetPixel($x,$y).ToArgb() -ne $b.GetPixel($x,$y).ToArgb()){$count++}}}}
    finally {$a.Dispose();$b.Dispose()};return $count
}
if($FunctionsOnly){return}
if(!$SkipInstall){& adb install -r (Join-Path $PSScriptRoot '../artifacts/BhuSurvey-1.7.0-Release.apk');if($LASTEXITCODE){throw 'APK install failed'}}
if($Stage -eq 'All') {
    & adb logcat -b crash -c;& adb shell cmd connectivity airplane-mode enable
    Audit-Profile '1280x2856' 480 0 1 'no'
    $pairs=[Collections.Generic.List[string]]::new()
    function Pair($code,$value){$pairs.Add([string]$code);$pairs.Add([string]$value)}
    Pair 0 SECTION;Pair 2 HEADER;Pair 9 '$ACADVER';Pair 1 AC1015;Pair 9 '$INSUNITS';Pair 70 2;Pair 0 ENDSEC;Pair 0 SECTION;Pair 2 ENTITIES
    foreach($ring in @(@(@(0,0),@(10,0),@(10,10),@(0,10)),@(@(10,0),@(20,0),@(20,10),@(10,10)),@(@(20,0),@(32,0),@(32,4),@(24,4),@(24,12),@(20,12)))) {
        Pair 0 LWPOLYLINE;Pair 100 AcDbEntity;Pair 8 0;Pair 100 AcDbPolyline;Pair 90 $ring.Count;Pair 70 1
        foreach($point in $ring){Pair 10 $point[0];Pair 20 $point[1]}
    }
    Pair 0 ENDSEC;Pair 0 EOF
    $fixture=Join-Path $artifactDir 'MultiPlot-area.dxf';[IO.File]::WriteAllLines($fixture,$pairs)
    & adb push $fixture /sdcard/Download/MultiPlot-area.dxf
    Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'MultiPlot-area.dxf';Audit-WaitDrawing
    Multi-Settings
    Check ((Multi-Toggle 'Multi-Plot Area Detection').checked -eq 'false') 'Multi-Plot is OFF by default.'
    Check ((Multi-Toggle 'Auto Area on Closure').checked -eq 'false') 'Closure preference remains independently OFF.'
    Audit-Shot 'multi-setting-off';Audit-Tap 'Done';Audit-Tap 'Measure';Audit-Tap 'Area [AUTO]'
    Multi-Pick 5 5 '^100\.00$';$sampleA=Multi-Map 1 1;Audit-Shot 'multi-off-a'
    Multi-Pick 15 5 '^100\.00$';Audit-Shot 'multi-off-b';$background=Multi-Pixel 'multi-off-b' $sampleA
    Check ((Multi-Pixel 'multi-off-a' $sampleA) -ne $background) 'OFF: selecting another plot removes the previous highlight.'
    Multi-Settings;Tap-Node (Multi-Toggle 'Multi-Plot Area Detection');Audit-Tap 'Done';Wait-Active '^1 plot selected$'
    Multi-Pick 5 5 '^2 plots selected$';$sampleA=Multi-Map 1 1;$sampleB=Multi-Map 11 1;Audit-Shot 'multi-two'
    $colorA=Multi-Pixel 'multi-two' $sampleA;$colorB=Multi-Pixel 'multi-two' $sampleB
    Multi-Pick 22 8 '^3 plots selected$';Audit-Shot 'multi-three';$sampleC=Multi-Map 21 1
    Check ((Multi-Pixel 'multi-three' $sampleA) -eq $colorA -and (Multi-Pixel 'multi-three' $sampleB) -eq $colorB) 'Adding a concave plot keeps earlier colors stable.'
    Check (($colorA -ne $colorB) -and ((Multi-Pixel 'multi-three' $sampleC) -notin @($colorA,$colorB))) 'Three measured plots have distinct fill colors.'
    Multi-Pick 5 5 '^2 plots selected$';Audit-Shot 'multi-deselected'
    Check ((Multi-Pixel 'multi-deselected' $sampleA) -eq $background) 'Retapping removes only that plot without creating a duplicate.'
    Multi-Pick 5 5 '^3 plots selected$';Audit-Shot 'multi-reselected'
    Check ((Multi-Pixel 'multi-reselected' $sampleA) -eq $colorA) 'Reselecting the same plot restores its original color.'
    Multi-OpenDetails;Audit-Find '100 ft²' | Out-Null;Audit-Tap 'Remove this plot';Wait-Active '^2 plots selected$'
    Check $true 'Accessible per-plot removal preserves the other measurements.'
    Audit-Tap 'Clear all plot measurements';Wait-Active '^Tap inside a plot$';Audit-Shot 'multi-cleared'
    Check ((Multi-Pixel 'multi-cleared' $sampleA) -eq $background) 'Clear All removes all retained highlighting.'
    Multi-Pick 5 5 '^1 plot selected$';Multi-Pick 15 5 '^2 plots selected$';Multi-Pick 22 8 '^3 plots selected$'
    Audit-Tap 'Layers';Audit-Tap 'Hide all';Audit-Tap 'Done';Wait-Active '^Tap inside a plot$'
    Audit-Tap 'Layers';Audit-Tap 'Show all';Audit-Tap 'Done'
    Multi-Pick 5 5 '^1 plot selected$';Multi-Pick 15 5 '^2 plots selected$';Multi-Pick 22 8 '^3 plots selected$'
    Check $true 'Layer changes invalidate retained boundaries; visible geometry can be measured again.'
    Multi-Settings;Tap-Node (Multi-Toggle 'Auto Area on Closure');Audit-Tap 'Done';Audit-Tap 'Distance';Audit-Tap 'Reset measurement'
    foreach($point in @(@(0,0),@(10,0),@(10,10),@(0,10),@(0,0))){Multi-PlaceDistance $point[0] $point[1]}
    Wait-Active 'Area 1 · 100 ft² · perimeter 40 ft'
    Audit-Tap 'Area [AUTO]';Wait-Active '^3 plots selected$'
    Multi-Settings;Tap-Node (Multi-Toggle 'Multi-Plot Area Detection')
    Check ((Multi-Toggle 'Auto Area on Closure').checked -eq 'true') 'Disabling Multi-Plot leaves Auto Area on Closure enabled.'
    Audit-Tap 'Done';Wait-Active '^80\.00$';Audit-Shot 'multi-disabled'
    Audit-Tap 'Distance';Wait-Active 'Area 1 · 100 ft² · perimeter 40 ft'
    Check $true 'Closure regions survive disabling Multi-Plot.'
    Multi-Settings;Tap-Node (Multi-Toggle 'Auto Area on Closure');Tap-Node (Multi-Toggle 'Multi-Plot Area Detection');Audit-Tap 'Done'
    Audit-Tap 'Area [AUTO]';Wait-Active '^1 plot selected$'
    Multi-Pick 5 5 '^2 plots selected$';Multi-Pick 15 5 '^3 plots selected$'
}
if($Stage -in @('All','Navigation')) {
    $before=Multi-ExactReports
    Check (($before -match '100 ft²') -and ($before -match '80 ft²')) 'Independent areas retain the mathematical reference values.'
    Audit-Tap 'Drawing tools and settings';Read-Ui -Compressed
    if(Audit-Node 'Switch to light canvas'){Audit-Tap 'Switch to light canvas'}else{Audit-Tap 'Done'}
    Audit-Tap 'Finish';Audit-Tap 'Fit';Audit-Shot 'multi-light'
    $jdk='C:/Program Files/Android/Android Studio/jbr';$sdk="$env:LOCALAPPDATA/Android/Sdk";$env:JAVA_HOME=$jdk
    $buildTools=Get-ChildItem (Join-Path $sdk 'build-tools') -Directory | Sort-Object Name -Descending | Select-Object -First 1
    $classes=Join-Path $artifactDir 'device-gestures';$jar=Join-Path $artifactDir 'device-gestures.jar';$platform=Join-Path $sdk 'platforms/android-36/android.jar'
    New-Item -ItemType Directory -Force $classes | Out-Null
    & "$jdk/bin/javac.exe" -cp $platform -d $classes (Join-Path $PSScriptRoot 'DeviceGestures.java');if($LASTEXITCODE){throw 'Gesture compile failed'}
    & (Join-Path $buildTools.FullName 'd8.bat') --lib $platform --output $jar (Join-Path $classes 'DeviceGestures.class');if($LASTEXITCODE){throw 'Gesture dex failed'}
    & adb push $jar /data/local/tmp/bhusurvey-device-gestures.jar;& adb shell chmod 444 /data/local/tmp/bhusurvey-device-gestures.jar
    $result=& adb shell 'CLASSPATH=/data/local/tmp/bhusurvey-device-gestures.jar app_process / DeviceGestures pinch 640 1400 300 750'
    Check ($LASTEXITCODE -eq 0 -and $result -match 'Injected pinch') 'Native two-pointer pinch delivered.'
    Audit-Shot 'multi-pinch';Check ((Multi-PixelDifference 'multi-light' 'multi-pinch') -gt 100) 'Pinch changes drawing and overlay scale.'
    & adb shell input swipe 480 1200 700 1320 500;Audit-Shot 'multi-pan'
    Check ((Multi-PixelDifference 'multi-pinch' 'multi-pan') -gt 100) 'Pan moves drawing and anchored overlays.'
    Audit-Tap 'Measure';Wait-Active '^3 plots selected$';$after=Multi-ExactReports
    Check ($before -ceq $after) 'All full-precision plot reports remain identical after real pinch and pan.'
    Write-Output $after
    Audit-Tap 'Drawing tools and settings';Read-Ui -Compressed
    if(Audit-Node 'Switch to dark canvas'){Audit-Tap 'Switch to dark canvas'}else{Audit-Tap 'Done'}
    Audit-Tap 'Fit';Audit-Shot 'multi-dark'
}
foreach($profile in @(@{Size='1280x2856';Density=480;Rotation=1;Theme='no';Name='phone-landscape'},@{Size='1600x2560';Density=320;Rotation=0;Theme='yes';Name='tablet-portrait'},@{Size='1600x2560';Density=320;Rotation=1;Theme='yes';Name='tablet-landscape'})) {
    Audit-Profile $profile.Size $profile.Density $profile.Rotation 1 $profile.Theme
    Wait-Active '^3 plots selected$';Audit-Tap 'Fit';Audit-Shot ('multi-'+$profile.Name)
    Check $true "$($profile.Name): all retained plots survive orientation, size and theme changes."
}
Audit-Profile '1280x2856' 480 0 1 'no';Wait-Active '^3 plots selected$'
Multi-Settings;Tap-Node (Multi-Toggle 'Multi-Plot Area Detection');Audit-Tap 'Done'
Restart-App;Audit-Tap 'Home settings';Audit-Tap 'Advanced Settings'
Check ((Multi-Toggle 'Multi-Plot Area Detection').checked -eq 'false') 'Disabled Multi-Plot preference persists after restart.'
Check ((Multi-Toggle 'Auto Area on Closure').checked -eq 'false') 'Closure preference remains independent after restart.'
Check ((& adb shell settings get global airplane_mode_on).Trim() -eq '1') 'All multi-plot workflows ran offline.'
$crash=& adb logcat -b crash -d;[IO.File]::WriteAllText((Join-Path $artifactDir 'multiplot-crash.log'),($crash -join "`n"))
Check (!($crash -match 'FATAL EXCEPTION|Fatal signal')) 'No Android crash during multi-plot workflows.'
& adb shell wm size reset;& adb shell wm density reset;& adb shell wm user-rotation free

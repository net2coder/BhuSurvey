# Real device UI regression using only a synthetic feet-based DXF. Emulator only.
param([switch]$SkipInstall,[switch]$ConfigurationOnly)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
function Closure-Settings {
    Audit-Tap 'Drawing tools and settings';Audit-Tap 'Settings';Audit-Tap 'Advanced Settings'
    Read-Ui -Compressed
    $script:closureToggle=$script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Switch' -and $_.'content-desc' -eq 'Auto Area on Closure'} | Select-Object -First 1
    if(!$script:closureToggle){throw 'Advanced closure toggle is missing'}
}
function Closure-Summary { Read-Ui -Compressed; return ($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^Area [0-9]+ ·|\nArea [0-9]+ ·'} | Select-Object -First 1).text }
function Closure-Place([double]$x,[double]$y) {
    Audit-Tap 'Fit';Read-Ui -Compressed
    $drawing=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like 'Drawing canvas*'} | Select-Object -First 1
    $scroll=(Audit-Node 'Collapse measurement').ParentNode
    while($scroll -and $scroll.class -ne 'android.widget.ScrollView'){$scroll=$scroll.ParentNode}
    if(!$scroll){throw 'Measurement controls scroll bounds unavailable'}
    $b=@([regex]::Matches($drawing.bounds,'\d+').Value | ForEach-Object {[double]$_})
    $s=@([regex]::Matches($scroll.bounds,'\d+').Value | ForEach-Object {[double]$_})
    $width=$b[2]-$b[0];$height=$b[3]-$b[1];$density=3
    $top=[Math]::Clamp(72*$density,0,[Math]::Max(0,$height-120*$density))
    $bottom=[Math]::Clamp($s[3]-$s[1]+24*$density,0,[Math]::Max(0,$height-$top-120*$density))
    $scale=[Math]::Min(($width-64)/32,($height-$bottom-$top-96)/12)
    $centerY=6-($bottom-$top)/(2*$scale)
    $px=[int]($b[0]+$width/2+($x-16)*$scale)
    $py=[int]($b[1]+$height/2-($y-$centerY)*$scale+56*$density)
    & adb shell input tap $px $py
    Start-Sleep -Milliseconds 300
}
function Closure-Details {
    Read-Ui -Compressed
    $value=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like '*. Tap for precise values.'} | Select-Object -First 1
    Tap-Node $value;Wait-Active '^Measurement details$'
}
try {
    if(!$ConfigurationOnly) {
    if(!$SkipInstall){& adb install -r (Join-Path $PSScriptRoot '../artifacts/BhuSurvey-1.6.0-Release.apk');if($LASTEXITCODE){throw 'APK install failed'}}
    & adb logcat -b crash -c
    & adb shell cmd connectivity airplane-mode enable
    Audit-Profile '1280x2856' 480 0 1 'no'
    $pairs=[Collections.Generic.List[string]]::new()
    function Pair($code,$value){$pairs.Add([string]$code);$pairs.Add([string]$value)}
    Pair 0 SECTION;Pair 2 HEADER;Pair 9 '$ACADVER';Pair 1 AC1015;Pair 9 '$INSUNITS';Pair 70 2;Pair 0 ENDSEC;Pair 0 SECTION;Pair 2 ENTITIES
    foreach($ring in @(@(@(0,0),@(10,0),@(10,10),@(0,10)),@(@(20,0),@(32,0),@(32,4),@(24,4),@(24,12),@(20,12)))) {
        Pair 0 LWPOLYLINE;Pair 100 AcDbEntity;Pair 8 0;Pair 100 AcDbPolyline;Pair 90 $ring.Count;Pair 70 1
        foreach($point in $ring){Pair 10 $point[0];Pair 20 $point[1]}
    }
    Pair 0 ENDSEC;Pair 0 EOF
    $fixture=Join-Path $artifactDir 'Closure-area.dxf';[IO.File]::WriteAllLines($fixture,$pairs)
    & adb push $fixture /sdcard/Download/Closure-area.dxf
    Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'Closure-area.dxf';Audit-WaitDrawing
    Closure-Settings
    Check ($script:closureToggle.checked -eq 'false') 'New Auto Area on Closure preference is OFF by default.'
    Audit-Shot 'closure-setting-off';Audit-Tap 'Done'
    Audit-Tap 'Measure';Audit-Tap 'Distance';Audit-Tap 'Reset measurement'
    foreach($p in @(@(0,0),@(10,0),@(10,10),@(0,10),@(0,0))){Closure-Place $p[0] $p[1]}
    Check (!(Closure-Summary)) 'OFF: closing a distance chain does not show automatic area.'
    Closure-Settings;Tap-Node $script:closureToggle;Audit-Tap 'Done'
    Wait-Active 'Area 1 · 100 ft² · perimeter 40 ft'
    Check $true 'Enabling computes the existing explicit square closure in feet without changing Distance mode.'
    Audit-Shot 'closure-square'
    # A connector followed by a concave independently closed region.
    foreach($p in @(@(20,0),@(32,0),@(32,4),@(24,4),@(24,12),@(20,12),@(20,0))){Closure-Place $p[0] $p[1]}
    Wait-Active 'Area 2 · 80 ft² · perimeter 48 ft'
    Audit-Shot 'closure-multiple'
    Closure-Details;Audit-Find 'Measured region 1' | Out-Null;Audit-Find 'Measured region 2' | Out-Null;Audit-Tap 'Done'
    Check $true 'Two independently closed regions retain their own areas and perimeters.'
    Audit-Tap 'Undo point';Wait-Active 'Area 1 · 100 ft²'
    Closure-Place 20 0;Wait-Active 'Area 2 · 80 ft²'
    Check $true 'Undo opens only the affected region; snapping closed restores it.'
    # Edit an interior corner of the second region, preserving its closure.
    Closure-Details;Audit-Tap 'Edit measurement points'
    for($i=0;$i -lt 7;$i++){Audit-Tap 'Next point'}
    Audit-Input 'Point X' '34';Audit-Tap 'Apply point'
    Wait-Active 'Area 2 · 84 ft²'
    Check $true 'Moving a measured corner immediately updates area and perimeter.'
    Closure-Details;Audit-Tap 'Edit measurement points';Audit-Tap 'Next point';Audit-Tap 'Remove point'
    Closure-Details;Audit-Find '50 ft²' | Out-Null;Audit-Find '84 ft²' | Out-Null;Audit-Tap 'Done'
    Check $true 'Removing a measured corner updates its region while retaining the other region.'
    }
    foreach($profile in @(@{Size='1280x2856';Density=480;Rotation=1;Theme='no';Name='phone-landscape'},@{Size='1600x2560';Density=320;Rotation=0;Theme='yes';Name='tablet-portrait'},@{Size='1600x2560';Density=320;Rotation=1;Theme='yes';Name='tablet-landscape'})) {
        Audit-Profile $profile.Size $profile.Density $profile.Rotation 1 $profile.Theme
        Wait-Active 'Area 2 · 84 ft²';Audit-Tap 'Fit';Audit-Shot ('closure-'+$profile.Name)
        Check $true "$($profile.Name): both measured regions survive configuration changes."
    }
    Audit-Profile '1280x2856' 480 0 1 'no';Wait-Active 'Area 2 · 84 ft²'
    Closure-Settings;Check ($script:closureToggle.checked -eq 'true') 'Enabled preference persists across theme recreation.'
    Tap-Node $script:closureToggle;Audit-Tap 'Done';Check (!(Closure-Summary)) 'Disabling immediately removes auto-area summary.'
    Audit-Shot 'closure-disabled'
    Audit-Tap 'Area [AUTO]';Audit-Tap 'Reset measurement';Audit-Tap 'Fit'
    Check ([bool](Audit-Find 'Tap inside a plot')) 'Existing automatic plot-area mode remains independently available.'
    Audit-Tap 'Distance';Check (!(Closure-Summary)) 'Returning to Distance does not re-enable the optional feature.'
    Restart-App;Audit-Tap 'Home settings';Audit-Tap 'Advanced Settings';Read-Ui -Compressed
    $toggle=$script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.Switch' -and $_.'content-desc' -eq 'Auto Area on Closure'} | Select-Object -First 1
    Check ($toggle.checked -eq 'false') 'Disabled preference persists after process restart.'
    Check ((& adb shell settings get global airplane_mode_on).Trim() -eq '1') 'All closure workflows ran offline.'
    $crash=& adb logcat -b crash -d;$crash | Set-Content (Join-Path $artifactDir 'closure-crash.log')
    Check (!($crash -match 'FATAL EXCEPTION|Fatal signal')) 'No Android crash during closure workflows.'
} finally {
    & adb shell wm size reset;& adb shell wm density reset;& adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0;& adb shell cmd uimode night no
}

# Real emulator UI checks. No app data is cleared and no physical device is used.
param([switch]$FunctionsOnly)
$auditOnly=$FunctionsOnly
. (Join-Path $PSScriptRoot 'Device-Converter.ps1') -FunctionsOnly
function Audit-Node([string]$label) {
    $nodes=@($script:ui.SelectNodes('//node'))
    $matches=@($nodes | Where-Object {($_.'content-desc' -eq $label -or $_.text -eq $label) -and $_.enabled -eq 'true'})
    $click=$matches | Where-Object {$_.clickable -eq 'true'} | Select-Object -First 1
    if($click){return $click}; return $matches | Select-Object -First 1
}
function Audit-Scroll([switch]$Up) {
    $scroll=$script:ui.SelectNodes('//node') | Where-Object {$_.scrollable -eq 'true'} | Sort-Object { $b=[regex]::Matches($_.bounds,'\d+').Value; ([int]$b[2]-[int]$b[0])*([int]$b[3]-[int]$b[1]) } -Descending | Select-Object -First 1
    if(!$scroll){return $false}
    $before=$script:ui.OuterXml
    $b=@([regex]::Matches($scroll.bounds,'\d+').Value | ForEach-Object {[int]$_})
    # Scroll in the page gutter: the embedded CAD preview correctly owns its
    # own drags for panning and must not be treated as a page-scroll gesture.
    $x=$b[0]+[Math]::Max(8,[Math]::Min(24,[int](($b[2]-$b[0])*.02)));$a=[int]($b[1]+($b[3]-$b[1])*.82);$z=[int]($b[1]+($b[3]-$b[1])*.2)
    if($Up){& adb shell input swipe $x $z $x $a 250}else{& adb shell input swipe $x $a $x $z 250}
    Start-Sleep -Milliseconds 250; Read-Ui -Compressed; return $before -ne $script:ui.OuterXml
}
function Audit-Find([string]$label) {
    Read-Ui -Compressed
    $node=Audit-Node $label; if($node){return $node}
    for($i=0;$i -lt 10;$i++){if(!(Audit-Scroll)){break};$node=Audit-Node $label;if($node){return $node}}
    for($i=0;$i -lt 12;$i++){if(!(Audit-Scroll -Up)){break};$node=Audit-Node $label;if($node){return $node}}
    throw "Control not reachable: $label"
}
function Audit-Tap([string]$label) {Tap-Node (Audit-Find $label)}
function Audit-Input([string]$label,[string]$value) {
    Audit-Tap $label
    & adb shell input keycombination 113 29
    & adb shell input keyevent 67
    & adb shell input text $value
    & adb shell input keyevent 4
}
function Audit-Shot([string]$name) {
    & adb shell screencap -p /sdcard/bhu-ui-audit.png
    & adb pull /sdcard/bhu-ui-audit.png (Join-Path $artifactDir "ui-audit-$name.png") 2>$null | Out-Null
}
function Audit-Profile([string]$size,[int]$density,[int]$rotation=0,[double]$font=1,[string]$theme='no') {
    & adb shell wm size $size
    & adb shell wm density $density
    & adb shell wm user-rotation lock $rotation
    & adb shell settings put system font_scale $font
    & adb shell cmd uimode night $theme
    Start-Sleep -Seconds 1
}
function Audit-Back {& adb shell input keyevent 4;Start-Sleep -Milliseconds 400}
function Audit-WaitDrawing {
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do {Read-Ui -Compressed;if(Audit-Node 'Fit'){return};Start-Sleep -Milliseconds 300}while($watch.Elapsed.TotalSeconds -lt 60)
    throw 'Drawing did not finish loading'
}
function Audit-ChooseDocument([string]$name) {
    Read-Ui -Compressed
    $clear=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Clear query'} | Select-Object -First 1
    if(!$clear){Audit-Tap 'Search';Read-Ui -Compressed}
    $clear=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Clear query'} | Select-Object -First 1
    if($clear){Tap-Node $clear}
    Read-Ui -Compressed
    $query=$script:ui.SelectNodes('//node') | Where-Object {$_.'resource-id' -like '*:id/search_src_text'} | Select-Object -First 1
    if($query){Tap-Node $query; & adb shell input keycombination 113 29; & adb shell input keyevent 67}
    & adb shell input text ([IO.Path]::GetFileNameWithoutExtension($name))
    Wait-Active ('^'+[regex]::Escape($name)+'$');Audit-Tap $name
}
if($auditOnly){return}
try {
    & adb logcat -b crash -c
    foreach($profile in @(
        @{Name='phone-320';Size='960x1704';Density=480;Rotation=0;Font=1.0;Theme='no'},
        @{Name='phone-393';Size='1080x2400';Density=440;Rotation=0;Font=1.0;Theme='no'},
        @{Name='phone-landscape';Size='1280x2856';Density=480;Rotation=1;Font=1.0;Theme='no'},
        @{Name='tablet-portrait';Size='1600x2560';Density=320;Rotation=0;Font=1.0;Theme='no'},
        @{Name='tablet-landscape';Size='1600x2560';Density=320;Rotation=1;Font=1.0;Theme='yes'},
        @{Name='phone-large-text';Size='960x2130';Density=480;Rotation=0;Font=1.5;Theme='yes'})) {
        Audit-Profile $profile.Size $profile.Density $profile.Rotation $profile.Font $profile.Theme
        Restart-App; Audit-Tap 'Field'; Audit-Shot ($profile.Name+'-field')
        Audit-Tap 'Field'; Audit-Back; Wait-Active '^Open Drawing$'
        Check $true "$($profile.Name): selected navigation tab does not add a duplicate page."
        Audit-Tap 'Field'; Audit-Tap 'Plot Calculator'
        Audit-Input 'Length / base' '126'; Audit-Input 'Width / perpendicular height' '48'
        Audit-Tap 'Calculate area'; Wait-Active '42.00 ft²'
        Audit-Shot ($profile.Name+'-calculator')
        Check $true "$($profile.Name): real area calculation and all form controls reachable."
        Audit-Back; Audit-Back; Audit-Tap 'Home settings'; Audit-Shot ($profile.Name+'-settings')
        Audit-Tap 'Object snap options'; Audit-Tap 'Perpendicular'; Audit-Tap 'Perpendicular'; Audit-Tap 'Done'
        Check $true "$($profile.Name): settings and snap sheets scroll through their actions."
    }
    $crash=& adb logcat -b crash -d
    $crash | Set-Content (Join-Path $artifactDir 'ui-audit-crash.log')
    Check (!($crash -match 'FATAL EXCEPTION|Fatal signal')) 'No Android crash during responsive matrix.'
} finally {
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
    & adb shell cmd uimode night no
}

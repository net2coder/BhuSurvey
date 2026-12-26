# Synthetic viewer checks via the emulator only. No app data is cleared.
param([switch]$FunctionsOnly,[ValidateSet('Flow','Profiles')][string]$Stage='Flow')
$viewerStage=$Stage
$viewerFunctionsOnly=$FunctionsOnly
. (Join-Path $PSScriptRoot 'Device-MultiPlot.ps1') -FunctionsOnly
function Viewer-Bounds($node) { @([regex]::Matches($node.bounds,'\d+').Value | ForEach-Object {[double]$_}) }
function Viewer-Expand {Read-Ui -Compressed;if(Audit-Node 'Expand measurement controls'){Audit-Tap 'Expand measurement controls'}}
function Viewer-Collapse {Read-Ui -Compressed;if(Audit-Node 'Collapse measurement'){Audit-Tap 'Collapse measurement'}}
function Viewer-Map([double]$x,[double]$y,[double]$density=3) {
    Read-Ui -Compressed
    $drawing=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like 'Drawing canvas*'} | Select-Object -First 1
    $b=Viewer-Bounds $drawing
    $compact=Audit-Node 'Expand measurement controls'
    $control=if($compact){$compact}else{Audit-Node 'Collapse measurement'}
    $scroll=$control.ParentNode
    while($scroll -and $scroll.class -ne 'android.widget.ScrollView'){$scroll=$scroll.ParentNode}
    if(!$scroll){throw 'Viewer dock unavailable'}
    $s=Viewer-Bounds $scroll;$width=$b[2]-$b[0];$height=$b[3]-$b[1]
    $side=$s[0] -ge $b[2]
    $top=if($compact -and $height -ge 400*$density){116*$density}else{64*$density}
    $top=[Math]::Clamp($top,0,[Math]::Max(0,$height-120*$density))
    $bottom=if($side){0}else{$s[3]-$s[1]+16*$density}
    $bottom=[Math]::Clamp($bottom,0,[Math]::Max(0,$height-$top-120*$density))
    $scale=[Math]::Min(($width-64)/32,($height-$bottom-$top-96)/12)
    $centerY=6-($bottom-$top)/(2*$scale)
    @([int]($b[0]+$width/2+($x-16)*$scale),[int]($b[1]+$height/2-($y-$centerY)*$scale))
}
function Viewer-Pick([double]$x,[double]$y) {Audit-Tap 'Fit';$p=Viewer-Map $x $y;& adb shell input tap $p[0] $p[1];Start-Sleep -Milliseconds 400}
function Viewer-Point([double]$x,[double]$y) {Audit-Tap 'Fit';$p=Viewer-Map $x $y;$finger=$p[1]+168;& adb shell input swipe $p[0] $finger $p[0] $finger 300}
function Viewer-Summary {Read-Ui -Compressed;($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like '*. Tap for precise values.'} | Select-Object -First 1).text}
function Viewer-Report {Read-Ui -Compressed;$node=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like '*. Tap for precise values.'} | Select-Object -First 1;Tap-Node $node}
function Viewer-TextMatch([string]$pattern) {
    for($i=0;$i -lt 12;$i++) {
        Read-Ui -Compressed
        if($script:ui.SelectNodes('//node') | Where-Object {$_.text -match $pattern}){return}
        if(!(Audit-Scroll)){break}
    }
    throw "Expected text not found: $pattern"
}
if($viewerFunctionsOnly){return}
if($viewerStage -eq 'Flow') {
    & adb shell cmd connectivity airplane-mode enable
    Audit-Profile '1280x2856' 480 0 1 'no'
    Viewer-Expand;Audit-Tap 'Distance';Audit-Tap 'Reset measurement';Viewer-Collapse
    Viewer-Point 0 0;Viewer-Point 10 0
    Check ((Viewer-Summary) -match '10.*1 segment') 'Compact distance shows exact 10 ft segment and chain total.'
    Audit-Shot 'compact-distance'
    Viewer-Point 10 10;Viewer-Point 0 10;Viewer-Point 0 0
    Check ((Viewer-Summary) -match '40.*4 segment') 'Progressive distance retains a 40 ft total.'
    Viewer-Report;Audit-Tap 'Show full precision';Viewer-TextMatch 'Segment: 120 in';Audit-Tap 'Done'
    Audit-Tap 'Undo point';Check ((Viewer-Summary) -match '30.*3 segment') 'Compact Undo updates the chain total.'
    Viewer-Expand;Audit-Tap 'Area [AUTO]';Viewer-Collapse;Viewer-Pick 5 5
    Check ((Viewer-Summary) -match '100') 'Single plot area remains 100 square feet.'
    Audit-Shot 'compact-single-area'
    Multi-Settings
    if((Multi-Toggle 'Multi-Plot Area Detection').checked -ne 'true'){Tap-Node (Multi-Toggle 'Multi-Plot Area Detection')}
    Audit-Tap 'Done';Viewer-Pick 15 5;Viewer-Pick 22 8
    Check ((Viewer-Summary) -match '3 plots') 'Compact multi-plot retains three independent measurements.'
    Audit-Shot 'compact-multi-area'
    Viewer-Expand;Audit-Shot 'compact-expanded';Viewer-Collapse
    Check ((Viewer-Summary) -match '3 plots') 'Expanding/collapsing preserves measured plots.'
    Viewer-Pick 5 5;Check ((Viewer-Summary) -match '2 plots') 'Retapping still deselects one measured plot.'
    Audit-Tap 'Clear all plot measurements';Check ((Viewer-Summary) -match 'Tap inside') 'Compact Clear All clears retained plots.'
    Multi-Settings;Tap-Node (Multi-Toggle 'Multi-Plot Area Detection');Audit-Tap 'Done'
    Viewer-Pick 5 5;Viewer-Expand;Audit-Tap 'Cancel';Read-Ui -Compressed
    Check ($null -ne (Audit-Node 'Measure')) 'Cancel restores the complete viewer toolbar.'
    Audit-Shot 'compact-idle'
    Audit-Tap 'Measure';Viewer-Expand;Audit-Tap 'Area [AUTO]';Viewer-Collapse;Viewer-Pick 5 5
}
if($viewerStage -eq 'Profiles') {
    foreach($profile in @(
        @{Name='phone-landscape';Size='1280x2856';Density=480;Rotation=1;Font=1;Theme='no'},
        @{Name='tablet-landscape';Size='1600x2560';Density=320;Rotation=1;Font=1;Theme='yes'},
        @{Name='tablet-portrait';Size='1600x2560';Density=320;Rotation=0;Font=1;Theme='yes'},
        @{Name='phone-large-text';Size='960x2130';Density=480;Rotation=0;Font=1.5;Theme='no'})) {
        Audit-Profile $profile.Size $profile.Density $profile.Rotation $profile.Font $profile.Theme
        Viewer-Collapse;Audit-Tap 'Fit';Audit-Shot ('compact-'+$profile.Name)
        Check ((Viewer-Summary) -match '100') ($profile.Name+': selected area survives configuration changes.')
        Viewer-Expand;Audit-Shot ('expanded-'+$profile.Name);Read-Ui -Compressed
        foreach($name in @('Collapse measurement','Cancel','Finish')) {
            $node=Audit-Find $name;$b=Viewer-Bounds $node
            Check (($b[2]-$b[0]) -ge 48*$profile.Density/160-1 -and ($b[3]-$b[1]) -ge 48*$profile.Density/160-1) ($profile.Name+': '+$name+' retains a 48 dp touch target.')
        }
        Viewer-Collapse
    }
    Audit-Profile '1280x2856' 480 0 1 'no'
}
$crash=& adb logcat -b crash -d | Out-String
[IO.File]::WriteAllText((Join-Path $artifactDir 'compact-crash.log'),$crash)
Check ($crash -notmatch 'FATAL EXCEPTION|Fatal signal') 'No Android crash recorded.'

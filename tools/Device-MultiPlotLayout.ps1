# Final responsive action-row regression on the emulator, preserving app data.
param([switch]$SkipInstall)
$layoutSkipInstall=$SkipInstall
. (Join-Path $PSScriptRoot 'Device-MultiPlot.ps1') -FunctionsOnly
try {
    if(!$layoutSkipInstall){& adb install -r (Join-Path $PSScriptRoot '../artifacts/BhuSurvey-1.7.0-Release.apk');if($LASTEXITCODE){throw 'APK install failed'}}
    & adb logcat -b crash -c
    Audit-Profile '1280x2856' 480 0 1 'no'
    Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'MultiPlot-area.dxf';Audit-WaitDrawing
    Multi-Settings;if((Multi-Toggle 'Multi-Plot Area Detection').checked -eq 'false'){Tap-Node (Multi-Toggle 'Multi-Plot Area Detection')};Audit-Tap 'Done'
    Audit-Tap 'Measure';Audit-Tap 'Area [AUTO]';Read-Ui -Compressed
    if(Audit-Node 'Clear all plot measurements'){Audit-Tap 'Clear all plot measurements'}
    Multi-Pick 5 5 '^1 plot selected$';Multi-Pick 15 5 '^2 plots selected$';Multi-Pick 22 8 '^3 plots selected$'
    Audit-Profile '960x2130' 480 0 1.5 'yes';Wait-Active '^3 plots selected$';Audit-Tap 'Fit'
    Read-Ui -Compressed;$centers=@()
    foreach($label in @('Clear all plot measurements','Cancel','Finish')) {
        $node=Audit-Node $label;if(!$node){throw "Missing action: $label"}
        $b=@([regex]::Matches($node.bounds,'\d+').Value | ForEach-Object {[int]$_})
        $parent=@([regex]::Matches($node.ParentNode.bounds,'\d+').Value | ForEach-Object {[int]$_})
        Check ($b[1] -ge $parent[1] -and $b[3] -le $parent[3] -and ($b[3]-$b[1]) -ge 144) "$label stays inside its action row with a 48dp or larger touch target."
        $centers+=($b[1]+$b[3])/2
    }
    Check ((($centers | Measure-Object -Maximum).Maximum-($centers | Measure-Object -Minimum).Minimum) -le 2) 'Large-text actions are vertically centered without baseline clipping.'
    Audit-Shot 'multi-final-large-text-aligned';Audit-Tap 'Clear all plot measurements';Wait-Active '^Tap inside a plot$'
    Audit-Profile '1280x2856' 480 0 1 'no';Multi-Settings;Tap-Node (Multi-Toggle 'Multi-Plot Area Detection');Audit-Tap 'Done'
    $crash=& adb logcat -b crash -d;[IO.File]::WriteAllText((Join-Path $artifactDir 'multiplot-layout-crash.log'),($crash -join "`n"))
    Check (!($crash -match 'FATAL EXCEPTION|Fatal signal')) 'No crash during final responsive checks.'
} finally {
    & adb shell wm size reset;& adb shell wm density reset;& adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0;& adb shell cmd uimode night no
}

# Final APK integration checks using synthetic drawings and the emulator only.
param([switch]$SkipInstall,[ValidateSet('All','Hidden')][string]$Stage='All')
$ErrorActionPreference='Stop'
$integrationSkipInstall=$SkipInstall;$integrationStage=$Stage
. (Join-Path $PSScriptRoot 'Device-MultiPlot.ps1') -FunctionsOnly
$SkipInstall=$integrationSkipInstall;$Stage=$integrationStage
try {
    if(!$SkipInstall){& adb install -r (Join-Path $PSScriptRoot '../artifacts/BhuSurvey-1.7.0-Release.apk');if($LASTEXITCODE){throw 'APK install failed'}}
    & adb logcat -b crash -c
    Audit-Profile '1280x2856' 480 0 1 'no'
    if($Stage -eq 'All') {
    Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'MultiPlot-area.dxf';Audit-WaitDrawing
    Multi-Settings
    Check ((Multi-Toggle 'Multi-Plot Area Detection').checked -eq 'false') 'Final APK preserves the disabled preference.'
    Tap-Node (Multi-Toggle 'Multi-Plot Area Detection');Audit-Tap 'Done';Audit-Tap 'Measure';Audit-Tap 'Area [AUTO]'
    Read-Ui -Compressed;if(Audit-Node 'Clear all plot measurements'){Audit-Tap 'Clear all plot measurements'}
    Multi-Pick 5 5 '^1 plot selected$';Multi-Pick 15 5 '^2 plots selected$';Multi-Pick 22 8 '^3 plots selected$'
    $before=Multi-ExactReports
    $sampleA=Multi-Map 1 1;Audit-Shot 'multi-final-before-font';$color=Multi-Pixel 'multi-final-before-font' $sampleA
    & adb push (Join-Path $PSScriptRoot '../src/BhuSurvey.Android/Assets/Barlow-Regular.ttf') /sdcard/Download/MultiPlot-Font.ttf
    Audit-Tap 'Drawing tools and settings';Audit-Tap 'Drawing fonts';Audit-Tap 'Import TTF / OTF Font';Audit-ChooseDocument 'MultiPlot-Font.ttf'
    Wait-Active '^Drawing Fonts$';Audit-Tap 'Done';Wait-Active '^3 plots selected$';Audit-Tap 'Fit';Audit-Shot 'multi-final-after-font'
    Check ((Multi-Pixel 'multi-final-after-font' $sampleA) -eq $color) 'Replacing the font renderer preserves selected highlights and colors.'
    Check ((Multi-ExactReports) -ceq $before) 'Font import leaves all full-precision areas unchanged.'
    Multi-Pick 28 9 '^3 plots selected$';Wait-Active 'No closed boundary found'
    Audit-Tap 'Select corners manually';Wait-Active '^0 corners selected$';Audit-Tap 'Reset measurement';Wait-Active '^3 plots selected$'
    Check ((Multi-ExactReports) -ceq $before) 'A failed new pick offers manual entry without losing retained plot measurements.'
    Audit-Profile '960x2130' 480 0 1.5 'yes';Wait-Active '^3 plots selected$';Audit-Tap 'Fit';Audit-Shot 'multi-final-large-text'
    Audit-Tap 'Clear all plot measurements';Wait-Active '^Tap inside a plot$'
    Check $true 'Compact 320dp phone at 150% text scale retains plots and has reachable Clear All.'
    Audit-Profile '1280x2856' 480 0 1 'no'
    }

    # A hidden divider and searchable annotation share a layer. Revealing the
    # annotation changes the true first face from 100 ft² into two 50 ft² faces.
    $original=[IO.File]::ReadAllText((Join-Path $artifactDir 'MultiPlot-area.dxf')).Replace("`r`n","`n")
    $tables=@'
0
SECTION
2
TABLES
0
TABLE
2
LAYER
70
2
0
LAYER
2
0
70
0
62
7
6
CONTINUOUS
0
LAYER
2
QA-Hidden
70
0
62
-1
6
CONTINUOUS
0
ENDTAB
0
ENDSEC
'@.Replace("`r`n","`n")
    $entities=@'
0
LINE
100
AcDbEntity
8
QA-Hidden
100
AcDbLine
10
5
20
0
11
5
21
10
0
TEXT
100
AcDbEntity
8
QA-Hidden
100
AcDbText
10
5
20
5
40
0.5
1
QA-MULTIPLOT
'@.Replace("`r`n","`n")
    $fixture=$original.Replace("0`nSECTION`n2`nENTITIES",$tables+"`n0`nSECTION`n2`nENTITIES").Replace("0`nENDSEC`n0`nEOF",$entities+"`n0`nENDSEC`n0`nEOF")
    $path=Join-Path $artifactDir 'MultiPlot-hidden.dxf';[IO.File]::WriteAllText($path,$fixture)
    & adb push $path /sdcard/Download/MultiPlot-hidden.dxf
    Audit-Tap 'Open';Audit-ChooseDocument 'MultiPlot-hidden.dxf';Audit-WaitDrawing;Audit-Tap 'Measure';Audit-Tap 'Area [AUTO]'
    Multi-Pick 2 5 '^1 plot selected$';Multi-Pick 15 5 '^2 plots selected$'
    Multi-OpenDetails;Audit-Tap 'Previous plot';Audit-Find '100 ft²' | Out-Null;Audit-Tap 'Done'
    Audit-Tap 'Find plot / khesra in drawing';Audit-Input 'Plot / khesra number' 'QA-MULTIPLOT';Audit-Tap 'Text contains';Audit-Tap 'Include hidden layers';Audit-Tap 'Search this drawing'
    Read-Ui -Compressed;Tap-Node ($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'QA-MULTIPLOT'} | Select-Object -First 1)
    Audit-Tap 'Close drawing search';Audit-Tap 'Measure';Wait-Active '^Tap inside a plot$'
    Check $true 'Revealing a hidden layer through search clears obsolete cached selections.'
    Multi-Pick 2 5 '^1 plot selected$';Multi-OpenDetails;Audit-Find '50 ft²' | Out-Null;Audit-Tap 'Done'
    Audit-Shot 'multi-final-hidden-revealed'
    Check $true 'Revealed divider is measured as its true 50 ft² face, not stale 100 ft².'
    Multi-Settings;Tap-Node (Multi-Toggle 'Multi-Plot Area Detection');Audit-Tap 'Done'
    Check ((& adb shell settings get global airplane_mode_on).Trim() -eq '1') 'Final APK integration remains entirely offline.'
    $crash=& adb logcat -b crash -d;[IO.File]::WriteAllText((Join-Path $artifactDir 'multiplot-final-crash.log'),($crash -join "`n"))
    Check (!($crash -match 'FATAL EXCEPTION|Fatal signal')) 'No crash during final APK integration checks.'
} finally {
    & adb shell wm size reset;& adb shell wm density reset;& adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0;& adb shell cmd uimode night no
}

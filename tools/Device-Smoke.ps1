# Integration check for the Pixel 9 Pro API 36 emulator (1280 x 2856, density 480).
# Uses only the bundled field sketch and BhuSurvey-reference.dxf copied from that asset.
param([switch]$FunctionsOnly)
$ErrorActionPreference='Stop'
$artifactDir=if($env:BHUSURVEY_TEST_ARTIFACTS){$env:BHUSURVEY_TEST_ARTIFACTS}else{Join-Path $PSScriptRoot '../artifacts'}
New-Item -ItemType Directory -Force -Path $artifactDir | Out-Null
function Read-Ui {
    param([switch]$Compressed)
    [xml]$script:ui='<hierarchy />'
    $dump=if($Compressed){& adb shell uiautomator dump --compressed /sdcard/bhusurvey-smoke.xml 2>$null}else{& adb shell uiautomator dump /sdcard/bhusurvey-smoke.xml 2>$null}
    if($dump -notmatch 'dumped to:'){return}
    & adb pull /sdcard/bhusurvey-smoke.xml (Join-Path $artifactDir 'device-ui.xml') 2>$null | Out-Null
    [xml]$script:ui=Get-Content (Join-Path $artifactDir 'device-ui.xml')
}
function Wait-Text([string]$pattern) {
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do { Read-Ui; $nodes=@($script:ui.SelectNodes('//node') | Where-Object { $_.text -match $pattern }); if($nodes.Count){return}; Start-Sleep -Milliseconds 300 } while($watch.Elapsed.TotalSeconds -lt 25)
    throw "UI did not show: $pattern"
}
function Tap-Node($node) {
    if(!$node){throw 'Missing UI node'}
    $coords=[regex]::Matches($node.bounds,'\d+') | ForEach-Object { [int]$_.Value }
    & adb shell input tap ([int](($coords[0]+$coords[2])/2)) ([int](($coords[1]+$coords[3])/2))
    Start-Sleep -Milliseconds 350
}
function Tap-Text([string]$value) {
    Read-Ui; $node=$script:ui.SelectNodes('//node') | Where-Object { $_.text -eq $value } | Select-Object -First 1
    if(!$node){$node=$script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq $value } | Select-Object -First 1}
    Tap-Node $node
}
function Open-DeviceFile([string]$name,[switch]$AutomaticUnits) {
    for($attempt=0;$attempt -lt 4;$attempt++) {
        Read-Ui
        if($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Open Drawing' }) { Tap-Text 'Open Drawing' } else { Tap-Text 'Open' }
        Read-Ui
        if(!($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Home settings' -or $_.'content-desc' -eq 'Drawing tools and settings' })){break}
        Start-Sleep -Seconds 1
    }
    if(!($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq $name })) {
        Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Show roots' } | Select-Object -First 1)
        Wait-Text '^Downloads$'; Tap-Text 'Downloads'
    }
    Read-Ui
    if(!($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq $name })) {
        Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Search' } | Select-Object -First 1)
        & adb shell input text ([IO.Path]::GetFileNameWithoutExtension($name)); & adb shell input keyevent 66
    }
    Wait-Text ('^'+[regex]::Escape($name)+'$'); Tap-Text $name
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do {
        Read-Ui
        if($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Drawing units' }) { return }
        if(($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq $name }) -and ($script:ui.SelectNodes('//node') | Where-Object { ($_.text -eq 'Fit' -or $_.'content-desc' -eq 'Fit') -and $_.enabled -eq 'true' })) {
            if($AutomaticUnits){return}
            Tap-Node ($script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq 'Drawing units and active reference scale' } | Select-Object -First 1)
            Wait-Text '^Drawing units$'; return
        }
    } while($watch.Elapsed.TotalSeconds -lt 45)
    throw "Drawing did not become ready: $name"
}
function Check([bool]$condition,[string]$message) { if(!$condition){throw $message}; "PASS: $message" }
function Restart-App {
    & adb shell am force-stop app.bhusurvey.viewer
    # Discard the test activity stack, including a leftover system picker;
    # retain all application files and preferences.
    & adb shell am start -a android.intent.action.MAIN -c android.intent.category.LAUNCHER -f 0x10008000 -n app.bhusurvey.viewer/.MainActivity | Out-Null
    Wait-Text '^(Open Drawing|Field Workspace)$'
    Read-Ui
    if(!($script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Open Drawing' })) { Tap-Text 'Home · recent drawings'; Wait-Text '^Open Drawing$' }
    # Accessibility can expose the new tree before the launch transition/insets finish.
    Start-Sleep -Milliseconds 1500
}
if($FunctionsOnly){return}
& (Join-Path $PSScriptRoot 'Device-Polish.ps1') -SkipInstall


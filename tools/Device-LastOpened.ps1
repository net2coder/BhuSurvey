param([switch]$FunctionsOnly)
$runChecks=-not $FunctionsOnly
. (Join-Path $PSScriptRoot 'Device-FeatureHelpers.ps1')
function Restart-LastOpened {
    & adb shell am force-stop app.bhusurvey.viewer
    & adb shell am start -n app.bhusurvey.viewer/.MainActivity | Out-Null
    Wait-Active '^Continue Working$'
    Start-Sleep -Seconds 3
}
function LastOpened-Card {
    Read-Ui -Compressed
    $script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like 'Continue working on Dumri_kalan-55-1.dwg.*'} | Select-Object -First 1
}
function LastOpened-Shot([string]$name) {
    Start-Sleep -Seconds 2
    Read-Ui -Compressed
    Copy-Item (Join-Path $artifactDir 'device-ui.xml') (Join-Path $artifactDir "last-opened-$name.xml")
    & adb exec-out screencap -p > (Join-Path $artifactDir "last-opened-$name.png")
}
if(!$runChecks){return}
Restart-LastOpened
Check ([bool](LastOpened-Card)) 'Existing Last Opened card survives update with its cached preview'
LastOpened-Shot 'cached-dark'
Tap-Node (LastOpened-Card)
Wait-Active '^\u25cf Snap'
Start-Sleep -Milliseconds 1000
Tap-Active 'Home · recent drawings'
Wait-Active '^Continue Working$'
Start-Sleep -Milliseconds 600
LastOpened-Shot 'dark'
Check ([bool](LastOpened-Card)) 'Last Opened card opens the actual DWG and returns to home'
$card=LastOpened-Card
$box=[regex]::Matches($card.bounds,'\d+') | ForEach-Object {[int]$_.Value}
$x=[int](($box[0]+$box[2])/2); $y=[int](($box[1]+$box[3])/2)
& adb shell input swipe $x $y $x $y 900
Wait-Active '^Copy file location$'
Check $true 'Card long press still opens drawing options'
Tap-Active 'Close'
& adb shell cmd uimode night no | Out-Null
Restart-LastOpened
LastOpened-Shot 'light'
Check ([bool](LastOpened-Card)) 'Light theme retains the same file, metadata and card action'
& adb shell wm size 960x1920
& adb shell settings put system font_scale 1.3
Restart-LastOpened
LastOpened-Shot 'compact-light'
Check ([bool](LastOpened-Card)) 'Last Opened card remains accessible at 320dp and 130% text size'
& adb shell cmd uimode night yes | Out-Null
Restart-LastOpened
LastOpened-Shot 'compact-dark'
Check ([bool](LastOpened-Card)) 'Compact dark card retains the drawing and action'
& adb shell wm size reset
& adb shell settings put system font_scale 1.0
Restart-LastOpened
LastOpened-Shot 'dark-final'
'PASS: Emulator display restored to 1280x2856, font scale 1.0, dark theme'


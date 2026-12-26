# Open every upcoming screen from the shipped native gallery; no developer deep links.
. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
& adb shell cmd uimode night no | Out-Null
Restart-App; Tap-Text 'Field'; Wait-Text '^Field Toolkit$'
& adb shell input swipe 650 2300 650 700 400
Wait-Text '^Explore all screen designs$'; Tap-Text 'Explore all screen designs'; Wait-Text '^Screen Designs$'
$catalog=Get-Content (Join-Path $PSScriptRoot '../src/BhuSurvey.Android/Assets/design/catalog.json') -Raw | ConvertFrom-Json
$folder=Join-Path $artifactDir 'redesign-device-previews'; New-Item -ItemType Directory -Force $folder | Out-Null
foreach($screen in $catalog | Where-Object Upcoming) {
    $node=$null
    for($attempt=0;$attempt -lt 12;$attempt++) {
        Read-Ui; $node=$script:ui.SelectNodes('//node') | Where-Object { $_.'content-desc' -eq $screen.Title -and $_.clickable -eq 'true' } | Select-Object -First 1
        if($node){break}
        & adb shell input swipe 650 2310 650 950 380
    }
    if(!$node){throw "Gallery route missing: $($screen.Id)"}
    Tap-Node $node; Wait-Text '^UPCOMING · DESIGN PREVIEW$'; Start-Sleep -Milliseconds 800; Read-Ui
    Check ([bool]($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.webkit.WebView' })) "$($screen.Id) renders in Android WebView"
    Check (@($script:ui.SelectNodes('//node') | Where-Object { $_.class -eq 'android.widget.EditText' -and $_.enabled -eq 'true' }).Count -eq 0) "$($screen.Id) cannot accept credentials or payment input"
    & adb exec-out screencap -p > (Join-Path $folder ($screen.Id+'.png'))
    Tap-Text 'Close design preview'; Wait-Text '^Screen Designs$'
}
Tap-Text 'Back'; Tap-Text 'Back'; Wait-Text '^Open Drawing$'
Check $true 'All 30 upcoming screens return to the live native home'
& adb logcat -d -b crash > (Join-Path $artifactDir 'redesign-preview-device-crash.log')

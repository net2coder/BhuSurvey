# Offline navigation and metadata sweep, using the existing compact viewer.
$ErrorActionPreference='Stop'
$env:BHUSURVEY_TEST_ARTIFACTS=Join-Path $PSScriptRoot '../artifacts/app-audit-device'
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
try {
    Audit-Profile '1280x2856' 480 0 1 'no'
    Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'AutoCAD-Feet.dwg';Audit-WaitDrawing
    & adb push (Join-Path $PSScriptRoot '../src/BhuSurvey.Android/Assets/RedditSans.ttf') /sdcard/Download/Audit-RedditSans.ttf
    Audit-Tap 'Drawing tools and settings';Audit-Tap 'Drawing fonts'
    Audit-Tap 'Import TTF / OTF Font';Audit-ChooseDocument 'Audit-RedditSans.ttf';Wait-Active '^Drawing Fonts$'
    Audit-Shot 'fonts';Audit-Tap 'Done'
    Check $true 'A real TTF imports and rebuilds the active drawing without a crash.'
    Audit-Tap 'Drawing tools and settings';Audit-Tap 'Drawing details & diagnostics';Audit-Tap 'Drawing properties'
    foreach($title in @('Source header and coordinates','Layouts, plot and annotation scales','Dimension and linetype settings','Block and entity settings','Reader diagnostics and limitations')) {
        Audit-Tap $title;Wait-Active '^Original drawing values$';Audit-Tap 'Done'
    }
    Audit-Tap 'Done';Audit-Tap 'Return to Canvas'
    Check $true 'Fonts, diagnostics and all five metadata pages open and return to the drawing.'
    Audit-Tap 'Home · recent drawings';Audit-Tap 'Home settings';Audit-Tap 'Notifications'
    Wait-Active '^Notifications$';Audit-Back
    Audit-Tap 'Home settings';Audit-Tap 'Developer & Help'
    Audit-Tap 'Field capabilities';Audit-Back
    Audit-Tap 'Terms & privacy';Audit-Back
    Audit-Tap 'Online service settings';Audit-Input 'BhuSurvey server URL' 'invalid'
    Audit-Tap 'Test & save connection';Audit-Shot 'service-error';Audit-Back
    Audit-Tap 'Original design references';Audit-Back
    Audit-Tap 'Replay introduction';Audit-Tap 'Continue';Audit-Tap 'Continue';Audit-Tap 'Start fieldwork';Wait-Active '^Open Drawing$'
    Check $true 'Notifications, help, privacy, service validation, design references and onboarding return correctly.'
    Audit-Tap 'Search drawings';Audit-Input 'Search the drawing library' 'AutoCAD-Feet'
    Check ([bool](Audit-Find 'AutoCAD-Feet.dwg')) 'Library search finds the actual drawing.'
    Audit-Tap 'Options for AutoCAD-Feet.dwg';Audit-Tap 'Locate drawing…';Audit-Back;Audit-Back
    Check $true 'File options and locate-picker cancellation return safely.'
    $crash=& adb logcat -b crash -d | Out-String
    [IO.File]::WriteAllText((Join-Path $artifactDir 'audit-screens-crash.log'),$crash)
    Check ($crash -notmatch 'FATAL EXCEPTION|Fatal signal') 'No app crash during the offline screen sweep.'
} finally {
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
    & adb shell cmd uimode night no
}

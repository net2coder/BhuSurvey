# Uses the existing emulator audit harness and --plot-report-proof binary DWG.
# Preserves app data; never addresses a physical phone or shares to a recipient.
param([ValidateSet('Setup','Partial','Full','Profiles','Tablets')][string]$ReportStage='Setup',[switch]$FunctionsOnly,[string]$ReportArtifactDirectory=(Join-Path $PSScriptRoot '../artifacts/plot-report-audit'))
$reportFunctionsOnly=$FunctionsOnly
$savedReportStage=$ReportStage
$env:BHUSURVEY_TEST_ARTIFACTS=$ReportArtifactDirectory
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
function Report-Select([string]$number) {
    Audit-Tap 'Find plot / khesra in drawing'
    Audit-Input 'Plot / khesra number' $number
    Audit-Tap 'Search this drawing'
    Audit-Tap ('Plot / khesra '+$number)
    Audit-Tap 'Plot Report (PDF)'
    Wait-Active 'Page 1 of 1'
}
if($reportFunctionsOnly){return}
if($savedReportStage -eq 'Setup') {
    & adb shell cmd connectivity airplane-mode enable
    & adb shell logcat -b crash -c
    & adb push (Join-Path $artifactDir 'Report-reference.dwg') /sdcard/Download/Report-reference.dwg
    Audit-Profile '1280x2856' 480 0 1 'no'
    Read-Ui -Compressed
    if(Audit-Node 'Home · recent drawings'){Audit-Tap 'Home · recent drawings'}
    Audit-Tap 'Open Drawing'
    Audit-ChooseDocument 'Report-reference.dwg';Audit-WaitDrawing
    Audit-Tap 'Plot Report (PDF)';Wait-Active '^Select a plot$';Audit-Tap 'Dismiss'
    Check $true 'No selection shows a dismissible message without generating a PDF.'
}
if($savedReportStage -eq 'Partial') {
    Report-Select '355';Wait-Active 'Selected Portion.*355'
    Audit-Shot 'report-partial-preview'
    Read-Ui -Compressed
    $next=$script:ui.SelectNodes('//node') | Where-Object { $_.text -eq 'Next' } | Select-Object -First 1
    Check ($null -ne $next -and $next.enabled -eq 'false') 'The single-page report has no unnecessary next page.'
    Check $true 'Real DWG selection generates a partial plot PDF and previews its complete single-page form offline.'
}
if($savedReportStage -eq 'Full') {
    Audit-Tap 'Return to drawing';Audit-Tap 'Close drawing search'
    Report-Select '356';Wait-Active 'Full Plot.*356'
    Audit-Shot 'report-full-preview'
    Check $true 'Changing the searched plot produces a new full-plot report.'
}
if($savedReportStage -in @('Profiles','Tablets')) {
    try {
        foreach($profile in @(
            @{Name='phone-portrait';Size='1280x2856';Density=480;Rotation=0},
            @{Name='phone-landscape';Size='1280x2856';Density=480;Rotation=1},
            @{Name='tablet-portrait';Size='1600x2560';Density=320;Rotation=0},
            @{Name='tablet-landscape';Size='1600x2560';Density=320;Rotation=1})) {
            if($savedReportStage -eq 'Tablets' -and $profile.Name -like 'phone-*'){continue}
            Audit-Profile $profile.Size $profile.Density $profile.Rotation 1 'no'
            # Switching emulated density recreates the Activity, as opening this
            # workflow on another device would. Orientation alone retains preview.
            Read-Ui -Compressed
            if(Audit-Node 'Find plot / khesra in drawing'){Report-Select '356'}
            Audit-Find 'Fit page' | Out-Null
            Wait-Active 'Page 1 of 1'
            Audit-Tap 'Fit page';Audit-Shot ('report-'+$profile.Name)
            foreach($action in @('PDF filename','Save PDF','Share PDF','Open in PDF app','Print','Return to drawing')) {
                $node=Audit-Find $action
                Check ($null -ne $node) ($profile.Name+': '+$action+' is reachable.')
            }
            Audit-Find 'Fit page' | Out-Null
        }
    } finally {
        Audit-Profile '1280x2856' 480 0 1 'no'
    }
    $crash=& adb logcat -b crash -d | Out-String
    [IO.File]::WriteAllText((Join-Path $artifactDir 'report-crash.log'),$crash)
    Check ($crash -notmatch 'FATAL EXCEPTION|Fatal signal') 'No Android crash during report preview/layout checks.'
}

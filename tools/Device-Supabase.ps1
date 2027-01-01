param([Parameter(Mandatory)][string]$TestIdentityPath)
$ErrorActionPreference='Stop'
$env:BHUSURVEY_TEST_ARTIFACTS=Join-Path $PSScriptRoot '../artifacts/supabase-device'
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
$identity=Get-Content -LiteralPath $TestIdentityPath -Raw | ConvertFrom-Json
if($identity.email -notlike 'bhusurvey-qa-*@test.invalid'){throw 'This harness only accepts isolated QA identities'}
try {
    & adb install -r (Join-Path $PSScriptRoot '../artifacts/BhuSurvey-Release.apk')
    if($LASTEXITCODE){throw 'Audit APK install failed'}
    & adb shell cmd connectivity airplane-mode disable
    & adb shell svc wifi enable
    Audit-Profile '1280x2856' 480 0 1 'no'
    Restart-App
    Audit-Tap 'Home settings';Audit-Tap 'Developer & Help';Audit-Tap 'Online service settings'
    Audit-Input 'BhuSurvey server URL' 'https://pkstbcehcvblposryejg.supabase.co'
    Audit-Tap 'Test & save connection';Wait-Active 'Connected to BhuSurvey'
    Audit-Shot 'connected'
    Check $true 'Installed Android client connects to the deployed Supabase service.'
    Audit-Tap 'Open Store';Wait-Active 'No published resources match'
    Audit-Shot 'empty-catalogue'
    Audit-Tap 'My orders & access';Wait-Active '^Sign In$'
    Audit-Input 'Email' $identity.email;Audit-Input 'Password' $identity.password
    Audit-Tap 'Sign in'
    # A system autofill prompt can temporarily cover the authenticated page.
    # Never save the disposable QA credentials to a password manager.
    $loginWait=[Diagnostics.Stopwatch]::StartNew()
    do {
        Read-Ui -Compressed
        $decline=$script:ui.SelectNodes('//node') | Where-Object {$_.'resource-id' -eq 'android:id/autofill_save_no'} | Select-Object -First 1
        if($decline){Tap-Node $decline;continue}
        if(Audit-Node 'Account & Usage'){break}
        Start-Sleep -Milliseconds 250
    } while($loginWait.Elapsed.TotalSeconds -lt 30)
    Wait-Active '^Account & Usage$'
    Wait-Active 'No purchased resources yet'
    Audit-Shot 'account'
    Check $true 'Real confirmed QA account signs in and loads its own empty library.'
    Audit-Tap 'Notifications';Wait-Active '^Notifications$';Audit-Back
    Audit-Tap 'Sign out on all devices';Wait-Active '^Sign In$'
    Check $true 'Sign-out-all returns the installed client to Sign In.'
    Audit-Tap 'Create an account';Wait-Active '^Create Account$'
    Audit-Tap 'Verify email / resend link';Wait-Active '^Verify Email$'
    Audit-Find 'Confirmation code or original email link' | Out-Null
    Audit-Tap "I’ve confirmed · Sign in";Audit-Tap 'Reset password'
    Audit-Find 'Reset code or original email link' | Out-Null
    & adb shell wm user-rotation lock 1
    Audit-Find 'Reset password' | Out-Null;Audit-Shot 'recovery-landscape'
    Check $true 'Confirmation and recovery controls are reachable in both orientations without sending email.'
    $crash=& adb logcat -b crash -d | Out-String
    [IO.File]::WriteAllText((Join-Path $artifactDir 'supabase-crash.log'),$crash)
    Check ($crash -notmatch 'FATAL EXCEPTION|Fatal signal') 'No Android crash during Supabase integration checks.'
} finally {
    & adb shell wm size reset
    & adb shell wm density reset
    & adb shell wm user-rotation free
    & adb shell settings put system font_scale 1.0
}

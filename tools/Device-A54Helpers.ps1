# Explicit physical-device routing: never falls back to a connected emulator.
param([string]$Serial)
$a54SdkAdb=Join-Path $env:LOCALAPPDATA 'Android/Sdk/platform-tools/adb.exe'
if(!$Serial) {
    $phones=@(& $a54SdkAdb devices | Select-String '^([^\s]+)\s+device$' | ForEach-Object {$_.Matches[0].Groups[1].Value} | Where-Object {$_ -notlike 'emulator-*'})
    if($phones.Count -ne 1){throw 'Specify one authorized physical phone with -Serial.'}
    $Serial=$phones[0]
}
# Environment scope survives calls through helpers defined in other scripts.
$env:BHUSURVEY_TEST_SERIAL=$Serial
function adb { & "$env:LOCALAPPDATA/Android/Sdk/platform-tools/adb.exe" -s $env:BHUSURVEY_TEST_SERIAL @args }
. (Join-Path $PSScriptRoot 'Device-FeatureHelpers.ps1')
function A54-Check([bool]$condition,[string]$message) {
    Check $condition $message | Tee-Object (Join-Path $artifactDir 'a54-final-checks.log') -Append
}
function A54-Shot([string]$name) {
    & "$env:LOCALAPPDATA/Android/Sdk/platform-tools/adb.exe" -s $env:BHUSURVEY_TEST_SERIAL exec-out screencap -p > (Join-Path $artifactDir "a54-$name.png")
}

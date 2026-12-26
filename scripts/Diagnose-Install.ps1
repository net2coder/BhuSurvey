param([string]$Apk=(Join-Path $PSScriptRoot '../artifacts/BhuSurvey-Phone-ARM64-Release.apk'),[string]$Serial,[string]$AndroidSdkDirectory="$env:LOCALAPPDATA/Android/Sdk")
$ErrorActionPreference='Stop'
if(!(Test-Path -LiteralPath $Apk)){throw "APK not found: $Apk"}
$adb=Join-Path $AndroidSdkDirectory 'platform-tools/adb.exe'
if(!(Test-Path -LiteralPath $adb)){$adb='adb'}
$devices=@(& $adb devices | Select-String '^([^\s]+)\s+device$' | ForEach-Object { $_.Matches[0].Groups[1].Value } | Where-Object { $_ -notlike 'emulator-*' })
if(!$Serial){
    if($devices.Count -ne 1){throw 'Connect one phone by USB, enable USB debugging, and approve its USB debugging prompt. No app data will be removed.'}
    $Serial=$devices[0]
}
$log=Join-Path $PSScriptRoot '../artifacts/phone-install-diagnostic.txt'
$report=[Collections.Generic.List[string]]::new()
foreach($property in @('ro.product.manufacturer','ro.product.model','ro.build.version.release','ro.build.version.sdk','ro.product.cpu.abilist')) {
    $value=(& $adb -s $Serial shell getprop $property).Trim(); $report.Add("${property}: $value")
}
$report.Add("APK SHA256: $((Get-FileHash -LiteralPath $Apk -Algorithm SHA256).Hash)")
$report.Add('Free space:'); $report.AddRange([string[]](& $adb -s $Serial shell df -h /data))
# Preserve the installed application and preferences. Never silently uninstall on a failure.
$result=& $adb -s $Serial install --no-streaming -r $Apk 2>&1
$code=$LASTEXITCODE
$report.AddRange([string[]]($result | ForEach-Object { "$_" }))
$report | Tee-Object -FilePath $log
if($code -ne 0){throw "Phone installation failed. The exact Android error is saved to $log"}
& $adb -s $Serial shell am start -n app.bhusurvey.viewer/.MainActivity

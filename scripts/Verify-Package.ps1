param([string]$Apk=(Join-Path $PSScriptRoot '../artifacts/BhuSurvey-Release.apk'),[string]$AndroidSdkDirectory="$env:LOCALAPPDATA/Android/Sdk",[string]$JavaSdkDirectory='C:/Program Files/Android/Android Studio/jbr')
$ErrorActionPreference='Stop'
$env:JAVA_HOME=$JavaSdkDirectory
$buildTools=Get-ChildItem (Join-Path $AndroidSdkDirectory 'build-tools') -Directory | Sort-Object Name -Descending | Select-Object -First 1
& (Join-Path $buildTools.FullName 'apksigner.bat') verify --verbose --print-certs $Apk
if($LASTEXITCODE){throw 'APK signature is invalid'}
& (Join-Path $buildTools.FullName 'zipalign.exe') -c -P 16 4 $Apk
if($LASTEXITCODE){throw 'APK ZIP alignment is invalid'}
'PASS: APK signature and 16 KB ZIP alignment.'
& (Join-Path $buildTools.FullName 'aapt2.exe') dump badging $Apk | Select-String 'package:|minSdkVersion|targetSdkVersion|native-code:'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Apk).Path)
try {
    $checked=0
    foreach($entry in $zip.Entries | Where-Object { $_.FullName -match '^lib/(arm64-v8a|x86_64)/.+\.so$' }) {
        $stream=$entry.Open(); $memory=[IO.MemoryStream]::new()
        try { $stream.CopyTo($memory); $bytes=$memory.ToArray() } finally { $memory.Dispose(); $stream.Dispose() }
        if($bytes[4] -ne 2 -or $bytes[5] -ne 1){throw "Unexpected ELF format: $($entry.FullName)"}
        $offset=[BitConverter]::ToUInt64($bytes,32); $stride=[BitConverter]::ToUInt16($bytes,54); $count=[BitConverter]::ToUInt16($bytes,56)
        for($i=0;$i -lt $count;$i++) {
            $header=[int]($offset+$i*$stride)
            if([BitConverter]::ToUInt32($bytes,$header) -eq 1 -and [BitConverter]::ToUInt64($bytes,$header+48) -lt 16384){throw "ELF load segment is not 16 KB aligned: $($entry.FullName)"}
        }
        $checked++
    }
    if(!$checked){throw 'No 64-bit native libraries found'}
    "PASS: $checked native libraries have 16 KB-compatible ELF load alignment."
}
finally {$zip.Dispose()}
& (Join-Path $PSScriptRoot 'Verify-Privacy.ps1') -Apk $Apk -AndroidSdkDirectory $AndroidSdkDirectory

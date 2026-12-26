param([ValidateSet('Debug','Release')][string]$Configuration='Release',[string]$AndroidSdkDirectory="$env:LOCALAPPDATA/Android/Sdk",[string]$JavaSdkDirectory='C:/Program Files/Android/Android Studio/jbr',[switch]$Install,[switch]$Phone,[switch]$NoRestore)
$ErrorActionPreference='Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$localDotnet=Join-Path $PSScriptRoot '../../tools/dotnet/dotnet.exe'
$dotnet=if(Test-Path $localDotnet){$localDotnet}else{'dotnet'}
$project=Join-Path $PSScriptRoot '../src/BhuSurvey.Android/BhuSurvey.Android.csproj'
New-Item -ItemType Directory -Force (Join-Path $PSScriptRoot '../artifacts') | Out-Null
# Android can retain a per-ABI assembly store from a different RID build even after
# recompiling the managed projects. Delivery always starts with fresh outputs.
# Only generated configuration folders inside these five explicit projects are removed.
if($Configuration -in @('Debug','Release')) {
    $workspace=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path.TrimEnd([IO.Path]::DirectorySeparatorChar)+[IO.Path]::DirectorySeparatorChar
    foreach($name in @('BhuSurvey.Contracts','BhuSurvey.Core','BhuSurvey.Parser','BhuSurvey.Rendering','BhuSurvey.Android')) {
        foreach($kind in @('bin','obj')) {
            $target=[IO.Path]::GetFullPath((Join-Path $workspace "src/$name/$kind/$Configuration"))
            if(!$target.StartsWith($workspace,[StringComparison]::OrdinalIgnoreCase)){throw "Generated output escaped workspace: $target"}
            if(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target -Recurse -Force}
        }
    }
}
$buildArgs=@('build',$project,'-c',$Configuration,"-p:AndroidSdkDirectory=$AndroidSdkDirectory","-p:JavaSdkDirectory=$JavaSdkDirectory",'--nologo','-p:AndroidBuildApplicationPackage=true','-m:1','-nodeReuse:false','-p:UseSharedCompilation=false')
if($Phone){$buildArgs+=@('--runtime','android-arm64')}
if($NoRestore){$buildArgs+='--no-restore'}
& $dotnet @buildArgs
if($LASTEXITCODE -ne 0){throw 'Android build failed'}
$ridFolder=if($Phone){'android-arm64/'}else{''}
$apk=Join-Path $PSScriptRoot "../src/BhuSurvey.Android/bin/$Configuration/net10.0-android/${ridFolder}app.bhusurvey.viewer-Signed.apk"
$name=if($Phone){"BhuSurvey-Phone-ARM64-$Configuration.apk"}else{"BhuSurvey-$Configuration.apk"}
Copy-Item -LiteralPath $apk -Destination (Join-Path $PSScriptRoot "../artifacts/$name")
if($Install){
    $adb=Join-Path $AndroidSdkDirectory 'platform-tools/adb.exe'
    if(!(Test-Path -LiteralPath $adb)){$adb='adb'}
    $target=if($Phone){@('-d')}else{@('-e')}
    & $adb @target install -r $apk; if($LASTEXITCODE -ne 0){throw 'APK install failed; use Diagnose-Install.ps1 to capture the device error'}
    & $adb @target shell am start -n app.bhusurvey.viewer/.MainActivity
}


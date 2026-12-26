param([string]$Apk=(Join-Path $PSScriptRoot '../artifacts/BhuSurvey-Release.apk'),[string]$AndroidSdkDirectory="$env:LOCALAPPDATA/Android/Sdk")
$ErrorActionPreference='Stop'
$buildTools=Get-ChildItem (Join-Path $AndroidSdkDirectory 'build-tools') -Directory | Sort-Object Name -Descending | Select-Object -First 1
$permissions=& (Join-Path $buildTools.FullName 'aapt2.exe') dump permissions $Apk
if($LASTEXITCODE -ne 0){throw 'Could not inspect APK permissions'}
$allowed=@('android.permission.INTERNET','android.permission.ACCESS_NETWORK_STATE','android.permission.POST_NOTIFICATIONS')
$actual=@($permissions | ForEach-Object {if($_ -match "uses-permission: name='([^']+)'"){$Matches[1]}})
foreach($permission in $actual){if($permission -notin $allowed){throw "Unexpected permission: $permission"}}
foreach($permission in $allowed){if($permission -notin $actual){throw "Required authorized-scope permission missing: $permission"}}
$permissions
'PASS: only INTERNET, ACCESS_NETWORK_STATE for optional account/store services and opt-in POST_NOTIFICATIONS; no broad storage permission.'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$sources=Get-ChildItem (Join-Path $root 'src') -Recurse -Filter *.cs | Where-Object {$_.FullName -notmatch '[\\/](bin|obj)[\\/]'}
$unwanted=$sources | Select-String -Pattern 'Firebase\.|AppCenter\.|BillingClient|MobileAds\.|Analytics\.Track|PlayIntegrity\.'
if($unwanted){$unwanted;throw 'Unexpected tracking, ad, integrity or billing SDK code'}
$network=$sources | Select-String -Pattern 'new HttpClient|HttpClientHandler|WebClient|TcpClient|UdpClient'
foreach($match in $network){if($match.Path -notlike '*BhuSurvey.Android*Services*StoreClient.cs'){throw "Networking outside the optional StoreClient: $($match.Path)"}}
$engine=[IO.File]::ReadAllText((Join-Path $root 'src/BhuSurvey.Android/Services/OfflinePdfEngine.cs'))
if($engine -notmatch 'BlockNetworkLoads = true'){throw 'The offline computation WebView must block network loads'}
'PASS: network APIs stay in optional StoreClient; local PDF engine blocks network loads; no ad/analytics/Firebase/billing SDK code.'
$manifest=[IO.File]::ReadAllText((Join-Path $root 'src/BhuSurvey.Android/Properties/AndroidManifest.xml'))
if($manifest -notmatch 'android:allowBackup="false"'){throw 'Android backup must stay disabled'}
"SHA256 $((Get-FileHash -LiteralPath $Apk -Algorithm SHA256).Hash)"

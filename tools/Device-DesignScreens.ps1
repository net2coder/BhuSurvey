# Smoke/visual coverage of the supplied native designs. Never makes a purchase.
param([string[]]$Profiles=@('phone-dark','phone-light','phone-small','tablet-landscape','large-text'))
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
$cases=@{
 'phone-dark'=@('1080x2400',440,0,1,'yes')
 'phone-light'=@('1080x2400',440,0,1,'no')
 'phone-small'=@('960x1704',480,0,1,'yes')
 'tablet-landscape'=@('1600x2560',320,1,1,'yes')
 'large-text'=@('960x2130',480,0,1.5,'no')
}
foreach($name in $Profiles) {
 $p=$cases[$name];if(!$p){throw "Unknown profile $name"}
 Audit-Profile $p[0] $p[1] $p[2] $p[3] $p[4]
 Restart-App
 Audit-Find 'Open Drawing' | Out-Null
 Audit-Shot "design-home-$name"
 Audit-Tap 'Store';Wait-Active 'Map Shop';Audit-Shot "design-map-$name"
 Audit-Tap 'BhuSurvey Pro · Plans & Offers';Audit-Find 'Choose your plan' | Out-Null
 # The prepared project has no merchant credentials. The purchase CTA must be disabled.
 Start-Sleep -Seconds 2
 Read-Ui -Compressed
 $buy=$script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Go Professional'}
 if(!$buy -or $buy.enabled -ne 'false'){throw 'Expected unavailable checkout to remain disabled'}
 Audit-Shot "design-plans-$name"
 Audit-Find 'Compare plans' | Out-Null
 Audit-Shot "design-comparison-$name"
 Audit-Tap 'Day Pass, ₹50 / 24 hours, 3 plot reports'
 Read-Ui -Compressed
 $buy=$script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Get Day Pass'}
 if(!$buy -or $buy.enabled -ne 'false'){throw 'Day Pass selection enabled unavailable checkout'}
 Audit-Back
 Audit-Tap 'Drawings'
 Audit-Tap 'Home settings';Audit-Tap 'Developer & Help';Wait-Active 'Alok Kuswaha'
 Audit-Shot "design-help-$name"
 Audit-Find 'Support Email' | Out-Null
 Audit-Find 'Help in the field' | Out-Null
 "PASS: $name — home, catalogue, plan selection/comparison, disabled checkout, profile and scroll/back navigation."
}
& adb logcat -b crash -d

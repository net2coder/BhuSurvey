& (Join-Path $PSScriptRoot 'Device-Converter.ps1') -Apk (Join-Path $PSScriptRoot '../artifacts/BhuSurvey-Release.apk')
if(!$?){throw 'Offline converter regression failed'}
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
foreach($name in @('converted','scan','invalid')) {
    Copy-Item -LiteralPath (Join-Path $artifactDir "offline-$name.png") -Destination (Join-Path $artifactDir "ui-audit-converter-$name.png")
}
& (Join-Path $PSScriptRoot 'Device-UiConverterLayout.ps1')
& (Join-Path $PSScriptRoot 'Device-UiExport.ps1')

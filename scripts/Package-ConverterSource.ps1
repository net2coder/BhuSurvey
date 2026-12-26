param([string]$Output=(Join-Path $PSScriptRoot '../artifacts/BhuSurvey-1.8.1-Source.zip'))
$ErrorActionPreference='Stop'
$projectRoot=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
New-Item -ItemType Directory -Force (Split-Path ([IO.Path]::GetFullPath($Output)) -Parent) | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
$upstreamRoot=Join-Path $projectRoot 'engine/third_party/mupdf/'
# Source and current synthetic QA evidence only. Never collect installed-app
# data, old survey screenshots, signing keys, server state, or local credentials.
$files=Get-ChildItem -LiteralPath $projectRoot -File -Recurse | Where-Object {
    if ($_.FullName.StartsWith($upstreamRoot,[StringComparison]::OrdinalIgnoreCase)) {
        # Preserve upstream source verbatim, including curl's public test-only
        # certificate fixtures and source directories named bin.
        $_.FullName -notmatch '[\\/](\.git|node_modules)[\\/]' -and $_.Name -ne '.git'
    } else {
        $_.FullName -notmatch '[\\/](bin|obj|node_modules|App_Data|artifacts|ErrorReports|\.git|\.vs|pdf-api|PdfProbe)[\\/]' -and
        $_.Extension -notin '.keystore','.jks','.user','.pfx','.p12','.key','.sealed' -and
        $_.Name -notlike '.env*' -and $_.Name -ne 'appsettings.Local.json'
    }
}
$evidence=@('offline-core-tests.log','offline-engine-tests.log','offline-android-build.log','offline-package-audit.txt','offline-device-checks.log','offline-interoperability.log','offline-selected.png','offline-converted.png','offline-viewer.png','offline-scan.png','offline-dark.png','offline-invalid.png')
$evidence+=@('clip-nesting-before.log','clip-nesting-engine-tests.log','clip-nesting-core-tests.log','clip-nesting-android-build.log','clip-nesting-package-audit.txt','clip-nesting-device-checks.log','offline-clip-before.png','offline-clip-converted.png','offline-clip-notes.png','offline-clip-viewer.png')
$evidence+=@('converter-text-build.log','converter-text-package-audit.txt','converter-text-device.log','offline-text-light.png','offline-text-notes.png','offline-text-dark.png')
$evidence+=@('ui-audit-build.log','ui-audit-core-tests.log','ui-audit-engine-tests.log','ui-audit-service-tests.log','ui-audit-matrix.log','ui-audit-flows.log','ui-audit-screens.log','ui-audit-restore.log','ui-audit-converter.log','ui-audit-stress.log','ui-audit-contrast.log','ui-audit-package.txt','ui-audit-crash.log','ui-audit-stress-crash.log','ui-audit-performance-lines.txt','ui-audit-performance-circles.txt','ui-audit-memory-lines.txt','ui-audit-memory-circles.txt','ui-audit-plot.csv')
# Deliberately select reviewed synthetic screens; settings/home/library captures
# can reveal pre-existing user recents and must not be collected by a wildcard.
$evidence+=@('ui-audit-converter-layout.log','ui-audit-export.log','ui-audit-export-validation.log','ui-audit-export.dwg','ui-audit-final-crash.log')
$evidence+=@('ui-audit-phone-320-calculator.png','ui-audit-phone-large-text-field.png','ui-audit-tablet-portrait-field.png','ui-audit-viewer-tablet.png','ui-audit-viewer-landscape.png','ui-audit-keyboard.png','ui-audit-fonts.png','ui-audit-equal-division.png','ui-audit-named-shares.png','ui-audit-cutout-threebutton.png','ui-audit-converter-converted.png','ui-audit-converter-scan.png','ui-audit-converter-landscape.png','ui-audit-converter-invalid.png')
$evidence+=@('cleanup-build.log','cleanup-core-tests.log','cleanup-engine-tests.log','cleanup-engine-typecheck.log','cleanup-service-tests.log','cleanup-analyzers-after.log','cleanup-package.log','cleanup-package-comparison.json','cleanup-css-equivalence.json','cleanup-renderer-allocation.log','cleanup-before-lines.json','cleanup-after-lines.json','cleanup-before-circles.json','cleanup-after-circles.json','cleanup-startup-before.log','cleanup-startup-after.log','cleanup-device-stress.log','cleanup-Device-UiAudit.log','cleanup-Device-UiFlows.log','cleanup-Device-UiScreens.log','cleanup-Device-UiRestore.log','cleanup-Device-UiConverter.log','cleanup-dwg-proof.log','cleanup-dwg/perf-accuracy-independent-verification.json')
$files+=foreach($name in $evidence) { $path=Join-Path $projectRoot "artifacts/$name"; if(Test-Path -LiteralPath $path){Get-Item -LiteralPath $path} }
$files+=foreach($name in @('multiplot-core-tests.log','multiplot-build.log','multiplot-package.log','multiplot-analyzers.log','multiplot-device.log','multiplot-integration.log','multiplot-device/multiplot-crash.log','multiplot-device/multiplot-final-crash.log','multiplot-device/MultiPlot-area.dxf','multiplot-device/MultiPlot-hidden.dxf','multiplot-device/ui-audit-multi-setting-off.png','multiplot-device/ui-audit-multi-three.png','multiplot-device/ui-audit-multi-light.png','multiplot-device/ui-audit-multi-phone-landscape.png','multiplot-device/ui-audit-multi-tablet-landscape.png')) { $path=Join-Path $projectRoot "artifacts/$name"; if(Test-Path -LiteralPath $path){Get-Item -LiteralPath $path} }
$files+=foreach($name in @('closure-core-tests.log','closure-build.log','closure-package.log','closure-analyzers.log','closure-device.log','closure-device-rerun.log','closure-navigation.log','closure-device/closure-crash.log','closure-device/closure-final-crash.log','closure-device/Closure-area.dxf','closure-device/ui-audit-closure-setting-off.png','closure-device/ui-audit-closure-square.png','closure-device/ui-audit-closure-multiple.png','closure-device/ui-audit-closure-phone-landscape.png','closure-device/ui-audit-closure-tablet-portrait.png','closure-device/ui-audit-closure-tablet-landscape.png','closure-device/ui-audit-closure-disabled.png','closure-device/ui-audit-closure-light-canvas.png','closure-device/ui-audit-closure-pinch.png','closure-device/ui-audit-closure-pan.png','closure-device/ui-audit-closure-final-off.png')) { $path=Join-Path $projectRoot "artifacts/$name"; if(Test-Path -LiteralPath $path){Get-Item -LiteralPath $path} }
$files+=foreach($name in @('cleanup-source-comparison.json','cleanup-dependencies.log','cleanup-device-suite.log','cleanup-references.log','cleanup-clip-warning.log','cleanup-csv-validation.log','cleanup-device-export-validation.log','cleanup-final-crash.log')) { $path=Join-Path $projectRoot "artifacts/$name"; if(Test-Path -LiteralPath $path){Get-Item -LiteralPath $path} }
$files+=foreach($name in @('multiplot-hidden-integration.log','multiplot-layout.log','multiplot-installed-apk.log','MultiPlot-revealed-area-proof.json','multiplot-device/multiplot-layout-crash.log','multiplot-device/ui-audit-multi-final-after-font.png','multiplot-device/ui-audit-multi-final-large-text-aligned.png','multiplot-device/ui-audit-multi-final-hidden-revealed.png')) { $path=Join-Path $projectRoot "artifacts/$name"; if(Test-Path -LiteralPath $path){Get-Item -LiteralPath $path} }
# Public synthetic allocation probe only, including the exact pre-cleanup renderer.
$files+=foreach($name in @('compact-viewer-tests.log','compact-viewer-build.log','compact-viewer-package.log','compact-viewer-analyzers.log','compact-viewer-flow.log','compact-viewer-profiles.log','compact-viewer-integration.log','compact-viewer-cad-reference.log','compact-viewer-cad-reference.json','compact-viewer-installed-apk.log','compact-viewer-device/compact-crash.log','compact-viewer-device/compact-final-crash.log','compact-viewer-device/ui-audit-compact-distance.png','compact-viewer-device/ui-audit-compact-single-area.png','compact-viewer-device/ui-audit-compact-expanded.png','compact-viewer-device/ui-audit-compact-phone-landscape.png','compact-viewer-device/ui-audit-expanded-phone-final.png','compact-viewer-device/ui-audit-compact-tablet-landscape.png','compact-viewer-device/ui-audit-compact-tablet-portrait.png','compact-viewer-device/ui-audit-compact-phone-large-text.png','compact-viewer-device/ui-audit-expanded-phone-large-text.png','compact-viewer-device/ui-audit-reference-area-light.png','compact-viewer-device/ui-audit-reference-area-zoom.png')) { $path=Join-Path $projectRoot "artifacts/$name"; if(Test-Path -LiteralPath $path){Get-Item -LiteralPath $path} }
$files+=Get-Item (Join-Path $projectRoot 'artifacts/compact-viewer-device/ui-audit-reference-area-final.png') -ErrorAction SilentlyContinue
$files+=foreach($name in @(
    'label-rendering-tests.log','label-rendering-build.log','label-rendering-package.log','label-rendering-analyzers.log','label-rendering-proof.log','label-rendering-installed-apk.log',
    'label-rendering-device-setup.log','label-rendering-device-profiles.log','label-rendering-device-finish.log','label-rendering-device/labels-crash.log',
    'label-rendering/proof.json','label-rendering/dense-performance.json','label-rendering/Label-hierarchy.dwg',
    'label-rendering-device/ui-audit-labels-single-dark.png','label-rendering-device/ui-audit-labels-multi-dark.png',
    'label-rendering-device/ui-audit-labels-phone-light.png','label-rendering-device/ui-audit-labels-phone-landscape.png','label-rendering-device/ui-audit-labels-phone-landscape-zoom.png',
    'label-rendering-device/ui-audit-labels-tablet-portrait.png','label-rendering-device/ui-audit-labels-tablet-landscape.png','label-rendering-device/ui-audit-labels-phone-large-text.png',
    'label-rendering-device/ui-audit-labels-zoom.png','label-rendering-device/ui-audit-labels-single-restored.png'
)) { $path=Join-Path $projectRoot "artifacts/$name"; if(Test-Path -LiteralPath $path){Get-Item -LiteralPath $path} }
$files+=Get-ChildItem (Join-Path $projectRoot 'artifacts/cleanup-allocation-probe') -File -ErrorAction SilentlyContinue | Where-Object {$_.Extension -in '.cs','.csproj'}
$stream=[IO.File]::Open($Output,[IO.FileMode]::Create)
$zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach($file in $files) {
        $relative=$file.FullName.Substring($projectRoot.Length+1).Replace('\','/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,"BhuSurvey/$relative",[IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $zip.Dispose(); $stream.Dispose() }
"Packaged $($files.Count) source/evidence files: $Output"

param([string]$Output=(Join-Path $PSScriptRoot '../artifacts/BhuSurvey-Source.zip'),[switch]$PdfImport)
$ErrorActionPreference='Stop'
# Keep the established entry point and -PdfImport argument. All current source
# bundles include the real offline engine and its corresponding licensed source.
# Use one reviewed exclusion/evidence policy for every source package.
& (Join-Path $PSScriptRoot 'Package-ConverterSource.ps1') -Output $Output

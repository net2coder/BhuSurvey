param([string]$CoreConsole='D:/AUTODESK/AutoCAD 2027/accoreconsole.exe')
$ErrorActionPreference='Stop'
$folder=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../artifacts/metadata-fixtures'))
foreach($name in @('Feet','Metres','Millimetres')) {
    $seed=Join-Path $folder "Seed-$name.dxf"
    if(!(Test-Path -LiteralPath $seed)){throw 'Generate --metadata-fixtures first.'}
    $output=(Join-Path $folder "AutoCAD-$name.dwg").Replace('\','/')
    $report=(Join-Path $folder "AutoCAD-$name-reference.txt").Replace('\','/')
    if(Test-Path -LiteralPath $output){Remove-Item -LiteralPath $output}
    $script=@"
(setvar "FILEDIA" 0)
(setvar "CMDDIA" 0)
(setvar "OSMODE" 0)
(setvar "LUPREC" 6)
(setq fp (open "$report" "w"))
(write-line (strcat "INSUNITS=" (itoa (getvar "INSUNITS"))) fp)
(write-line (strcat "MEASUREMENT=" (itoa (getvar "MEASUREMENT"))) fp)
(write-line (strcat "LUPREC=" (itoa (getvar "LUPREC"))) fp)
(command "_.DIST" '(0 0 0) '(10.5 0 0))
(write-line (strcat "DISTANCE=" (rtos (getvar "DISTANCE") 2 12)) fp)
(setq plot (ssname (ssget "_X" '((0 . "LWPOLYLINE") (410 . "Model"))) 0))
(command "_.AREA" "_Object" plot)
(write-line (strcat "AREA=" (rtos (getvar "AREA") 2 12)) fp)
(setq view (ssname (ssget "_X" '((0 . "VIEWPORT") (69 . 2))) 0))
(setq data (entget view))
(write-line (strcat "VIEWPORT=" (rtos (/ (cdr (assoc 41 data)) (cdr (assoc 45 data))) 2 12)) fp)
(close fp)
(command "_.SAVEAS" "2018" "$output")
_.QUIT
"@
    $scriptPath=Join-Path $folder "AutoCAD-$name.scr"
    Set-Content -LiteralPath $scriptPath -Value $script
    & $CoreConsole /i $seed /s $scriptPath /l en-US *> (Join-Path $folder "AutoCAD-$name.log")
    if(!(Test-Path -LiteralPath $output)){throw "AutoCAD did not save $name; inspect its log."}
    Get-Content -LiteralPath $report
}

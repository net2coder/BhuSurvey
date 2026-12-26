param([Parameter(Mandatory)][string]$Drawing,[Parameter(Mandatory)][string]$Font,[string]$Handle='72EF',[string]$CoreConsole='D:/AUTODESK/AutoCAD 2027/accoreconsole.exe')
$ErrorActionPreference='Stop'
if($Handle -notmatch '^[0-9A-Fa-f]+$'){throw 'Use a hexadecimal entity handle.'}
$source=(Resolve-Path -LiteralPath $Drawing).Path
$fontSource=(Resolve-Path -LiteralPath $Font).Path
$hash=(Get-FileHash -LiteralPath $source).Hash
$artifacts=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../artifacts'))
$work=Join-Path $artifacts 'cad-font-reference'
New-Item -ItemType Directory -Force -Path $work | Out-Null
Copy-Item -LiteralPath $source -Destination (Join-Path $work 'reference.dwg')
Copy-Item -LiteralPath $fontSource -Destination (Join-Path $work (Split-Path $fontSource -Leaf))
$png=Join-Path $artifacts 'dumri-autocad-detail.png'
if(Test-Path -LiteralPath $png){Remove-Item -LiteralPath $png -Force}
$camera=(Join-Path $artifacts 'cad-camera.txt').Replace('\','/')
$image=$png.Replace('\','/')
$script=@"
(setvar "FILEDIA" 0)
(setvar "CMDDIA" 0)
_.REGENALL
_.ZOOM
_Object
(handent "$Handle")

(setq fp (open "$camera" "w"))
(write-line (rtos (car (getvar "VIEWCTR")) 2 12) fp)
(write-line (rtos (cadr (getvar "VIEWCTR")) 2 12) fp)
(write-line (rtos (getvar "VIEWSIZE") 2 12) fp)
(close fp)
_.PNGOUT
$image
_ALL

_.QUIT
_Y
"@
$scriptPath=Join-Path $work 'reference.scr'
Set-Content -LiteralPath $scriptPath -Value $script
Push-Location $work
try { & $CoreConsole /i (Join-Path $work 'reference.dwg') /s $scriptPath /l en-US *> (Join-Path $artifacts 'cad-detail.log') }
finally { Pop-Location }
if($hash -ne (Get-FileHash -LiteralPath $source).Hash){throw 'Original drawing hash changed.'}
if(!(Test-Path -LiteralPath $png)){throw 'AutoCAD did not generate a reference image; inspect cad-detail.log.'}
"Reference generated from a private copy: $png"

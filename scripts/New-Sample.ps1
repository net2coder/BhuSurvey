$ErrorActionPreference = 'Stop'
$lines = [System.Collections.Generic.List[string]]::new()
function Pair($code, $value) { $lines.Add([string]$code); $lines.Add([string]$value) }
function StartEntity($kind, $layer) { Pair 0 $kind; Pair 100 AcDbEntity; Pair 8 $layer; $subclass=@{LINE='AcDbLine';TEXT='AcDbText';LWPOLYLINE='AcDbPolyline';CIRCLE='AcDbCircle';ARC='AcDbCircle'}; Pair 100 $subclass[$kind] }
function Line($x1,$y1,$x2,$y2,$layer) { StartEntity 'LINE' $layer; Pair 10 $x1; Pair 20 $y1; Pair 30 0; Pair 11 $x2; Pair 21 $y2; Pair 31 0 }
function Text($x,$y,$height,$value,$layer) { StartEntity 'TEXT' $layer; Pair 10 $x; Pair 20 $y; Pair 30 0; Pair 40 $height; Pair 1 $value }
function Poly($points,$layer) { StartEntity 'LWPOLYLINE' $layer; Pair 90 ($points.Count/2); Pair 70 1; for($i=0;$i -lt $points.Count;$i+=2) { Pair 10 $points[$i]; Pair 20 $points[$i+1] } }
Pair 0 SECTION; Pair 2 HEADER; Pair 9 '$ACADVER'; Pair 1 AC1015; Pair 0 ENDSEC
Pair 0 SECTION; Pair 2 TABLES; Pair 0 TABLE; Pair 2 LAYER; Pair 70 4
foreach($layer in @(@('Boundary',3),@('Building',7),@('Reference',2),@('Notes',4))) { Pair 0 LAYER; Pair 2 $layer[0]; Pair 70 0; Pair 62 $layer[1]; Pair 6 CONTINUOUS }
Pair 0 ENDTAB; Pair 0 ENDSEC; Pair 0 SECTION; Pair 2 ENTITIES
Poly @(0,0,100,0,100,70,15,85,-8,45) Boundary
Poly @(14,16,84,16,84,61,14,61) Building
Poly @(16,18,82,18,82,59,16,59) Building
Line 48 18 48 59 Building; Line 50 18 50 59 Building; Line 16 39 48 39 Building; Line 50 39 82 39 Building
Line 14 11 29.9090909090909 11 Reference
Line 14 8 14 14 Reference; Line 29.9090909090909 8 29.9090909090909 14 Reference
Line 0 -9 100 -9 Reference; Line 0 -12 0 -6 Reference; Line 100 -12 100 -6 Reference
Text 31 -7 2.5 '100 KADI / 66 FT' Reference
Text 14 5 2 'REFERENCE  10 ft 6 in' Reference
Text 20 48 3 'ROOM 01' Notes; Text 56 48 3 'ROOM 02' Notes; Text 21 27 3 'LIVING' Notes; Text 57 27 3 'KITCHEN' Notes
Text 0 96 4 'FIELD SKETCH' Notes; Text 0 89 2 'BHUSURVEY / SAMPLE 01' Notes
StartEntity CIRCLE Boundary; Pair 10 91; Pair 20 76; Pair 30 0; Pair 40 3
Line 91 72 91 82 Reference; Text 89 84 3 'N' Notes
StartEntity ARC Building; Pair 10 38; Pair 20 18; Pair 30 0; Pair 40 10; Pair 100 AcDbArc; Pair 50 0; Pair 51 90
Pair 0 ENDSEC; Pair 0 EOF
$target = Join-Path $PSScriptRoot '../src/BhuSurvey.Android/Assets/Field-sketch.dxf'
[System.IO.File]::WriteAllLines($target,$lines,[System.Text.Encoding]::ASCII)
$localDotnet=Join-Path $PSScriptRoot '../../tools/dotnet/dotnet.exe'
$dotnet=if(Test-Path $localDotnet){$localDotnet}else{'dotnet'}
Push-Location (Join-Path $PSScriptRoot '..')
try { & $dotnet run --project tools/BhuSurvey.Smoke -- --normalize-sample; if($LASTEXITCODE -ne 0){throw 'Sample normalization failed'} }
finally { Pop-Location }

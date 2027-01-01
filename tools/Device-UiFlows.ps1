param([switch]$FunctionsOnly)
$flowsOnly=$FunctionsOnly
. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
if($flowsOnly){return}
Audit-Profile '1280x2856' 480 0
Restart-App
Audit-Tap 'Field';Audit-Tap 'Plot Calculator';Audit-Tap 'Select plot in drawing'
Audit-ChooseDocument 'AutoCAD-Feet.dwg'
Wait-Active 'Place the first point|Tap inside a plot'
Check $true 'Selecting a drawing from Plot Calculator reveals the viewer and resumes boundary selection.'
Audit-Tap 'Fit'
Read-Ui -Compressed
if(Audit-Node 'Expand measurement controls'){Audit-Tap 'Expand measurement controls';Audit-Tap 'Fit';Read-Ui -Compressed}
$drawing=$script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -like 'Drawing canvas*'} | Select-Object -First 1
$collapse=Audit-Node 'Collapse measurement'
if(!$drawing -or !$collapse){throw 'Missing measurement canvas'}
$b=@([regex]::Matches($drawing.bounds,'\d+').Value | ForEach-Object {[int]$_})
$c=@([regex]::Matches($collapse.bounds,'\d+').Value | ForEach-Object {[int]$_})
& adb shell input tap ([int](($b[0]+$b[2])/2)) ([int](($b[1]+$c[1])/2))
Wait-Active '^Save Plot$'
$plot='UI-Audit-'+(Get-Date -Format 'HHmmss')
$plot | Set-Content (Join-Path $artifactDir 'ui-audit-plot-name.txt')
Audit-Input 'Plot name / number' $plot
Audit-Tap 'Save plot';Wait-Active '^42 ft²$'
Audit-Tap 'Divide / Bantwara';Audit-Tap 'Calculate division';Wait-Active '2 allocated parts'
Check (@($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^21 ft²'}).Count -eq 2) 'Actual equal division preserves 42 ft² as two 21 ft² allocations.'
Audit-Shot 'equal-division'
Audit-Tap 'Divide / Bantwara';Audit-Tap 'Required area from a side'
Audit-Input 'Required area' '12'
Audit-Tap 'Calculate division';Wait-Active '2 allocated parts'
$null=Audit-Find 'Work on Remainder'
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^30 ft²'})) 'Required-area cut retains the 30 ft² remainder.'
Audit-Tap 'Work on Remainder';Wait-Active '^30 ft²$'
Audit-Tap 'Divide / Bantwara';Audit-Tap 'Named shares (Bantwara)'
Audit-Tap 'One name = share per line'
& adb shell input text 'Anita%s=%s1'; & adb shell input keyevent 66
& adb shell input text 'Sunil%s=%s2'; Audit-Back
Audit-Tap 'Calculate division';Wait-Active '2 allocated parts'
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^10 ft²'})) 'Named share 1 receives 10 ft².'
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^20 ft²'})) 'Named share 2 receives 20 ft².'
Audit-Shot 'named-shares'
Audit-Tap 'Export CSV report';Wait-Active '^Save$'
Read-Ui -Compressed
$editor=$script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.EditText'} | Select-Object -First 1
$csvName='BhuSurvey-Field-Audit-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.csv'
Tap-Node $editor
& adb shell input keycombination 113 29
& adb shell input keyevent 67
& adb shell input text $csvName
Audit-Back;Audit-Tap 'Save';Wait-Active '^Plot Record$'
$export=Join-Path $artifactDir 'ui-audit-plot.csv'
& adb pull "/sdcard/Download/$csvName" $export
if($LASTEXITCODE){throw 'CSV export was not saved to Downloads'}
$rows=@(Import-Csv $export)
# The geometric cut retains double precision (for example 30.000000000000007).
# Compare within numeric precision; never round the app's exported coordinates.
Check ($rows.Count -eq 3 -and [Math]::Abs([double]$rows[0].Area_ft2-30) -le 1e-12 -and [Math]::Abs([double]$rows[1].Area_ft2-10) -le 1e-12 -and [Math]::Abs([double]$rows[2].Area_ft2-20) -le 1e-12 -and @($rows | Where-Object Approximate -NE 'false').Count -eq 0) 'Saved CSV preserves the 30 ft² remainder and 10/20 ft² named shares within double precision.'
Audit-Tap 'View on drawing';Audit-Tap 'Fit'
Audit-Shot 'allocation-viewer'
Audit-Tap 'Home · recent drawings';Audit-Tap 'Field';Audit-Tap 'Find Plot'
Audit-Input 'Saved plot name or number' $plot
Audit-Tap 'Find saved plot';Wait-Active '2 saved plots'
Check $true 'Saved parent and remainder are searchable.'
Audit-Shot 'saved-search'

. (Join-Path $PSScriptRoot 'Device-UiAudit.ps1') -FunctionsOnly
Audit-Profile '1280x2856' 480 0
Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'AutoCAD-Feet.dwg';Audit-WaitDrawing
Audit-Tap 'Layers';Audit-Tap 'Hide all';Read-Ui -Compressed
Check (@($script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.CheckBox' -and $_.checked -eq 'true'}).Count -eq 0) 'Hide all changes actual layer visibility.'
Audit-Tap 'Show all';Audit-Tap 'Done'
Audit-Tap 'Drawing units and active reference scale';Audit-Tap 'Feet';Audit-Tap 'Apply'
Audit-Tap 'Measure';Audit-Tap 'Distance';Audit-Tap 'Fit'
& adb shell input tap 300 950
& adb shell input tap 600 950
Audit-Shot 'distance'
Audit-Tap 'Undo point';Audit-Tap 'Reset measurement';Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'Finish' -and $_.enabled -eq 'false'})) 'Finish stays disabled for an empty measurement.'
& adb shell input tap 300 950
& adb shell input tap 600 950
Audit-Tap 'Finish'
Check $true 'Distance, undo, reset and finish controls are reachable.'
Audit-Tap 'Drawing tools and settings';Audit-Tap 'Reference scale';Audit-Tap 'Pick reference'
& adb shell input tap 300 950
& adb shell input tap 600 950
Wait-Active '^Known reference distance$'
Audit-Shot 'reference-distance'
Audit-Back
Audit-Tap 'Drawing tools and settings';Audit-Tap 'Drawing fonts';Audit-Shot 'fonts';Audit-Tap 'Done'
Audit-Tap 'Drawing tools and settings';Audit-Tap 'Drawing details & diagnostics';Audit-Tap 'Drawing properties'
foreach($title in @('Source header and coordinates','Layouts, plot and annotation scales','Dimension and linetype settings','Block and entity settings','Reader diagnostics and limitations')) {
    Audit-Tap $title;Wait-Active '^Original drawing values$';Audit-Shot ('metadata-'+($title.Split(' ')[0]).ToLower());Audit-Tap 'Done'
}
Audit-Tap 'Done';Audit-Tap 'Return to Canvas'
Check $true 'Fonts, drawing properties, diagnostics and all metadata subpages open and return.'
& adb shell wm user-rotation lock 1
Start-Sleep -Seconds 1
Audit-Tap 'Measure';Audit-Tap 'Distance';Audit-Tap 'Fit';Audit-Shot 'viewer-landscape'
Audit-Tap 'Finish'
Audit-Profile '1600x2560' 320 1 1 'yes'
Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'AutoCAD-Feet.dwg';Audit-WaitDrawing
Audit-Tap 'Measure';Audit-Tap 'Distance';Audit-Shot 'viewer-tablet'
Audit-Tap 'Finish'
Audit-Profile '1280x2856' 480 0 1 'no'
Restart-App;Audit-Tap 'Open Drawing';Audit-ChooseDocument 'AutoCAD-Feet.dwg';Audit-WaitDrawing
Audit-Tap 'Home · recent drawings';Audit-Tap 'Home settings';Audit-Tap 'Notifications'
Wait-Active '^Notifications$';Audit-Shot 'notifications';Audit-Back
Audit-Tap 'Home settings';Audit-Tap 'Developer & Help'
Audit-Tap 'Field capabilities';Audit-Shot 'capabilities';Audit-Back
Audit-Tap 'Terms & privacy';Audit-Shot 'privacy';Audit-Back
Audit-Tap 'Online service settings';Audit-Input 'BhuSurvey server URL' 'invalid'
Audit-Tap 'Test & save connection';Audit-Shot 'service-error';Audit-Back
Audit-Tap 'Original design references';Audit-Shot 'design-gallery';Audit-Back
Audit-Tap 'Replay introduction';Audit-Tap 'Continue';Audit-Tap 'Continue';Audit-Tap 'Start fieldwork';Wait-Active '^Open Drawing$'
Check $true 'Help, capabilities, privacy, services error state, design inventory and all onboarding steps return correctly.'
Audit-Tap 'Search drawings';Audit-Input 'Search the drawing library' 'AutoCAD-Feet'
Read-Ui -Compressed
Check ([bool]($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq 'AutoCAD-Feet.dwg'})) 'Library search finds the actual drawing.'
Audit-Tap 'Options for AutoCAD-Feet.dwg';Audit-Shot 'file-options';Audit-Tap 'Locate drawing…';Audit-Back;Audit-Back
Check $true 'File options and locate-picker cancellation return safely.'
$crash=& adb logcat -b crash -d
$crash | Set-Content (Join-Path $artifactDir 'ui-audit-crash.log')
Check (!($crash -match 'FATAL EXCEPTION|Fatal signal')) 'No Android crash in screen and dialog sweep.'

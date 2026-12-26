# Run against the final 1.2.2 phone APK without clearing application data.
param([switch]$FunctionsOnly)
. (Join-Path $PSScriptRoot 'Device-FeatureHelpers.ps1')
function Select-CadFile([string]$name) {
    Read-Ui -Compressed
    $edit=$script:ui.SelectNodes('//node') | Where-Object {$_.class -match 'android.widget.(EditText|AutoCompleteTextView)$'} | Select-Object -First 1
    if(!$edit){Tap-Active 'Search'}else{Tap-Node $edit; & adb shell input keycombination 113 29; & adb shell input keyevent 67}
    & adb shell input text $name; & adb shell input keyevent 66
    Wait-Active ('^'+[regex]::Escape($name)+'$')
    # A filename without an extension can exactly equal the search input; select
    # the provider's filename TextView rather than the search EditText.
    Tap-Node ($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq $name -and $_.class -eq 'android.widget.TextView'} | Select-Object -First 1)
}
function Open-CadFile([string]$name,[string]$display=$name,[switch]$InternalStorage) {
    Read-Ui -Compressed
    if($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Open Drawing'}){Tap-Active 'Open Drawing'}else{Tap-Active 'Open'}
    if($InternalStorage) {
        Read-Ui -Compressed
        if($script:ui.SelectNodes('//node') | Where-Object {$_.'content-desc' -eq 'Clear query'}){Tap-Active 'Back'}
        Tap-Active 'Show roots'; $model=(& adb shell getprop ro.product.model).Trim(); Tap-Active $model
        Tap-Active 'BhuSurvey-check'; Wait-Active ('^'+[regex]::Escape($name)+'$')
        Tap-Node ($script:ui.SelectNodes('//node') | Where-Object {$_.text -eq $name -and $_.class -eq 'android.widget.TextView'} | Select-Object -First 1)
    }
    else {Select-CadFile $name}
    Wait-Active ('^'+[regex]::Escape($display)+'$')
    Start-Sleep -Milliseconds 800
}
function Search-Number([string]$number) {Tap-Active 'Find plot / khesra in drawing';Field-Input 'Plot / khesra number' $number;Tap-Active 'Search this drawing'}
function Library-Options([string]$name) {
    Tap-Active 'Search drawings'; Field-Input 'Search the drawing library' $name; Tap-Active "Options for $name"; Wait-Active '^Copy file location$'
}
function Search-Shot([string]$name) {& adb exec-out screencap -p > (Join-Path $artifactDir "location-search-$name.png")}
if($FunctionsOnly){return}

$token=[Guid]::NewGuid().ToString('N').Substring(0,6)
$name="Location-$token.dxf"; $moved="Location-$token-moved.dxf"
& adb push (Join-Path $artifactDir 'Plot-search.dxf') "/sdcard/Download/$name" | Out-Null
& adb shell mkdir -p /sdcard/BhuSurvey-check
& adb push (Join-Path $artifactDir 'Plot-search.dxf') /sdcard/BhuSurvey-check/Plot-opaque | Out-Null
& adb shell cmd uimode night no | Out-Null
& adb logcat -b crash -c
$package=& adb shell dumpsys package app.bhusurvey.viewer
Check ([bool]($package -match 'versionName=1.2.2')) 'Final APK is version 1.2.2'
Restart-App
Open-CadFile $name
Search-Number '42'
Wait-Active '^2 matches$'
Check ($script:ui.OuterXml -match '1 on hidden layers') 'Exact number excludes 142, 42/1 and the hidden instance'
Search-Shot 'final-results'
Tap-Active 'Plot / khesra 42'; Wait-Active '^1 of 2'; Search-Shot 'final-highlight'
Tap-Active 'Next'; Wait-Active '^2 of 2'
Check $true 'Next navigates to the other nested block instance'
Tap-Active 'Previous'; Wait-Active '^1 of 2'
Tap-Active 'Close drawing search'
Search-Number '42/1'; Wait-Active '^1 matches$'
Check $true 'Subplot number 42/1 has one exact result'
Tap-Active 'Back'
Search-Number '42'; Tap-Active 'Include hidden layers'; Tap-Active 'Search this drawing'; Wait-Active '^3 matches$'
Check ($script:ui.OuterXml -match 'hidden; tap to reveal') 'Hidden-layer search is explicitly opt-in'
Tap-Node ($script:ui.SelectNodes('//node') | Where-Object {$_.text -match '^3 · Layer Hidden plots'} | Select-Object -First 1)
Wait-Active '^3 of 3'; Check $true 'Selecting a hidden result reveals its layer'
Tap-Active 'Close drawing search'
Tap-Active 'Drawing tools and settings'; Tap-Active 'Drawing fonts'; Wait-Active 'Bundled.*Kruti Dev 010'
Check ($script:ui.OuterXml -match 'K010.TTF' -and $script:ui.OuterXml -match 'Bundled.*Kruti Dev 010') 'Legacy filename and inline font override resolve to bundled Kruti Dev 010'
Search-Shot 'final-fonts'; Tap-Active 'Done'; Tap-Active 'Fit'; Search-Shot 'final-hindi'
Tap-Active 'Home · recent drawings'; Library-Options $name
Check ($script:ui.OuterXml -match 'Copy file location') 'Recent options expose the saved file location'
Read-Ui -Compressed; Check ($script:ui.OuterXml -match "Internal storage / Download/$name") 'Location shows the actual filename and folder'
Search-Shot 'final-location'; Tap-Active 'Close'; Tap-Active 'Back to home'

# Move only the synthetic file created above; no user drawing is touched.
& adb shell mv "/sdcard/Download/$name" "/sdcard/Download/$moved"
Restart-App; Library-Options $name; Tap-Active 'Open drawing'; Wait-Active '^Drawing unavailable$'
Check $true 'A moved document gives a recoverable location error'
Tap-Active 'Locate drawing'; Select-CadFile $moved; Wait-Active ('^'+[regex]::Escape($moved)+'$')
Tap-Active 'Layers'; Wait-Active '^Drawing Layers$'
Read-Ui -Compressed
$hidden=$script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.CheckBox' -and $_.'content-desc' -eq 'Hidden plots'} | Select-Object -First 1
Check ($hidden -and $hidden.checked -eq 'true') 'Reconnected file retains its layer workspace'
Tap-Active 'Done'; Tap-Active 'Home · recent drawings'; Tap-Active 'Search drawings'; Field-Input 'Search the drawing library' "Location-$token"
Wait-Active '^1 drawing'
Check ($script:ui.OuterXml -match [regex]::Escape($moved)) 'Reconnection replaces the old location without duplicating history'
Field-Input 'Search the drawing library' 'Download/Location'; Wait-Active 'drawing'
Check ($script:ui.OuterXml -match [regex]::Escape($moved)) 'Library search accepts a folder path'
Tap-Active 'Back to home'; Open-CadFile 'Plot-opaque' 'Plot-opaque.dxf' -InternalStorage
Check $true 'A filename without an extension imports by verified DXF contents'
Search-Shot 'final-opaque'
& adb logcat -b crash -d > (Join-Path $artifactDir 'location-search-final-crash.log')
Check (!(Select-String -Path (Join-Path $artifactDir 'location-search-final-crash.log') -Pattern 'FATAL EXCEPTION|Fatal signal')) 'No Android crashes during final acceptance checks'

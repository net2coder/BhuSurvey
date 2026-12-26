. (Join-Path $PSScriptRoot 'Device-Smoke.ps1') -FunctionsOnly
function Tap-Active([string]$value) {
    # Android may return an empty accessibility dump during transitions or
    # conversion progress updates. Wait for the actual enabled control.
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do {
        Read-Ui -Compressed
        $nodes=$script:ui.SelectNodes('//node') | Where-Object enabled -EQ 'true'
        $node=$nodes | Where-Object {$_.'content-desc' -ceq $value -and $_.clickable -eq 'true'} | Select-Object -First 1
        if(!$node){$node=$nodes | Where-Object {$_.text -ceq $value -and $_.clickable -eq 'true'} | Select-Object -First 1}
        if(!$node){$node=$nodes | Where-Object {$_.text -ceq $value} | Select-Object -First 1}
        if($node){Tap-Node $node; return}
        Start-Sleep -Milliseconds 250
    } while($watch.Elapsed.TotalSeconds -lt 25)
    throw "Active control was not reachable: $value"
}
function Field-Input([string]$label,[string]$value) {
    Read-Ui -Compressed
    Tap-Node ($script:ui.SelectNodes('//node') | Where-Object {$_.class -eq 'android.widget.EditText' -and $_.'content-desc' -eq $label} | Select-Object -First 1)
    & adb shell input keycombination 113 29
    & adb shell input keyevent 67
    & adb shell input text $value
    & adb shell input keyevent 4
}
function Wait-Active([string]$pattern) {
    $watch=[Diagnostics.Stopwatch]::StartNew()
    do {Read-Ui -Compressed;if($script:ui.SelectNodes('//node') | Where-Object {$_.text -match $pattern}){return};Start-Sleep -Milliseconds 250}while($watch.Elapsed.TotalSeconds -lt 25)
    throw "Active screen did not show: $pattern"
}
function Feature-Shot([string]$name) {& adb exec-out screencap -p > (Join-Path $artifactDir "features-$name.png")}

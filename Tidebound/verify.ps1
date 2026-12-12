param([string]$Player = (Join-Path $PSScriptRoot '../../tide-player/Tidebound.exe'))
$ErrorActionPreference='Stop'
$dir=Split-Path (Resolve-Path $Player)
function Start-TideInstance([string]$label,[string]$options) {
    Start-Process -FilePath $Player -WorkingDirectory $dir -WindowStyle Hidden -PassThru -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile $label.log $options"
}
function Assert-TideProcess($process,[string]$label,[string]$marker) {
    if (!$process.WaitForExit(120000)) {throw "$label exceeded 120 seconds"}
    $log=Get-Content (Join-Path $dir "$label.log") -Raw
    if ($process.ExitCode -ne 0 -or !$log.Contains($marker) -or $log -match 'Exception:|COOP TIMEOUT|Shader error|InvalidOperationException') {
        throw "Check $label.log for errors"
    }
    $log -split "\r?\n" | Where-Object {$_ -match 'ROUTE OK|EQUIVALENCE OK|COOP PASS|GUEST INPUT|PASS RUN'}
}
$trial=Start-TideInstance 'comparison' '-shoalTrial yes'
Assert-TideProcess $trial 'comparison' 'EQUIVALENCE OK 2867200'
$server=Start-TideInstance 'harbour' '-crew host -testCrew yes'
$deadline=(Get-Date).AddSeconds(30)
do {
    Start-Sleep -Milliseconds 250
    if ((Get-Date) -gt $deadline) {throw 'Host did not load routes'}
} until ((Test-Path "$dir/harbour.log") -and (Select-String -Path "$dir/harbour.log" -SimpleMatch 'ROUTE OK Gale' -Quiet))
Start-Sleep -Milliseconds 700
$guest=Start-TideInstance 'guest' '-crew join -testCrew yes'
Assert-TideProcess $server 'harbour' 'COOP PASS 4 4 100 1'
Assert-TideProcess $guest 'guest' 'COOP PASS 4 4 100 1'
Copy-Item "$dir/comparison.csv" "$PSScriptRoot/comparison.csv"
Copy-Item "$dir/comparison.csv.png" "$PSScriptRoot/frame.png"

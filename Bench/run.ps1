param([string]$Player = (Join-Path $PSScriptRoot '../../native/Drift.exe'))
$ErrorActionPreference='Stop'
$folder = Split-Path (Resolve-Path $Player)
foreach($size in @(720,1080)){
    $width = [int]($size * 16 / 9)
    $samples = [System.Collections.Generic.List[string]]::new()
    $p=Start-Process -FilePath $Player -WindowStyle Hidden -ArgumentList "-orchardBenchmark -screen-fullscreen 0 -screen-width $width -screen-height $size -logFile run-$size.log" -WorkingDirectory $folder -PassThru
    $timer=[Diagnostics.Stopwatch]::StartNew()
    while(!$p.HasExited){
        $p.Refresh()
        $samples.Add("$($timer.ElapsedMilliseconds),$($p.WorkingSet64)")
        Start-Sleep -Milliseconds 50
        if ($timer.Elapsed.TotalMinutes -gt 3){throw 'Player did not complete'}
    }
    if($p.ExitCode -ne 0){throw "Player exited with $($p.ExitCode)"}
    Copy-Item "$folder/trial.csv" "$PSScriptRoot/$size.csv"
    Copy-Item "$folder/trial.csv.txt" "$PSScriptRoot/$size.txt"
    @('elapsed_ms,working_set_bytes') + $samples | Set-Content "$PSScriptRoot/$size-memory.csv"
    Get-Content "$PSScriptRoot/$size.txt"
    Get-Content "$PSScriptRoot/$size.csv" -Tail 2
}

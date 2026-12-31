#requires -Version 7.0
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$run='dark-house'
$qa=Join-Path $root "Saved/EmberQA/$run"
$scriptPath=Join-Path $PSScriptRoot 'NativeQA.ps1'
if(!(Test-Path -LiteralPath (Join-Path $root 'GeneratedImport/manifest.json'))){throw 'Brak GeneratedImport. Rozpakuj całą paczkę źródłową z zasobami.'}
$lock=[Threading.Mutex]::new($false,'Local\EmberAbyssUE59Play')
try{
    try{$held=$lock.WaitOne(0)}catch [Threading.AbandonedMutexException]{$held=$true}
    if(!$held){throw 'Uruchomienie gry już trwa.'}
    foreach($stage in @('Export','Build','Import','Smoke','Play')){
        if($stage -ne 'Play' -and (Test-Path -LiteralPath (Join-Path $qa ($stage.ToLowerInvariant()+'.json')))){continue}
        Write-Host "EMBER ABYSS / $stage"
        & $scriptPath -Stage $stage -RunId $run -Execute -UseStagedAssets
    }
}finally{
    if($held){$lock.ReleaseMutex()}
    $lock.Dispose()
}

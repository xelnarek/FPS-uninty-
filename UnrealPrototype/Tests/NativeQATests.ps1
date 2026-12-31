#requires -Version 7.0
$ErrorActionPreference='Stop'
# Extract only the standalone helpers. Never run a native stage during unit tests.
$ProjectDir=Split-Path -Parent $PSScriptRoot
$script=Join-Path $ProjectDir 'Tools/NativeQA.ps1'
$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile($script,[ref]$null,[ref]$errors)
if($errors.Count){throw $errors[0]}
foreach($fn in $ast.FindAll({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst]},$false)){
    if($fn.Name -in @('Get-PackageFiles','Package-Digest','New-VerifiedZip','Require-Log','Assert-File')){. ([scriptblock]::Create($fn.Extent.Text))}
}
$node=(Get-Command node).Source
$base=Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString())
$sample=Join-Path $base 'sample/nested'
$zip=Join-Path $base 'sample.zip'
$log=Join-Path $sample 'import.log'
try{
    New-Item -ItemType Directory -Path $sample -Force | Out-Null
    'LogPython: EMBER UE IMPORT READY' | Set-Content -LiteralPath $log
    $null=Require-Log $log 'EMBER UE IMPORT READY'
    'LogMaterial: Warning: Failed to compile Material for platform PCD3D_SM6' | Add-Content -LiteralPath $log
    try{$null=Require-Log $log 'EMBER UE IMPORT READY';throw 'Accepted failed shader'}catch{if($_ -notlike '*Native diagnostics failed*'){throw}}
    New-VerifiedZip (Split-Path -Parent $sample) $zip
    try{New-VerifiedZip (Split-Path -Parent $sample) $zip;throw 'Overwrote ZIP'}catch{if($_ -notlike '*ZIP already exists*'){throw}}
    $bundle=Join-Path $base 'bundle'
    $runtime=Join-Path $bundle 'Windows'
    $local=Join-Path $runtime 'EmberUE/Saved/Config'
    New-Item -ItemType Directory -Force -Path $local | Out-Null
    'exe-v1' | Set-Content (Join-Path $runtime 'EmberUE.exe')
    'optional symbols' | Set-Content (Join-Path $runtime 'EmberUE.pdb')
    $digest=Package-Digest $bundle
    'local runtime settings' | Set-Content (Join-Path $local 'GameUserSettings.ini')
    if((Package-Digest $bundle) -ne $digest){throw 'Runtime user settings altered package digest'}
    $bundleZip=Join-Path $base 'portable.zip'
    New-VerifiedZip $bundle $bundleZip -RuntimeBundle
    $reader=[IO.Compression.ZipFile]::OpenRead($bundleZip)
    try{
        if(@($reader.Entries).Count -ne 2 -or !$reader.GetEntry('Windows/EmberUE.exe') -or !$reader.GetEntry('SHA256SUMS.txt') -or $reader.GetEntry('Windows/EmberUE.pdb')){throw 'Wrong portable ZIP payload'}
    }finally{$reader.Dispose()}
    'exe-v2' | Set-Content (Join-Path $runtime 'EmberUE.exe')
    if((Package-Digest $bundle) -eq $digest){throw 'Runtime binary mutation was not detected'}
    Write-Host 'EMBER QA HELPERS PASS'
}finally{
    if(Test-Path -LiteralPath $base){[IO.Directory]::Delete($base,$true)}
}

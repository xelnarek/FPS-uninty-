#requires -Version 7.0
$ErrorActionPreference='Stop'
# Extract only the standalone helpers. Never run a native stage during unit tests.
$ProjectDir=Split-Path -Parent $PSScriptRoot
$script=Join-Path $ProjectDir 'Tools/NativeQA.ps1'
$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile($script,[ref]$null,[ref]$errors)
if($errors.Count){throw $errors[0]}
foreach($fn in $ast.FindAll({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst]},$false)){
    if($fn.Name -in @('New-VerifiedZip','Require-Log','Assert-File')){. ([scriptblock]::Create($fn.Extent.Text))}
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
    Write-Host 'EMBER QA HELPERS PASS'
}finally{
    if(Test-Path -LiteralPath $base){[IO.Directory]::Delete($base,$true)}
}

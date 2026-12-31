#requires -Version 7.0
$ErrorActionPreference='Stop'
# Extract only the standalone helpers. Never run a native stage during unit tests.
$ProjectDir=Split-Path -Parent $PSScriptRoot
$script=Join-Path $ProjectDir 'Tools/NativeQA.ps1'
$errors=$null
$ast=[Management.Automation.Language.Parser]::ParseFile($script,[ref]$null,[ref]$errors)
if($errors.Count){throw $errors[0]}
$runner=Join-Path $ProjectDir 'Tools/Run-EmberAbyssNativeQA.ps1'
$runnerErrors=$null
$null=[Management.Automation.Language.Parser]::ParseFile($runner,[ref]$null,[ref]$runnerErrors)
if($runnerErrors.Count){throw $runnerErrors[0]}
$runnerText=Get-Content -Raw -LiteralPath $runner
if(!$runnerText.Contains("[ValidateSet('Preflight','Export','Build','Import','Smoke','Benchmark','Package','VerifyPackage','Zip')]")){throw 'Native QA runner must expose Zip as a resumable stage'}
if(!$runnerText.Contains("`$sequence = @('Preflight','Export','Build','Import','Smoke','Benchmark','Package','VerifyPackage','Zip')")){throw 'Native QA runner stage order must include Package, VerifyPackage and Zip'}
if(!$runnerText.Contains("`$Stage -in @('Package','Zip')")){throw 'Both Package and Zip must pass the manual QA gate'}
if(!$runnerText.Contains('package-manual-qa-template.json')){throw 'Verified package must produce a separate manual distribution checklist'}
$bootstrap=Join-Path (Split-Path -Parent $ProjectDir) 'Start-EmberAbyssNativeBuild.ps1'
$bootstrapErrors=$null
$null=[Management.Automation.Language.Parser]::ParseFile($bootstrap,[ref]$null,[ref]$bootstrapErrors)
if($bootstrapErrors.Count){throw $bootstrapErrors[0]}
$bootstrapText=Get-Content -Raw -LiteralPath $bootstrap
$expectedShaDeclaration = '[string]$AssetSha256 = ''d5e7f6390c2ba5095c160fdd5046929e19df9b254df455e4955f30564dc994ec'''; if(-not $bootstrapText.Contains($expectedShaDeclaration)){throw 'Bootstrap asset SHA256 pin is missing'}
if($bootstrapText -notmatch '\$meshCount -ne 31' -or $bootstrapText -notmatch '\$textureCount -ne 86'){throw 'Bootstrap must gate 31 meshes and 86 texture bindings'}
if(!$bootstrapText.Contains('Preflight every asset destination before copying') -or !$bootstrapText.Contains('Archive path escapes repository')){throw 'Bootstrap must preflight all destination paths before copying any file'}
$sourceText=Get-Content -Raw -LiteralPath $script
$meshMatch=[regex]::Match($sourceText,'(?s)\$requiredMesh=@\((?<items>.*?)\)\s*function')
if(!$meshMatch.Success){throw 'Native QA required mesh list missing'}
$requiredMeshes=@([regex]::Matches($meshMatch.Groups['items'].Value,"'([^']+)'")|ForEach-Object{$_.Groups[1].Value})
$importer=Join-Path $ProjectDir 'Content/Python/import_ember.py'
$importerText=Get-Content -Raw -LiteralPath $importer
$importerMatch=[regex]::Match($importerText,'(?s)expected\s*=\s*\{(?<items>[^}]+)\}')
if(!$importerMatch.Success){throw 'Unreal importer expected mesh set missing'}
$importerMeshes=@([regex]::Matches($importerMatch.Groups['items'].Value,'["'']([^"'']+)["'']')|ForEach-Object{$_.Groups[1].Value})
if($requiredMeshes.Count -ne 31){throw "Native QA must gate all 31 meshes; found $($requiredMeshes.Count)"}
if((Compare-Object @($requiredMeshes|Sort-Object) @($importerMeshes|Sort-Object)).Count){throw 'Native QA mesh list differs from the Unreal Python importer'}
if($sourceText -notmatch 'EMBER UE \(ASSET\|STAGING\) PASS: 31 meshes' -or $sourceText -match 'PASS: 16 meshes'){throw 'Native QA export marker does not match the 31-model staging validator'}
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

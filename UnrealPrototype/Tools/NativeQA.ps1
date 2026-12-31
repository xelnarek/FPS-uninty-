#requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateSet('Plan','Preflight','Export','Build','Import','Smoke','Play','Benchmark','Package','VerifyPackage','Zip')]
    [string]$Stage='Plan',
    [string]$EngineRoot='D:\unreal eng\UE_5.9',
    [string]$ProjectDir=(Split-Path -Parent $PSScriptRoot),
    [string]$UnityRoot=(Split-Path -Parent (Split-Path -Parent $PSScriptRoot)),
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_-]{0,63}$')]
    [string]$RunId='first-build',
    [ValidateRange(640,3840)][int]$ResX=1920,
    [ValidateRange(360,2160)][int]$ResY=1080,
    [ValidateRange(50,100)][int]$ScreenPercentage=75,
    [string]$ManualQaPath,
    [string]$PackagedInputQaPath,
    [string]$SharedDdcPath,
    [string]$QaPolicyParentDir,
    [switch]$UseStagedAssets,
    [switch]$VideoSmoke,
    [switch]$RitualSmoke,
    [switch]$BellEyeSmoke,
    [switch]$MindSmoke,
    [switch]$BookSmoke,
    [ValidateSet("None","Dry","Modular","Conflict")][string]$ModularFloorSmoke="None",
    [switch]$DevelopmentPreview,
    [switch]$FastExperimental,
    [switch]$Execute
)
$ErrorActionPreference='Stop'
# Experimental speed is an explicit QA policy, not a bypass of current native smoke.
function Assert-FastExperimentalOptions([bool]$Fast,[bool]$Preview,[string]$RequestedStage){
    if($Fast -and (!$Preview -or $RequestedStage -notin @('Package','VerifyPackage','Zip'))){
        throw 'FastExperimental is only for DevelopmentPreview Package, VerifyPackage and Zip.'
    }
}
function Assert-FastExperimentalSmoke($Record){
    foreach($key in @('videoSmoke','ritualSmoke','objectiveEchoSmoke','bellEyeSmoke','mindSmoke','bookSmoke')){
        if($Record.$key -isnot [bool] -or !$Record.$key){throw "Experimental preview requires current strict smoke: $key"}
    }
}
function Assert-FastExperimentalManual($Manual){
    foreach($key in @('previewVisualReview','menuInput','previewCombatObserved','cleanExit')){
        if($Manual.$key -isnot [bool] -or !$Manual.$key){throw "Experimental preview requires actual short menu/combat review: $key"}
    }
    if([string]::IsNullOrWhiteSpace($Manual.previewManualNotes)){throw 'Experimental preview requires specific observed visual and test limitations.'}
}
function Assert-FastExperimentalRecord($Record,[bool]$Requested){
    if($null -ne $Record.fastExperimental -and $Record.fastExperimental -isnot [bool]){throw 'Invalid experimental policy evidence'}
    if([bool]$Record.fastExperimental -ne $Requested){throw 'Experimental package policy must match explicit flag.'}
    if($Requested -and ($Record.developmentPreview -isnot [bool] -or !$Record.developmentPreview -or
        $Record.benchmarkRerun -isnot [bool] -or $Record.benchmarkRerun)){
        throw 'Experimental package must remain a development preview with benchmarkRerun=false.'
    }
}
function Get-QAPackageFolder([bool]$Fast){
    if($Fast){'Package-EXPERIMENTAL-NO-NEW-BENCHMARK'}else{'Package'}
}
function Get-QAZipName([string]$Id,[bool]$Fast){
    if($Fast){"EmberAbyss-Win64-$Id-EXPERIMENTAL-NO-NEW-BENCHMARK.zip"}else{"EmberAbyss-Win64-$Id.zip"}
}
function Get-FastPackagedInputCoverage($Record,[string]$ExpectedDigest){
    if($Record.packageDigest -ne $ExpectedDigest -or $Record.extractedPackageDigest -ne $ExpectedDigest -or [string]::IsNullOrWhiteSpace($ExpectedDigest)){
        throw 'Experimental extracted-game visual/input review package digest mismatch.'
    }
    foreach($key in @('packagedRuntimeVerified','previewVisualReview','menuInput','previewCombatObserved','cleanExit')){
        if($Record.$key -isnot [bool] -or !$Record.$key){throw "Experimental extracted-game actual review required: $key"}
    }
    if([string]::IsNullOrWhiteSpace($Record.previewManualNotes)){throw 'Extracted-game actual review requires specific observations.'}
    $keys=@('classSelect','lmbTap','rmbHoldRelease','wheelSwitchNoFire','mmbSingle','mmbCooldownAfterSwitch','pauseResumeNoStuckFire')
    $coverage=[ordered]@{};$limitations=[ordered]@{}
    foreach($key in $keys){
        $status=$Record.physicalInputStatus.$key
        if($status -isnot [string] -or $status -cnotin @('passed','failed','unavailable','not_run')){
            throw "Physical input status required for $key (passed, failed, unavailable, not_run)"
        }
        if($status -ceq 'failed'){throw "Observed physical input failure blocks even experimental ZIP: $key"}
        $coverage[$key]=$status -ceq 'passed'
        if(!$coverage[$key]){
            $note=$Record.physicalInputNotes.$key
            if($note -isnot [string] -or [string]::IsNullOrWhiteSpace($note)){throw "Physical input limitation needs a reason: $key"}
            $limitations[$key]="$status : $note"
        }
    }
    return [pscustomobject]@{
        physicalInputVerified=($limitations.Count -eq 0)
        physicalInputCoverage=$coverage
        physicalInputLimitations=$limitations
        packagedPreviewManualNotes=[string]$Record.previewManualNotes
    }
}
Assert-FastExperimentalOptions ([bool]$FastExperimental) ([bool]$DevelopmentPreview) $Stage
if($PackagedInputQaPath -and (!$FastExperimental -or $Stage -ne 'Zip')){
    throw 'PackagedInputQaPath belongs only to FastExperimental Zip.'
}
if($FastExperimental -and $Stage -eq 'VerifyPackage' -and (!$VideoSmoke -or !$RitualSmoke -or !$BellEyeSmoke -or !$MindSmoke -or !$BookSmoke)){
    throw 'FastExperimental packaged verification requires explicit Video, Ritual, BellEye, Mind and Book smoke.'
}
$ProjectDir=[IO.Path]::GetFullPath($ProjectDir)
$EngineRoot=[IO.Path]::GetFullPath($EngineRoot)
$UnityRoot=[IO.Path]::GetFullPath($UnityRoot)
$project=Join-Path $ProjectDir 'EmberUE.uproject'
$ubt=Join-Path $EngineRoot 'Engine\Binaries\DotNET\UnrealBuildTool\UnrealBuildTool.exe'
$build=Join-Path $EngineRoot 'Engine\Build\BatchFiles\Build.bat'
$editor=Join-Path $EngineRoot 'Engine\Binaries\Win64\UnrealEditor-Cmd.exe'
$uat=Join-Path $EngineRoot 'Engine\Build\BatchFiles\RunUAT.bat'
$map='/Game/Ember/Maps/AbyssPrototype'
$qa=Join-Path $ProjectDir "Saved\EmberQA\$RunId"
$cache=if($SharedDdcPath){[IO.Path]::GetFullPath($SharedDdcPath)}else{Join-Path $ProjectDir 'Saved\EmberLocalDDC'}
$requiredMesh=@('SM_AbyssFloor','SM_AbyssFoundation','SM_AbyssRimInlay','SM_AbyssArches','SM_RivenColumn','SM_Knight','SM_Maw','SM_Oracle','SM_BellPriest','SM_Shatterling','SM_Orb','SM_Lance','SM_Star','SM_Joanna','SM_Kluska','SM_DarkCrossbow','SM_HangingCenser','SM_CrimsonBanner','SM_CinderGolem','SM_AshWisp','SM_OrbBolt','SM_LanceBolt','SM_StarBolt','SM_EmberCenser','SM_VoidGrimoire','SM_CentipedeHead','SM_CentipedeSegment','SM_NightmareColossus','SM_BoneBreaker','SM_WhisperMother','SM_GraveReaper')
function Get-PackageFiles([string]$source){
    # The playable EXE creates local user settings/crash headers after launch.
    # Treat those as run data, not distributable binaries or package identity.
    Get-ChildItem -LiteralPath $source -Force -File -Recurse | Where-Object {
        [IO.Path]::GetRelativePath($source,$_.FullName).Replace('\','/') -notmatch '^Windows/(EmberUE|Engine)/Saved/'
    } | Sort-Object FullName
}
function Package-Digest([string]$source){
    $files=@(Get-PackageFiles $source)
    if(!$files.Count){throw 'Empty runtime bundle'}
    $lines=foreach($f in $files){$rel=[IO.Path]::GetRelativePath($source,$f.FullName).Replace('\','/');"$rel $((Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash)"}
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($lines -join "`n")))
}
function New-VerifiedZip([string]$source,[string]$zip,[switch]$RuntimeBundle){
    if(Test-Path -LiteralPath $zip){throw 'ZIP already exists. Refusing to replace it.'}
    $files=if($RuntimeBundle){@(Get-PackageFiles $source | Where-Object Extension -ne '.pdb')}else{@(Get-ChildItem -LiteralPath $source -Force -File -Recurse)}
    if(!$files.Count){throw 'No ZIP files'}
    $expected=@{}
    $writer=[IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
    try{
        foreach($file in $files){
            $rel=[IO.Path]::GetRelativePath($source,$file.FullName).Replace('\','/')
            if($file.Attributes -band [IO.FileAttributes]::ReparsePoint -or $rel.StartsWith('../')){throw "Unsafe archive file: $rel"}
            $expected[$rel]=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
            $level=if($file.Extension -in @('.ucas','.pak')){[IO.Compression.CompressionLevel]::NoCompression}else{[IO.Compression.CompressionLevel]::Fastest}
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($writer,$file.FullName,$rel,$level)
        }
        if($RuntimeBundle){
            $manifest=($expected.Keys|Sort-Object|ForEach-Object{"$($expected[$_])  $_"}) -join "`n"
            $bytes=[Text.Encoding]::UTF8.GetBytes($manifest+"`n")
            $entry=$writer.CreateEntry('SHA256SUMS.txt')
            $stream=$entry.Open()
            try{$stream.Write($bytes,0,$bytes.Length)}finally{$stream.Dispose()}
            $expected['SHA256SUMS.txt']=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
        }
    }finally{$writer.Dispose()}
    $reader=[IO.Compression.ZipFile]::OpenRead($zip)
    try{
        if($reader.Entries.Count -ne $expected.Count){throw 'ZIP entry count mismatch'}
        foreach($entry in $reader.Entries){
            $stream=$entry.Open()
            try{$hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}finally{$stream.Dispose()}
            if(!$expected.ContainsKey($entry.FullName) -or $hash -ne $expected[$entry.FullName]){throw "ZIP verification failed: $($entry.FullName)"}
        }
    }finally{$reader.Dispose()}
}
function Show-Plan {
    Write-Host "EMBER SOURCE QA PLAN (no actions): project=$project; engine=$EngineRoot; Unity source=$UnityRoot"
    Write-Host "1. Preflight: UE 5.9 and UBT Win64 SDK valid (10.0.26100.0 preferred). No SDK installation."
    Write-Host "2. Export: Node exporter, verifier, ORM fixtures. 3. Build: EmberUEEditor Win64 Development."
    Write-Host "4. Import: UnrealEditor-Cmd -ExecutePythonScript=...\import_ember.py (full-editor import); validate all 31 assets + saved map."
    Write-Host "5. Smoke: uncooked -game -EmberSmoke, actual simulation/menu checks. 6. Benchmark: -EmberBenchmark=22 and 48."
    Write-Host "7. Manual QA checklist + matching source digest, then UAT BuildCookRun Development Win64 package."
    Write-Host "8. VerifyPackage: run the actual portable EXE and require every art/audio/combat marker. 9. Zip: requires matching verified package digest."
    Write-Host "Stages require -Execute; use the same -RunId. Logs and DDC under the D: project; no automatic deletion."
}
if($Stage -eq 'Plan' -or !$Execute){Show-Plan;return}
function Assert-File([string]$Path) { if(!(Test-Path -LiteralPath $Path -PathType Leaf)){throw "Missing required file: $Path"} }
function Assert-Engine {
    Assert-File $project; Assert-File $ubt; Assert-File $build; Assert-File $editor; Assert-File $uat
    $v=Get-Content -Raw -LiteralPath (Join-Path $EngineRoot 'Engine\Build\Build.version') | ConvertFrom-Json
    $p=Get-Content -Raw -LiteralPath $project | ConvertFrom-Json
    if($v.MajorVersion -ne 5 -or $v.MinorVersion -ne 9 -or $p.EngineAssociation -ne '5.9'){throw "Expected UE5.9 engine and 5.9 project association."}
    # Installed UProjectPackagingSettings is config=Game. Both runtime-loaded
    # Ember assets and the primitive effect meshes must be cooked from this file.
    $cook=Join-Path $ProjectDir 'Config/DefaultGame.ini';Assert-File $cook
    $cookText=Get-Content -Raw -LiteralPath $cook
    foreach($rule in @('[/Script/UnrealEd.ProjectPackagingSettings]','+DirectoriesToAlwaysCook=(Path="/Game/Ember")','+DirectoriesToAlwaysCook=(Path="/Engine/BasicShapes")','+MapsToCook=(FilePath="/Game/Ember/Maps/AbyssPrototype")')){
        if($cookText -notmatch ('(?m)^'+[regex]::Escape($rule)+'\s*$')){throw "Required Game-config cooking rule missing: $rule"}
    }
    if((Get-Content -Raw -LiteralPath (Join-Path $ProjectDir 'Config/DefaultEngine.ini')) -match '\[/Script/UnrealEd\.ProjectPackagingSettings\]'){throw 'Packaging settings incorrectly duplicated in Engine config'}
}
function Assert-Sdk {
    $out=& $ubt '-Mode=ValidatePlatforms' '-Platforms=Win64' '-OutputSDKs' 2>&1
    $code=$LASTEXITCODE; $out|ForEach-Object{Write-Host $_}
    if($code -ne 0 -or ($out -join "`n") -notmatch '##PlatformValidate:\s+Win64\s+VALID\b'){throw 'Windows SDK not ready; install official SDK with user consent and rerun. No automatic install.'}
}
function Assert-Workspace {
    $allow=[IO.Path]::GetFullPath('D:\unreal eng').TrimEnd('\')+'\'
    $enginePrefix=$EngineRoot.TrimEnd('\')+'\'
    if(!$ProjectDir.StartsWith($allow,[StringComparison]::OrdinalIgnoreCase) -or $ProjectDir.StartsWith($enginePrefix,[StringComparison]::OrdinalIgnoreCase) -or $ProjectDir.Equals($EngineRoot,[StringComparison]::OrdinalIgnoreCase)){throw 'Use an existing project checkout under D:\unreal eng, separate from the installed engine.'}
    # Reject junction/symlink project roots and any existing path ancestor under the authorized D folder.
    $d=Get-Item -LiteralPath $ProjectDir -Force
    while($d -and ($d.FullName.StartsWith($allow,[StringComparison]::OrdinalIgnoreCase) -or $d.FullName.Equals($allow.TrimEnd('\'),[StringComparison]::OrdinalIgnoreCase))){if($d.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Reparse point not supported: $($d.FullName)"};$d=$d.Parent}
    foreach($dir in @('Saved','Saved\EmberQA',"Saved\EmberQA\$RunId",'Saved\EmberLocalDDC','GeneratedImport','Content\Ember','Binaries','Intermediate')){
        $full=Join-Path $ProjectDir $dir
        if(Test-Path -LiteralPath $full){$item=Get-Item -LiteralPath $full -Force;if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Reparse point not supported: $full"}}
    }
    if($SharedDdcPath){
        if(!$cache.StartsWith($allow,[StringComparison]::OrdinalIgnoreCase) -or $cache.StartsWith($enginePrefix,[StringComparison]::OrdinalIgnoreCase) -or !(Test-Path -LiteralPath $cache -PathType Container)){throw 'Shared DDC must be an existing dedicated cache under D:\unreal eng, outside engine'}
        $entry=Get-Item -LiteralPath $cache -Force
        while($entry -and ($entry.FullName.StartsWith($allow,[StringComparison]::OrdinalIgnoreCase) -or $entry.FullName.Equals($allow.TrimEnd('\'),[StringComparison]::OrdinalIgnoreCase))){
            if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Shared DDC reparse point: $($entry.FullName)"}
            $entry=$entry.Parent
        }
    }
    $c=[IO.DriveInfo]::new('C');$d=[IO.DriveInfo]::new('D')
    if($c.AvailableFreeSpace -lt 3GB -or $d.AvailableFreeSpace -lt 15GB){throw 'Reserve at least 3 GiB free on C: for Windows tooling and 15 GiB on D: for build/cache; no cleanup is performed.'}
}
function Assert-NotOpen {
    if(Get-Process -Name 'UnrealBuildTool','AutomationTool','ShaderCompileWorker','UnrealEditor','UnrealEditor-Cmd','EmberUE','EmberUE-Win64-Development' -ErrorAction SilentlyContinue){throw 'Close existing Unreal Editor / EmberUE sessions yourself before a build/import/run. Nothing was stopped.'}
}
function Source-Digest([string]$PriorPolicyDir) {
    $paths=@(Get-Item -LiteralPath $project)
    foreach($dir in @('Config','Source','Content\Python','Tools','SourceAssets','Tests','Docs')){
        $d=Join-Path $ProjectDir $dir
        if(Test-Path -LiteralPath $d){$paths+=Get-ChildItem -LiteralPath $d -File -Recurse | Where-Object Extension -notin @('.obj','.exe','.pdb','.pyc')}
    }
    $policyFiles=@('Tools/NativeQA.ps1','Docs/NativeQA.md')
    $lines=foreach($f in $paths|Sort-Object FullName){
        $rel=[IO.Path]::GetRelativePath($ProjectDir,$f.FullName).Replace('\','/')
        $sourceFile=$f.FullName
        if($PriorPolicyDir -and $rel -in $policyFiles){
            $sourceFile=Join-Path ([IO.Path]::GetFullPath($PriorPolicyDir)) $rel
            $entry=Get-Item -LiteralPath $sourceFile -Force -ErrorAction Stop
            if($entry.PSIsContainer -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Invalid prior QA policy file: $rel"}
        }
        "$rel $((Get-FileHash -LiteralPath $sourceFile -Algorithm SHA256).Hash)"
    }
    $bytes=[Text.Encoding]::UTF8.GetBytes($lines -join "`n")
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
}
function Folder-Digest([string]$Relative){
    $folder=Join-Path $ProjectDir $Relative
    if(!(Test-Path -LiteralPath $folder -PathType Container)){throw "Missing QA input folder: $folder"}
    $files=@(Get-ChildItem -LiteralPath $folder -File -Force -Recurse|Sort-Object FullName)
    if(!$files.Count){throw "Empty QA input folder: $folder"}
    $lines=foreach($f in $files){$rel=[IO.Path]::GetRelativePath($ProjectDir,$f.FullName).Replace('\','/');"$rel $((Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash)"}
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($lines -join "`n")))
}
function New-Log([string]$Name){Join-Path $qa ("{0}-{1}.log" -f $Name,[Guid]::NewGuid().ToString('N').Substring(0,8))}
function Run-Console([string]$Exe,[string[]]$Arguments,[string]$Log){
    & $Exe @Arguments 2>&1 | Tee-Object -FilePath $Log | ForEach-Object{Write-Host $_}
    if($LASTEXITCODE -ne 0){throw "Command failed ($LASTEXITCODE); log: $Log"}
}
function Run-Editor([string[]]$Arguments,[string]$Log){
    # Start-Process correctly waits for GUI executables. Quotes are only
    # needed around arguments with whitespace; do not permit embedded quotes.
    $argsQuoted=foreach($a in $Arguments+@("-abslog=$Log")){
        if($a -match '["\r\n]'){throw 'Invalid native argument.'}
        if($a -match '\s'){'"'+$a+'"'}else{$a}
    }
    $proc=Start-Process -FilePath $editor -ArgumentList $argsQuoted -Wait -PassThru
    if($proc.ExitCode -ne 0){throw "Editor/game exited $($proc.ExitCode); log: $Log"}
    Assert-File $Log
}
function Require-Log([string]$Log,[string]$PassPattern){
    Assert-File $Log
    if($Log -like '*.log' -and (Split-Path -Leaf $Log) -notlike 'asset-validation-*'){
        & $node (Join-Path $ProjectDir 'Tools/check-logs.mjs') $Log | ForEach-Object { Write-Host $_ }
        if($LASTEXITCODE -ne 0){throw "Native diagnostics failed: $Log"}
    }
    $contents=Get-Content -Raw -LiteralPath $Log
    if($contents -notmatch $PassPattern -or $contents -match 'EMBER NATIVE SMOKE FAIL|EMBER BENCH INVALID|EMBER ABYSS ART IMPORT REQUIRED|EMBER ENEMY ASSETS IMPORT REQUIRED|EMBER OBSERVER IMPORT REQUIRED|missing usage flag .*Default Material will be used|Fatal error:|Assertion failed:'){throw "Native marker missing or failure detected: $Log"}
    return $contents
}
function Assert-Imported {
    Assert-File (Join-Path $ProjectDir 'Content\Ember\Maps\AbyssPrototype.umap')
    Assert-File (Join-Path $ProjectDir 'Content\Ember\Materials\M_EmberRadiance.uasset')
    Assert-File (Join-Path $ProjectDir 'Content\Ember\Materials\M_Eclipse.uasset')
    foreach($sound in @('Cast','Impact','Pierce','LanceHit','Scatter','StarHit','Shatter','Dash','Hurt','Fallen','Surge','Select','Knight','Maw','Oracle','Bell','Shard','Cinder','Wisp','Wind','Heart')){
        Assert-File (Join-Path $ProjectDir "Content\Ember\Audio\S_$sound.uasset")
    }
    foreach($name in $requiredMesh){Assert-File (Join-Path $ProjectDir "Content\Ember\Meshes\$name.uasset")}
}
function Save-Evidence([string]$Name,[hashtable]$Record){
    $path=Join-Path $qa "$Name.json"
    if(Test-Path -LiteralPath $path){throw "Evidence already exists; choose a fresh RunId: $path"}
    $Record.sourceDigest=Source-Digest
    $Record.assetDigest=Folder-Digest 'GeneratedImport'
    if($Name -in @('import','smoke','benchmark','package','verifypackage','zip')){$Record.importDigest=Folder-Digest 'Content\Ember'}
    $Record.utc=[DateTime]::UtcNow.ToString('o')
    $Record|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $path -Encoding utf8NoBOM
}
function Read-Evidence([string]$Name){
    $path=Join-Path $qa "$Name.json";Assert-File $path;$record=Get-Content -Raw -LiteralPath $path|ConvertFrom-Json
    if($record.pass -isnot [bool] -or !$record.pass){throw "Missing pass: $Name"}
    if($record.sourceDigest -ne (Source-Digest)){
        # Only a development-preview package may carry forward exact prior
        # runtime evidence after a QA-policy-only revision. Reconstruct the old
        # full digest with precisely two previous policy files; every other
        # source byte and all generated/imported asset bytes must still match.
        if($Stage -ne 'Package' -or !$DevelopmentPreview -or !$QaPolicyParentDir -or $Name -notin @('smoke','benchmark') -or $record.sourceDigest -ne (Source-Digest $QaPolicyParentDir)){
            throw "Source changed after QA: $Name"
        }
        Write-Host "QA-policy-only carry-forward verified: $Name $($record.sourceDigest)"
    }
    if($record.assetDigest -ne (Folder-Digest 'GeneratedImport')){throw "Generated assets changed after QA: $Name"}
    if($record.importDigest -and $record.importDigest -ne (Folder-Digest 'Content\Ember')){throw "Imported assets changed after QA: $Name"}
    if($record.log){Assert-File $record.log};if($record.results){foreach($result in $record.results){Assert-File $result.log}}
    return $record
}
Assert-Engine
Assert-NotOpen
if($Stage -eq 'Preflight'){Assert-Sdk;Write-Host 'EMBER PREFLIGHT PASS: UE5.9 and Win64 SDK';return}
Assert-Workspace
if($Stage -notin @('Export','Zip')){Assert-Sdk;Assert-NotOpen}
if(Test-Path -LiteralPath (Join-Path $qa ($Stage.ToLowerInvariant()+".json"))){throw "Evidence for this stage exists; use a new RunId or resume a later stage."}
New-Item -ItemType Directory -Force -Path $qa,$cache|Out-Null
$oldCache=[Environment]::GetEnvironmentVariable('UE-LocalDataCachePath','Process')
[Environment]::SetEnvironmentVariable('UE-LocalDataCachePath',$cache,'Process')
try{
    $node=(Get-Command node -ErrorAction Stop).Source
    switch($Stage){
        'Export' {
            if(!$UseStagedAssets){Run-Console $node @((Join-Path $ProjectDir 'Tools\export-assets.mjs'),$UnityRoot) (New-Log 'export')}
            $log=New-Log 'asset-validation';$sourceArg=if($UseStagedAssets){'--staged'}else{$UnityRoot};Run-Console $node @((Join-Path $ProjectDir 'Tools\validate-assets.mjs'),$sourceArg) $log
            $null=Require-Log $log 'EMBER UE (ASSET|STAGING) PASS: 31 meshes'
            Run-Console $node @((Join-Path $ProjectDir 'Tools\test-orm.mjs')) (New-Log 'orm-fixtures')
            Save-Evidence 'export' @{pass=$true;log=$log;stagedOnly=[bool]$UseStagedAssets}
        }
        'Build' {
            $null=Read-Evidence 'export'
            $log=New-Log 'build';Run-Console $build @('EmberUEEditor','Win64','Development',"-Project=$project",'-WaitMutex','-NoHotReloadFromIDE') $log
            Assert-File (Join-Path $ProjectDir 'Binaries\Win64\UnrealEditor-EmberUE.dll')
            Save-Evidence 'build' @{pass=$true;log=$log}
        }
        'Import' {
            $null=Read-Evidence 'build'
            $log=New-Log 'import'
            # Official full-editor Python invocation intentionally loads the
            # startup editor world; the script creates and saves the real map.
            Run-Editor @($project,"-ExecutePythonScript=$(Join-Path $ProjectDir 'Content\Python\import_ember.py')",'-unattended','-nosplash','-NoSound') $log
            $contents=Require-Log $log 'EMBER UE IMPORT READY'
            if($env:EMBER_MODULAR_FLOOR -eq '1' -and !$contents.Contains('EMBER MODULAR FLOOR IMPORT READY')){throw 'Missing modular floor import validation'}
            if($contents -notmatch 'EMBER OBSERVER IMPORT READY'){throw 'Missing ObserverEye material preflight'}
            if($contents -notmatch 'EMBER AUDIO IMPORT READY count=21\b'){throw 'Missing audio import marker'}
            foreach($mesh in $requiredMesh){
                if($contents -notmatch "EMBER MATERIAL READY $mesh "){throw "Missing material validation: $mesh"}
            }
            Assert-Imported;Save-Evidence 'import' @{pass=$true;log=$log}
        }
        'Play'{
            $null=Read-Evidence 'smoke'
            Assert-Imported
            Run-Editor @($project,$map,'-game','-EmberProfile','-nosplash') (New-Log 'play')
        }
        'Smoke'{
            $null=Read-Evidence 'import';Assert-Imported
            $log=New-Log 'smoke'
            $smokeArgs=@($project,$map,'-game','-EmberSmoke','-EmberArmorySmoke','-EmberObjectiveEchoSmoke','-EmberRitualSmoke','-windowed',"-ResX=$ResX","-ResY=$ResY",'-seconds=120','-nosplash')
            if($ModularFloorSmoke -ne 'None'){$smokeArgs+='-EmberModularFloorSmoke'}
            if($ModularFloorSmoke -in @('Modular','Conflict')){$smokeArgs+='-EmberModularFloor'}
            if($ModularFloorSmoke -eq 'Conflict'){$smokeArgs+='-EmberWetFloor'}
            if($VideoSmoke){$smokeArgs+='-EmberVideoSmoke'}
            if($BellEyeSmoke -or $MindSmoke){$smokeArgs+='-EmberBellEyeSmoke'}
            if($MindSmoke){$smokeArgs+='-EmberMindSmoke'}
            if($BookSmoke){$smokeArgs+='-EmberBookSmoke'}
            Run-Editor $smokeArgs $log
            $contents=Require-Log $log 'EMBER NATIVE SMOKE PASS'
            if($ModularFloorSmoke -ne 'None'){
                $selection=if($ModularFloorSmoke -eq 'Modular'){'modular'}else{'dry'}
                if(!$contents.Contains("EMBER NATIVE MODULAR FLOOR PASS: $selection actual mesh/material")){throw 'Missing expected native modular floor object/collision/fallback check'}
                if($ModularFloorSmoke -eq 'Conflict' -and !$contents.Contains('EMBER FLOOR LOOKDEV CONFLICT')){throw 'Missing explicit dry fallback for conflicting floor flags'}
            }
            if($contents -notmatch 'EMBER ABYSS ART READY' -or $contents -notmatch 'EMBER ENEMY ASSETS READY count=7'){throw 'Missing imported-art runtime markers'}
            foreach($marker in @('EMBER GOTHIC DECOR READY censers=4 banners=5','EMBER DARK HOUSE READY','EMBER MAGIC READY','EMBER MAGIC V3 READY heads=3 bolts=24 impacts=8 sparks=48 tapered=1','EMBER NATIVE CALLING LOADOUT PASS','EMBER NATIVE ARMORY PASS','EMBER NATIVE KNIGHT VISUAL PASS','EMBER RELIC READY','EMBER AUDIO READY count=21')){
                if(!$contents.Contains($marker)){throw "Missing smoke marker: $marker"}
            }
            foreach($marker in @('EMBER NATIVE INTRO PASS','EMBER NATIVE AUDIO PASS','EMBER NATIVE AUTO SCALE PASS','EMBER NATIVE ENEMY MOTION PASS','EMBER NATIVE NEW ENEMIES PASS','EMBER NATIVE LARGE THREATS PASS','EMBER NATIVE NIGHTMARE VISUAL PASS','EMBER NATIVE NIGHTMARE PASS','EMBER NATIVE RITUAL PASS','EMBER NATIVE PACT ARMORY PASS','EMBER NATIVE OBJECTIVE ECHO PASS','EMBER OBSERVER READY','EMBER OBSERVER GAZE ACTIVE','EMBER NATIVE WEATHER PASS','EMBER NATIVE LIGHT PRIORITY PASS','EMBER NATIVE BOUNDARY PASS','EMBER NATIVE COMBAT PASS')){if($contents -notmatch $marker){throw "Missing native check: $marker"}}
            foreach($marker in @('EMBER MAGIC V3 CAST form=0 mesh=SM_OrbBolt','EMBER MAGIC V3 CAST form=1 mesh=SM_LanceBolt','EMBER MAGIC V3 CAST form=2 mesh=SM_StarBolt')){if(!$contents.Contains($marker)){throw "Missing actual magic form: $marker"}}
            if($VideoSmoke){foreach($marker in @('EMBER NATIVE VIDEO PASS','EMBER NATIVE TSR PASS','EMBER NATIVE HDR STATUS')){if(!$contents.Contains($marker)){throw "Missing native video marker: $marker"}}}
            if(!$contents.Contains('EMBER NATIVE RITUAL PASS')){throw 'Missing required native RITUAL marker'}
            if(!$contents.Contains('EMBER NATIVE PACT ARMORY PASS')){throw 'Missing required native PACT ARMORY marker'}
            if(!$contents.Contains('EMBER NATIVE OBJECTIVE ECHO PASS')){throw 'Missing actual native objective Echo marker'}
            if(($BellEyeSmoke -or $MindSmoke) -and !$contents.Contains('EMBER NATIVE BELL EYE PASS')){throw 'Missing opt-in native bell eye marker'}
            if($MindSmoke -and !$contents.Contains('EMBER NATIVE RITUAL MIND PASS')){throw 'Missing opt-in native Ritual Mind marker'}
            if($BookSmoke -and !$contents.Contains('EMBER NATIVE RITUAL BOOK PASS')){throw 'Missing opt-in native Ritual Book marker'}
            Save-Evidence 'smoke' @{modularFloorSmoke=$ModularFloorSmoke;pass=$true;log=$log;resolution="$ResX x $ResY";videoSmoke=[bool]$VideoSmoke;ritualSmoke=$true;objectiveEchoSmoke=$true;bellEyeSmoke=[bool]($BellEyeSmoke -or $MindSmoke);mindSmoke=[bool]$MindSmoke;bookSmoke=[bool]$BookSmoke}
        }
        'Benchmark'{
            $null=Read-Evidence 'smoke';Assert-Imported
            $results=@()
            foreach($n in @(22,48)){
                Assert-NotOpen;$log=New-Log "benchmark-$n"
                $exec="sg.ViewDistanceQuality 2,sg.AntiAliasingQuality 2,sg.ShadowQuality 2,sg.GlobalIlluminationQuality 2,sg.ReflectionQuality 2,sg.PostProcessQuality 2,sg.TextureQuality 2,sg.EffectsQuality 2,sg.FoliageQuality 2,sg.ShadingQuality 2,r.ScreenPercentage $ScreenPercentage,r.VSync 0,t.MaxFPS 0"
                Run-Editor @($project,$map,'-game',"-EmberBenchmark=$n",'-windowed',"-ResX=$ResX","-ResY=$ResY",'-seconds=60','-nosplash','-NoSound',"-ExecCmds=$exec") $log
                $contents=Require-Log $log "EMBER BENCH RESULT enemies=$n\s+samples="
                if($contents -notmatch "EMBER BENCH START requested=$n actual=$n" -or $contents -notmatch 'EMBER ABYSS ART READY' -or $contents -notmatch 'EMBER ENEMY ASSETS READY count=7' -or $contents -notmatch 'EMBER GOTHIC DECOR READY censers=4 banners=5'){throw 'Benchmark actual count or art gate failed'}
                $m=[regex]::Match($contents,"EMBER BENCH RESULT enemies=$n samples=(\d+) mean_ms=([0-9.]+) p95_ms=([0-9.]+) p99_ms=([0-9.]+) fps=([0-9.]+)")
                if(!$m.Success -or [int]$m.Groups[1].Value -lt 30){throw 'Invalid benchmark measurement'}
                $values=@($m.Groups[2].Value,$m.Groups[3].Value,$m.Groups[4].Value,$m.Groups[5].Value)|ForEach-Object{[double]::Parse($_,[Globalization.CultureInfo]::InvariantCulture)}
                if($values[0] -le 0 -or $values[1] -le 0 -or $values[2] -lt $values[1] -or $values[3] -le 0){throw 'Invalid benchmark timings'}
                $profile=[regex]::Match($contents,"EMBER BENCH PROFILE viewport=(\d+)x(\d+) screen=([0-9.]+) vsync=(\d+) maxfps=([0-9.]+)")
                if(!$profile.Success -or [int]$profile.Groups[1].Value -ne $ResX -or [int]$profile.Groups[2].Value -ne $ResY -or [Math]::Abs([double]::Parse($profile.Groups[3].Value,[Globalization.CultureInfo]::InvariantCulture)-$ScreenPercentage) -gt .1 -or [int]$profile.Groups[4].Value -ne 0 -or [double]::Parse($profile.Groups[5].Value,[Globalization.CultureInfo]::InvariantCulture) -ne 0){throw 'Actual viewport, screen percentage, vsync or frame cap did not match benchmark request.'}
                if(!$contents.Contains('EMBER RENDER gi=1 reflections=1 vsm=1 aa=4 nanite=1')){throw 'Unexpected renderer settings'}
                $mem=[regex]::Match($contents,'EMBER MEMORY start_mib=(\d+\.\d+) peak_mib=(\d+\.\d+) end_mib=(\d+\.\d+)')
                if(!$mem.Success){throw 'Missing process memory samples'}
                $mib=1..3 | ForEach-Object {[double]::Parse($mem.Groups[$_].Value,[Globalization.CultureInfo]::InvariantCulture)}
                if($mib[0] -le 0 -or $mib[2] -le 0 -or $mib[1] -lt [Math]::Max($mib[0],$mib[2])){throw 'Invalid process memory samples'}
                $results+=@{enemies=$n;startMiB=$mib[0];peakMiB=$mib[1];endMiB=$mib[2];samples=[int]$m.Groups[1].Value;meanMs=$values[0];p95Ms=$values[1];p99Ms=$values[2];fps=$values[3];log=$log}
            }
            Save-Evidence 'benchmark' @{pass=$true;resolution="$ResX x $ResY";screenPercentage=$ScreenPercentage;qualityRequested='High';results=$results}
        }
        'Zip'{
            $record=Read-Evidence 'package';$verified=Read-Evidence 'verifypackage'
            Assert-FastExperimentalRecord $record ([bool]$FastExperimental)
            Assert-FastExperimentalRecord $verified ([bool]$FastExperimental)
            $relative="Saved/EmberQA/$RunId/$(Get-QAPackageFolder ([bool]$FastExperimental))"
            $bundle=Join-Path $ProjectDir $relative
            $digest=Package-Digest $bundle
            if(!$verified.packagedRuntimeVerified -or $digest -ne $record.packageDigest -or $digest -ne $verified.packageDigest){throw 'Package changed or actual runtime not verified'}
            if($record.developmentPreview){
                if(!$DevelopmentPreview){throw 'Development preview requires explicit -DevelopmentPreview'}
            }else{
                if(!$ManualQaPath){throw 'Packaged runtime manual QA record required'}
                Assert-File $ManualQaPath
                $manual=Get-Content -Raw -LiteralPath $ManualQaPath|ConvertFrom-Json
                if($digest -ne $manual.packageDigest){throw 'Manual package digest mismatch'}
                foreach($key in @('packagedRuntimeVerified','menuInput','combatReadability','arenaBoundary','materials','settings','cleanExit','intro','audio','progression','performance')){
                    if($manual.$key -isnot [bool] -or !$manual.$key){throw "Packaged QA incomplete: $key"}
                }
            }
            $inputRecord=$null
            if($FastExperimental){
                if(!$PackagedInputQaPath){throw 'Experimental ZIP requires separate extracted-game input review record.'}
                Assert-File $PackagedInputQaPath
                $packagedManual=Get-Content -Raw -LiteralPath $PackagedInputQaPath|ConvertFrom-Json
                $inputRecord=Get-FastPackagedInputCoverage $packagedManual $digest
                if([string]::IsNullOrWhiteSpace($packagedManual.reviewBundlePath) -or ![IO.Path]::IsPathFullyQualified([string]$packagedManual.reviewBundlePath)){throw 'Explicit absolute extracted review bundle path required.'}
                $reviewBundle=[IO.Path]::GetFullPath([string]$packagedManual.reviewBundlePath)
                $qaPrefix=[IO.Path]::GetFullPath($qa).TrimEnd([IO.Path]::DirectorySeparatorChar)+[IO.Path]::DirectorySeparatorChar
                $bundlePrefix=[IO.Path]::GetFullPath($bundle).TrimEnd([IO.Path]::DirectorySeparatorChar)+[IO.Path]::DirectorySeparatorChar
                if(!$reviewBundle.StartsWith($qaPrefix,[StringComparison]::OrdinalIgnoreCase) -or
                    ($reviewBundle.TrimEnd([IO.Path]::DirectorySeparatorChar)+[IO.Path]::DirectorySeparatorChar).StartsWith($bundlePrefix,[StringComparison]::OrdinalIgnoreCase)){
                    throw 'Review must use a separate exact runtime copy inside this QA run.'
                }
                # Reject reparse points before hashing any of the review copy.
                $cursor=Get-Item -LiteralPath $reviewBundle -Force -ErrorAction Stop
                while($cursor.FullName.StartsWith($qaPrefix,[StringComparison]::OrdinalIgnoreCase)){
                    if(!$cursor.PSIsContainer -or ($cursor.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Unsafe review bundle path.'}
                    $cursor=$cursor.Parent
                }
                if(Get-ChildItem -LiteralPath $reviewBundle -Force -Recurse | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint } | Select-Object -First 1){
                    throw 'Review bundle contains a reparse point.'
                }
                Assert-File (Join-Path $reviewBundle 'Windows\EmberUE.exe')
                if((Package-Digest $reviewBundle) -ne $digest){throw 'Reviewed extracted runtime copy differs from verified package.'}
                if(!$inputRecord.physicalInputVerified){Write-Host 'EXPERIMENTAL INPUT LIMITATIONS: not all physical mouse checks were observable.'}
            }
            $zip=Join-Path $qa (Get-QAZipName $RunId ([bool]$FastExperimental))
            New-VerifiedZip $bundle $zip -RuntimeBundle
            if((Package-Digest $bundle) -ne $digest){throw 'Package changed during ZIP verification'}
            Save-Evidence 'zip' @{pass=$true;packageDigest=$digest;zip=$zip;sha256=(Get-FileHash -LiteralPath $zip).Hash;packagedRuntimeVerified=$true;developmentPreview=[bool]$record.developmentPreview;manualCoverage=$record.manualCoverage;previewManualNotes=$record.previewManualNotes;validatedRuntimeSourceDigest=$record.validatedRuntimeSourceDigest;qaPolicyCarryForward=$record.qaPolicyCarryForward;fastExperimental=[bool]$FastExperimental;benchmarkRerun=[bool](!$FastExperimental);previewCombatObserved=[bool]$record.previewCombatObserved;experimentalNote=[string]$record.experimentalNote;physicalInputVerified=[bool]($FastExperimental -and $inputRecord.physicalInputVerified);physicalInputCoverage=$inputRecord.physicalInputCoverage;physicalInputLimitations=$inputRecord.physicalInputLimitations;packagedPreviewManualNotes=$inputRecord.packagedPreviewManualNotes}
            Write-Host "Verified Windows x64 ZIP $zip"
        }
        'Package'{
            $smokeRecord=Read-Evidence 'smoke';Assert-Imported
            if($FastExperimental){
                Assert-FastExperimentalSmoke $smokeRecord
                Write-Host 'EXPERIMENTAL DEVELOPMENT PREVIEW: no new benchmark; strict current native and packaged smoke remain mandatory.'
            }else{$null=Read-Evidence 'benchmark'}
            if(!$ManualQaPath){throw 'Manual QA checklist is required; see Docs/NativeQA.md'}
            Assert-File $ManualQaPath;$manual=Get-Content -Raw -LiteralPath $ManualQaPath|ConvertFrom-Json
            if($manual.sourceDigest -ne $smokeRecord.sourceDigest -or $manual.assetDigest -ne $smokeRecord.assetDigest -or $manual.importDigest -ne $smokeRecord.importDigest){throw 'Manual QA source/assets/import digests mismatched.'}
            $manualKeys=@('menuInput','combatReadability','arenaBoundary','materials','settings','cleanExit','intro','audio','progression','performance')
            $manualCoverage=[ordered]@{}
            foreach($key in $manualKeys){
                if($manual.$key -isnot [bool]){throw "Manual QA must record explicit true/false: $key"}
                $manualCoverage[$key]=[bool]$manual.$key
            }
            if($DevelopmentPreview){
                # Explicit partial manual coverage is allowed only for a labeled
                # preview with observed visuals/UI and every genuine native gate.
                if($manual.previewVisualReview -isnot [bool] -or !$manual.previewVisualReview -or [string]::IsNullOrWhiteSpace($manual.previewManualNotes)){throw 'Development preview requires actual visual review and specific notes.'}
                $smokeLog=Get-Content -Raw -LiteralPath $smokeRecord.log
                if($FastExperimental){
                    Assert-FastExperimentalManual $manual
                    foreach($marker in @('EMBER NATIVE VIDEO PASS','EMBER NATIVE TSR PASS','EMBER NATIVE HDR STATUS','EMBER NATIVE RITUAL PASS','EMBER NATIVE BELL EYE PASS','EMBER NATIVE RITUAL MIND PASS','EMBER NATIVE RITUAL BOOK PASS')){
                        if(!$smokeLog.Contains($marker)){throw "Experimental strict smoke marker missing: $marker"}
                    }
                }
                foreach($marker in @('EMBER ABYSS ART READY','EMBER ENEMY ASSETS READY count=7','EMBER GOTHIC DECOR READY censers=4 banners=5','EMBER DARK HOUSE READY','EMBER MAGIC READY','EMBER MAGIC V3 READY heads=3 bolts=24 impacts=8 sparks=48 tapered=1','EMBER NATIVE CALLING LOADOUT PASS','EMBER NATIVE ARMORY PASS','EMBER NATIVE KNIGHT VISUAL PASS','EMBER RELIC READY','EMBER AUDIO READY count=21','EMBER NATIVE INTRO PASS','EMBER NATIVE AUDIO PASS','EMBER NATIVE BOUNDARY PASS','EMBER NATIVE COMBAT PASS','EMBER NATIVE AUTO SCALE PASS','EMBER NATIVE ENEMY MOTION PASS','EMBER NATIVE NEW ENEMIES PASS','EMBER NATIVE LARGE THREATS PASS','EMBER NATIVE NIGHTMARE VISUAL PASS','EMBER NATIVE NIGHTMARE PASS','EMBER NATIVE RITUAL PASS','EMBER NATIVE PACT ARMORY PASS','EMBER NATIVE OBJECTIVE ECHO PASS','EMBER OBSERVER READY','EMBER OBSERVER GAZE ACTIVE','EMBER NATIVE WEATHER PASS','EMBER NATIVE LIGHT PRIORITY PASS','EMBER NATIVE SMOKE PASS: intro, class, draft, start, actual spawn, pause, resume, damage/results, retry, respawn, boundary, combat, light priority','LogExit: Exiting')){
                    if(!$smokeLog.Contains($marker)){throw "Development preview native gate not met: $marker"}
                }
            }else{
                foreach($key in $manualKeys){if(!$manualCoverage[$key]){throw "Manual QA incomplete: $key"}}
            }
            $archive=Join-Path $qa (Get-QAPackageFolder ([bool]$FastExperimental))
            if(Test-Path -LiteralPath $archive){throw 'Package output exists; use a new RunId, no overwrite.'}
            $log=New-Log 'package';Run-Console $uat @('BuildCookRun',"-project=$project",'-noP4','-platform=Win64','-clientconfig=Development',"-map=$map",'-build','-cook','-stage','-pak','-archive',"-archivedirectory=$archive",'-unattended','-utf8output') $log
            if(!(Get-ChildItem -LiteralPath $archive -Recurse -Filter 'EmberUE.exe' -File|Select-Object -First 1)){throw 'Packaged executable missing'}
            if(!(Get-ChildItem -LiteralPath $archive -Recurse -File|Where-Object Extension -in @('.pak','.utoc')|Select-Object -First 1)){throw 'Cooked package data missing'}
            $null=Require-Log $log 'AutomationTool exiting with ExitCode=0|BUILD SUCCESSFUL'
            $packageDigest=Package-Digest $archive
            Save-Evidence 'package' @{pass=$true;packageDigest=$packageDigest;log=$log;archive=$archive;packagedRuntimeVerified=$false;developmentPreview=[bool]$DevelopmentPreview;manualCombatVerified=[bool]$manual.combatReadability;manualBoundaryVerified=[bool]$manual.arenaBoundary;manualCoverage=$manualCoverage;previewManualNotes=[string]$manual.previewManualNotes;validatedRuntimeSourceDigest=$smokeRecord.sourceDigest;qaPolicyCarryForward=[bool]($smokeRecord.sourceDigest -ne (Source-Digest));fastExperimental=[bool]$FastExperimental;benchmarkRerun=[bool](!$FastExperimental);previewCombatObserved=[bool]$manual.previewCombatObserved;experimentalNote=$(if($FastExperimental){'Experimental Development preview: no new benchmark; performance unmeasured on this build.'}else{''});physicalInputVerified=$false}
            Write-Host 'PACKAGE CREATED; run VerifyPackage before delivery.'
        }
        'VerifyPackage'{
            $record=Read-Evidence 'package';Assert-Imported
            Assert-FastExperimentalRecord $record ([bool]$FastExperimental)
            $expected=Join-Path $qa (Get-QAPackageFolder ([bool]$FastExperimental))
            if([IO.Path]::GetFullPath([string]$record.archive) -ne [IO.Path]::GetFullPath($expected)){throw 'Package evidence path mismatch'}
            $digest=Package-Digest $expected
            if($digest -ne $record.packageDigest){throw 'Package changed after archive'}
            $folder=Join-Path $expected 'Windows'
            $exe=Join-Path $folder 'EmberUE.exe';Assert-File $exe
            if((Get-Item -LiteralPath $folder -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Packaged folder is a reparse point'}
            $log=New-Log 'packaged-smoke'
            $argv=@('-EmberSmoke','-EmberArmorySmoke','-EmberObjectiveEchoSmoke','-EmberRitualSmoke','-windowed',"-ResX=$ResX","-ResY=$ResY",'-nosplash',"-abslog=$log")
            if($ModularFloorSmoke -ne 'None'){$argv+='-EmberModularFloorSmoke'}
            if($ModularFloorSmoke -in @('Modular','Conflict')){$argv+='-EmberModularFloor'}
            if($ModularFloorSmoke -eq 'Conflict'){$argv+='-EmberWetFloor'}
            if($FastExperimental){$argv+='-EmberVideoSmoke'}
            if($BellEyeSmoke -or $MindSmoke){$argv+='-EmberBellEyeSmoke'}
            if($MindSmoke){$argv+='-EmberMindSmoke'}
            if($BookSmoke){$argv+='-EmberBookSmoke'}
            $quoted=foreach($a in $argv){if($a -match '["\r\n]'){throw 'Invalid packaged argument'};if($a -match '\s'){'"'+$a+'"'}else{$a}}
            $proc=Start-Process -FilePath $exe -WorkingDirectory $folder -ArgumentList $quoted -Wait -PassThru
            if($proc.ExitCode -ne 0){throw "Packaged game exited $($proc.ExitCode)"}
            $contents=Require-Log $log 'EMBER NATIVE SMOKE PASS'
            if($ModularFloorSmoke -ne 'None'){
                $selection=if($ModularFloorSmoke -eq 'Modular'){'modular'}else{'dry'}
                if(!$contents.Contains("EMBER NATIVE MODULAR FLOOR PASS: $selection actual mesh/material")){throw 'Missing expected native modular floor object/collision/fallback check'}
                if($ModularFloorSmoke -eq 'Conflict' -and !$contents.Contains('EMBER FLOOR LOOKDEV CONFLICT')){throw 'Missing explicit dry fallback for conflicting floor flags'}
            }
            foreach($marker in @('EMBER ABYSS ART READY','EMBER ENEMY ASSETS READY count=7','EMBER GOTHIC DECOR READY censers=4 banners=5','EMBER DARK HOUSE READY','EMBER MAGIC READY','EMBER MAGIC V3 READY heads=3 bolts=24 impacts=8 sparks=48 tapered=1','EMBER NATIVE CALLING LOADOUT PASS','EMBER NATIVE ARMORY PASS','EMBER NATIVE KNIGHT VISUAL PASS','EMBER RELIC READY','EMBER AUDIO READY count=21','EMBER NATIVE INTRO PASS','EMBER NATIVE AUDIO PASS','EMBER NATIVE AUTO SCALE PASS','EMBER NATIVE ENEMY MOTION PASS','EMBER NATIVE NEW ENEMIES PASS','EMBER NATIVE LARGE THREATS PASS','EMBER NATIVE NIGHTMARE VISUAL PASS','EMBER NATIVE NIGHTMARE PASS','EMBER NATIVE RITUAL PASS','EMBER NATIVE PACT ARMORY PASS','EMBER NATIVE OBJECTIVE ECHO PASS','EMBER OBSERVER READY','EMBER OBSERVER GAZE ACTIVE','EMBER NATIVE WEATHER PASS','EMBER NATIVE LIGHT PRIORITY PASS','EMBER NATIVE COMBAT PASS','EMBER NATIVE BOUNDARY PASS','LogExit: Exiting')){if($contents -notmatch [regex]::Escape($marker)){throw "Packaged runtime marker missing: $marker"}}
            if(!$contents.Contains('EMBER NATIVE RITUAL PASS')){throw 'Missing required packaged RITUAL marker'}
            if(!$contents.Contains('EMBER NATIVE PACT ARMORY PASS')){throw 'Missing required packaged PACT ARMORY marker'}
            if(!$contents.Contains('EMBER NATIVE OBJECTIVE ECHO PASS')){throw 'Missing actual packaged objective Echo marker'}
            if(($BellEyeSmoke -or $MindSmoke) -and !$contents.Contains('EMBER NATIVE BELL EYE PASS')){throw 'Missing opt-in packaged bell eye marker'}
            if($MindSmoke -and !$contents.Contains('EMBER NATIVE RITUAL MIND PASS')){throw 'Missing opt-in packaged Ritual Mind marker'}
            foreach($marker in @('EMBER MAGIC V3 CAST form=0 mesh=SM_OrbBolt','EMBER MAGIC V3 CAST form=1 mesh=SM_LanceBolt','EMBER MAGIC V3 CAST form=2 mesh=SM_StarBolt')){if(!$contents.Contains($marker)){throw "Missing packaged actual magic form: $marker"}}
            if((Package-Digest $expected) -ne $digest){throw 'Runtime bundle changed during verification'}
            if($BookSmoke -and !$contents.Contains('EMBER NATIVE RITUAL BOOK PASS')){throw 'Missing opt-in packaged Ritual Book marker'}
            if($FastExperimental){foreach($marker in @('EMBER NATIVE VIDEO PASS','EMBER NATIVE TSR PASS','EMBER NATIVE HDR STATUS')){if(!$contents.Contains($marker)){throw "Missing experimental packaged video marker: $marker"}}}
            Save-Evidence 'verifypackage' @{modularFloorSmoke=$ModularFloorSmoke;pass=$true;packageDigest=$digest;log=$log;archive=$expected;packagedRuntimeVerified=$true;ritualSmoke=$true;objectiveEchoSmoke=$true;bellEyeSmoke=[bool]($BellEyeSmoke -or $MindSmoke);mindSmoke=[bool]$MindSmoke;bookSmoke=[bool]$BookSmoke;developmentPreview=[bool]$record.developmentPreview;manualCombatVerified=[bool]$record.manualCombatVerified;manualBoundaryVerified=[bool]$record.manualBoundaryVerified;manualCoverage=$record.manualCoverage;previewManualNotes=$record.previewManualNotes;validatedRuntimeSourceDigest=$record.validatedRuntimeSourceDigest;qaPolicyCarryForward=$record.qaPolicyCarryForward;fastExperimental=[bool]$FastExperimental;benchmarkRerun=[bool](!$FastExperimental);previewCombatObserved=[bool]$record.previewCombatObserved;experimentalNote=[string]$record.experimentalNote;physicalInputVerified=$false;videoSmoke=[bool]($FastExperimental -and $VideoSmoke)}
            Write-Host 'PACKAGED RUNTIME SMOKE PASS: actual portable EXE, imported arena and enemy meshes, gameplay and clean exit.'
        }
    }
}finally{[Environment]::SetEnvironmentVariable('UE-LocalDataCachePath',$oldCache,'Process')}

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
    [switch]$UseStagedAssets,
    [switch]$DevelopmentPreview,
    [switch]$Execute
)
$ErrorActionPreference='Stop'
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
$cache=Join-Path $ProjectDir 'Saved\EmberLocalDDC'
$requiredMesh=@('SM_AbyssFloor','SM_AbyssFoundation','SM_AbyssRimInlay','SM_AbyssArches','SM_RivenColumn','SM_Knight','SM_Maw','SM_Oracle','SM_BellPriest','SM_Shatterling','SM_Orb','SM_Lance','SM_Star','SM_Joanna','SM_Kluska','SM_DarkCrossbow')
function New-VerifiedZip([string]$source,[string]$zip){
    if(Test-Path -LiteralPath $zip){throw 'ZIP already exists. Refusing to replace it.'}
    [IO.Compression.ZipFile]::CreateFromDirectory($source,$zip)
    $reader=[IO.Compression.ZipFile]::OpenRead($zip)
    try{
        $count=@(Get-ChildItem -LiteralPath $source -Force -File -Recurse).Count
        if(!$count -or @($reader.Entries | Where-Object Name).Count -ne $count){throw 'ZIP entry count mismatch'}
        foreach($entry in $reader.Entries){
            if(!$entry.Name){continue}
            $stream=$entry.Open()
            try{$hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}finally{$stream.Dispose()}
            if($hash -ne (Get-FileHash -LiteralPath (Join-Path $source $entry.FullName)).Hash){throw "ZIP verification failed: $($entry.FullName)"}
        }
    }finally{$reader.Dispose()}
}
function Show-Plan {
    Write-Host "EMBER SOURCE QA PLAN (no actions): project=$project; engine=$EngineRoot; Unity source=$UnityRoot"
    Write-Host "1. Preflight: UE 5.9 and UBT Win64 SDK valid (10.0.26100.0 preferred). No SDK installation."
    Write-Host "2. Export: Node exporter, verifier, ORM fixtures. 3. Build: EmberUEEditor Win64 Development."
    Write-Host "4. Import: UnrealEditor-Cmd -ExecutePythonScript=...\import_ember.py (full-editor import); validate all 16 assets + saved map."
    Write-Host "5. Smoke: uncooked -game -EmberSmoke, actual simulation/menu checks. 6. Benchmark: -EmberBenchmark=22 and 48."
    Write-Host "7. Manual QA checklist + matching source digest, then UAT BuildCookRun Development Win64 package. 8. VerifyPackage: actual standalone bootstrap smoke and art markers."
    Write-Host "9. Zip: requires fresh packaged-runtime QA and a matching package digest."
    Write-Host "Stages require -Execute; use the same -RunId. Logs and DDC under the D: project; no automatic deletion."
}
if($Stage -eq 'Plan' -or !$Execute){Show-Plan;return}
function Assert-File([string]$Path) { if(!(Test-Path -LiteralPath $Path -PathType Leaf)){throw "Missing required file: $Path"} }
function Assert-Engine {
    Assert-File $project; Assert-File $ubt; Assert-File $build; Assert-File $editor; Assert-File $uat
    $v=Get-Content -Raw -LiteralPath (Join-Path $EngineRoot 'Engine\Build\Build.version') | ConvertFrom-Json
    $p=Get-Content -Raw -LiteralPath $project | ConvertFrom-Json
    if($v.MajorVersion -ne 5 -or $v.MinorVersion -ne 9 -or $p.EngineAssociation -ne '5.9'){throw "Expected UE5.9 engine and 5.9 project association."}
    # UProjectPackagingSettings is config=Game. Runtime LoadObject meshes
    # require the cook directory here, not in DefaultEngine.ini.
    $cookConfig=Join-Path $ProjectDir 'Config/DefaultGame.ini';Assert-File $cookConfig
    $cookText=Get-Content -Raw -LiteralPath $cookConfig
    if($cookText -notmatch '(?m)^\[/Script/UnrealEd\.ProjectPackagingSettings\]\s*$' -or
       $cookText -notmatch '(?m)^\+DirectoriesToAlwaysCook=\(Path="/Game/Ember"\)\s*$' -or
       $cookText -notmatch '(?m)^\+MapsToCook=\(FilePath="/Game/Ember/Maps/AbyssPrototype"\)\s*$'){throw 'Required Game-config cooking rules missing; runtime-loaded assets would be omitted.'}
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
    $c=[IO.DriveInfo]::new('C');$d=[IO.DriveInfo]::new('D')
    if($c.AvailableFreeSpace -lt 3GB -or $d.AvailableFreeSpace -lt 15GB){throw 'Reserve at least 3 GiB free on C: for Windows tooling and 15 GiB on D: for build/cache; no cleanup is performed.'}
}
function Assert-NotOpen {
    if(Get-Process -Name 'UnrealBuildTool','AutomationTool','ShaderCompileWorker','UnrealEditor','UnrealEditor-Cmd','EmberUE','EmberUE-Win64-Development' -ErrorAction SilentlyContinue){throw 'Close existing Unreal Editor / EmberUE sessions yourself before a build/import/run. Nothing was stopped.'}
}
function Source-Digest {
    $paths=@(Get-Item -LiteralPath $project)
    foreach($dir in @('Config','Source','Content\Python','Tools','SourceAssets','Tests','Docs')){
        $d=Join-Path $ProjectDir $dir
        if(Test-Path -LiteralPath $d){$paths+=Get-ChildItem -LiteralPath $d -File -Recurse | Where-Object Extension -notin @('.obj','.exe','.pdb','.pyc')}
    }
    $lines=foreach($f in $paths|Sort-Object FullName){$rel=[IO.Path]::GetRelativePath($ProjectDir,$f.FullName).Replace('\','/');"$rel $((Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash)"}
    $bytes=[Text.Encoding]::UTF8.GetBytes($lines -join "`n")
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
}
function Folder-Digest([string]$Relative){
    $folder=Join-Path $ProjectDir $Relative
    if(!(Test-Path -LiteralPath $folder -PathType Container)){throw "Missing QA input folder: $folder"}
    $files=@(Get-ChildItem -LiteralPath $folder -File -Force -Recurse|Sort-Object FullName)
    if(!$files.Count){throw "Empty QA input folder: $folder"}
    $lines=foreach($f in $files){$rel=[IO.Path]::GetRelativePath($folder,$f.FullName).Replace('\','/');"$rel $((Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash)"}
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
    if($contents -notmatch $PassPattern -or $contents -match 'EMBER NATIVE SMOKE FAIL|EMBER BENCH INVALID|EMBER ABYSS ART IMPORT REQUIRED|EMBER ENEMY ASSETS IMPORT REQUIRED|Fatal error:|Assertion failed:'){throw "Native marker missing or failure detected: $Log"}
    return $contents
}
function Assert-Imported {
    Assert-File (Join-Path $ProjectDir 'Content\Ember\Maps\AbyssPrototype.umap')
    Assert-File (Join-Path $ProjectDir 'Content\Ember\Materials\M_EmberRadiance.uasset')
    Assert-File (Join-Path $ProjectDir 'Content\Ember\Materials\M_Eclipse.uasset')
    foreach($sound in @('Cast','Impact','Pierce','LanceHit','Scatter','StarHit','Shatter','Dash','Hurt','Fallen','Surge','Select','Knight','Maw','Oracle','Bell','Shard','Wind','Heart')){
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
    if($record.pass -isnot [bool] -or !$record.pass -or $record.sourceDigest -ne (Source-Digest)){throw "Missing pass or source changed after QA: $Name"}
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
            $null=Require-Log $log 'EMBER UE (ASSET|STAGING) PASS: 16 meshes'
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
            if($contents -notmatch 'EMBER AUDIO IMPORT READY count=19\b'){throw 'Missing audio import marker'}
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
            Run-Editor @($project,$map,'-game','-EmberSmoke','-windowed',"-ResX=$ResX","-ResY=$ResY",'-seconds=90','-nosplash','-NoSound') $log
            $contents=Require-Log $log 'EMBER NATIVE SMOKE PASS'
            if($contents -notmatch 'EMBER ABYSS ART READY' -or $contents -notmatch 'EMBER ENEMY ASSETS READY'){throw 'Missing imported-art runtime markers'}
            foreach($marker in @('EMBER DARK HOUSE READY','EMBER MAGIC READY','EMBER RELIC READY','EMBER AUDIO READY count=19')){
                if(!$contents.Contains($marker)){throw "Missing smoke marker: $marker"}
            }
            foreach($marker in @('EMBER NATIVE LIGHT PRIORITY PASS','EMBER NATIVE BOUNDARY PASS','EMBER NATIVE COMBAT PASS')){if($contents -notmatch $marker){throw "Missing native check: $marker"}}
            Save-Evidence 'smoke' @{pass=$true;log=$log;resolution="$ResX x $ResY"}
        }
        'Benchmark'{
            $null=Read-Evidence 'smoke';Assert-Imported
            $results=@()
            foreach($n in @(22,48)){
                Assert-NotOpen;$log=New-Log "benchmark-$n"
                $exec="sg.ViewDistanceQuality 2,sg.AntiAliasingQuality 2,sg.ShadowQuality 2,sg.GlobalIlluminationQuality 2,sg.ReflectionQuality 2,sg.PostProcessQuality 2,sg.TextureQuality 2,sg.EffectsQuality 2,sg.FoliageQuality 2,sg.ShadingQuality 2,r.ScreenPercentage $ScreenPercentage,r.VSync 0,t.MaxFPS 0"
                Run-Editor @($project,$map,'-game',"-EmberBenchmark=$n",'-windowed',"-ResX=$ResX","-ResY=$ResY",'-seconds=60','-nosplash','-NoSound',"-ExecCmds=$exec") $log
                $contents=Require-Log $log "EMBER BENCH RESULT enemies=$n\s+samples="
                if($contents -notmatch "EMBER BENCH START requested=$n actual=$n" -or $contents -notmatch 'EMBER ABYSS ART READY' -or $contents -notmatch 'EMBER ENEMY ASSETS READY'){throw 'Benchmark actual count or art gate failed'}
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
            $record=Read-Evidence 'package'
            $verified=Read-Evidence 'verifypackage'
            if($verified.packagedRuntimeVerified -ne $true -or $verified.packageDigest -ne $record.packageDigest){throw 'Missing packaged smoke for this archive'}
            if($record.developmentPreview){throw 'Use a fully tested non-preview package for ZIP delivery'}
            if(!$ManualQaPath){throw 'Packaged runtime QA record required'}
            Assert-File $ManualQaPath
            $manual=Get-Content -Raw -LiteralPath $ManualQaPath|ConvertFrom-Json
            $relative="Saved/EmberQA/$RunId/Package"
            $digest=Folder-Digest $relative
            if($digest -ne $record.packageDigest -or $digest -ne $manual.packageDigest){throw 'Package changed or untested'}
            foreach($key in @('packagedRuntimeVerified','menuInput','combatReadability','arenaBoundary','materials','settings','cleanExit','intro','audio','progression','performance')){
                if($manual.$key -isnot [bool] -or !$manual.$key){throw "Packaged QA incomplete: $key"}
            }
            $zip=Join-Path $qa "EmberAbyss-Win64-$RunId.zip"
            New-VerifiedZip (Join-Path $ProjectDir $relative) $zip
            if((Folder-Digest $relative) -ne $digest){throw 'Package changed during ZIP verification'}
            Save-Evidence 'zip' @{pass=$true;packageDigest=$digest;zip=$zip;sha256=(Get-FileHash -LiteralPath $zip).Hash;packagedRuntimeVerified=$true}
            Write-Host "Verified Windows x64 ZIP $zip"
        }
        'Package'{
            $smokeRecord=Read-Evidence 'smoke';$null=Read-Evidence 'benchmark';Assert-Imported
            if(!$ManualQaPath){throw 'Manual QA checklist is required; see Docs/NativeQA.md'}
            Assert-File $ManualQaPath;$manual=Get-Content -Raw -LiteralPath $ManualQaPath|ConvertFrom-Json
            if($manual.sourceDigest -ne $smokeRecord.sourceDigest -or $manual.assetDigest -ne $smokeRecord.assetDigest -or $manual.importDigest -ne $smokeRecord.importDigest){throw 'Manual QA source/assets/import digests mismatched.'}
            foreach($key in @('menuInput','materials','settings','cleanExit','intro','audio','progression','performance')){if($manual.$key -isnot [bool] -or !$manual.$key){throw "Manual QA incomplete: $key"}}
            if($DevelopmentPreview){
                # Development preview may ship with explicitly unfinished visual/boundary checks
                # only after the actual runtime smoke has exercised the corresponding mechanics.
                foreach($key in @('combatReadability','arenaBoundary')){if($manual.$key -isnot [bool]){throw "Manual QA must record explicit true/false: $key"}}
                $smokeLog=Get-Content -Raw -LiteralPath $smokeRecord.log
                foreach($marker in @('EMBER NATIVE BOUNDARY PASS','EMBER NATIVE COMBAT PASS','EMBER NATIVE LIGHT PRIORITY PASS')){if($smokeLog -notmatch $marker){throw "Development preview native gate not met: $marker"}}
            }else{
                foreach($key in @('combatReadability','arenaBoundary')){if($manual.$key -isnot [bool] -or !$manual.$key){throw "Manual QA incomplete: $key"}}
            }
            $archive=Join-Path $qa 'Package'
            if(Test-Path -LiteralPath $archive){throw 'Package output exists; use a new RunId, no overwrite.'}
            $log=New-Log 'package';Run-Console $uat @('BuildCookRun',"-project=$project",'-noP4','-platform=Win64','-clientconfig=Development',"-map=$map",'-build','-cook','-stage','-pak','-archive',"-archivedirectory=$archive",'-unattended','-utf8output') $log
            if(!(Get-ChildItem -LiteralPath $archive -Recurse -Filter 'EmberUE.exe' -File|Select-Object -First 1)){throw 'Packaged executable missing'}
            if(!(Get-ChildItem -LiteralPath $archive -Recurse -File|Where-Object Extension -in @('.pak','.utoc')|Select-Object -First 1)){throw 'Cooked package data missing'}
            $null=Require-Log $log 'AutomationTool exiting with ExitCode=0|BUILD SUCCESSFUL'
            $packageDigest=Folder-Digest "Saved/EmberQA/$RunId/Package"
            Save-Evidence 'package' @{pass=$true;packageDigest=$packageDigest;log=$log;archive=$archive;packagedRuntimeVerified=$false;developmentPreview=[bool]$DevelopmentPreview;manualCombatVerified=[bool]$manual.combatReadability;manualBoundaryVerified=[bool]$manual.arenaBoundary}
            Write-Host 'PACKAGE CREATED; run VerifyPackage before delivery, and replay manual QA for full release.'
        }
        'VerifyPackage'{
            $record=Read-Evidence 'package';Assert-Imported
            $expected=Join-Path $qa 'Package'
            if([IO.Path]::GetFullPath([string]$record.archive) -ne [IO.Path]::GetFullPath($expected)){throw 'Package evidence path mismatch'}
            $relative="Saved/EmberQA/$RunId/Package"
            if((Folder-Digest $relative) -ne $record.packageDigest){throw 'Package changed before verification'}
            $copy=Join-Path $qa 'VerifyCopy'
            if(Test-Path -LiteralPath $copy){throw 'Verification output exists'}
            Copy-Item -LiteralPath $expected -Destination $copy -Recurse
            if((Folder-Digest "Saved/EmberQA/$RunId/VerifyCopy") -ne $record.packageDigest){throw 'Verification copy changed'}
            $folder=Join-Path $copy 'Windows'
            $exe=Join-Path $folder 'EmberUE.exe';Assert-File $exe
            if((Get-Item -LiteralPath $folder -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Packaged folder is a reparse point'}
            $log=New-Log 'packaged-smoke'
            $argv=@('-EmberSmoke','-windowed',"-ResX=$ResX","-ResY=$ResY",'-nosplash','-NoSound',"-abslog=$log")
            $quoted=foreach($a in $argv){if($a -match '["\r\n]'){throw 'Invalid packaged argument'};if($a -match '\s'){'"'+$a+'"'}else{$a}}
            $proc=Start-Process -FilePath $exe -WorkingDirectory $folder -ArgumentList $quoted -Wait -PassThru
            if($proc.ExitCode -ne 0){throw "Packaged game exited $($proc.ExitCode)"}
            $contents=Require-Log $log 'EMBER NATIVE SMOKE PASS'
            foreach($marker in @('EMBER ABYSS ART READY','EMBER ENEMY ASSETS READY','EMBER DARK HOUSE READY','EMBER MAGIC READY','EMBER RELIC READY','EMBER AUDIO READY count=19','EMBER NATIVE LIGHT PRIORITY PASS','EMBER NATIVE COMBAT PASS','EMBER NATIVE BOUNDARY PASS','LogExit: Exiting')){if($contents -notmatch [regex]::Escape($marker)){throw "Packaged runtime marker missing: $marker"}}
            Save-Evidence 'verifypackage' @{pass=$true;packageDigest=$record.packageDigest;log=$log;archive=$expected;packagedRuntimeVerified=$true;developmentPreview=[bool]$record.developmentPreview;manualCombatVerified=[bool]$record.manualCombatVerified;manualBoundaryVerified=[bool]$record.manualBoundaryVerified}
            Write-Host 'PACKAGED RUNTIME SMOKE PASS: actual portable EXE, imported arena and enemy meshes, gameplay and clean exit.'
        }
    }
}finally{[Environment]::SetEnvironmentVariable('UE-LocalDataCachePath',$oldCache,'Process')}

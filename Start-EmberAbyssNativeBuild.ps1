#requires -Version 7.0
[CmdletBinding()]
param(
    [string]$RepoPath = 'D:\unreal eng\FPS-uninty-',
    [string]$EngineRoot = 'D:\unreal eng\UE_5.9',
    [string]$AssetArchive = (Join-Path $PSScriptRoot 'Ember-Unreal-Blender-Expansion.zip'),
    [string]$AssetSha256 = 'd5e7f6390c2ba5095c160fdd5046929e19df9b254df455e4955f30564dc994ec',
    [string]$RunId = 'first-win64'
)
$ErrorActionPreference = 'Stop'

function Invoke-Git {
    param([string[]]$GitArgs)
    & git @GitArgs
    if ($LASTEXITCODE -ne 0) { throw "Git command failed: git $($GitArgs -join ' ')" }
}

try {
    if (-not $IsWindows) { throw 'Win64 native build requires Windows 10/11.' }
    if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use PowerShell 7 (pwsh), not Windows PowerShell 5.1.' }
    if ($RunId -notmatch '\A[A-Za-z0-9][A-Za-z0-9_-]{0,63}\z') { throw 'RunId must contain 1-64 safe ASCII letters, numbers, underscores or hyphens.' }
    if ($AssetSha256 -notmatch '\A[a-fA-F0-9]{64}\z') { throw 'AssetSha256 must be a 64-character hexadecimal SHA-256.' }

    $null = Get-Command git -ErrorAction Stop
    $pwsh = Get-Command pwsh -ErrorAction Stop
    $RepoPath = [IO.Path]::GetFullPath($RepoPath)
    $EngineRoot = [IO.Path]::GetFullPath($EngineRoot)
    $AssetArchive = [IO.Path]::GetFullPath($AssetArchive)

    if (-not (Test-Path -LiteralPath $AssetArchive -PathType Leaf)) { throw "Missing asset archive: $AssetArchive" }
    $actualAssetSha256 = (Get-FileHash -LiteralPath $AssetArchive -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actualAssetSha256 -ne $AssetSha256.ToLowerInvariant()) {
        throw "Asset archive SHA-256 mismatch. Expected $AssetSha256, found $actualAssetSha256. No project files were copied."
    }
    if (-not (Test-Path -LiteralPath $EngineRoot -PathType Container)) { throw "Unreal Engine folder not found: $EngineRoot" }
    if (-not (Test-Path -LiteralPath (Join-Path $EngineRoot 'Engine\Build\BatchFiles\Build.bat') -PathType Leaf)) {
        throw 'Selected EngineRoot does not contain a valid Unreal Engine installation.'
    }

    $parent = Split-Path -Parent $RepoPath
    if (-not (Test-Path -LiteralPath $parent -PathType Container)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
    if (-not (Test-Path -LiteralPath $RepoPath)) {
        Invoke-Git @('clone','--branch','experiment/unreal-pc','--single-branch','https://github.com/xelnarek/FPS-uninty-.git',$RepoPath)
    } else {
        if (-not (Test-Path -LiteralPath (Join-Path $RepoPath '.git') -PathType Container)) {
            throw "Folder exists but is not a Git checkout: $RepoPath. Nothing was changed."
        }
        $status = @(& git -C $RepoPath status --porcelain --untracked-files=normal)
        if ($LASTEXITCODE -ne 0) { throw 'Could not inspect local Git status.' }
        if ($status.Count -gt 0) {
            throw "Local checkout has modifications. Commit/stash them yourself before updating: $RepoPath. Nothing was overwritten."
        }
        Invoke-Git @('-C',$RepoPath,'fetch','origin','experiment/unreal-pc')
        $branch = (& git -C $RepoPath branch --show-current).Trim()
        if ($LASTEXITCODE -ne 0) { throw 'Could not read the current branch.' }
        if ($branch -ne 'experiment/unreal-pc') {
            $hasLocal = @(& git -C $RepoPath branch --list 'experiment/unreal-pc').Count -gt 0
            if ($hasLocal) { Invoke-Git @('-C',$RepoPath,'switch','experiment/unreal-pc') }
            else { Invoke-Git @('-C',$RepoPath,'switch','--track','-c','experiment/unreal-pc','origin/experiment/unreal-pc') }
        }
        Invoke-Git @('-C',$RepoPath,'pull','--ff-only','origin','experiment/unreal-pc')
    }

    # Validate the complete archive before modifying the checkout.
    $temp = Join-Path $env:TEMP ('EmberAbyss-Staging-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $temp | Out-Null
    try {
        Expand-Archive -LiteralPath $AssetArchive -DestinationPath $temp
        $files = @(Get-ChildItem -LiteralPath $temp -File -Recurse)
        if (-not $files.Count) { throw 'The asset archive contains no files.' }

        $importManifestPath = Join-Path $temp 'UnrealPrototype\GeneratedImport\manifest.json'
        $sourceManifestPath = Join-Path $temp 'UnrealPrototype\SourceAssets\Expansion\manifest.json'
        foreach ($manifestPath in @($importManifestPath,$sourceManifestPath)) {
            if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) { throw "Asset archive is incomplete; missing $manifestPath" }
        }
        $importManifest = Get-Content -Raw -LiteralPath $importManifestPath | ConvertFrom-Json
        $meshCount = @($importManifest).Count
        $textureCount = 0
        foreach ($mesh in $importManifest) {
            if ([string]::IsNullOrWhiteSpace([string]$mesh.name) -or [string]::IsNullOrWhiteSpace([string]$mesh.file)) {
                throw 'Invalid generated mesh manifest entry.'
            }
            $textureCount += @($mesh.images).Count
            $meshDir = Split-Path -Parent (Join-Path $temp ('UnrealPrototype\GeneratedImport\' + $mesh.file))
            if (-not (Test-Path -LiteralPath $meshDir -PathType Container)) { throw "Missing generated model folder: $meshDir" }
        }
        if ($meshCount -ne 31 -or $textureCount -ne 86) {
            throw "Unexpected asset manifest: expected 31 models and 86 texture bindings; found $meshCount models and $textureCount texture bindings."
        }
        Write-Host "Asset archive verified: SHA256=$actualAssetSha256; $meshCount models; $textureCount texture bindings." -ForegroundColor Green

        # Preflight every asset destination before copying any file. This avoids partial staging
        # when a later archive entry conflicts with local project data.
        $repoRoot = [IO.Path]::GetFullPath($RepoPath)
        $repoPrefix = [IO.Path]::TrimEndingDirectorySeparator($repoRoot) + [IO.Path]::DirectorySeparatorChar
        foreach ($file in $files) {
            $relative = [IO.Path]::GetRelativePath($temp,$file.FullName)
            if ($relative.StartsWith('..') -or [IO.Path]::IsPathRooted($relative)) { throw "Unsafe archive path: $relative" }
            $target = [IO.Path]::GetFullPath((Join-Path $repoRoot $relative))
            if (-not $target.StartsWith($repoPrefix,[StringComparison]::OrdinalIgnoreCase)) { throw "Archive path escapes repository: $relative" }
            if (Test-Path -LiteralPath $target -PathType Container) { throw "Archive file collides with an existing directory: $target" }
            if (Test-Path -LiteralPath $target -PathType Leaf) {
                $sourceHash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
                $targetHash = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash
                if ($sourceHash -ne $targetHash) {
                    throw "Existing file differs; refusing to stage any files: $target. Back it up and inspect it manually."
                }
            }
        }

        # All paths and pre-existing files are now clear; copy only missing entries.
        foreach ($file in $files) {
            $relative = [IO.Path]::GetRelativePath($temp,$file.FullName)
            if ($relative.StartsWith('..') -or [IO.Path]::IsPathRooted($relative)) { throw "Unsafe archive path: $relative" }
            $target = Join-Path $RepoPath $relative
            if (Test-Path -LiteralPath $target -PathType Leaf) {
                $sourceHash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
                $targetHash = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash
                if ($sourceHash -ne $targetHash) {
                    throw "Existing file differs; refusing to overwrite: $target. Back it up and inspect it manually."
                }
                continue
            }
            $targetParent = Split-Path -Parent $target
            if (-not (Test-Path -LiteralPath $targetParent -PathType Container)) { New-Item -ItemType Directory -Path $targetParent -Force | Out-Null }
            Copy-Item -LiteralPath $file.FullName -Destination $target
        }
    } finally {
        if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Recurse -Force }
    }

    $projectDir = Join-Path $RepoPath 'UnrealPrototype'
    $runner = Join-Path $projectDir 'Tools\Run-EmberAbyssNativeQA.ps1'
    foreach ($required in @(
        (Join-Path $projectDir 'EmberUE.uproject'),
        (Join-Path $projectDir 'GeneratedImport\manifest.json'),
        (Join-Path $projectDir 'SourceAssets\Expansion\manifest.json'),
        $runner
    )) {
        if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw "Staging incomplete: $required" }
    }

    Write-Host 'Repository and verified asset staging are ready.' -ForegroundColor Green
    Write-Host "Project: $projectDir"
    Write-Host "Engine:  $EngineRoot"
    Write-Host "Run ID:  $RunId"
    Write-Host 'Starting Preflight -> Export -> Build -> Import -> Smoke -> Benchmark.'
    & $pwsh.Source -NoProfile -File $runner -ProjectDir $projectDir -EngineRoot $EngineRoot -RunId $RunId
    if ($LASTEXITCODE -ne 0) { throw 'Native QA runner failed. Inspect Saved\EmberQA\<RunId> logs before retrying.' }
} catch {
    Write-Error $_
    exit 1
}

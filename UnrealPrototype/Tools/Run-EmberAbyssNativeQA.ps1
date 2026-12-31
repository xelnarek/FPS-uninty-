#requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateSet('Preflight','Export','Build','Import','Smoke','Benchmark','Package','VerifyPackage','Zip')]
    [string]$FromStage = 'Preflight',
    [string]$EngineRoot = 'D:\unreal eng\UE_5.9',
    [string]$ProjectDir = (Split-Path -Parent $PSScriptRoot),
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_-]{0,63}$')]
    [string]$RunId = 'first-win64',
    [string]$ManualQaPath,
    [switch]$DevelopmentPreview,
    [ValidateRange(640,3840)][int]$ResX = 1920,
    [ValidateRange(360,2160)][int]$ResY = 1080,
    [ValidateRange(50,100)][int]$ScreenPercentage = 75
)
$ErrorActionPreference = 'Stop'

function Invoke-NativeStage {
    param([string]$Stage)
    $arguments = @(
        '-NoProfile',
        '-File', $nativeQa,
        '-Stage', $Stage,
        '-ProjectDir', $ProjectDir,
        '-EngineRoot', $EngineRoot,
        '-RunId', $RunId,
        '-Execute'
    )
    if ($Stage -eq 'Export') {
        $arguments += '-UseStagedAssets'
    }
    if ($Stage -eq 'Benchmark') {
        $arguments += @('-ResX', "$ResX", '-ResY', "$ResY", '-ScreenPercentage', "$ScreenPercentage")
    }
    if ($Stage -in @('Package','Zip')) {
        if ([string]::IsNullOrWhiteSpace($ManualQaPath)) {
            throw "$Stage requires -ManualQaPath. Complete the matching manual QA checklist first."
        }
        $arguments += @('-ManualQaPath', [IO.Path]::GetFullPath($ManualQaPath))
        if ($DevelopmentPreview) { $arguments += '-DevelopmentPreview' }
    }
    Write-Host ''
    Write-Host ("========== EMBER ABYSS / " + $Stage + " ==========") -ForegroundColor Cyan
    & pwsh @arguments
    if ($LASTEXITCODE -ne 0) { throw "Native QA stage failed: $Stage (exit $LASTEXITCODE)" }
}

try {
    if (-not $IsWindows) { throw 'Win64 native packaging requires Windows 10/11.' }
    if ($PSVersionTable.PSVersion.Major -lt 7) { throw 'Use PowerShell 7 (pwsh), not Windows PowerShell 5.1.' }
    $ProjectDir = [IO.Path]::GetFullPath($ProjectDir)
    $EngineRoot = [IO.Path]::GetFullPath($EngineRoot)
    $nativeQa = Join-Path $PSScriptRoot 'NativeQA.ps1'
    $uproject = Join-Path $ProjectDir 'EmberUE.uproject'
    foreach ($required in @(
        $nativeQa,
        $uproject,
        (Join-Path $ProjectDir 'GeneratedImport\manifest.json'),
        (Join-Path $ProjectDir 'SourceAssets\Expansion\manifest.json'),
        (Join-Path $ProjectDir 'Content\Python\import_ember.py')
    )) {
        if (-not (Test-Path -LiteralPath $required -PathType Leaf)) {
            throw "Missing $required. Use the merged experiment/unreal-pc checkout and extract the matching Blender/Unreal expansion ZIP into the repository root."
        }
    }
    $node = Get-Command node -ErrorAction Stop
    $nodeMajor = [int](& $node.Source -p 'process.versions.node.split(".")[0]')
    if ($LASTEXITCODE -ne 0 -or $nodeMajor -ne 22) {
        throw "Node.js 22 LTS is required; found major version $nodeMajor."
    }
    if ($DevelopmentPreview -and $FromStage -notin @('Package','Zip')) {
        throw '-DevelopmentPreview is valid only for Package or Zip.'
    }

    Write-Host ("Project: " + $uproject)
    Write-Host ("Engine:  " + $EngineRoot)
    Write-Host ("Run ID:  " + $RunId)
    Write-Host 'NativeQA.ps1 remains the authority for source digests, test gates and packaging.'

    $sequence = @('Preflight','Export','Build','Import','Smoke','Benchmark','Package','VerifyPackage','Zip')
    $start = [Array]::IndexOf($sequence, $FromStage)
    if ($start -lt 0) { throw "Unknown starting stage: $FromStage" }

    for ($i = $start; $i -lt $sequence.Count; $i++) {
        $stage = $sequence[$i]
        Invoke-NativeStage $stage
        if ($stage -eq 'Benchmark') {
            $qa = Join-Path $ProjectDir "Saved\EmberQA\$RunId"
            $template = Join-Path $qa 'manual-qa-template.json'
            $manual = Join-Path $qa 'manual-qa.json'
            Write-Host ''
            Write-Host 'Automated native stages passed. No package is created until manual checks are recorded.' -ForegroundColor Green
            Write-Host ('Copy checklist: Copy-Item "' + $template + '" "' + $manual + '"')
            Write-Host 'Open manual-qa.json and set a flag to true only after you personally verify that item in the native game.'
            Write-Host ('Then run: pwsh -NoProfile -File "' + (Join-Path $PSScriptRoot 'Run-EmberAbyssNativeQA.ps1') + '" -FromStage Package -RunId ' + $RunId + ' -ManualQaPath "' + $manual + '"')
            return
        }
        if ($stage -eq 'VerifyPackage') {
            $exe = Join-Path $ProjectDir "Saved\EmberQA\$RunId\Package\Windows\EmberUE.exe"
            if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) {
                throw "VerifyPackage passed but the expected EXE was not found: $exe"
            }
            $qa = Join-Path $ProjectDir "Saved\EmberQA\$RunId"
            $verificationPath = Join-Path $qa 'verifypackage.json'
            if (-not (Test-Path -LiteralPath $verificationPath -PathType Leaf)) {
                throw "Missing packaged runtime verification evidence: $verificationPath"
            }
            $verification = Get-Content -Raw -LiteralPath $verificationPath | ConvertFrom-Json
            $template = Join-Path $qa 'package-manual-qa-template.json'
            $packageManual = [ordered]@{
                packageDigest = [string]$verification.packageDigest
                packagedRuntimeVerified = $false
                menuInput = $false
                combatReadability = $false
                arenaBoundary = $false
                materials = $false
                settings = $false
                cleanExit = $false
                intro = $false
                audio = $false
                progression = $false
                performance = $false
                notes = 'Perform these checks against the packaged Windows EXE, not only inside Unreal Editor. Set each flag true only after direct observation.'
            }
            $packageManual | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $template -Encoding utf8NoBOM
            $manual = Join-Path $qa 'package-manual-qa.json'
            Write-Host ''
            Write-Host ("PACKAGED EXE VERIFIED: " + $exe) -ForegroundColor Green
            Write-Host 'Automated packaged smoke passed. Complete a separate manual pass on the packaged EXE before creating a distribution ZIP.'
            Write-Host ('Copy checklist: Copy-Item "' + $template + '" "' + $manual + '"')
            Write-Host 'After direct visual/gameplay/audio checks, set all required flags true.'
            Write-Host ('Then run: pwsh -NoProfile -File "' + (Join-Path $PSScriptRoot 'Run-EmberAbyssNativeQA.ps1') + '" -FromStage Zip -RunId ' + $RunId + ' -ManualQaPath "' + $manual + '"')
            return
        }
        if ($stage -eq 'Zip') {
            $zipEvidence = Join-Path $ProjectDir "Saved\EmberQA\$RunId\zip.json"
            if (-not (Test-Path -LiteralPath $zipEvidence -PathType Leaf)) {
                throw "Zip stage returned without evidence: $zipEvidence"
            }
            $zip = Get-Content -Raw -LiteralPath $zipEvidence | ConvertFrom-Json
            if ($zip.pass -ne $true -or -not (Test-Path -LiteralPath ([string]$zip.zip) -PathType Leaf)) {
                throw 'Distribution ZIP was not created and verified.'
            }
            Write-Host ''
            Write-Host ("VERIFIED WINDOWS DISTRIBUTION ZIP: " + $zip.zip) -ForegroundColor Green
            Write-Host ("SHA-256: " + $zip.sha256)
            return
        }
    }
}
catch {
    Write-Error $_
    exit 1
}

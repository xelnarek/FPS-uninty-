#requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateSet('Preflight','Export','Build','Import','Smoke','Benchmark','Package','VerifyPackage')]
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
    if ($Stage -eq 'Package') {
        if ([string]::IsNullOrWhiteSpace($ManualQaPath)) {
            throw 'Package requires -ManualQaPath. Complete the false-by-default manual checklist first.'
        }
        $arguments += @('-ManualQaPath', [IO.Path]::GetFullPath($ManualQaPath))
        if ($DevelopmentPreview) { $arguments += '-DevelopmentPreview' }
    }
    Write-Host ''
    Write-Host ("========== EMBER ABYSS / " + $Stage + " ==========") -ForegroundColor Cyan
    & pwsh @arguments
    if (-not $?) { throw "Native QA stage failed: $Stage" }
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
            throw "Missing $required. Use the merged experiment/unreal-pc checkout and extract the Blender/Unreal expansion ZIP into the repository root."
        }
    }
    $node = Get-Command node -ErrorAction Stop
    $nodeMajor = [int](& $node.Source -p 'process.versions.node.split(".")[0]')
    if ($LASTEXITCODE -ne 0 -or $nodeMajor -ne 22) {
        throw "Node.js 22 LTS is required; found major version $nodeMajor."
    }
    if ($DevelopmentPreview -and $FromStage -ne 'Package') {
        throw '-DevelopmentPreview is valid only with -FromStage Package.'
    }

    Write-Host ("Project: " + $uproject)
    Write-Host ("Engine:  " + $EngineRoot)
    Write-Host ("Run ID:  " + $RunId)
    Write-Host 'NativeQA.ps1 remains the authority for source digests, test gates and packaging.'

    $sequence = @('Preflight','Export','Build','Import','Smoke','Benchmark','Package','VerifyPackage')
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
            Write-Host ''
            Write-Host ("PACKAGED EXE VERIFIED: " + $exe) -ForegroundColor Green
        }
    }
}
catch {
    Write-Error $_
    exit 1
}

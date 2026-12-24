[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [string]$Version,
    [switch]$SelfContained
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\RcloneTray\RcloneTray.csproj'
$publishDir = Join-Path $root 'artifacts\publish\win-x64'
$distDir = Join-Path $root 'dist'
$issPath = Join-Path $root 'installer\RcloneTray.iss'
$flavor = if ($SelfContained) { 'self-contained' } else { 'framework-dependent' }
$outputSuffix = if ($SelfContained) { '-self-contained' } else { '' }

if ([string]::IsNullOrWhiteSpace($Version)) {
    [xml]$projectXml = Get-Content -LiteralPath $project -Raw -Encoding UTF8
    $Version = [string]$projectXml.Project.PropertyGroup.Version
    if ([string]::IsNullOrWhiteSpace($Version)) {
        throw "RcloneTray.csproj에 Version 값이 없습니다."
    }
}

if ($Runtime -ne 'win-x64') {
    throw "이 설치 스크립트는 win-x64만 지원합니다. 요청한 Runtime: $Runtime"
}

$isccCandidates = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
)
$isccCommand = Get-Command iscc.exe -ErrorAction SilentlyContinue
$iscc = if ($isccCommand) { $isccCommand.Source } else { $isccCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1 }
if ([string]::IsNullOrWhiteSpace($iscc) -or -not (Test-Path -LiteralPath $iscc)) {
    throw "Inno Setup 6(ISCC.exe)를 찾을 수 없습니다. 'winget install JRSoftware.InnoSetup --scope user'로 설치하세요."
}
if (-not (Test-Path -LiteralPath $issPath)) {
    throw "설치 스크립트를 찾을 수 없습니다: $issPath"
}

# Only clean the two generated output locations owned by this script.
$rootResolved = (Resolve-Path -LiteralPath $root).Path.TrimEnd('\')
foreach ($generatedDir in @($publishDir, $distDir)) {
    $expected = Join-Path $rootResolved ($generatedDir.Substring($rootResolved.Length).TrimStart('\'))
    if ($expected -ne $generatedDir) {
        throw "Unexpected generated path: $generatedDir"
    }
    if (Test-Path -LiteralPath $generatedDir) {
        $resolved = (Resolve-Path -LiteralPath $generatedDir).Path.TrimEnd('\')
        if ($resolved -ne $expected -or -not $resolved.StartsWith($rootResolved + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing to clean unexpected path: $resolved"
        }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
    New-Item -ItemType Directory -Path $generatedDir -Force | Out-Null
}

Push-Location $root
try {
    Write-Host "[1/3] Release $flavor 배포본 게시..."
    & dotnet publish $project `
        --configuration $Configuration `
        --runtime $Runtime `
        --self-contained $SelfContained.IsPresent `
        -p:PublishReadyToRun=false `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        --nologo `
        --output $publishDir
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish가 실패했습니다. 종료 코드: $LASTEXITCODE"
    }

    $exePath = Join-Path $publishDir 'RcloneTray.exe'
    if (-not (Test-Path -LiteralPath $exePath)) {
        throw "게시 결과에 RcloneTray.exe가 없습니다: $exePath"
    }

    Write-Host '[2/3] Inno Setup 설치 프로그램 컴파일...'
    $isccArguments = @("/DMyAppVersion=$Version")
    if ($SelfContained) {
        $isccArguments += "/DOutputSuffix=$outputSuffix"
    }
    $isccArguments += $issPath
    & $iscc @isccArguments
    if ($LASTEXITCODE -ne 0) {
        throw "ISCC 컴파일이 실패했습니다. 종료 코드: $LASTEXITCODE"
    }

    $setupPath = Join-Path $distDir "RcloneTray-Setup-$Version-win-x64$outputSuffix.exe"
    if (-not (Test-Path -LiteralPath $setupPath)) {
        throw "설치 프로그램이 생성되지 않았습니다: $setupPath"
    }

    Write-Host '[3/3] SHA-256 체크섬 기록...'
    $hash = (Get-FileHash -LiteralPath $setupPath -Algorithm SHA256).Hash.ToLowerInvariant()
    $hashPath = "$setupPath.sha256"
    [System.IO.File]::WriteAllText(
        $hashPath,
        "$hash  $(Split-Path -Leaf $setupPath)`r`n",
        [System.Text.Encoding]::ASCII)

    $publishFiles = Get-ChildItem -LiteralPath $publishDir -Recurse -File
    $setupItem = Get-Item -LiteralPath $setupPath
    [pscustomobject]@{
        Version = $Version
        Flavor = $flavor
        Installer = $setupPath
        InstallerMB = [math]::Round($setupItem.Length / 1MB, 2)
        Sha256 = $hash
        PublishedFiles = $publishFiles.Count
        PublishedMB = [math]::Round((($publishFiles | Measure-Object Length -Sum).Sum) / 1MB, 2)
    } | Format-List
}
finally {
    Pop-Location
}

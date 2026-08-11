#requires -version 5.1
$ErrorActionPreference = "Stop"

$ProjectFile = Join-Path $PSScriptRoot "ConsoleApp1\ConsoleApp1.csproj"
$OutputDirectory = Join-Path $PSScriptRoot "dist"
$OutputFile = Join-Path $OutputDirectory "SN30pro_Xcloud_Windows.exe"
$HashFile = "$OutputFile.sha256"
$NuGetConfig = Join-Path $PSScriptRoot "NuGet.Config"

function Stop-WithError {
    param([Parameter(Mandatory = $true)][string]$Message)

    Write-Host ""
    Write-Host "BUILD ERROR: $Message" -ForegroundColor Red
    Write-Host ""

    if ($env:CI -ne "true") {
        Read-Host "Press Enter to close"
    }

    exit 1
}

try {
    if ($env:OS -ne "Windows_NT") {
        Stop-WithError "This executable must be compiled on Windows."
    }

    if (-not [Environment]::Is64BitOperatingSystem) {
        Stop-WithError "This build targets 64-bit Windows."
    }

    if (-not (Test-Path -LiteralPath $ProjectFile -PathType Leaf)) {
        Stop-WithError "Missing project file: $ProjectFile"
    }

    if (-not (Test-Path -LiteralPath $NuGetConfig -PathType Leaf)) {
        Stop-WithError "Missing package-source configuration: $NuGetConfig"
    }

    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($null -eq $dotnet) {
        Stop-WithError "The .NET 8 SDK is required. Download it from https://dotnet.microsoft.com/download/dotnet/8.0"
    }

    $sdkList = & $dotnet.Source --list-sdks
    if ($LASTEXITCODE -ne 0 -or -not ($sdkList -match '(?m)^8\.')) {
        Stop-WithError "The .NET 8 SDK is required. A runtime alone is not enough."
    }

    [void](New-Item -ItemType Directory -Path $OutputDirectory -Force)

    Write-Host "SN30PRO XCLOUD WINDOWS EXE BUILDER" -ForegroundColor Cyan
    Write-Host "Project: $ProjectFile"
    Write-Host "Output:  $OutputFile"
    Write-Host ""
    Write-Host "Restoring build packages..." -ForegroundColor Cyan

    & $dotnet.Source restore $ProjectFile `
        --runtime win-x64 `
        --configfile $NuGetConfig

    if ($LASTEXITCODE -ne 0) {
        Stop-WithError "Package restore failed with exit code $LASTEXITCODE."
    }

    Write-Host "Compiling the standalone Windows executable..." -ForegroundColor Cyan

    & $dotnet.Source publish $ProjectFile `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        --no-restore `
        -p:PublishSingleFile=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        --output $OutputDirectory

    if ($LASTEXITCODE -ne 0) {
        Stop-WithError "The .NET build failed with exit code $LASTEXITCODE."
    }

    if (-not (Test-Path -LiteralPath $OutputFile -PathType Leaf)) {
        Stop-WithError "The build did not create the expected executable."
    }

    $hash = Get-FileHash -LiteralPath $OutputFile -Algorithm SHA256
    "$($hash.Hash.ToLowerInvariant())  $([IO.Path]::GetFileName($OutputFile))" |
        Set-Content -LiteralPath $HashFile -Encoding ASCII

    Write-Host ""
    Write-Host "BUILD COMPLETE" -ForegroundColor Green
    Write-Host "Executable: $OutputFile"
    Write-Host "SHA-256:    $($hash.Hash)"
    Write-Host ""
    Write-Host "The compiled application is a single standalone EXE." -ForegroundColor Green

    if ($env:CI -ne "true") {
        Start-Process explorer.exe -ArgumentList @("/select,", "`"$OutputFile`"")
        Read-Host "Press Enter to close"
    }
}
catch {
    Stop-WithError $_.Exception.Message
}

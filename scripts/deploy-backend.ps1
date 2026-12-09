$ErrorActionPreference = "Stop"

$subscriptionId = "2e314e26-483c-4af8-9013-69d56a59c1f2"
$tenantId = "ab840be7-206b-432c-bd22-4c20fdc1b261"
$resourceGroup = "rg-documentscanner-prod"
$appName = "documentscanner-backend-prod"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectFile = Join-Path $repoRoot "backend/DocumentScanner.API/DocumentScanner.API.csproj"
$tempDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ("documentscanner-deploy-" + [guid]::NewGuid().ToString("N"))
$publishDirectory = Join-Path $tempDirectory "publish"
$archivePath = Join-Path $tempDirectory "backend-publish.zip"

function Invoke-NativeCommand {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string[]]$Arguments
    )

    & $Name @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE."
    }
}

try {
    foreach ($commandName in @("az", "dotnet")) {
        if (-not (Get-Command $commandName -ErrorAction SilentlyContinue)) {
            throw "Required command '$commandName' is not installed."
        }
    }

    $hasTargetSubscription = $false
    try {
        & az account show --subscription $subscriptionId --output none 2>$null
        $hasTargetSubscription = ($LASTEXITCODE -eq 0)
    }
    catch {
        $hasTargetSubscription = $false
    }

    if (-not $hasTargetSubscription) {
        Write-Host "No Azure CLI session for the target subscription; signing in to tenant $tenantId..."
        Invoke-NativeCommand -Name "az" -Arguments @("login", "--tenant", $tenantId)
    }

    Invoke-NativeCommand -Name "az" -Arguments @("account", "set", "--subscription", $subscriptionId)

    $selectedSubscription = & az account show --query id --output tsv
    if ($LASTEXITCODE -ne 0) {
        throw "Could not read the selected Azure subscription."
    }
    if ($selectedSubscription.Trim() -ne $subscriptionId) {
        throw "Expected subscription $subscriptionId, got $selectedSubscription."
    }

    New-Item -ItemType Directory -Path $publishDirectory -Force | Out-Null
    Invoke-NativeCommand -Name "dotnet" -Arguments @(
        "publish", $projectFile, "-c", "Release", "-o", $publishDirectory
    )

    Compress-Archive -Path (Join-Path $publishDirectory "*") -DestinationPath $archivePath -Force

    Invoke-NativeCommand -Name "az" -Arguments @(
        "webapp", "deploy",
        "--resource-group", $resourceGroup,
        "--name", $appName,
        "--src-path", $archivePath,
        "--type", "zip",
        "--subscription", $subscriptionId
    )
}
catch {
    Write-Error $_
    exit 1
}
finally {
    if (Test-Path -LiteralPath $tempDirectory) {
        Remove-Item -LiteralPath $tempDirectory -Recurse -Force
    }
}

$ErrorActionPreference = "Stop"

$subscriptionId = "2e314e26-483c-4af8-9013-69d56a59c1f2"
$tenantId = "ab840be7-206b-432c-bd22-4c20fdc1b261"
$resourceGroup = "rg-documentscanner-prod"
$openAiName = "oai-documentscanner-prod"
$endpoint = "https://oai-documentscanner-prod.openai.azure.com/"
$deploymentName = "gpt-5.4-mini"
$docIntelligenceName = "cog-documentscanner-prod"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectFile = Join-Path $repoRoot "backend/DocumentScanner.API/DocumentScanner.API.csproj"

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

    Write-Host "Using Azure subscription $selectedSubscription."

    $deploymentState = & az cognitiveservices account deployment show `
        --name $openAiName `
        --resource-group $resourceGroup `
        --deployment-name $deploymentName `
        --subscription $subscriptionId `
        --query properties.provisioningState `
        --output tsv
    if ($LASTEXITCODE -ne 0) {
        throw "Deployment '$deploymentName' was not found or cannot be read. Create it with Terraform, then run this script again."
    }
    if ($deploymentState.Trim() -ne "Succeeded") {
        throw "Deployment '$deploymentName' is not ready (state: $deploymentState). Wait for provisioning to complete, then try again."
    }

    $docIntelligenceEndpoint = & az cognitiveservices account show `
        --name $docIntelligenceName `
        --resource-group $resourceGroup `
        --subscription $subscriptionId `
        --query properties.endpoint `
        --output tsv
    if ($LASTEXITCODE -ne 0) {
        throw "Document Intelligence account '$docIntelligenceName' was not found or cannot be read. Create it with Terraform, then run this script again."
    }
    if ([string]::IsNullOrWhiteSpace($docIntelligenceEndpoint)) {
        throw "Document Intelligence account '$docIntelligenceName' has no endpoint."
    }

    Invoke-NativeCommand -Name "dotnet" -Arguments @(
        "user-secrets", "set", "OpenAI:Endpoint", $endpoint, "--project", $projectFile
    )
    Invoke-NativeCommand -Name "dotnet" -Arguments @(
        "user-secrets", "set", "OpenAI:DeploymentName", $deploymentName, "--project", $projectFile
    )
    Invoke-NativeCommand -Name "dotnet" -Arguments @(
        "user-secrets", "set", "DocIntelligence:Endpoint", $docIntelligenceEndpoint.Trim(), "--project", $projectFile
    )

    Write-Host "Local Azure AI settings are configured."
    Write-Host "Start the API with:"
    Write-Host "dotnet run --project `"$projectFile`" --launch-profile http"
}
catch {
    Write-Error $_
    exit 1
}

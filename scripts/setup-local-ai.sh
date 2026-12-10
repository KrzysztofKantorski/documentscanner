#!/usr/bin/env bash
set -euo pipefail

subscription_id="2e314e26-483c-4af8-9013-69d56a59c1f2"
tenant_id="ab840be7-206b-432c-bd22-4c20fdc1b261"
resource_group="rg-documentscanner-prod"
openai_name="oai-documentscanner-prod"
endpoint="https://oai-documentscanner-prod.openai.azure.com/"
deployment_name="gpt-5.4-mini"
doc_intelligence_name="cog-documentscanner-prod"

repo_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
project_file="$repo_root/backend/DocumentScanner.API/DocumentScanner.API.csproj"

if ! command -v az >/dev/null 2>&1; then
  echo "Error: Azure CLI (az) is not installed." >&2
  exit 1
fi

if ! command -v dotnet >/dev/null 2>&1; then
  echo "Error: .NET SDK is not installed." >&2
  exit 1
fi

if ! az account show --subscription "$subscription_id" --output none >/dev/null 2>&1; then
  echo "No Azure CLI login found; signing in to tenant $tenant_id..."
  az login --tenant "$tenant_id"
fi

if ! az account set --subscription "$subscription_id"; then
  echo "Error: subscription $subscription_id is not available to the signed-in account." >&2
  echo "Check that you used the correct Microsoft account and have access to the subscription." >&2
  exit 1
fi

selected_subscription="$(az account show --query id --output tsv)"
if [[ "$selected_subscription" != "$subscription_id" ]]; then
  echo "Error: expected subscription $subscription_id, got $selected_subscription." >&2
  exit 1
fi

echo "Using Azure subscription $selected_subscription."

if ! deployment_state="$(az cognitiveservices account deployment show \
  --name "$openai_name" \
  --resource-group "$resource_group" \
  --deployment-name "$deployment_name" \
  --subscription "$subscription_id" \
  --query properties.provisioningState \
  --output tsv)"; then
  echo "Error: deployment '$deployment_name' was not found or cannot be read." >&2
  echo "Create it with Terraform, then run this script again." >&2
  exit 1
fi

if [[ "$deployment_state" != "Succeeded" ]]; then
  echo "Error: deployment '$deployment_name' is not ready (state: $deployment_state)." >&2
  echo "Wait until provisioning completes, then run this script again." >&2
  exit 1
fi

if ! doc_intelligence_endpoint="$(az cognitiveservices account show \
  --name "$doc_intelligence_name" \
  --resource-group "$resource_group" \
  --subscription "$subscription_id" \
  --query properties.endpoint \
  --output tsv)"; then
  echo "Error: Document Intelligence account '$doc_intelligence_name' was not found or cannot be read." >&2
  echo "Create it with Terraform, then run this script again." >&2
  exit 1
fi

if [[ -z "$doc_intelligence_endpoint" ]]; then
  echo "Error: Document Intelligence account '$doc_intelligence_name' has no endpoint." >&2
  exit 1
fi

dotnet user-secrets set "OpenAI:Endpoint" "$endpoint" --project "$project_file"
dotnet user-secrets set "OpenAI:DeploymentName" "$deployment_name" --project "$project_file"
dotnet user-secrets set "DocIntelligence:Endpoint" "$doc_intelligence_endpoint" --project "$project_file"

echo "Local Azure AI settings are configured."
echo "Start the API with:"
printf 'dotnet run --project "%s" --launch-profile http\n' "$project_file"

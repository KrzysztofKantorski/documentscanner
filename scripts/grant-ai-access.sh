#!/usr/bin/env bash
set -euo pipefail

subscription_id="2e314e26-483c-4af8-9013-69d56a59c1f2"
tenant_id="ab840be7-206b-432c-bd22-4c20fdc1b261"
resource_group="rg-documentscanner-prod"
openai_name="oai-documentscanner-prod"
doc_intelligence_name="cog-documentscanner-prod"

if [[ $# -ne 1 || -z "$1" ]]; then
  echo "Usage: $0 <email>" >&2
  exit 2
fi

email="$1"
if [[ ! "$email" =~ ^[^[:space:]@]+@[^[:space:]@]+\.[^[:space:]@]+$ ]]; then
  echo "Error: provide a valid email address." >&2
  exit 2
fi

if ! command -v az >/dev/null 2>&1; then
  echo "Error: Azure CLI (az) is not installed." >&2
  exit 1
fi

if ! az account show --subscription "$subscription_id" --output none >/dev/null 2>&1; then
  echo "No session for the target subscription; signing in to tenant $tenant_id..."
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

if ! openai_scope="$(az cognitiveservices account show \
  --name "$openai_name" \
  --resource-group "$resource_group" \
  --subscription "$subscription_id" \
  --query id \
  --output tsv)"; then
  echo "Error: Azure OpenAI account '$openai_name' was not found or cannot be read." >&2
  exit 1
fi

if ! doc_intelligence_scope="$(az cognitiveservices account show \
  --name "$doc_intelligence_name" \
  --resource-group "$resource_group" \
  --subscription "$subscription_id" \
  --query id \
  --output tsv)"; then
  echo "Error: Document Intelligence account '$doc_intelligence_name' was not found or cannot be read." >&2
  exit 1
fi

az role assignment create \
  --assignee "$email" \
  --role "Cognitive Services OpenAI User" \
  --scope "$openai_scope" \
  --subscription "$subscription_id" \
  --output none
echo "Granted Azure OpenAI access to $email."

az role assignment create \
  --assignee "$email" \
  --role "Cognitive Services User" \
  --scope "$doc_intelligence_scope" \
  --subscription "$subscription_id" \
  --output none
echo "Granted Document Intelligence access to $email."

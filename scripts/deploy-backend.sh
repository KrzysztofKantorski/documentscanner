#!/usr/bin/env bash
set -euo pipefail

subscription_id="2e314e26-483c-4af8-9013-69d56a59c1f2"
tenant_id="ab840be7-206b-432c-bd22-4c20fdc1b261"
resource_group="rg-documentscanner-prod"
app_name="documentscanner-backend-prod"

repo_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
project_file="$repo_root/backend/DocumentScanner.API/DocumentScanner.API.csproj"
temp_dir="$(mktemp -d)"
trap 'rm -rf -- "$temp_dir"' EXIT

for command_name in az dotnet zip; do
  if ! command -v "$command_name" >/dev/null 2>&1; then
    echo "Error: required command '$command_name' is not installed." >&2
    exit 1
  fi
done

if ! az account show --subscription "$subscription_id" --output none >/dev/null 2>&1; then
  echo "No Azure CLI session for the target subscription; signing in to tenant $tenant_id..."
  az login --tenant "$tenant_id"
fi

if ! az account set --subscription "$subscription_id"; then
  echo "Error: subscription $subscription_id is not available to the signed-in account." >&2
  exit 1
fi

dotnet publish "$project_file" -c Release -o "$temp_dir/publish"
(cd "$temp_dir/publish" && zip -q -r "$temp_dir/backend-publish.zip" .)

az webapp deploy \
  --resource-group "$resource_group" \
  --name "$app_name" \
  --src-path "$temp_dir/backend-publish.zip" \
  --type zip \
  --subscription "$subscription_id"
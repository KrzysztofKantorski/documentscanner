#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 1 ]]; then
  echo "Usage: $0 <file>" >&2
  exit 2
fi

file_path="$1"
if [[ ! -f "$file_path" ]]; then
  echo "Error: file '$file_path' does not exist." >&2
  exit 2
fi
if [[ ! -s "$file_path" ]]; then
  echo "Error: file '$file_path' is empty." >&2
  exit 2
fi

endpoint="http://localhost:5062/api/document-intelligence"
response="$(curl --silent --show-error --write-out $'\n%{http_code}' \
  --form "file=@${file_path}" \
  "$endpoint")"
status="${response##*$'\n'}"
body="${response%$'\n'*}"

if [[ ! "$status" =~ ^2[0-9][0-9]$ ]]; then
  printf '%s\n' "$body" >&2
  echo "API returned HTTP $status." >&2
  exit 1
fi

printf '%s\n' "$body"

#!/usr/bin/env bash
# Detects which CI areas a change touches and writes them as job outputs.
#
# Usage: detect-changes.sh <base-commit>
#
# Compares the base commit with HEAD and writes backend, frontend, openapi,
# kubernetes and workflows (true or false) to GITHUB_OUTPUT, or to standard
# output when it is not set. Without a usable base commit every area is selected.
set -euo pipefail

base="${1:-}"
backend=false
frontend=false
openapi=false
kubernetes=false
workflows=false

select_all() {
  backend=true
  frontend=true
  openapi=true
  kubernetes=true
  workflows=true
}

classify() {
  case "$1" in
    *.md | .claude/* | .vscode/* | .devcontainer/*) ;;
    Backend/*) backend=true openapi=true ;;
    Frontend/*) frontend=true openapi=true ;;
    Infra/.k8s/*) backend=true frontend=true kubernetes=true ;;
    Infra/*) backend=true frontend=true ;;
    .github/*) backend=true frontend=true kubernetes=true workflows=true ;;
    *) backend=true frontend=true kubernetes=true ;;
  esac
}

if [[ -z "$base" || "$base" =~ ^0+$ ]] || ! git cat-file -e "$base^{commit}" 2>/dev/null; then
  select_all
else
  while IFS= read -r path; do
    classify "$path"
  done < <(git diff --name-only "$base...HEAD")
fi

output="${GITHUB_OUTPUT:-/dev/stdout}"
{
  echo "backend=$backend"
  echo "frontend=$frontend"
  echo "openapi=$openapi"
  echo "kubernetes=$kubernetes"
  echo "workflows=$workflows"
} >>"$output"

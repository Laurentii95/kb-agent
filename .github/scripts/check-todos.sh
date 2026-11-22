#!/usr/bin/env bash
# Fails when a tracked file contains a TODO that does not reference an issue.
#
# Usage: check-todos.sh <path> [<path> ...]
#
# Every TODO must be written as TODO(#<issue number>). Offending lines are
# printed with their file and line number. This script is not checked.
set -euo pipefail

marker='TODO'
self=':(top,exclude).github/scripts/check-todos.sh'
offending="$(git grep -n -i -E "\\b${marker}\\b" -- "$@" "$self" | sed -E "s/${marker}\\(#[0-9]+\\)//gI" | grep -i -E "\\b${marker}\\b" || true)"

if [[ -n "$offending" ]]; then
  echo "TODO without an issue reference, write it as TODO(#<issue>):"
  echo "$offending"
  exit 1
fi

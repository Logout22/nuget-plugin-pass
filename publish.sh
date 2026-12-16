#!/usr/bin/env bash
# Creates a public GitHub repo from this folder and pushes it.
# Usage: ./publish.sh [repo-name]   (default: nuget-plugin-pass)
set -euo pipefail

name="${1:-nuget-plugin-pass}"
cd "$(dirname "$0")"

command -v gh >/dev/null || { echo "Needs the GitHub CLI: https://cli.github.com" >&2; exit 1; }
gh auth status >/dev/null || { echo "Run 'gh auth login' first." >&2; exit 1; }

if [ ! -d .git ]; then
  git init -q -b main
  git add -A
  git commit -q -m "Initial commit: pass-backed NuGet credential provider"
fi

gh repo create "$name" --public --source=. --remote=origin --push
gh repo view --web

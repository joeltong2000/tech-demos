#!/usr/bin/env bash
# List agent skills found in restored packages for the consumer sample.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CONSUMER="$ROOT/samples/Consumer/Consumer.csproj"
TOOL="$ROOT/tools/DiscoverSkills/DiscoverSkills.csproj"

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"

PACKAGES_DIR="${NUGET_PACKAGES:-$ROOT/artifacts/packages}"
mkdir -p "$PACKAGES_DIR"
export NUGET_PACKAGES="$PACKAGES_DIR"

echo "==> Restoring consumer (NUGET_PACKAGES=$NUGET_PACKAGES)"
dotnet restore "$CONSUMER" --nologo

echo "==> Discovering skills"
dotnet run --project "$TOOL" -c Release -- --project "$CONSUMER"

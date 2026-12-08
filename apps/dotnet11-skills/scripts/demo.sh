#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

if ! command -v dotnet >/dev/null 2>&1; then
  echo "dotnet SDK not found on PATH."
  echo "Install .NET 11: https://dotnet.microsoft.com/download"
  echo "Or: curl -fsSL https://dot.net/v1/dotnet-install.sh | bash /dev/stdin --channel 11.0"
  exit 1
fi

echo "==> Restoring & building DotNet11Skills"
dotnet build "$ROOT/DotNet11Skills.slnx" -v q

echo "==> Running tests"
dotnet test "$ROOT/DotNet11Skills.slnx" --no-build -v q

echo "==> Side-by-side comparison (offline scripted model)"
dotnet run --project "$ROOT/src/DotNet11Skills.Demo/DotNet11Skills.Demo.csproj" --no-build

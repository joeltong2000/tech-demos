#!/usr/bin/env bash
# Pack TechDemos.JdeHelpers into the local folder feed (no nuget.org publish).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
VERSION="${1:-1.0.0}"
CONFIG="${CONFIG:-Release}"
FEED="${FEED:-$ROOT/feed}"
PROJ="$ROOT/src/TechDemos.JdeHelpers/TechDemos.JdeHelpers.csproj"
SKILL_DIR="$ROOT/src/TechDemos.JdeHelpers/skills/techdemos-jdehelpers"
TEMPLATE="$SKILL_DIR/SKILL.v${VERSION}.md"

if [[ ! -f "$TEMPLATE" ]]; then
  echo "error: missing skill template for version ${VERSION}: $TEMPLATE" >&2
  exit 1
fi

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"

mkdir -p "$FEED"
cp "$TEMPLATE" "$SKILL_DIR/SKILL.md"

echo "==> Packing TechDemos.JdeHelpers ${VERSION} → ${FEED}"
dotnet pack "$PROJ" \
  -c "$CONFIG" \
  -p:Version="$VERSION" \
  -p:PackageVersion="$VERSION" \
  -o "$FEED" \
  --nologo

echo "==> Package contents (skills):"
nupkg="$FEED/TechDemos.JdeHelpers.${VERSION}.nupkg"
if command -v unzip >/dev/null 2>&1; then
  unzip -l "$nupkg" | grep -E 'SKILL\.md|lib/' || true
else
  echo "(unzip not available; packed at $nupkg)"
fi

echo "OK: $nupkg"

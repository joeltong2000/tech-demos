#!/usr/bin/env bash
# Happy path: pack 1.0.0 → consume → discover → bump to 1.1.0 → rediscover.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CONSUMER_CSPROJ="$ROOT/samples/Consumer/Consumer.csproj"
TOOL="$ROOT/tools/DiscoverSkills/DiscoverSkills.csproj"
PACKAGES_DIR="$ROOT/artifacts/packages"

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
export NUGET_PACKAGES="$PACKAGES_DIR"

cd "$ROOT"
mkdir -p "$PACKAGES_DIR" "$ROOT/feed"

set_consumer_version() {
  local ver="$1"
  python3 - <<PY
from pathlib import Path
path = Path(r"$CONSUMER_CSPROJ")
text = path.read_text()
import re
text2, n = re.subn(
    r'(<PackageReference Include="TechDemos\.JdeHelpers" Version=")[^"]+("\s*/>)',
    r'\g<1>' + "$ver" + r'\2',
    text,
    count=1,
)
if n != 1:
    raise SystemExit(f"failed to set PackageReference version to $ver")
path.write_text(text2)
print(f"Consumer → TechDemos.JdeHelpers $ver")
PY
}

echo "======== 1) Pack 1.0.0 ========"
bash "$ROOT/scripts/pack.sh" 1.0.0

echo
echo "======== 2) Restore + run consumer @ 1.0.0 ========"
set_consumer_version 1.0.0
# Clear cached package so restore picks the local feed copy cleanly
rm -rf "$PACKAGES_DIR/techdemos.jdehelpers"
dotnet restore "$CONSUMER_CSPROJ" --force --nologo
dotnet run --project "$CONSUMER_CSPROJ" -c Release --no-restore --nologo

echo
echo "======== 3) Discover skills @ 1.0.0 ========"
dotnet run --project "$TOOL" -c Release -- --project "$CONSUMER_CSPROJ"

echo
echo "======== 4) Pack 1.1.0 (skill bump) ========"
bash "$ROOT/scripts/pack.sh" 1.1.0

echo
echo "======== 5) Restore + run consumer @ 1.1.0 ========"
set_consumer_version 1.1.0
rm -rf "$PACKAGES_DIR/techdemos.jdehelpers"
dotnet restore "$CONSUMER_CSPROJ" --force --nologo
dotnet run --project "$CONSUMER_CSPROJ" -c Release --no-restore --nologo

echo
echo "======== 6) Discover skills @ 1.1.0 ========"
dotnet run --project "$TOOL" -c Release -- --project "$CONSUMER_CSPROJ"

echo
echo "======== 7) Tests ========"
dotnet test "$ROOT/NuGetSkills.sln" -c Release --nologo

echo
echo "Demo complete."

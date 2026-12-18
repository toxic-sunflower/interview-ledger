#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT"

SLN="code/backend/Ledger.Backend.slnx"

step() { printf '\n==> %s\n' "$1"; }

rm -rf ./TestResults

step "Check test projects"
if ! dotnet sln "$SLN" list | tail -n +3 | sed "s|^|$(dirname "$SLN")/|" | tr '\n' '\0' \
  | xargs -0 -r grep -lE 'Microsoft\.NET\.Test\.Sdk|<IsTestProject>\s*true' >/dev/null 2>&1; then
  echo "verify.sh: no test projects in $SLN; a gate without tests proves nothing" >&2
  exit 1
fi

step "1. dotnet restore"
dotnet restore "$SLN"

step "2. dotnet build"
dotnet build "$SLN" --no-restore

step "3. dotnet test (Docker is required for Testcontainers)"
dotnet test "$SLN" --no-build --results-directory ./TestResults --logger "trx;LogFileName=backend.trx"

step "4. TRX path"
echo "$ROOT/TestResults/backend.trx"

#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT"

SLN="code/backend/Ledger.Backend.slnx"
API="http://localhost:8080"
UI="http://localhost:3000"
UI_EXPECTED=("Booked balance" "Reserved balance" "Available balance" "Reference" "Amount" "Create suspense")
INITIAL_BODY='{"currency":"EUR","bookedMinor":100000,"reservedMinor":0,"availableMinor":100000}'
R1="verify-$(date +%s)-$$"
UNKNOWN="unknown-$R1"
CURRENT_STEP="start"
DEPLOY_STARTED=0

step() { CURRENT_STEP="$1"; printf '\n==> %s\n' "$1"; }
fail() { echo "verify.sh: FAILED at step '$CURRENT_STEP': $*" >&2; exit 1; }

cleanup() {
  local code=$?
  if [ "$DEPLOY_STARTED" = 1 ]; then
    echo; echo "==> D8. docker compose down"
    docker compose down || code=${code:-1}
  fi
  if [ "$code" -ne 0 ]; then
    echo "verify.sh: FAILED at step '$CURRENT_STEP' (exit $code)" >&2
  else
    printf '\n==> 4. TRX path\n%s\n' "$ROOT/TestResults/backend.trx"
  fi
  exit "$code"
}
trap cleanup EXIT

nospace() { tr -d ' \n\r'; }

# status <expected> <method> <url> [json body]; leaves the response body in $BODY
status() {
  local expected=$1 method=$2 url=$3 data=${4-} out code
  if [ -n "$data" ]; then
    out=$(curl -sS -m 20 -w '\n%{http_code}' -X "$method" -H 'Content-Type: application/json' -d "$data" "$url") || fail "curl $method $url failed"
  else
    out=$(curl -sS -m 20 -w '\n%{http_code}' -X "$method" "$url") || fail "curl $method $url failed"
  fi
  code=${out##*$'\n'}
  BODY=${out%$'\n'*}
  [ "$code" = "$expected" ] || fail "$method $url returned $code, expected $expected: $BODY"
}

ledger_body() { status 200 GET "$API/api/ledger"; printf '%s' "$BODY" | nospace; }

expect_listed() {
  status 200 GET "$API/api/suspenses"
  printf '%s' "$BODY" | grep -q "\"$R1\"" || fail "$R1 is not listed: $BODY"
}

compose_up() {
  docker compose up "$@" -d --wait --wait-timeout 120 || fail "docker compose up failed or timed out (ports 8080/3000/5432 busy?)"
}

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

command -v docker >/dev/null 2>&1 || fail "docker is not available"
docker compose version >/dev/null 2>&1 || fail "docker compose is not available"

step "D1. Clean start"
DEPLOY_STARTED=1
docker compose down -v
compose_up --build

step "D2. API smoke"
[ "$(ledger_body)" = "$INITIAL_BODY" ] || fail "initial ledger body differs: $BODY"
CREATE="{\"reference\":\"$R1\",\"amountMinor\":20000}"
status 201 POST "$API/api/suspenses" "$CREATE"
status 200 POST "$API/api/suspenses" "$CREATE"
expect_listed
status 200 POST "$API/api/suspenses/$R1/commit"
[ "$(ledger_body)" = '{"currency":"EUR","bookedMinor":80000,"reservedMinor":0,"availableMinor":80000}' ] || fail "ledger after commit: $BODY"
status 400 POST "$API/api/suspenses" '{"reference":"  ","amountMinor":100}'
status 404 POST "$API/api/suspenses/$UNKNOWN/commit"

step "D3. Logs"
LOGS=$(docker compose logs api --no-color)
for o in Created Replayed Done; do
  printf '%s\n' "$LOGS" | grep "reference=$R1" | grep -q "outcome=$o" || fail "no log entry with reference=$R1 and outcome=$o"
done
printf '%s\n' "$LOGS" | grep "reference=$UNKNOWN" | grep -q "outcome=NotFound" || fail "no log entry with outcome=NotFound for $UNKNOWN"

step "D4. UI smoke"
status 200 GET "$UI/"
for e in "${UI_EXPECTED[@]}"; do
  printf '%s' "$BODY" | grep -qF "$e" || fail "UI does not contain '$e'"
done

step "D5. Persistence"
BEFORE=$(ledger_body)
docker compose down
compose_up
[ "$(ledger_body)" = "$BEFORE" ] || fail "ledger body changed after down/up: $BODY"
expect_listed

step "D6. Recovery after a hard stop"
BEFORE=$(ledger_body)
docker kill "$(docker compose ps -q db)" "$(docker compose ps -q api)" >/dev/null
compose_up
[ "$(ledger_body)" = "$BEFORE" ] || fail "ledger body changed after hard stop: $BODY"
expect_listed
printf '%s' "$BODY" | tr -d ' \n' | grep -q "\"reference\":\"$R1\"[^}]*\"status\":\"Committed\"" || fail "$R1 is not Committed: $BODY"

step "D7. Clean install"
docker compose down -v
compose_up
[ "$(ledger_body)" = "$INITIAL_BODY" ] || fail "ledger is not initial after clean install: $BODY"

CURRENT_STEP="4. TRX path"

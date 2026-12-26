#!/usr/bin/env bash
# state.sh <state> <expected API tests> <expected client tests>
set -uo pipefail
state=$1
api=$2
client=$3
out="$RUNNER_TEMP/out"
mkdir -p "$out"
failed=0
line() { echo "$1  $state: $2"; [ "$1" = PASS ] || failed=1; }

dotnet --version
node --version
npm --version
cd "$state"

dotnet build "$state.sln" > "$out/build.txt" 2>&1
code=$?
warnings=$(grep -E '^ +[0-9]+ Warning' "$out/build.txt" | tr -s ' ')
errors=$(grep -E '^ +[0-9]+ Error' "$out/build.txt" | tr -s ' ')
grep -E ' (warning|error) [A-Z]+[0-9]+' "$out/build.txt" | sed "s#$GITHUB_WORKSPACE/##g" | sort -u | head -20
[ $code = 0 ] && [ "$warnings" = " 0 Warning(s)" ] && line PASS "dotnet build,$warnings,$errors" || line FAIL "dotnet build, exit code $code,$warnings,$errors"

dotnet test "$state.sln" --no-build > "$out/test.txt" 2>&1
code=$?
summary=$(grep -E '(Passed!|Failed!)' "$out/test.txt" | sed 's/, Duration.*//' | tr -s ' ')
passed=$(echo "$summary" | grep -oE 'Passed: [0-9]+' | grep -oE '[0-9]+')
[ $code = 0 ] && [ "$passed" = "$api" ] && line PASS "dotnet test, $summary" || { line FAIL "dotnet test, exit code $code, $summary, expected $api"; tail -60 "$out/test.txt"; }

dotnet tool install --global dotnet-ef --version 11.0.1 > /dev/null 2>&1
export PATH="$PATH:$HOME/.dotnet/tools"
pending=$(cd CompanyEmployees && JwtSettings__securityKey=$(openssl rand -hex 32) dotnet ef migrations has-pending-model-changes 2>&1)
code=$?
[ $code = 0 ] && line PASS "has-pending-model-changes, $(echo "$pending" | tail -1)" || line FAIL "has-pending-model-changes, exit code $code, $(echo "$pending" | tail -3)"

cd AngularClient
npm ci > "$out/ci.txt" 2>&1
code=$?
grep -iE 'warn|vulnerab|added|error' "$out/ci.txt" | head -20
[ $code = 0 ] && line PASS "npm ci" || line FAIL "npm ci, exit code $code"

npm run build > "$out/ng-build.txt" 2>&1
code=$?
count=$(grep -ciE 'warning' "$out/ng-build.txt")
total=$(grep -E 'Initial total' "$out/ng-build.txt" | tr -s ' ')
[ $code = 0 ] && [ "$count" = 0 ] && line PASS "npm run build, no warning, $total" || { line FAIL "npm run build, exit code $code, $count warning lines, $total"; tail -40 "$out/ng-build.txt"; }

npm test -- --watch=false > "$out/ng-test.txt" 2>&1
code=$?
summary=$(grep -E '^ *(Test Files|Tests) ' "$out/ng-test.txt" | tr -s ' ' | paste -sd, -)
grep -iE 'warning|NG[0-9]{4}' "$out/ng-test.txt" | sort -u | head -10
[ $code = 0 ] && echo "$summary" | grep -q "Tests $client passed ($client)" && line PASS "npm test,$summary" || { line FAIL "npm test, exit code $code,$summary, expected $client"; tail -60 "$out/ng-test.txt"; }

changed=$(git -C "$GITHUB_WORKSPACE" status --porcelain)
[ -z "$changed" ] && line PASS "no file of the sample changed, nothing unignored was written" || line FAIL "changed files: $changed"
exit $failed

#!/usr/bin/env bash
# The commands of the README of AngularGoogleSignIn, then the API on its launch profile and the client on port 4200.
set -uo pipefail
source "$RUNNER_TEMP/values.sh"
root=$GITHUB_WORKSPACE
export ConnectionStrings__sqlConnection="Server=localhost,1433;Database=CompanyEmployees;User Id=sa;Password=$SQL_PW;TrustServerCertificate=True"
dotnet tool install --global dotnet-ef --version 11.0.1 > /dev/null 2>&1
export PATH="$PATH:$HOME/.dotnet/tools"

cd "$root/AngularGoogleSignIn/CompanyEmployees"
dotnet build > "$RUNNER_TEMP/api-build.txt" 2>&1 || { tail -20 "$RUNNER_TEMP/api-build.txt"; exit 1; }

echo "--- the API without the two user secrets"
timeout 60 dotnet run --no-build --launch-profile CompanyEmployees 2>&1 | grep -m1 -E 'InvalidOperationException'

echo "--- the commands of the README"
dotnet user-secrets set "JwtSettings:securityKey" "$JWT_VALUE" > /dev/null; echo "dotnet user-secrets set JwtSettings:securityKey, exit code $?"
dotnet user-secrets set "EmailConfiguration:Password" "$MAIL_PW" > /dev/null; echo "dotnet user-secrets set EmailConfiguration:Password, exit code $?"
dotnet ef database update > "$RUNNER_TEMP/ef.txt" 2>&1; echo "dotnet ef database update, exit code $?"
grep -E '^(Applying|Done)' "$RUNNER_TEMP/ef.txt"
dotnet dev-certs https > /dev/null 2>&1; echo "dotnet dev-certs https, exit code $?"
nohup dotnet run --launch-profile CompanyEmployees > "$RUNNER_TEMP/api.log" 2>&1 &
for _ in $(seq 1 90); do
  curl -sk -o /dev/null https://localhost:5001/api/companies && break
  sleep 1
done
grep -E 'Now listening|Hosting environment' "$RUNNER_TEMP/api.log"
echo "GET https://localhost:5001/api/companies without a token: $(curl -sk -o /dev/null -w '%{http_code}, HTTP/%{http_version}' https://localhost:5001/api/companies)"

cd "$root/AngularGoogleSignIn/AngularClient"
npm ci > "$RUNNER_TEMP/ci.txt" 2>&1 || { tail -20 "$RUNNER_TEMP/ci.txt"; exit 1; }
npx ng build --configuration development > "$RUNNER_TEMP/ng-build.txt" 2>&1 || { tail -30 "$RUNNER_TEMP/ng-build.txt"; exit 1; }
dist=$(dirname "$(find "$PWD/dist" -name index.html | head -1)")
nohup node "$root/real-run/client-server.mjs" "$dist" > "$RUNNER_TEMP/client.log" 2>&1 &
sleep 2
cat "$RUNNER_TEMP/client.log"

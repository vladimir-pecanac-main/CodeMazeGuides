#!/usr/bin/env bash
# The database steps of parts 1 and 4 against a real SQL Server.
set -uo pipefail
source "$RUNNER_TEMP/values.sh"
root=$GITHUB_WORKSPACE
export JwtSettings__securityKey="$JWT_VALUE"
dotnet tool install --global dotnet-ef --version 11.0.1 > /dev/null 2>&1
export PATH="$PATH:$HOME/.dotnet/tools"
echo "dotnet-ef $(dotnet ef --version | tail -1)"
failed=0
line() { echo "$1  $2"; [ "$1" = PASS ] || failed=1; }
use() { export ConnectionStrings__sqlConnection="Server=localhost,1433;Database=$1;User Id=sa;Password=$SQL_PW;TrustServerCertificate=True"; }
sql() { bash "$root/real-run/sql.sh" "$1" "SET NOCOUNT ON; $2"; }
tables() { sql "$1" "SELECT STRING_AGG(CAST(TABLE_NAME AS varchar(max)), ', ') WITHIN GROUP (ORDER BY TABLE_NAME) FROM INFORMATION_SCHEMA.TABLES" -h -1; }
code=0
ef() { # shows the lines that a reader reads, not the SQL
  echo "\$ dotnet ef $*"
  dotnet ef "$@" > "$RUNNER_TEMP/ef.txt" 2>&1
  code=$?
  grep -E '^(Applying|Done|No |The |An |Changes|Your|Build|Unable|Removing|Reverting|System\.|Unhandled|fail)|Exception|pending changes|PendingModelChanges' "$RUNNER_TEMP/ef.txt" | awk '!seen[$0]++' | head -20
  echo "exit code $code"
}
companies="__EFMigrationsHistory, Companies, Employees"
identity="__EFMigrationsHistory, AspNetRoleClaims, AspNetRoles, AspNetUserClaims, AspNetUserLogins, AspNetUserRoles, AspNetUsers, AspNetUserTokens, Companies, Employees"
sorted() { echo "$1" | tr -d ' ' | tr ',' '\n' | sort | paste -sd, -; }
expect() { # <name> <tables that must be there> <database>
  local got
  got=$(tables "$3")
  [ "$(sorted "$got")" = "$(sorted "$2")" ] && line PASS "$1: $got" || line FAIL "$1: $got, expected $2"
}

echo "=================== the way of a reader, one database, state by state"
use Reader
cd "$root/Start/CompanyEmployees"
echo "--- a fresh download, nothing restored or built yet"
ef database update
[ $code != 0 ] && echo "NOTE  database update stops before a restore"
ready() { dotnet restore > /dev/null 2>&1; echo "\$ dotnet restore, exit code $?"; }
ready
ef database update
expect "tables after the start project" "$companies" Reader
cd "$root/AngularUserRegistration/CompanyEmployees" && ready && ef database update
expect "tables after part 1" "$identity" Reader
cd "$root/AngularRoleAuthorization/CompanyEmployees" && ready && ef database update
sql Reader "SELECT Id, Name, NormalizedName, ConcurrencyStamp FROM AspNetRoles ORDER BY Name"
[ "$(sql Reader "SELECT COUNT(*) FROM AspNetRoles" -h -1 | tr -d ' \r')" = 2 ] && line PASS "two roles after part 4" || line FAIL "roles after part 4"

echo "=================== the finished state, empty database"
use Finished
cd "$root/AngularGoogleSignIn/CompanyEmployees" && ready && ef database update
[ $code = 0 ] && line PASS "database update of the finished state" || line FAIL "database update of the finished state"
expect "tables of the finished state" "$identity" Finished
sql Finished "SELECT Id, Name, NormalizedName FROM AspNetRoles ORDER BY Name"
sql Finished "SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory ORDER BY MigrationId"
sql Finished "SELECT (SELECT COUNT(*) FROM Companies) AS Companies, (SELECT COUNT(*) FROM Employees) AS Employees"
echo "--- once more"
ef database update

copy() { # <state> <new folder> <migrations to leave out> <state of the snapshot>
  mkdir -p "$RUNNER_TEMP/$2"
  rsync -a --exclude AngularClient --exclude bin --exclude obj --exclude "$3" "$root/$1/" "$RUNNER_TEMP/$2/"
  cp "$root/$4/CompanyEmployees/Migrations/RepositoryContextModelSnapshot.cs" "$RUNNER_TEMP/$2/CompanyEmployees/Migrations/"
  cd "$RUNNER_TEMP/$2/CompanyEmployees"
  ls Migrations
  ready
}

echo "=================== part 1 in the order of the live page: update after AddIdentity, before the new migration"
use LiveOrder
copy AngularUserRegistration live-order '*IdentityTablesCreation*' Start
ef database update
[ $code != 0 ] && line PASS "database update stops" || line FAIL "database update went through"

echo "=================== part 4 with the role configuration of the live page"
use RandomRoles
copy AngularRoleAuthorization random-roles '*InitialRoleSeed*' AngularAuthentication
cp "$root/real-run/RoleConfiguration.live.txt" Entities/Configuration/RoleConfiguration.cs
ef migrations add InitialRoleSeed
ef database update
[ $code != 0 ] && line PASS "database update stops" || line FAIL "database update went through"
echo "--- the last lines, word for word"
tail -4 "$RUNNER_TEMP/ef.txt"
echo "--- is there a database after it?"
sql master "SELECT name FROM sys.databases WHERE name IN ('LiveOrder', 'RandomRoles', 'Finished', 'Reader') ORDER BY name"
exit $failed

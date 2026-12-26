#!/usr/bin/env bash
# Migration steps against SQL Server LocalDB. Runs on a GitHub Windows runner only.
set -uo pipefail
[ "${GITHUB_ACTIONS:-}" = "true" ] || { echo "GitHub runner only"; exit 1; }
root=$(pwd)
base=http://localhost:5253
over="$root/overlays"

step() { echo; echo "=================== $*"; }
ef() { echo "\$ dotnet ef $*"; dotnet ef "$@" 2>&1; echo "exit code $?"; }
query() { powershell -NoProfile -ExecutionPolicy Bypass -File "$root/query.ps1" -Sql "$1" -Database "${2:-Shop}"; }
script() { powershell -NoProfile -ExecutionPolicy Bypass -File "$root/query.ps1" -Script "$1" -Database "$2"; }
databases() { query "SELECT name FROM sys.databases WHERE name LIKE 'Shop%'" master; }
objects() { query "SELECT name, type_desc FROM sys.objects WHERE type IN ('U', 'P') ORDER BY type_desc DESC, name" "${1:-Shop}"; }
history() { query "SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory ORDER BY MigrationId" "${1:-Shop}"; }
rows() { query "SELECT * FROM Product ORDER BY ProductId" "${1:-Shop}"; }
show() { echo "--- file $1"; cat Migrations/*_"$1".cs; echo; }

start() {
  ASPNETCORE_ENVIRONMENT=Development dotnet run --no-launch-profile --urls $base > server.log 2>&1 &
  local pid=$!
  for _ in $(seq 1 120); do
    grep -q 'Now listening' server.log && break
    kill -0 $pid 2>/dev/null || break
    sleep 0.5
  done
  echo "--- console of the application"
  cat server.log
  echo "GET /products -> $(curl -s -w ' %{http_code}' $base/products)"
  powershell -NoProfile -Command "Get-Process Shop -ErrorAction SilentlyContinue | Stop-Process -Force"
  sleep 1
}

cd "$root/Shop"

step "01 migrations add without the Tools and Design packages, with Tools only, with Design"
dotnet restore > add.log 2>&1; echo "dotnet restore, exit code $?"
ef migrations add CreateProducts
dotnet add package Microsoft.EntityFrameworkCore.Tools --version 11.0.1 > add.log 2>&1; echo "dotnet add package Microsoft.EntityFrameworkCore.Tools, exit code $?"
ef migrations add CreateProducts
dotnet add package Microsoft.EntityFrameworkCore.Design --version 11.0.1 > add.log 2>&1; echo "dotnet add package Microsoft.EntityFrameworkCore.Design, exit code $?"
cat Shop.csproj

step "02 the first migration"
ef migrations add CreateProducts
ls Migrations
show CreateProducts
echo "--- file ShopContextModelSnapshot"
cat Migrations/ShopContextModelSnapshot.cs
echo "--- databases after migrations add"
databases
ef migrations list

step "03 the first database update"
ef database update
objects
query "SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH AS MAXLEN, IS_NULLABLE, COLUMN_DEFAULT FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Product' ORDER BY ORDINAL_POSITION"
history
echo "--- again, nothing is pending"
ef database update
ef migrations list

step "04 an edit of the applied migration, then database update"
python "$root/edit.py" CreateProducts Up 'migrationBuilder.Sql(@"CREATE PROCEDURE ListProducts AS SELECT * FROM Product");'
python "$root/edit.py" CreateProducts Down 'migrationBuilder.Sql(@"DROP PROCEDURE ListProducts");'
show CreateProducts
ef database update
objects

step "05 database drop, then the same migration again"
echo "\$ (answer n)"; echo n | dotnet ef database drop 2>&1; echo "exit code $?"
databases
echo "\$ (answer y)"; echo y | dotnet ef database drop 2>&1; echo "exit code $?"
databases
ef database update
objects
query "EXEC ListProducts"

step "05b database update --add in the single project"
sed -i 's/    public bool IsActive { get; set; }/    public bool IsActive { get; set; }\n\n    public int? Rack { get; set; }/' Entities/Product.cs
grep -n 'public' Entities/Product.cs
ef database update AddRack --add
ls Migrations
show AddRack
history
query "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Product' ORDER BY ORDINAL_POSITION"
ef migrations remove --force
sed -i '/public int? Rack/d' Entities/Product.cs
ef migrations has-pending-model-changes
history

step "06 entities and context in a class library, no MigrationsAssembly"
mkdir ../Shop.Data
cp "$over/Shop.Data.csproj" ../Shop.Data/
mv Entities/Product.cs Entities/ShopContext.cs ../Shop.Data/
rmdir Entities
sed -i 's/namespace Shop.Entities;/namespace Shop.Data;/' ../Shop.Data/*.cs
dotnet add reference ../Shop.Data/Shop.Data.csproj
sed -i 's/using Shop.Entities;/using Shop.Data;/' Program.cs
echo "--- lines of the migration files that name the old namespace"
grep -n 'Shop.Entities' Migrations/*.cs
echo "--- build before the using lines of the migration files change"
dotnet build 2>&1 | grep -E 'error|Warn|Error' | sort -u
sed -i 's/using Shop.Entities;/using Shop.Data;/' Migrations/*.cs
dotnet build 2>&1 | grep -E 'error|Warn|Error' | sort -u
ef migrations add EmptyStep
ef database update
ef migrations list

step "07 with MigrationsAssembly, an empty migration"
cp "$over/Program.assembly.cs" Program.cs
ef migrations add EmptyStep
ls Migrations
show EmptyStep

step "08 migrations remove, not applied"
ef migrations remove
ls Migrations

step "09 migrations remove, applied"
ef migrations add EmptyStep
ef database update
history
ef migrations remove
ls Migrations
echo "--- revert first, then remove"
ef database update CreateProducts
history
ef migrations remove
echo "--- remove --force on an applied migration"
ef migrations add EmptyStep
ef database update
ef migrations remove --force
history
ls Migrations
echo "--- remove --offline on an applied migration"
ef migrations add EmptyStep
ef database update
ef migrations remove --offline
ls Migrations
history
ef database update
query "DELETE FROM __EFMigrationsHistory WHERE MigrationId LIKE '%_EmptyStep'"

step "10 HasData with Guid.NewGuid()"
cp "$over/ShopContext.newguid.cs" ../Shop.Data/ShopContext.cs
ef migrations add RandomIdsOne
show RandomIdsOne
ef migrations has-pending-model-changes
ef database update
history
ef migrations add RandomIdsTwo
show RandomIdsTwo
ef database update
history
rows
echo "--- Migrate() at application start with the same model"
cp "$over/Program.migrate.cs" Program.cs
start
history
cp "$over/Program.assembly.cs" Program.cs
ef migrations remove
ef migrations remove
ls Migrations

step "11 HasData with fixed ids"
cp "$over/ShopContext.fixed.cs" ../Shop.Data/ShopContext.cs
ef migrations add SeedProducts
show SeedProducts
ef database update
history
rows
ef migrations has-pending-model-changes

step "12 the configuration class, then a third row"
cp "$over/ShopContext.config.cs" ../Shop.Data/ShopContext.cs
cp "$over/ProductConfiguration.2.cs" ../Shop.Data/ProductConfiguration.cs
ef migrations has-pending-model-changes
cp "$over/ProductConfiguration.3.cs" ../Shop.Data/ProductConfiguration.cs
ef migrations has-pending-model-changes
ef database update
ef migrations add AddThirdProduct
show AddThirdProduct
ef database update
history
rows

step "13 Migrate() at application start on a missing database"
cp "$over/Program.migrate.cs" Program.cs
ef database drop --force
databases
echo "--- a dotnet ef command does not run the line with Migrate()"
ef migrations list
databases
start
objects
history
rows
echo "--- a second start"
start
echo "--- only the tables are gone, the procedure is still there"
query "DROP TABLE Product; DROP TABLE __EFMigrationsHistory; SELECT 1 AS dropped"
start
objects
cp "$over/Program.assembly.cs" Program.cs
ef database drop --force
ef database update

step "14 revert to an earlier migration by name"
cp "$over/ProductConfiguration.4.cs" ../Shop.Data/ProductConfiguration.cs
ef migrations add AddTrialRow
ef database update
rows
ef database update AddThirdProduct
rows
history
ef migrations list
echo "--- the application starts with Migrate(): the reverted migration comes back"
cp "$over/Program.migrate.cs" Program.cs
start
rows
cp "$over/Program.assembly.cs" Program.cs
echo "--- the row is out of the code first, then the revert"
cp "$over/ProductConfiguration.3.cs" ../Shop.Data/ProductConfiguration.cs
ef database update AddThirdProduct
rows
ef migrations remove
ls Migrations
ef migrations has-pending-model-changes

step "15 database update --add (new in the tool)"
cp "$over/ProductConfiguration.4.cs" ../Shop.Data/ProductConfiguration.cs
ef database update AddTrialRow --add
show AddTrialRow
history
rows
ef migrations remove --force
cp "$over/ProductConfiguration.3.cs" ../Shop.Data/ProductConfiguration.cs
ef migrations has-pending-model-changes

step "16 revert to 0"
ef database update 0
objects
history
databases
ef database update

step "17 migrations script"
ef migrations script
ef migrations script -o all.sql
ef migrations script SeedProducts AddThirdProduct
ef migrations script AddThirdProduct SeedProducts
query "CREATE DATABASE ShopScript" master
echo "--- the plain script on an empty database, then a second time"
script all.sql ShopScript
objects ShopScript
history ShopScript
script all.sql ShopScript

step "18 migrations script --idempotent"
ef migrations script --idempotent
ef migrations script --idempotent -o idempotent.sql
query "CREATE DATABASE ShopIdempotent" master
echo "--- the idempotent script on an empty database"
script idempotent.sql ShopIdempotent
objects ShopIdempotent
history ShopIdempotent
echo "--- CREATE PROCEDURE inside EXEC"
sed -i "s/CREATE PROCEDURE ListProducts AS SELECT \* FROM Product/EXEC('CREATE PROCEDURE ListProducts AS SELECT * FROM Product')/" Migrations/*_CreateProducts.cs
grep -n 'CREATE PROCEDURE' Migrations/*_CreateProducts.cs
ef migrations script --idempotent -o idempotent2.sql
grep -n -B3 -A3 'CREATE PROCEDURE' idempotent2.sql
query "CREATE DATABASE ShopIdempotent2" master
script idempotent2.sql ShopIdempotent2
objects ShopIdempotent2
history ShopIdempotent2
echo "--- a second time"
script idempotent2.sql ShopIdempotent2
rows ShopIdempotent2
echo "--- the plain script with EXEC, on an empty database, then a second time"
ef migrations script -o all2.sql
query "CREATE DATABASE ShopScript2" master
script all2.sql ShopScript2
objects ShopScript2
history ShopScript2
rows ShopScript2
script all2.sql ShopScript2
history ShopScript2

step "19 three pending migrations, the one in the middle fails"
ef migrations add AddNotes
ef migrations add AddBroken
ef migrations add AddTags
python "$root/edit.py" AddNotes Up 'migrationBuilder.Sql("CREATE TABLE Notes (Id int)");'
python "$root/edit.py" AddNotes Down 'migrationBuilder.Sql("DROP TABLE Notes");'
python "$root/edit.py" AddBroken Up 'migrationBuilder.Sql("CREATE TABLE HalfDone (Id int)"); migrationBuilder.Sql("INSERT INTO MissingTable VALUES (1)");'
python "$root/edit.py" AddTags Up 'migrationBuilder.Sql("CREATE TABLE Tags (Id int)");'
ef database update
objects
history
echo "--- the same six migrations on a missing database"
ef database drop --force
ef database update
objects
history
ef database drop --force
echo "--- migrations remove while the database does not exist"
ef migrations remove
ef migrations remove
ef migrations remove
ls Migrations

step "20 UseSeeding and UseAsyncSeeding"
cp "$over/Program.seeding.cs" Program.cs
export SEED=sync
ef database update
rows
echo "--- again, nothing is pending"
ef database update
rows
echo "--- only UseAsyncSeeding, with the tool"
export SEED=async
ef database update
rows
echo "--- only UseAsyncSeeding, MigrateAsync() at application start"
start
rows
echo "--- both, with the tool"
export SEED=both
ef database update
echo "--- UseSeeding and a revert to 0"
export SEED=sync
ef database update 0
objects
unset SEED

step "end"
exit 0

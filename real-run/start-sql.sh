#!/usr/bin/env bash
# SQL Server in a container on the runner.
set -uo pipefail
source "$RUNNER_TEMP/values.sh"
export MSSQL_SA_PASSWORD="$SQL_PW"
docker run -d --name sql -p 1433:1433 -e ACCEPT_EULA=Y -e MSSQL_PID=Developer -e MSSQL_SA_PASSWORD \
  mcr.microsoft.com/mssql/server:2022-latest > /dev/null 2>&1 || { echo "FAIL  the container did not start"; exit 1; }
for _ in $(seq 1 60); do
  bash real-run/sql.sh master "SELECT 1" > /dev/null 2>&1 && break
  sleep 2
done
bash real-run/sql.sh master "SELECT CONCAT(CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(50)), ' ', CAST(SERVERPROPERTY('Edition') AS nvarchar(50))) AS SqlServer"

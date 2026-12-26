#!/usr/bin/env bash
# sql.sh <database> <query> [more sqlcmd options]
source "$RUNNER_TEMP/values.sh"
export SQLCMDPASSWORD="$SQL_PW"
database=$1
query=$2
shift 2
docker exec -e SQLCMDPASSWORD sql /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -d "$database" -W -s '|' "$@" -Q "$query"

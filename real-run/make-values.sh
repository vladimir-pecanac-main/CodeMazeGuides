#!/usr/bin/env bash
# Throwaway values for this one run. They are never printed.
set -euo pipefail
umask 077
SQL_PW="Aa1_$(openssl rand -hex 16)"
JWT_VALUE="$(openssl rand -hex 32)"
MAIL_PW="$(openssl rand -hex 16)"
for value in "$SQL_PW" "$JWT_VALUE" "$MAIL_PW"; do echo "::add-mask::$value"; done
{
  echo "export SQL_PW='$SQL_PW'"
  echo "export JWT_VALUE='$JWT_VALUE'"
  echo "export MAIL_PW='$MAIL_PW'"
} > "$RUNNER_TEMP/values.sh"
echo "three values made"

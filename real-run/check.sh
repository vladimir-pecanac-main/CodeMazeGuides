#!/usr/bin/env bash
set -uo pipefail
source "$RUNNER_TEMP/values.sh"
export MAIL_PID=$(cat "$RUNNER_TEMP/mail.pid")
node real-run/check.mjs
code=$?
echo "--- the mail server"
sort "$RUNNER_TEMP/mail.log" | grep -E 'login|revocation|connection' | uniq -c
exit $code

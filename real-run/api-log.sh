#!/usr/bin/env bash
# Only headings and exception types, no request data.
log="$RUNNER_TEMP/api.log"
[ -f "$log" ] || exit 0
echo "--- warnings and errors by category"
grep -E '^(warn|fail|crit): ' "$log" | sort | uniq -c
echo "--- the line after each warning or error"
grep -A1 -E '^(warn|fail|crit): ' "$log" | grep -vE '^(warn|fail|crit|--)' | cut -c1-200 | sort | uniq -c | head -20
echo "--- exceptions"
grep -oE '[A-Za-z.]+Exception(: [^<]{0,160})?' "$log" | sort | uniq -c | head -10

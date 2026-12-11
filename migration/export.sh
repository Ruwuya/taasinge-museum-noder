#!/usr/bin/env bash
# Exports every table in the Access database to a UTF-8 CSV file.
#
# Usage:  ./export.sh [path/to/database.accdb]
# Output: migration/output/csv/<table>.csv  (git-ignored: contains private names)
#
# Requires mdbtools (Fedora: sudo dnf install mdbtools).

set -euo pipefail

cd "$(dirname "$0")"

ACCDB="${1:-noder_taasinge_museum.accdb}"
OUT="output/csv"

if [[ ! -f "$ACCDB" ]]; then
    echo "Access file not found: $ACCDB" >&2
    exit 1
fi

mkdir -p "$OUT"
rm -f "$OUT"/*.csv

# -1: one table name per line (names can contain spaces and hyphens)
mdb-tables -1 "$ACCDB" | while IFS= read -r table; do
    [[ -z "$table" ]] && continue
    # -D: ISO dates, -q: quote with ", -X: escape quotes by doubling them
    mdb-export -D '%Y-%m-%d' -q '"' -X '"' "$ACCDB" "$table" > "$OUT/$table.csv"
    rows=$(( $(wc -l < "$OUT/$table.csv") - 1 ))
    printf '%-30s %5d lines\n' "$table" "$rows"
done

echo "Exported to $(pwd)/$OUT"

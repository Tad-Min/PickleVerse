#!/usr/bin/env bash
set -euo pipefail

phase=${1:-}
case "$phase" in
    schema|coaching-cleanup) ;;
    *) printf '%s\n' "Usage: $0 {schema|coaching-cleanup}" >&2; exit 2 ;;
esac

: "${PGHOST:?Set PGHOST to the verified staging PostgreSQL host}"
: "${PGDATABASE:?Set PGDATABASE to the verified staging database}"
: "${PGUSER:?Set PGUSER to the staging database role}"

if [[ "$phase" == schema ]]; then
    runner_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../ci" && pwd)
    sql=$(bash "$runner_dir/report-category-schema.sh")
else
    sql=$(cat <<'SQL'
UPDATE aicoachingsessions
SET result = jsonb_set(result, '{recommendations}', '[]'::jsonb)
WHERE sessiontype = 'match' AND result->>'ruleVersion' IS DISTINCT FROM 'rules-v2'
    AND result->'recommendations' <> '[]'::jsonb;

UPDATE aicoachingprofiles AS profile
SET result = jsonb_set(profile.result, '{recommendations}', '[]'::jsonb)
FROM aitelemetrysessions AS session
WHERE session.batchid = profile.batchid AND session.playerid = profile.playerid AND session.sessiontype = 'match'
    AND profile.result->>'ruleVersion' IS DISTINCT FROM 'rules-v2'
    AND profile.result->'recommendations' <> '[]'::jsonb;
SQL
)
fi

printf '%s\n' "$sql" | psql --no-psqlrc --set=ON_ERROR_STOP=1 --single-transaction --file=-

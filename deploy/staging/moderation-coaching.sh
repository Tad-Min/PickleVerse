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

schema=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)/src/Database.sql
if [[ "$phase" == schema ]]; then
    sql=$(
        cat <<'SQL'
DO $upgrade$
BEGIN
    IF NOT EXISTS (
        SELECT FROM pg_attribute
        WHERE attrelid = to_regclass('reportplayerinmatchcategories')
            AND attname = 'categorycode' AND NOT attisdropped
    ) THEN
        RETURN;
    END IF;

    LOCK TABLE ReportCategories, ReportPlayerInMatchCategories IN ACCESS EXCLUSIVE MODE;
    ALTER TABLE ReportCategories
        ADD COLUMN Id INTEGER GENERATED ALWAYS AS IDENTITY,
        ADD COLUMN IsDelete BOOLEAN NOT NULL DEFAULT FALSE;
    ALTER TABLE ReportPlayerInMatchCategories ADD COLUMN CategoryId INTEGER;
    UPDATE ReportPlayerInMatchCategories AS link
        SET CategoryId = category.Id
        FROM ReportCategories AS category WHERE category.Code = link.CategoryCode;
    ALTER TABLE ReportPlayerInMatchCategories
        ALTER COLUMN CategoryId SET NOT NULL, DROP COLUMN CategoryCode;
    ALTER TABLE ReportCategories
        DROP CONSTRAINT reportcategories_pkey,
        DROP CONSTRAINT reportcategories_sortorder_key,
        ADD PRIMARY KEY (Id);
    ALTER TABLE ReportPlayerInMatchCategories
        ADD PRIMARY KEY (ReporterId, ReportedPlayerId, MatchId, CategoryId),
        ADD FOREIGN KEY (CategoryId) REFERENCES ReportCategories(Id) ON DELETE RESTRICT;
END;
$upgrade$;
SQL
        awk '
        {sub(/\r$/, "")}
        /^-- BEGIN REPORT CATEGORY SCHEMA$/ {inside=1; next}
        /^-- END REPORT CATEGORY SCHEMA$/ {if (inside) done=1; inside=0; next}
        inside {print}
        END {if (!done || inside) exit 1}
        ' "$schema"
    )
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

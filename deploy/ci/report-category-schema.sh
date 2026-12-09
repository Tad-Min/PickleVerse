#!/usr/bin/env bash
set -euo pipefail

schema=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)/src/Database.sql

cat <<'SQL'
SET LOCAL search_path = public;
DO $upgrade$
BEGIN
    IF NOT EXISTS (
        SELECT FROM pg_attribute
        WHERE attrelid = to_regclass('public.reportplayerinmatchcategories')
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
  { sub(/\r$/, "") }
  /^-- BEGIN REPORT CATEGORY SCHEMA$/ { starts++; inside=1; next }
  /^-- END REPORT CATEGORY SCHEMA$/ { if (inside) ends++; inside=0; next }
  inside { print }
  END { if (starts != 1 || ends != 1 || inside) exit 1 }
' "$schema"

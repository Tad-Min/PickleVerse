#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C
shopt -s nullglob

mode=${1:-}
case "$mode" in
  bootstrap|upgrade) ;;
  *) echo 'Usage: postgres-migrations.sh {bootstrap|upgrade}' >&2; exit 2 ;;
esac

files=(src/Migrations/*.sql)
versions=()
checksums=()
previous_version=
for file in "${files[@]}"; do
  name=${file##*/}
  if [[ ! $name =~ ^([0-9]{12})_[a-z0-9_]+\.sql$ || ${BASH_REMATCH[1]} == "$previous_version" ]]; then
    printf 'Invalid or duplicate migration version: %s\n' "$name" >&2
    exit 1
  fi
  version=${BASH_REMATCH[1]}
  checksum=$(sed 's/\r$//' "$file" | sha256sum)
  versions+=("$version")
  checksums+=("${checksum%% *}")
  previous_version=$version
done

if [[ $mode == bootstrap ]]; then
  # Keep schema verification and any migration registrations in the install transaction.
  if ! awk '
    { sub(/\r$/, "") }
    /^[[:space:]]*COMMIT;[[:space:]]*$/ { commits++; next }
    { print }
    END { if (commits != 1) exit 1 }
  ' src/Database.sql; then
    echo 'Expected one standalone COMMIT statement in src/Database.sql.' >&2
    exit 1
  fi
else
  cat <<'SQL'
BEGIN;
SET LOCAL lock_timeout = '10s';
SET LOCAL statement_timeout = '5min';
SELECT pg_advisory_xact_lock(hashtextextended('pickleverse-schema-migrations', 0));
SQL
fi

# Direct staging updates do not require a migration ledger.
if ((${#files[@]} > 0)); then
  cat <<'SQL'
CREATE TABLE IF NOT EXISTS public.pickleverse_schema_migrations (
    version VARCHAR(12) PRIMARY KEY,
    filename TEXT NOT NULL,
    checksum TEXT NOT NULL,
    applied_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE TEMP TABLE release_migrations (LIKE public.pickleverse_schema_migrations INCLUDING DEFAULTS) ON COMMIT DROP;
SQL
  for index in "${!files[@]}"; do
    printf "INSERT INTO release_migrations (version, filename, checksum) VALUES ('%s', '%s', '%s');\n" \
      "${versions[index]}" "${files[index]##*/}" "${checksums[index]}"
  done

  if [[ $mode == bootstrap ]]; then
    echo 'INSERT INTO public.pickleverse_schema_migrations SELECT * FROM release_migrations;'
  else
    cat <<'SQL'
DO $history$
DECLARE
    mismatched TEXT;
BEGIN
    SELECT applied.filename INTO mismatched
    FROM public.pickleverse_schema_migrations applied
    LEFT JOIN release_migrations shipped USING (version, filename, checksum)
    WHERE shipped.version IS NULL
    ORDER BY applied.version
    LIMIT 1;
    IF mismatched IS NOT NULL THEN
        RAISE EXCEPTION 'Previously applied migration is missing or changed: %', mismatched;
    END IF;
END;
$history$;
SQL
    for index in "${!files[@]}"; do
      version=${versions[index]}
      printf "SELECT NOT EXISTS (SELECT FROM public.pickleverse_schema_migrations WHERE version = '%s') AS pending\n" "$version"
      printf '\\gset\n\\if :pending\n\\echo Applying %s\n' "${files[index]##*/}"
      sed 's/\r$//' "${files[index]}"
      printf "\nINSERT INTO public.pickleverse_schema_migrations SELECT * FROM release_migrations WHERE version = '%s';\n" "$version"
      printf '\\endif\n'
    done
  fi
fi

if [[ $mode == upgrade ]]; then
  runner_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
  cat <<'SQL'
SELECT (to_regclass('public.reportcategories') IS NULL
    OR to_regclass('public.reportplayerinmatchcategories') IS NULL
    OR EXISTS (
        SELECT FROM pg_attribute
        WHERE attrelid = to_regclass('public.reportplayerinmatchcategories')
            AND attname = 'categorycode' AND NOT attisdropped
    )) AS needs_report_category_schema
\gset
\if :needs_report_category_schema
\echo Applying report category schema
SQL
  bash "$runner_dir/report-category-schema.sh"
  printf '\\endif\n'
  awk '
    { sub(/\r$/, "") }
    /^-- BEGIN ADMIN PROFILE SCHEMA$/ { starts++; inside=1; next }
    /^-- END ADMIN PROFILE SCHEMA$/ { if (inside) ends++; inside=0; next }
    inside { print }
    END { if (starts != 1 || ends != 1 || inside) exit 1 }
  ' "$runner_dir/../../src/Database.sql"
fi

cat <<'SQL'
DO $schema$
BEGIN
    -- Check the release requirements before committing pending migrations.
    PERFORM postid FROM public.socialposts LIMIT 0;
    PERFORM messageid FROM public.socialmessages LIMIT 0;
    PERFORM ordercode FROM public.membershiporders LIMIT 0;
    PERFORM teamastartside FROM public.matchscore LIMIT 0;
    PERFORM isverified FROM public.users LIMIT 0;
    PERFORM userid, fullname, dateofbirth, gender, address, phonenumber FROM public.adminprofiles LIMIT 0;
    PERFORM id, code, isdelete FROM public.reportcategories LIMIT 0;
    PERFORM reporterid, reportedplayerid, matchid, categoryid FROM public.reportplayerinmatchcategories LIMIT 0;
    PERFORM userid, purpose, challengeid, tokenhash, createdat, expiresat, failedattempts, consumed
    FROM public.verificationemail LIMIT 0;
END;
$schema$;
COMMIT;
SQL

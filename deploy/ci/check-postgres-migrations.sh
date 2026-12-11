#!/usr/bin/env bash
set -euo pipefail

: "${PKV_MIGRATION_TEST_CONTAINER:?Set to the disposable PostgreSQL test container}"
migration_script="$PWD/deploy/ci/postgres-migrations.sh"
scratch=$(mktemp -d)
databases=()
suffix="${RANDOM}_${RANDOM}"
fresh="pkv_fresh_$suffix"
migrated="pkv_migrated_$suffix"
test_migration=202601010001_create_fixture.sql
failing_migration=202601010002_intentional_failure.sql

psql_db() {
  docker exec -i "$PKV_MIGRATION_TEST_CONTAINER" sh -ec '
    export PGPASSWORD="$POSTGRES_PASSWORD"
    exec psql -Xq --no-password --username="$POSTGRES_USER" --dbname="$1" --set=ON_ERROR_STOP=1 --file=-
  ' sh "$1"
}

cleanup() {
  for database in "${databases[@]}"; do
    printf 'DROP DATABASE %s;\n' "$database" | psql_db postgres || true
  done
  rm -f -- "$scratch/failing.sql" "$scratch"/src/Migrations/*.sql
  rmdir -- "$scratch"/src/Migrations "$scratch"/src "$scratch"
}
mkdir -p "$scratch/src/Migrations"
trap cleanup EXIT

for database in "$fresh" "$migrated"; do
  printf 'CREATE DATABASE %s;\n' "$database" | psql_db postgres
  databases+=("$database")
done

bash "$migration_script" bootstrap | psql_db "$fresh"
bash "$migration_script" upgrade | psql_db "$fresh"

# Exercise the migration runner independently of the release's migration files.
psql_db "$migrated" < src/Database.sql
(cd "$scratch" && bash "$migration_script" upgrade) | psql_db "$migrated"

cat > "$scratch/src/Migrations/$test_migration" <<'SQL'
CREATE TABLE ci_migration_fixture (id INT PRIMARY KEY);
INSERT INTO ci_migration_fixture (id) VALUES (1);
SQL
cat > "$scratch/src/Migrations/$failing_migration" <<'SQL'
CREATE TABLE should_rollback (id INT);
SELECT 1 / 0;
SQL
(cd "$scratch" && bash "$migration_script" upgrade) > "$scratch/failing.sql"
if psql_db "$migrated" < "$scratch/failing.sql"; then
  echo 'The invalid migration unexpectedly succeeded.' >&2
  exit 1
fi
psql_db "$migrated" <<'SQL'
DO $test$
BEGIN
    IF to_regclass('public.pickleverse_schema_migrations') IS NOT NULL
       OR to_regclass('public.ci_migration_fixture') IS NOT NULL
       OR to_regclass('public.should_rollback') IS NOT NULL THEN
        RAISE EXCEPTION 'Verification created a ledger or the failed upgrade left changes behind';
    END IF;
END;
$test$;
SQL

rm -- "$scratch/src/Migrations/$failing_migration"
for attempt in 1 2; do
  (cd "$scratch" && bash "$migration_script" upgrade) | psql_db "$migrated"
done

printf '\n-- An applied migration must remain immutable.\n' >> "$scratch/src/Migrations/$test_migration"
(cd "$scratch" && bash "$migration_script" upgrade) > "$scratch/failing.sql"
if psql_db "$migrated" < "$scratch/failing.sql"; then
  echo 'An edit to an applied migration was accepted.' >&2
  exit 1
fi

rm -- "$scratch/src/Migrations/$test_migration"
(cd "$scratch" && bash "$migration_script" upgrade) | psql_db "$migrated"
psql_db "$migrated" <<'SQL'
DO $test$
BEGIN
    IF (SELECT count(*) FROM ci_migration_fixture WHERE id = 1) <> 1
       OR (SELECT count(*) FROM pickleverse_schema_migrations WHERE version = '202601010001') <> 1 THEN
        RAISE EXCEPTION 'The migration did not apply or schema verification did not preserve its record';
    END IF;
END;
$test$;
SQL

# Simulate staging before report categories and admin profiles existed.
psql_db "$migrated" <<'SQL'
DROP TABLE public.reportplayerinmatchcategories, public.reportcategories, public.adminprofiles;
INSERT INTO gamematches (matchid, kind, status, endedat, sequence)
VALUES ('00000000-0000-4000-8000-000000000001', 'BotPractice', 'FINISHED', now(), nextval('gamematches_history_seq'));
WITH players AS (SELECT userid FROM playerprofiles ORDER BY userid LIMIT 2)
INSERT INTO reportplayerinmatch (reporterid, reportedplayerid, matchid, reason)
SELECT reporter.userid, reported.userid, '00000000-0000-4000-8000-000000000001', 'Report before categories'
FROM players reporter JOIN players reported ON reporter.userid < reported.userid;
ALTER TABLE public.verificationemail RENAME COLUMN tokenhash TO oldtokenhash;
SQL
(cd "$scratch" && bash "$migration_script" upgrade) > "$scratch/failing.sql"
if psql_db "$migrated" < "$scratch/failing.sql"; then
  echo 'Schema verification accepted an incompatible OTP schema.' >&2
  exit 1
fi
psql_db "$migrated" <<'SQL'
DO $test$
BEGIN
    IF to_regclass('public.reportcategories') IS NOT NULL
       OR to_regclass('public.reportplayerinmatchcategories') IS NOT NULL
       OR to_regclass('public.adminprofiles') IS NOT NULL THEN
        RAISE EXCEPTION 'A staging schema update was committed despite failed verification';
    END IF;
END;
$test$;
ALTER TABLE public.verificationemail RENAME COLUMN oldtokenhash TO tokenhash;
SQL

for attempt in 1 2; do
  (cd "$scratch" && bash "$migration_script" upgrade) | psql_db "$migrated"
done
psql_db "$migrated" <<'SQL'
DO $test$
BEGIN
    IF (SELECT array_agg(code ORDER BY sortorder) FROM reportcategories WHERE NOT isdelete)
           IS DISTINCT FROM ARRAY['afk', 'team-sabotage', 'cheating', 'rank-manipulation', 'inappropriate-name', 'other']::varchar[]
       OR (SELECT count(*) FROM reportplayerinmatch WHERE reason = 'Report before categories') <> 1
       OR EXISTS (SELECT FROM reportplayerinmatchcategories) THEN
        RAISE EXCEPTION 'Report category upgrade did not seed the catalog or preserve the uncategorized report';
    END IF;
END;
$test$;
SQL
printf 'Verified fresh install, staging schema upgrades, repeat runs, transaction rollback, and migration history.\n'

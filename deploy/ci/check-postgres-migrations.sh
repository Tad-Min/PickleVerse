#!/usr/bin/env bash
set -euo pipefail

: "${PKV_MIGRATION_TEST_CONTAINER:?Set to the disposable PostgreSQL test container}"
migration_script="$PWD/deploy/ci/postgres-migrations.sh"
scratch=$(mktemp -d)
databases=()
suffix="${RANDOM}_${RANDOM}"
fresh="pkv_fresh_$suffix"
legacy="pkv_legacy_$suffix"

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

for database in "$fresh" "$legacy"; do
  printf 'CREATE DATABASE %s;\n' "$database" | psql_db postgres
  databases+=("$database")
done

bash "$migration_script" bootstrap | psql_db "$fresh"
bash "$migration_script" upgrade | psql_db "$fresh"

# Recreate the OTP schema used just before the migration on a disposable database.
psql_db "$legacy" < src/Database.sql
psql_db "$legacy" <<'SQL'
DROP TABLE verificationemail;
ALTER TABLE users DROP COLUMN isverified;
CREATE TABLE verificationemail (
    verificationemailid SERIAL PRIMARY KEY,
    userid UUID NOT NULL REFERENCES users(userid) ON DELETE CASCADE,
    email VARCHAR(254) NOT NULL,
    token VARCHAR(128) NOT NULL,
    failedattempts INT NOT NULL DEFAULT 0,
    createdat TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    expiresat TIMESTAMPTZ NOT NULL,
    isverified BOOLEAN NOT NULL DEFAULT FALSE
);
INSERT INTO users (userid, email, passwordhash, roleid)
SELECT fixture.id::UUID, fixture.email, 'fixture-hash', roles.roleid
FROM (VALUES
    ('00000000-0000-4000-8000-000000000001', 'verified@example.test'),
    ('00000000-0000-4000-8000-000000000002', 'pending@example.test')
) AS fixture(id, email)
CROSS JOIN roles WHERE rolename = 'Player';
INSERT INTO verificationemail (userid, email, token, expiresat, isverified)
SELECT userid, email, 'fixture-otp', CURRENT_TIMESTAMP + INTERVAL '1 minute', email = 'verified@example.test'
FROM users WHERE email IN ('verified@example.test', 'pending@example.test');
SQL

cp src/Migrations/*.sql "$scratch/src/Migrations/"
cat > "$scratch/src/Migrations/999999999999_intentional_failure.sql" <<'SQL'
CREATE TABLE should_rollback (id INT);
SELECT 1 / 0;
SQL
(cd "$scratch" && bash "$migration_script" upgrade) > "$scratch/failing.sql"
if psql_db "$legacy" < "$scratch/failing.sql"; then
  echo 'The invalid migration unexpectedly succeeded.' >&2
  exit 1
fi
psql_db "$legacy" <<'SQL'
DO $test$
BEGIN
    IF to_regclass('public.pickleverse_schema_migrations') IS NOT NULL
       OR to_regclass('public.should_rollback') IS NOT NULL
       OR to_regclass('public.verificationemail_legacy') IS NOT NULL
       OR (SELECT count(*) FROM verificationemail WHERE token = 'fixture-otp') <> 2 THEN
        RAISE EXCEPTION 'The failed upgrade left changes behind';
    END IF;
END;
$test$;
SQL

bash "$migration_script" upgrade | psql_db "$legacy"
bash "$migration_script" upgrade | psql_db "$legacy"
psql_db "$legacy" <<'SQL'
DO $test$
BEGIN
    IF (SELECT count(*) FROM users WHERE email = 'verified@example.test' AND isverified AND passwordhash = 'fixture-hash') <> 1
       OR (SELECT count(*) FROM users WHERE email = 'pending@example.test' AND NOT isverified) <> 1
       OR (SELECT count(*) FROM verificationemail_legacy WHERE token = 'fixture-otp') <> 2
       OR EXISTS (SELECT FROM verificationemail)
       OR (SELECT count(*) FROM pickleverse_schema_migrations WHERE version = '202612040001') <> 1 THEN
        RAISE EXCEPTION 'OTP migration failed to preserve account data or record its version';
    END IF;
END;
$test$;
SQL

rm -- "$scratch/src/Migrations/999999999999_intentional_failure.sql"
printf '\n-- An applied migration must remain immutable.\n' >> "$scratch/src/Migrations/202612040001_email_otp.sql"
(cd "$scratch" && bash "$migration_script" upgrade) > "$scratch/failing.sql"
if psql_db "$legacy" < "$scratch/failing.sql"; then
  echo 'An edit to an applied migration was accepted.' >&2
  exit 1
fi
printf 'Verified fresh install, OTP upgrade, repeat runs, transaction rollback, and migration history.\n'

#!/usr/bin/env bash
# Backup PostgreSQL (custom format) and MongoDB (archive) from the running compose stack.
# Usage: ./scripts/backup.sh            -> backups/<timestamp>/  (ENV_FILE=path to use another env file)
set -euo pipefail

cd "$(dirname "$0")/.."
set -a; source "${ENV_FILE:-.env}"; set +a

stamp=$(date +%Y%m%d-%H%M%S)
target="backups/$stamp"
mkdir -p "$target"

docker exec sirar-postgres-container pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc > "$target/sirar_db.dump"
docker exec sirar-mongo-container mongodump --quiet -u "$MONGO_USER" -p "$MONGO_PASSWORD" --authenticationDatabase admin \
    --db "$MONGO_DB" --archive --gzip > "$target/sirar_nosql_db.archive.gz"

ls -lh "$target"
echo "Backup listo en $target"

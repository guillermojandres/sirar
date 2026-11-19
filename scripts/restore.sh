#!/usr/bin/env bash
# Restore a backup created by backup.sh into the running compose stack.
# Usage: ./scripts/restore.sh backups/<timestamp>
set -euo pipefail

cd "$(dirname "$0")/.."
set -a; source "${ENV_FILE:-.env}"; set +a

source_dir=${1:?Uso: ./scripts/restore.sh backups/<timestamp>}

read -r -p "Se reemplazarán los datos actuales de $POSTGRES_DB y $MONGO_DB. ¿Continuar? (s/N) " answer
[[ "$answer" == "s" || "$answer" == "S" ]] || { echo "Cancelado."; exit 1; }

docker exec -i sirar-postgres-container pg_restore -U "$POSTGRES_USER" -d "$POSTGRES_DB" --clean --if-exists --no-owner < "$source_dir/sirar_db.dump"
docker exec -i sirar-mongo-container mongorestore --quiet -u "$MONGO_USER" -p "$MONGO_PASSWORD" --authenticationDatabase admin \
    --archive --gzip --drop < "$source_dir/sirar_nosql_db.archive.gz"

echo "Restauración completada desde $source_dir"

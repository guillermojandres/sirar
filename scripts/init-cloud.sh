#!/usr/bin/env bash
# usage: NEON_URL=... ATLAS_URL=... ./scripts/init-cloud.sh
set -euo pipefail

cd "$(dirname "$0")/.."
: "${NEON_URL:?set NEON_URL}"
: "${ATLAS_URL:?set ATLAS_URL}"

for script in 01_schema_oltp.sql 02_schema_dw.sql 03_views_and_cubes.sql 04_seed_oltp.sql 06_consultas_avanzadas_oltp.sql 07_app_extensions.sql; do
    echo "-> $script"
    docker run --rm -i postgres:16-alpine psql "$NEON_URL" -v ON_ERROR_STOP=1 -q < "postgres/$script"
done

echo "-> mongo seed"
docker run --rm -i mongo:7.0 mongosh "$ATLAS_URL" --quiet < mongo/seed_nosql_events.js

echo "Carga inicial completada. Siguiente paso en la app: Indicadores > Importar CSV con postgres/notas_historicas.csv y Actualizar indicadores."

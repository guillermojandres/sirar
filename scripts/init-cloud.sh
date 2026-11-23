#!/usr/bin/env bash
# Initial load for free cloud databases (Neon + MongoDB Atlas) using dockerized clients.
# Usage:
#   NEON_URL="postgresql://user:pass@ep-xxx.neon.tech/sirar_db?sslmode=require" \
#   ATLAS_URL="mongodb+srv://user:pass@cluster0.xxxx.mongodb.net/" \
#   ./scripts/init-cloud.sh
# 05_etl_load_dw.sql is skipped: COPY from a server file is not allowed on Neon.
# The dw is loaded afterwards from the app: Indicadores DW > Importar CSV and Sincronizar DW, or POST /api/ingesta and /api/etl/ejecutar.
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

echo "Carga inicial completada. Siguiente paso en la app: Indicadores DW > Importar CSV con postgres/notas_historicas.csv y Sincronizar DW."

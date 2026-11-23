#!/usr/bin/env bash
# usage: ./scripts/deploy.sh
set -euo pipefail

cd "$(dirname "$0")/.."
health_url="${HEALTH_URL:-http://127.0.0.1:8080/health}"

[ -f .env ] || { echo "Falta el archivo .env"; exit 1; }

docker compose up -d --build --remove-orphans

for _ in $(seq 1 60); do
    if curl -fsS "$health_url" > /dev/null 2>&1; then
        docker image prune -f > /dev/null
        echo "Despliegue correcto: $(git rev-parse --short HEAD)"
        exit 0
    fi
    sleep 5
done

docker compose ps
docker compose logs --tail 80 sirar-web
echo "La aplicación no respondió en $health_url"
exit 1

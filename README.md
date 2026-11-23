# Sistema de Ruta Académica y Alerta de Rezago (SIRAR)

Sistema web para ITCA-FEPADE que integra notas, inscripciones y actividad del aula virtual, calcula la ruta académica con estructuras de datos propias y genera alertas tempranas de rezago.

| Servicio | Tecnología | Carpeta |
|---|---|---|
| `sirar-web` | ASP.NET Core MVC + Web API (.NET 10), EF Core | `aplicacion/` |
| `sirar-postgres` | PostgreSQL 16 (OLTP `public` + Data Warehouse `dw`) | `postgres/` |
| `sirar-mongo` | MongoDB 7.0 (eventos del aula virtual) | `mongo/` |

## Requisitos

- Docker Desktop o Docker Engine con Compose v2.
- Puertos libres: `8080` (web). PostgreSQL y MongoDB solo escuchan en `127.0.0.1` (5432 y 27017); todos los puertos son configurables en `.env`.

## Arranque con un solo comando

```bash
cp .env.example .env        # editar contraseñas, JWT_KEY y DEMO_PASSWORD
docker compose up -d --build
```

Primera ejecución (2–4 min):
1. PostgreSQL ejecuta `postgres/01` → `07`: esquema OLTP, DW, vista materializada, seed, ETL SQL inicial, consultas avanzadas y extensiones de la app.
2. MongoDB ejecuta `mongo/seed_nosql_events.js` (20,000 eventos).
3. La web espera a que ambas bases estén saludables, aplica `07_app_extensions.sql` (idempotente) y prepara las cuentas demo.

| URL | Uso |
|---|---|
| http://localhost:8080 | Aplicación |
| http://localhost:8080/swagger | Documentación de la API |
| http://localhost:8080/health | Estado de PostgreSQL y MongoDB |

Cuentas demo (contraseña = `DEMO_PASSWORD`): `admin`, `coordinador` (también `coord1`, `coord2`), estudiantes con su carnet (p. ej. `240002`) o `est_2401` / `est_2501`.

Después de levantar: entrar como `coordinador` → **Actualizar indicadores** → **Generar alertas**. Las notas históricas adicionales se cargan desde **Indicadores → Importar CSV**.

## Comandos útiles

```bash
docker compose ps                       # estado
docker compose logs -f sirar-web        # logs de la app
docker compose down                     # detener (conserva datos)
docker compose up -d --build sirar-web  # reconstruir solo la app
./scripts/backup.sh                     # respaldo -> backups/<fecha>/
./scripts/restore.sh backups/<fecha>    # restauración
```

Para reinicializar las bases desde cero (borra los datos): `docker compose down -v` y luego `docker compose up -d --build`.

## Despliegue individual por servicio

| Servicio | Comando |
|---|---|
| Solo PostgreSQL | `cd postgres && docker compose up -d` |
| Solo MongoDB | `cd mongo && docker compose up -d` |
| Solo la app (bases en la nube) | `cd aplicacion && cp .env.example .env && docker compose up -d --build` |

## Despliegue en la nube gratuita

Arquitectura: app en Render (contenedor Docker) + PostgreSQL en Neon + MongoDB Atlas M0.

1. Crear la base en **Neon** y el clúster **Atlas M0** (permitir acceso desde `0.0.0.0/0` o desde las IP de Render).
2. Carga inicial desde esta carpeta:
   ```bash
   NEON_URL="postgresql://USER:PASS@HOST/sirar_db?sslmode=require" \
   ATLAS_URL="mongodb+srv://USER:PASS@CLUSTER/" \
   ./scripts/init-cloud.sh
   ```
3. En **Render** → New → Blueprint con `render.yaml` (o Web Service → Docker con root `aplicacion`). Variables:
   - `ConnectionStrings__Postgres` = `Host=HOST;Database=sirar_db;Username=USER;Password=PASS;SSL Mode=Require`
   - `MongoDb__ConnectionString` = cadena `mongodb+srv://…` de Atlas
   - `Jwt__Key` (Render la genera) y `Seed__DemoPassword`
4. Abrir la URL pública → `coordinador` → **Indicadores → Importar CSV** con `postgres/notas_historicas.csv` → **Actualizar indicadores** → **Generar alertas**.

El plan gratuito de Render suspende el servicio tras 15 min sin tráfico (el primer acceso tarda ~1 min) y Neon suspende el cómputo inactivo; abrir la URL unos minutos antes de una demostración.

## Seguridad

- Ninguna credencial vive en el repositorio: `.env` está en `.gitignore`; en la nube se usan variables/secretos del proveedor.
- Contraseñas con PBKDF2 (ASP.NET Core Identity), API con JWT y control por rol, bitácora de accesos en `auditoria_acceso`, estudiantes seudonimizados (SHA-256) en el DW.
- Cambiar `DEMO_PASSWORD` o desactivar `SEED_DEMO_USERS` en producción.

Detalle de cada módulo: `aplicacion/README.md`, `postgres/README.md`, `mongo/README.md`.

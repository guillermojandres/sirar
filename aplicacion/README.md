# SIRAR · Aplicación web, API y estructuras de datos

Servicio `aplicacion/` del monorepo SIRAR: ASP.NET Core MVC + Web API (.NET 10 LTS), EF Core (Npgsql) y MongoDB.Driver.

## Arquitectura en capas

| Proyecto | Capa | Contenido |
|---|---|---|
| `SIRAR.Core` | Lógica de negocio | Biblioteca de estructuras propias B1–B7 (`Structures/`), entidades, reglas R1–R7 (`Services/`), interfaces de repositorio (`Abstractions/`). No depende de EF, HTTP ni MongoDB. |
| `SIRAR.Infrastructure` | Acceso a datos | `SirarDbContext` (database-first sobre las tablas de `postgres/`), repositorios EF, agregaciones MongoDB, ETL OLTP → dw, cargador de notas históricas, reportes PDF con QuestPDF, script `Sql/07_app_extensions.sql`. |
| `SIRAR.Web` | Presentación | Controladores MVC por rol, API REST (`Controllers/Api`), vistas Razor + Bootstrap 5.3, seguridad cookie + JWT, Swagger. |
| `SIRAR.Tests` | Calidad | Pruebas de estructuras y de las reglas R1 y R3. |

Flujo: `HTTP → middleware (auth, auditoría) → Controller → Service (Core) → Repository (interfaz Core, implementación Infrastructure) → PostgreSQL / MongoDB`.

### Estructuras propias (Parte B)

| # | Clase | Uso |
|---|---|---|
| B1 | `DirectedGraph` | Prerrequisitos (lista de adyacencia), BFS, DFS, detección de ciclos (R3), módulos bloqueados |
| B2 | `RecursiveRoutes` | Cadena completa de prerrequisitos y ruta crítica (con memo y límite de profundidad) |
| B3 | `BinarySearchTree` | Índice de estudiantes por carnet (inserción balanceada, 3 recorridos, altura) |
| B4 | `LinkedQueue` | Cola de alertas pendientes (`AlertQueue`) |
| B5 | `LinkedStack` | Simulador de matrícula con deshacer |
| B6 | `SortedLinkedList` | Historial académico ordenado por ciclo |
| B7 | `Sorting` / `Searching` / `BenchmarkRunner` | Burbuja, Quicksort, Heapsort, búsqueda secuencial y binaria, benchmark |

No se usan `List<T>`, `Queue<T>`, `Stack<T>`, `Dictionary` ni `HashSet` dentro de las estructuras ni de los servicios de Core.

## Arranque rápido (todo el sistema)

Desde la raíz del monorepo:

```bash
cp .env.example .env
docker compose up -d --build
```

- Web: http://localhost:8080
- Swagger: http://localhost:8080/swagger
- Health: http://localhost:8080/health

Al iniciar, la app aplica `07_app_extensions.sql` (idempotente) y crea las cuentas demo.

## Solo la aplicación (bases en la nube)

```bash
cd aplicacion
cp .env.example .env   # completar Neon / Atlas / Jwt__Key
docker compose up -d --build
```

## Cuentas de demostración

| Rol | Usuario | Contraseña inicial |
|---|---|---|
| Administrador | `admin` | `Seed__DemoPassword` |
| Coordinador | `coordinador`, `coord1`, `coord2` | `Seed__DemoPassword` |
| Estudiante | su carnet (p. ej. `895023`) | el mismo carnet, temporal |

Las cuentas se crean solo si no existen; un reinicio nunca restablece contraseñas. Toda contraseña asignada por el administrador es temporal y se cambia en el primer inicio de sesión.

## API REST

Obtener token:

```bash
curl -X POST http://localhost:8080/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"usuario":"coordinador","contrasena":"Sirar2026!"}'
```

| Método | Ruta | Rol |
|---|---|---|
| POST | `/api/auth/token` | Público |
| GET | `/api/estudiantes/{carnet}/avance` | Estudiante (propio), staff |
| GET | `/api/estudiantes/{carnet}/modulos-disponibles` | Estudiante (propio), staff |
| GET | `/api/estudiantes/{carnet}/malla` · `/historial` · `/alertas` | Estudiante (propio), staff |
| GET | `/api/modulos` · `/api/modulos/{codigo}/prerrequisitos` | Autenticado |
| POST/PUT/DELETE | `/api/modulos` | Administrador |
| POST/DELETE | `/api/prerrequisitos` | Administrador (422 si forma ciclo, R3) |
| GET/POST/DELETE | `/api/simulador` · `/agregar` · `/deshacer` · `/validar` | Estudiante (propio) |
| GET | `/api/alertas?estado=pendiente` · `/api/alertas/cola` | Coordinador, Administrador |
| PUT | `/api/alertas/{id}/atender` · `/api/alertas/cola/atender-siguiente` | Coordinador, Administrador |
| POST | `/api/alertas/generar` | Coordinador, Administrador |
| GET | `/api/reportes/tasa-aprobacion` · `promedio-cohorte` · `cuellos-botella` · `kpis` · `actividad-modulos` · `actividad-semanal/{id}` | Coordinador, Administrador |
| POST | `/api/etl/ejecutar` | Coordinador, Administrador |
| GET/PUT | `/api/parametros` | Staff / Administrador |
| GET | `/api/benchmark` | Coordinador, Administrador |

Errores en formato `ProblemDetails` (400, 401, 403, 404, 409, 422, 500).

## Ingesta de datos

Modal **Importar CSV** en Indicadores, o `POST /api/ingesta` (multipart, campo `archivo`). El CSV de notas históricas se valida en `IngestionService` (Core): encabezado, formato, rangos, carrera y módulo existentes, ciclo no anterior a la cohorte, duplicados, sin traslape con estudiantes del OLTP y estado según la nota mínima R2. Las filas válidas se cargan al esquema `dw` con COPY binario y UPSERT (`HistoricalGradeLoader`), los carnets se seudonimizan con SHA-256 y cada carga queda en `ingesta_historica` con el detalle de rechazos. Plantilla: `GET /api/ingesta/plantilla`. El modal es un componente reutilizable configurable por contexto. Límites: 5 MB y 20,000 registros.

## Gestión de usuarios

**Administración → Usuarios** o `api/usuarios` (solo administrador): búsqueda por usuario, nombre o carnet, filtro por rol, paginación, alta, edición, restablecimiento de contraseña y eliminación. Reglas en `UserService`: usuario único, estudiantes vinculados a un carnet existente y libre con usuario y contraseña temporal igual al carnet, contraseñas de 8+ caracteres con letras, números y símbolos, cambio obligatorio tras cada contraseña temporal, no eliminarse a sí mismo y siempre al menos un administrador. La API de token rechaza con 403 las cuentas con contraseña temporal.

## Reportes PDF

| Reporte | Ruta | Acceso |
|---|---|---|
| Indicadores del Data Warehouse | `/reportes/indicadores` y por sección: `/aprobacion`, `/cohortes`, `/cuellos-botella`, `/actividad` | Coordinación, administración |
| Alertas de rezago | `/reportes/alertas` | Coordinación, administración |
| Expediente académico | `/reportes/expediente/{carnet}` | Staff o el propio estudiante |
| Comprobante de ingesta | `/reportes/ingestas/{id}` | Coordinación, administración |
| Benchmark B7 | `/reportes/benchmark` | Coordinación, administración |

`ReportService` (Core) arma los datos y `QuestPdfReportRenderer` (Infrastructure) los dibuja con el tema SIRAR y la fuente Saira incrustada.

## Variables de entorno

Ver `.env.example`. Ninguna credencial vive en el repositorio; en la nube se cargan como variables/secretos del proveedor.

## Despliegue en la nube (Render + Neon + Atlas)

1. **Neon** y **Atlas M0**: crear la base `sirar_db` y el clúster.
2. Carga inicial desde la raíz del monorepo con `NEON_URL=... ATLAS_URL=... ./scripts/init-cloud.sh` (omite `05`, el dw se carga desde la app).
3. **Render**: New → Blueprint con `render.yaml` (o Web Service → Docker, root `aplicacion`). Definir `ConnectionStrings__Postgres` (con `SSL Mode=Require`), `MongoDb__ConnectionString` y `Jwt__Key`. Health check: `/health`.
4. Entrar como `coordinador`: **Indicadores → Importar CSV** con `postgres/notas_historicas.csv`, luego **Actualizar indicadores** y **Generar alertas**.

Plan gratuito de Render: el servicio se suspende tras 15 min sin tráfico y tarda ~1 min en despertar; abrir la URL unos minutos antes de la defensa.

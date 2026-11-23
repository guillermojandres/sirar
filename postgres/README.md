# Módulo PostgreSQL - SIRAR

Base de datos relacional OLTP (10 entidades en 3FN) y Data Warehouse analítico (estrella: 4 dimensiones + 1 fact table). Incluye pipeline ETL con pseudonimización SHA256 y carga desde CSV histórico.

## Archivos

| Archivo | Descripción |
|---|---|
| `docker-compose.yml` | Despliegue standalone de PostgreSQL 16 Alpine |
| `01_schema_oltp.sql` | DDL de las 10 tablas OLTP con relación recursiva N:M |
| `02_schema_dw.sql` | DDL del esquema `dw` (dim_estudiante, dim_tiempo, dim_modulo, dim_carrera, fact_rendimiento) |
| `03_views_and_cubes.sql` | Vista materializada `dw.mv_resumen_rendimiento` para los 3 reportes del Coordinador |
| `04_seed_oltp.sql` | Pensum real IDS: 44 módulos, 42 prerrequisitos, 8 ciclos (2023-01 a 2026-02), 200 estudiantes y ~4,700 inscripciones simuladas ciclo por ciclo respetando prerrequisitos (determinístico) |
| `05_etl_load_dw.sql` | Pipeline ETL: dimensiones desde OLTP + hechos calificados desde OLTP (excluye CURSANDO) + carga CSV + refresh vista |
| `06_consultas_avanzadas_oltp.sql` | 6 consultas SQL avanzadas: ventana DENSE_RANK, vista vw_avance_estudiante, función fn_calcular_promedio_acumulado, subconsultas correlacionadas, CTE recursivo de impacto, análisis de riesgo R4+R5 |
| `notas_historicas.csv` | 500 calificaciones históricas de la cohorte 2022 (ciclos 2022-01 a 2023-02), anteriores al OLTP, como segunda fuente ETL |
| `generar_notas_historicas.py` | Generador determinístico del CSV histórico (`python3 generar_notas_historicas.py`) |

## Arranque Rápido

1. **Levantar PostgreSQL (primera vez):**
   ```bash
   cd postgres
   docker-compose up -d
   ```
   Los 6 scripts SQL se ejecutan automáticamente en orden (01→02→03→04→05→06) al iniciar el contenedor por primera vez.

2. **Verificar las tablas OLTP:**
   ```bash
   docker exec -it postgres-standalone-container psql -U postgres -d sirar_db -c "\dt"
   ```

3. **Verificar las tablas del DW:**
   ```bash
   docker exec -it postgres-standalone-container psql -U postgres -d sirar_db -c "\dt dw.*"
   ```

4. **Verificar conteos:**
   ```bash
   docker exec -it postgres-standalone-container psql -U postgres -d sirar_db -c "
     SELECT 'Modulos' AS entidad, COUNT(*) FROM Modulo
     UNION ALL SELECT 'Prerrequisitos', COUNT(*) FROM Prerrequisito
     UNION ALL SELECT 'Estudiantes', COUNT(*) FROM Estudiante
     UNION ALL SELECT 'Inscripciones', COUNT(*) FROM Inscripcion
     UNION ALL SELECT 'Calificaciones', COUNT(*) FROM Calificacion
     UNION ALL SELECT 'Hechos DW', COUNT(*) FROM dw.fact_rendimiento;
   "
   ```

5. **Consultar la vista materializada (reportes):**
   ```bash
   docker exec -it postgres-standalone-container psql -U postgres -d sirar_db -c "
     SELECT codigo_modulo, modulo, tasa_aprobacion, tasa_reprobacion, cantidad_dependientes
     FROM dw.mv_resumen_rendimiento
     ORDER BY tasa_reprobacion DESC
     LIMIT 10;
   "
   ```

6. **Consultar cuellos de botella:**
   ```bash
   docker exec -it postgres-standalone-container psql -U postgres -d sirar_db -c "
     SELECT codigo_modulo, modulo, tasa_reprobacion, cantidad_dependientes
     FROM dw.mv_resumen_rendimiento
     WHERE tasa_reprobacion > 30 AND cantidad_dependientes >= 3;
   "
   ```

7. **Verificar pseudonimización (no hay datos personales en dw):**
   ```bash
   docker exec -it postgres-standalone-container psql -U postgres -d sirar_db -c "
     SELECT * FROM dw.dim_estudiante LIMIT 5;
   "
   ```

## Consultas SQL Avanzadas (06)

Las consultas 2 y 3 crean objetos persistentes (vista y función). Las demás son consultas de demostración.

**Probar la vista de avance estudiantil (R5):**
```bash
docker exec -i postgres-standalone-container psql -U postgres -d sirar_db -c "
  SELECT carnet, estudiante, cohorte, modulos_aprobados, porcentaje_avance_carrera
  FROM vw_avance_estudiante ORDER BY porcentaje_avance_carrera DESC LIMIT 10;
"
```

**Probar la función de promedio acumulado:**
```bash
docker exec -i postgres-standalone-container psql -U postgres -d sirar_db -c "
  SELECT * FROM fn_calcular_promedio_acumulado('219024');
"
```

**Re-ejecutar todas las consultas avanzadas:**
```bash
docker exec -i postgres-standalone-container psql -U postgres -d sirar_db -f /docker-entrypoint-initdb.d/06_consultas_avanzadas_oltp.sql
```

## Re-ejecutar el ETL Manualmente

Si se modifican datos en el OLTP o el CSV y se necesita refrescar el DW:

```bash
docker exec -it postgres-standalone-container psql -U postgres -d sirar_db -f /docker-entrypoint-initdb.d/05_etl_load_dw.sql
```

**Alternativa PowerShell** (si el comando anterior falla por encoding):
```powershell
docker exec -i postgres-standalone-container psql -U postgres -d sirar_db -f /docker-entrypoint-initdb.d/05_etl_load_dw.sql
```

## Recrear desde Cero

Para eliminar todos los datos y reinicializar:

```bash
docker-compose down -v
docker-compose up -d
```

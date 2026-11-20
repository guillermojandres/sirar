-- ============================================================
-- SIRAR: Pipeline ETL — Carga del Data Warehouse
-- Archivo: 05_etl_load_dw.sql
-- Ejecutado automáticamente por docker-entrypoint-initdb.d
--   (después de 01-04, orden alfabético garantizado)
--
-- Fases:
--   1. Poblar dimensiones desde OLTP (pseudonimización SHA256)
--   2. Cargar hechos desde OLTP
--   3. Cargar hechos desde CSV histórico (staging)
--   4. Refrescar vista materializada
-- ============================================================

-- ===========================================
-- FASE 1: Poblar dimensiones desde OLTP
-- ===========================================

-- dim_carrera
INSERT INTO dw.dim_carrera (codigo, nombre)
SELECT codigo, nombre FROM Carrera
ON CONFLICT (codigo) DO UPDATE SET nombre = EXCLUDED.nombre;

-- dim_tiempo
INSERT INTO dw.dim_tiempo (anio, ciclo_codigo, ciclo_numero)
SELECT
    EXTRACT(YEAR FROM fecha_inicio)::INT,
    codigo,
    RIGHT(codigo, 2)::INT
FROM CicloAcademico
ON CONFLICT (ciclo_codigo) DO UPDATE SET
    anio = EXCLUDED.anio,
    ciclo_numero = EXCLUDED.ciclo_numero;

-- dim_modulo (con cantidad_dependientes calculado via CTE recursiva)
WITH RECURSIVE dependientes AS (
    SELECT prerrequisito_id AS origen_id, modulo_id AS dependiente_id
    FROM Prerrequisito
    UNION
    SELECT d.origen_id, p.modulo_id AS dependiente_id
    FROM dependientes d
    JOIN Prerrequisito p ON p.prerrequisito_id = d.dependiente_id
),
conteo AS (
    SELECT origen_id AS modulo_id, COUNT(DISTINCT dependiente_id) AS total
    FROM dependientes
    GROUP BY origen_id
)
INSERT INTO dw.dim_modulo (codigo, nombre, creditos, cantidad_dependientes)
SELECT m.codigo, m.nombre, m.creditos, COALESCE(c.total, 0)
FROM Modulo m
LEFT JOIN conteo c ON c.modulo_id = m.modulo_id
ON CONFLICT (codigo) DO UPDATE SET
    nombre = EXCLUDED.nombre,
    creditos = EXCLUDED.creditos,
    cantidad_dependientes = EXCLUDED.cantidad_dependientes;

-- dim_estudiante (pseudonimización: solo carnet_hash + cohorte, sin nombres)
INSERT INTO dw.dim_estudiante (carnet_hash, cohorte)
SELECT encode(sha256(carnet::bytea), 'hex'), cohorte
FROM Estudiante
ON CONFLICT (carnet_hash) DO UPDATE SET cohorte = EXCLUDED.cohorte;

-- ===========================================
-- FASE 2: Cargar hechos desde OLTP
-- ===========================================

INSERT INTO dw.fact_rendimiento
    (estudiante_key, modulo_key, tiempo_key, carrera_key,
     nota_final, es_aprobado, es_reprobado, es_retirado)
SELECT
    de.estudiante_key,
    dm.modulo_key,
    dt.tiempo_key,
    dc.carrera_key,
    cal.nota_final,
    CASE WHEN cal.estado_evaluacion = 'APROBADO'  THEN 1 ELSE 0 END,
    CASE WHEN cal.estado_evaluacion = 'REPROBADO' THEN 1 ELSE 0 END,
    CASE WHEN cal.estado_evaluacion = 'RETIRADO'  THEN 1 ELSE 0 END
FROM Inscripcion i
JOIN Calificacion    cal ON cal.inscripcion_id = i.inscripcion_id
JOIN Estudiante      e   ON e.estudiante_id    = i.estudiante_id
JOIN Modulo          m   ON m.modulo_id        = i.modulo_id
JOIN CicloAcademico  ca  ON ca.ciclo_id        = i.ciclo_id
JOIN Carrera         car ON car.carrera_id      = e.carrera_id
JOIN dw.dim_estudiante de ON de.carnet_hash = encode(sha256(e.carnet::bytea), 'hex')
JOIN dw.dim_modulo     dm ON dm.codigo      = m.codigo
JOIN dw.dim_tiempo     dt ON dt.ciclo_codigo = ca.codigo
JOIN dw.dim_carrera    dc ON dc.codigo       = car.codigo
-- grano: inscripción calificada (las que están en curso aún no tienen nota)
WHERE cal.estado_evaluacion <> 'CURSANDO'
ON CONFLICT (estudiante_key, modulo_key, tiempo_key) DO UPDATE SET
    nota_final  = EXCLUDED.nota_final,
    es_aprobado = EXCLUDED.es_aprobado,
    es_reprobado = EXCLUDED.es_reprobado,
    es_retirado = EXCLUDED.es_retirado;

-- ===========================================
-- FASE 3: Cargar hechos desde CSV histórico
-- ===========================================

CREATE TEMPORARY TABLE staging_notas (
    carnet_estudiante VARCHAR(10),
    cohorte INT,
    codigo_carrera VARCHAR(20),
    codigo_ciclo VARCHAR(10),
    codigo_modulo VARCHAR(15),
    nota_final NUMERIC(4,2),
    estado_evaluacion VARCHAR(15)
);

COPY staging_notas FROM '/data/notas_historicas.csv' CSV HEADER;

-- Dimensiones faltantes: ciclos históricos no presentes en OLTP (ej. 2023-01, 2023-02)
INSERT INTO dw.dim_tiempo (anio, ciclo_codigo, ciclo_numero)
SELECT DISTINCT
    LEFT(s.codigo_ciclo, 4)::INT,
    s.codigo_ciclo,
    RIGHT(s.codigo_ciclo, 2)::INT
FROM staging_notas s
WHERE NOT EXISTS (
    SELECT 1 FROM dw.dim_tiempo dt WHERE dt.ciclo_codigo = s.codigo_ciclo
)
ON CONFLICT (ciclo_codigo) DO NOTHING;

-- Dimensiones faltantes: estudiantes históricos no presentes en OLTP (ej. cohorte 2022)
INSERT INTO dw.dim_estudiante (carnet_hash, cohorte)
SELECT DISTINCT
    encode(sha256(s.carnet_estudiante::bytea), 'hex'),
    s.cohorte
FROM staging_notas s
WHERE NOT EXISTS (
    SELECT 1 FROM dw.dim_estudiante de
    WHERE de.carnet_hash = encode(sha256(s.carnet_estudiante::bytea), 'hex')
)
ON CONFLICT (carnet_hash) DO NOTHING;

-- Hechos desde CSV
INSERT INTO dw.fact_rendimiento
    (estudiante_key, modulo_key, tiempo_key, carrera_key,
     nota_final, es_aprobado, es_reprobado, es_retirado)
SELECT
    de.estudiante_key,
    dm.modulo_key,
    dt.tiempo_key,
    dc.carrera_key,
    s.nota_final,
    CASE WHEN s.estado_evaluacion = 'APROBADO'  THEN 1 ELSE 0 END,
    CASE WHEN s.estado_evaluacion = 'REPROBADO' THEN 1 ELSE 0 END,
    CASE WHEN s.estado_evaluacion = 'RETIRADO'  THEN 1 ELSE 0 END
FROM staging_notas s
JOIN dw.dim_estudiante de ON de.carnet_hash = encode(sha256(s.carnet_estudiante::bytea), 'hex')
JOIN dw.dim_modulo     dm ON dm.codigo      = s.codigo_modulo
JOIN dw.dim_tiempo     dt ON dt.ciclo_codigo = s.codigo_ciclo
JOIN dw.dim_carrera    dc ON dc.codigo       = s.codigo_carrera
ON CONFLICT (estudiante_key, modulo_key, tiempo_key) DO UPDATE SET
    nota_final  = EXCLUDED.nota_final,
    es_aprobado = EXCLUDED.es_aprobado,
    es_reprobado = EXCLUDED.es_reprobado,
    es_retirado = EXCLUDED.es_retirado;

DROP TABLE staging_notas;

-- ===========================================
-- FASE 4: Refrescar vista materializada
-- ===========================================

REFRESH MATERIALIZED VIEW dw.mv_resumen_rendimiento;

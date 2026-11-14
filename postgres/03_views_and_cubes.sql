-- ============================================================
-- SIRAR: Vista Materializada — Reportes Analíticos
-- Archivo: 03_views_and_cubes.sql
-- Ejecutado automáticamente por docker-entrypoint-initdb.d
--
-- Alimenta los 3 reportes del panel del Coordinador:
--   1. Tasa de aprobación por módulo
--   2. Evolución del promedio por cohorte (query directa a fact + dim_estudiante)
--   3. Módulos cuello de botella (tasa_reprobacion > 30% y cantidad_dependientes >= 3)
-- ============================================================

CREATE MATERIALIZED VIEW dw.mv_resumen_rendimiento AS
SELECT
    c.nombre                                                                    AS carrera,
    t.ciclo_codigo                                                              AS ciclo,
    m.codigo                                                                    AS codigo_modulo,
    m.nombre                                                                    AS modulo,
    m.cantidad_dependientes,
    COUNT(r.fact_id)                                                            AS total_inscritos,
    ROUND(AVG(r.nota_final), 2)                                                AS promedio_nota,
    SUM(r.es_aprobado)                                                          AS total_aprobados,
    SUM(r.es_reprobado)                                                         AS total_reprobados,
    ROUND((SUM(r.es_aprobado)::NUMERIC  / COUNT(r.fact_id)) * 100, 2)          AS tasa_aprobacion,
    ROUND((SUM(r.es_reprobado)::NUMERIC / COUNT(r.fact_id)) * 100, 2)          AS tasa_reprobacion
FROM dw.fact_rendimiento r
JOIN dw.dim_carrera     c ON r.carrera_key    = c.carrera_key
JOIN dw.dim_tiempo      t ON r.tiempo_key     = t.tiempo_key
JOIN dw.dim_modulo      m ON r.modulo_key     = m.modulo_key
GROUP BY c.nombre, t.ciclo_codigo, m.codigo, m.nombre, m.cantidad_dependientes
WITH NO DATA;

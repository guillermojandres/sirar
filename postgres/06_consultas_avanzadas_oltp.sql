-- ============================================================================
-- SIRAR — Parte A1: 6 Consultas SQL Avanzadas sobre el Esquema OLTP (public)
-- Archivo: 06_consultas_avanzadas_oltp.sql
-- Ejecutado automáticamente por docker-entrypoint-initdb.d
--
-- Objetos persistentes: vw_avance_estudiante (VIEW), fn_calcular_promedio_acumulado (FUNCTION)
-- Consultas de demostración: 1, 4, 5, 6 (salida visible en docker-compose logs)
-- ============================================================================


-- ----------------------------------------------------------------------------
-- CONSULTA 1: Función de Ventana (DENSE_RANK)
-- Ranking de estudiantes por promedio acumulado dentro de su cohorte.
-- ----------------------------------------------------------------------------
WITH promedios_estudiante AS (
    SELECT
        e.estudiante_id,
        e.carnet,
        e.nombre || ' ' || e.apellido AS nombre_completo,
        e.cohorte,
        COUNT(c.calificacion_id) AS modulos_evaluados,
        ROUND(AVG(c.nota_final), 2) AS promedio_acumulado
    FROM Estudiante e
    JOIN Inscripcion i ON i.estudiante_id = e.estudiante_id
    JOIN Calificacion c ON c.inscripcion_id = i.inscripcion_id
    WHERE c.estado_evaluacion IN ('APROBADO', 'REPROBADO')
    GROUP BY e.estudiante_id, e.carnet, e.nombre, e.apellido, e.cohorte
)
SELECT
    cohorte,
    DENSE_RANK() OVER (PARTITION BY cohorte ORDER BY promedio_acumulado DESC) AS posicion_cohorte,
    carnet,
    nombre_completo,
    modulos_evaluados,
    promedio_acumulado,
    ROUND(AVG(promedio_acumulado) OVER (PARTITION BY cohorte), 2) AS promedio_general_cohorte
FROM promedios_estudiante
ORDER BY cohorte DESC, posicion_cohorte ASC;


-- ----------------------------------------------------------------------------
-- CONSULTA 2: Vista Transaccional (vw_avance_estudiante)
-- Consolida el progreso curricular de cada estudiante (soporte Regla R5).
-- ----------------------------------------------------------------------------
CREATE OR REPLACE VIEW public.vw_avance_estudiante AS
WITH total_plan AS (
    SELECT plan_id, COUNT(*) AS total_modulos_plan, SUM(creditos) AS total_uv_plan
    FROM Modulo
    GROUP BY plan_id
)
SELECT
    e.estudiante_id,
    e.carnet,
    e.nombre || ' ' || e.apellido AS estudiante,
    e.cohorte,
    c.codigo AS codigo_carrera,
    tp.total_modulos_plan,
    COUNT(DISTINCT CASE WHEN cal.estado_evaluacion = 'APROBADO' THEN i.modulo_id END) AS modulos_aprobados,
    COUNT(DISTINCT CASE WHEN cal.estado_evaluacion = 'REPROBADO' THEN i.modulo_id END) AS modulos_reprobados,
    COUNT(DISTINCT CASE WHEN cal.estado_evaluacion = 'CURSANDO' THEN i.modulo_id END) AS modulos_cursando,
    COALESCE(SUM(CASE WHEN cal.estado_evaluacion = 'APROBADO' THEN m.creditos ELSE 0 END), 0) AS uv_aprobadas,
    ROUND(
        (COUNT(DISTINCT CASE WHEN cal.estado_evaluacion = 'APROBADO' THEN i.modulo_id END)::NUMERIC
        / NULLIF(tp.total_modulos_plan, 0)) * 100, 2
    ) AS porcentaje_avance_carrera
FROM Estudiante e
JOIN Carrera c ON c.carrera_id = e.carrera_id
JOIN PlanEstudio pe ON pe.carrera_id = c.carrera_id AND pe.estado = 'ACTIVO'
JOIN total_plan tp ON tp.plan_id = pe.plan_id
LEFT JOIN Inscripcion i ON i.estudiante_id = e.estudiante_id
LEFT JOIN Calificacion cal ON cal.inscripcion_id = i.inscripcion_id
LEFT JOIN Modulo m ON m.modulo_id = i.modulo_id
GROUP BY e.estudiante_id, e.carnet, e.nombre, e.apellido, e.cohorte, c.codigo, tp.total_modulos_plan;


-- ----------------------------------------------------------------------------
-- CONSULTA 3: Función Almacenada (fn_calcular_promedio_acumulado)
-- Calcula el CUM / promedio ponderado por UV y simple de un carnet.
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.fn_calcular_promedio_acumulado(p_carnet VARCHAR)
RETURNS TABLE (
    carnet_estudiante VARCHAR,
    nombre_estudiante TEXT,
    modulos_cursados BIGINT,
    uv_aprobadas BIGINT,
    promedio_simple NUMERIC(4,2),
    cum_ponderado_uv NUMERIC(4,2)
)
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN QUERY
    SELECT
        e.carnet,
        (e.nombre || ' ' || e.apellido)::TEXT,
        COUNT(cal.calificacion_id),
        COALESCE(SUM(CASE WHEN cal.estado_evaluacion = 'APROBADO' THEN m.creditos ELSE 0 END), 0),
        COALESCE(ROUND(AVG(cal.nota_final), 2), 0.00),
        COALESCE(
            ROUND(
                SUM(cal.nota_final * m.creditos) / NULLIF(SUM(m.creditos), 0),
            2),
        0.00)
    FROM Estudiante e
    LEFT JOIN Inscripcion i ON i.estudiante_id = e.estudiante_id
    LEFT JOIN Calificacion cal ON cal.inscripcion_id = i.inscripcion_id
        AND cal.estado_evaluacion IN ('APROBADO', 'REPROBADO')
    LEFT JOIN Modulo m ON m.modulo_id = i.modulo_id
    WHERE e.carnet = p_carnet
    GROUP BY e.carnet, e.nombre, e.apellido;
END;
$$;


-- ----------------------------------------------------------------------------
-- CONSULTA 4: Subconsultas Correlacionadas y Escalares
-- Módulos con tasa de reprobación superior al promedio global.
-- ----------------------------------------------------------------------------
SELECT
    m.codigo,
    m.nombre,
    m.ciclo_sugerido,
    (SELECT COUNT(*)
     FROM Inscripcion i2
     JOIN Calificacion c2 ON c2.inscripcion_id = i2.inscripcion_id
     WHERE i2.modulo_id = m.modulo_id) AS total_evaluaciones,
    (SELECT COUNT(*)
     FROM Inscripcion i3
     JOIN Calificacion c3 ON c3.inscripcion_id = i3.inscripcion_id
     WHERE i3.modulo_id = m.modulo_id AND c3.estado_evaluacion = 'REPROBADO') AS total_reprobados,
    ROUND(
        (SELECT COUNT(*)::NUMERIC FROM Inscripcion i4 JOIN Calificacion c4 ON c4.inscripcion_id = i4.inscripcion_id
         WHERE i4.modulo_id = m.modulo_id AND c4.estado_evaluacion = 'REPROBADO') * 100.0 /
        NULLIF((SELECT COUNT(*) FROM Inscripcion i5 JOIN Calificacion c5 ON c5.inscripcion_id = i5.inscripcion_id
                WHERE i5.modulo_id = m.modulo_id), 0),
    2) AS tasa_reprobacion_pct
FROM Modulo m
WHERE (
    SELECT COUNT(*)::NUMERIC FROM Inscripcion i6 JOIN Calificacion c6 ON c6.inscripcion_id = i6.inscripcion_id
    WHERE i6.modulo_id = m.modulo_id AND c6.estado_evaluacion = 'REPROBADO'
) / NULLIF((
    SELECT COUNT(*) FROM Inscripcion i7 JOIN Calificacion c7 ON c7.inscripcion_id = i7.inscripcion_id
    WHERE i7.modulo_id = m.modulo_id
), 0) > (
    SELECT COUNT(*) FILTER (WHERE estado_evaluacion = 'REPROBADO')::NUMERIC / NULLIF(COUNT(*), 0)
    FROM Calificacion
    WHERE estado_evaluacion IN ('APROBADO', 'REPROBADO')
)
ORDER BY tasa_reprobacion_pct DESC;


-- ----------------------------------------------------------------------------
-- CONSULTA 5: CTE Recursivo — Cadena de Impacto de Prerrequisitos
-- Detecta cuántos módulos posteriores bloquea cada módulo (soporte Regla R4).
-- ----------------------------------------------------------------------------
WITH RECURSIVE cadena_dependientes AS (
    SELECT
        p.prerrequisito_id AS modulo_raiz_id,
        p.modulo_id AS modulo_dependiente_id,
        1 AS nivel_profundidad
    FROM Prerrequisito p
    UNION ALL
    SELECT
        cd.modulo_raiz_id,
        p.modulo_id,
        cd.nivel_profundidad + 1
    FROM cadena_dependientes cd
    JOIN Prerrequisito p ON p.prerrequisito_id = cd.modulo_dependiente_id
    WHERE cd.nivel_profundidad < 15
)
SELECT
    m.codigo,
    m.nombre,
    m.ciclo_sugerido,
    COUNT(DISTINCT cd.modulo_dependiente_id) AS total_modulos_bloqueados_en_cadena,
    MAX(cd.nivel_profundidad) AS niveles_impacto
FROM Modulo m
LEFT JOIN cadena_dependientes cd ON cd.modulo_raiz_id = m.modulo_id
GROUP BY m.modulo_id, m.codigo, m.nombre, m.ciclo_sugerido
HAVING COUNT(DISTINCT cd.modulo_dependiente_id) >= 3
ORDER BY total_modulos_bloqueados_en_cadena DESC, m.ciclo_sugerido ASC;


-- ----------------------------------------------------------------------------
-- CONSULTA 6: Análisis de Riesgo Compuesto (Reglas R4 + R5)
-- Estudiantes con materias reprobadas críticas y avance < 70%.
-- Depende de vw_avance_estudiante (Consulta 2).
-- ----------------------------------------------------------------------------
SELECT
    va.carnet,
    va.estudiante,
    va.cohorte,
    va.modulos_aprobados,
    va.porcentaje_avance_carrera,
    STRING_AGG(DISTINCT m.codigo || ' (' || m.nombre || ')', ', ') AS modulos_reprobados_criticos
FROM public.vw_avance_estudiante va
JOIN Inscripcion i ON i.estudiante_id = va.estudiante_id
JOIN Calificacion cal ON cal.inscripcion_id = i.inscripcion_id AND cal.estado_evaluacion = 'REPROBADO'
JOIN Modulo m ON m.modulo_id = i.modulo_id
WHERE va.porcentaje_avance_carrera < 70.00
  AND NOT EXISTS (
      SELECT 1
      FROM Inscripcion i2
      JOIN Calificacion cal2 ON cal2.inscripcion_id = i2.inscripcion_id
      WHERE i2.estudiante_id = va.estudiante_id
        AND i2.modulo_id = i.modulo_id
        AND cal2.estado_evaluacion = 'APROBADO'
  )
GROUP BY va.carnet, va.estudiante, va.cohorte, va.modulos_aprobados, va.porcentaje_avance_carrera
ORDER BY va.porcentaje_avance_carrera ASC;

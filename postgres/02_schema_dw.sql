-- ============================================================
-- SIRAR: Esquema Data Warehouse — Modelo en Estrella
-- Archivo: 02_schema_dw.sql
-- Ejecutado automáticamente por docker-entrypoint-initdb.d
--
-- 4 Dimensiones + 1 Tabla de Hechos
-- Restricciones UNIQUE para soporte de UPSERT en el ETL
-- ============================================================

CREATE SCHEMA IF NOT EXISTS dw;

-- Dimensión: Estudiante (pseudonimizado)
CREATE TABLE dw.dim_estudiante (
    estudiante_key SERIAL PRIMARY KEY,
    carnet_hash VARCHAR(64) UNIQUE NOT NULL,
    cohorte INT NOT NULL
);

-- Dimensión: Tiempo (ciclos académicos)
CREATE TABLE dw.dim_tiempo (
    tiempo_key SERIAL PRIMARY KEY,
    anio INT NOT NULL,
    ciclo_codigo VARCHAR(10) UNIQUE NOT NULL,
    ciclo_numero INT NOT NULL
);

-- Dimensión: Módulo (con métrica de dependientes del grafo)
CREATE TABLE dw.dim_modulo (
    modulo_key SERIAL PRIMARY KEY,
    codigo VARCHAR(15) UNIQUE NOT NULL,
    nombre VARCHAR(150) NOT NULL,
    creditos INT NOT NULL,
    cantidad_dependientes INT NOT NULL DEFAULT 0
);

-- Dimensión: Carrera
CREATE TABLE dw.dim_carrera (
    carrera_key SERIAL PRIMARY KEY,
    codigo VARCHAR(20) UNIQUE NOT NULL,
    nombre VARCHAR(150) NOT NULL
);

-- Tabla de Hechos: Rendimiento (grano = 1 fila por inscripción calificada)
CREATE TABLE dw.fact_rendimiento (
    fact_id SERIAL PRIMARY KEY,
    estudiante_key INT NOT NULL REFERENCES dw.dim_estudiante(estudiante_key),
    modulo_key INT NOT NULL REFERENCES dw.dim_modulo(modulo_key),
    tiempo_key INT NOT NULL REFERENCES dw.dim_tiempo(tiempo_key),
    carrera_key INT NOT NULL REFERENCES dw.dim_carrera(carrera_key),
    nota_final NUMERIC(4,2),
    es_aprobado SMALLINT NOT NULL,
    es_reprobado SMALLINT NOT NULL,
    es_retirado SMALLINT NOT NULL,
    CONSTRAINT uq_fact_rendimiento UNIQUE (estudiante_key, modulo_key, tiempo_key)
);

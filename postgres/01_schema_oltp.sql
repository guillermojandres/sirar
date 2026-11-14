-- ============================================================
-- SIRAR: Esquema OLTP - 10 Entidades en 3FN
-- Archivo: 01_schema_oltp.sql
-- Ejecutado automáticamente por docker-entrypoint-initdb.d
-- ============================================================

-- 1. Carrera
CREATE TABLE Carrera (
    carrera_id SERIAL PRIMARY KEY,
    codigo VARCHAR(20) UNIQUE NOT NULL,
    nombre VARCHAR(150) NOT NULL
);

-- 2. PlanEstudio
CREATE TABLE PlanEstudio (
    plan_id SERIAL PRIMARY KEY,
    carrera_id INT NOT NULL REFERENCES Carrera(carrera_id),
    anio_inicio INT NOT NULL,
    estado VARCHAR(20) DEFAULT 'ACTIVO'
);

-- 3. CicloAcademico
CREATE TABLE CicloAcademico (
    ciclo_id SERIAL PRIMARY KEY,
    codigo VARCHAR(10) UNIQUE NOT NULL,
    fecha_inicio DATE NOT NULL,
    fecha_fin DATE NOT NULL
);

-- 4. Estudiante
CREATE TABLE Estudiante (
    estudiante_id SERIAL PRIMARY KEY,
    carnet VARCHAR(10) UNIQUE NOT NULL,
    nombre VARCHAR(100) NOT NULL,
    apellido VARCHAR(100) NOT NULL,
    carrera_id INT NOT NULL REFERENCES Carrera(carrera_id),
    cohorte INT NOT NULL
);

-- 5. Modulo
CREATE TABLE Modulo (
    modulo_id SERIAL PRIMARY KEY,
    plan_id INT NOT NULL REFERENCES PlanEstudio(plan_id),
    codigo VARCHAR(15) UNIQUE NOT NULL,
    nombre VARCHAR(150) NOT NULL,
    creditos INT NOT NULL,
    ciclo_sugerido INT NOT NULL
);

-- 6. Prerrequisito (Relación N:M Recursiva sobre Módulo)
CREATE TABLE Prerrequisito (
    modulo_id INT NOT NULL REFERENCES Modulo(modulo_id),
    prerrequisito_id INT NOT NULL REFERENCES Modulo(modulo_id),
    CONSTRAINT pk_prerrequisito PRIMARY KEY (modulo_id, prerrequisito_id),
    CONSTRAINT chk_no_autoreferencia CHECK (modulo_id <> prerrequisito_id)
);

-- 7. Inscripcion
CREATE TABLE Inscripcion (
    inscripcion_id SERIAL PRIMARY KEY,
    estudiante_id INT NOT NULL REFERENCES Estudiante(estudiante_id),
    modulo_id INT NOT NULL REFERENCES Modulo(modulo_id),
    ciclo_id INT NOT NULL REFERENCES CicloAcademico(ciclo_id),
    fecha_inscripcion DATE NOT NULL,
    CONSTRAINT uq_inscripcion_estudiante_modulo_ciclo UNIQUE (estudiante_id, modulo_id, ciclo_id)
);

-- 8. Calificacion (1:1 con Inscripcion)
CREATE TABLE Calificacion (
    calificacion_id SERIAL PRIMARY KEY,
    inscripcion_id INT UNIQUE NOT NULL REFERENCES Inscripcion(inscripcion_id),
    nota_final NUMERIC(4,2) CHECK (nota_final BETWEEN 0.00 AND 10.00),
    estado_evaluacion VARCHAR(20) NOT NULL CHECK (estado_evaluacion IN ('APROBADO', 'REPROBADO', 'CURSANDO', 'RETIRADO'))
);

-- 9. Usuario
CREATE TABLE Usuario (
    usuario_id SERIAL PRIMARY KEY,
    estudiante_id INT NULL REFERENCES Estudiante(estudiante_id),
    username VARCHAR(50) UNIQUE NOT NULL,
    password_hash VARCHAR(256) NOT NULL,
    rol VARCHAR(20) NOT NULL CHECK (rol IN ('ESTUDIANTE', 'COORDINADOR', 'ADMINISTRADOR'))
);

-- 10. Alerta
CREATE TABLE Alerta (
    alerta_id SERIAL PRIMARY KEY,
    estudiante_id INT NOT NULL REFERENCES Estudiante(estudiante_id),
    tipo_alerta VARCHAR(50) NOT NULL,
    nivel_riesgo VARCHAR(10) NOT NULL CHECK (nivel_riesgo IN ('BAJO', 'MEDIO', 'ALTO')),
    fecha_generacion TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    estado VARCHAR(20) DEFAULT 'PENDIENTE' CHECK (estado IN ('PENDIENTE', 'ATENDIDA'))
);

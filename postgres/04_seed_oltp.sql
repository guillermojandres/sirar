-- ============================================================
-- SIRAR: Datos de Prueba OLTP — Pensum Real IDS
-- Archivo: 04_seed_oltp.sql
-- Ejecutado automáticamente por docker-entrypoint-initdb.d
--
-- Fuente: Pensum oficial Ingeniería en Desarrollo de Software
--         ITCA-FEPADE, Guía Estudiantil 2027
--
-- Genera: 1 carrera, 1 plan, 6 ciclos académicos,
--         44 módulos reales, 42 prerrequisitos reales (DAG),
--         200 estudiantes, ~1220 inscripciones + calificaciones,
--         5 usuarios
-- ============================================================

-- =====================
-- Carrera y Plan
-- =====================
INSERT INTO Carrera (codigo, nombre) VALUES
('IDS', 'Ingeniería en Desarrollo de Software');

INSERT INTO PlanEstudio (carrera_id, anio_inicio, estado) VALUES
(1, 2027, 'ACTIVO');

-- =====================
-- 6 Ciclos Académicos
-- =====================
INSERT INTO CicloAcademico (codigo, fecha_inicio, fecha_fin) VALUES
('2024-01', '2024-01-15', '2024-06-15'),
('2024-02', '2024-07-15', '2024-12-15'),
('2025-01', '2025-01-15', '2025-06-15'),
('2025-02', '2025-07-15', '2025-12-15'),
('2026-01', '2026-01-15', '2026-06-15'),
('2026-02', '2026-07-15', '2026-12-15');

-- =====================
-- 44 Módulos — Pensum Real IDS (ITCA-FEPADE 2027)
-- Insertados en orden correlativo (1-44) para que modulo_id = N° correlativo
-- =====================
INSERT INTO Modulo (plan_id, codigo, nombre, creditos, ciclo_sugerido) VALUES
-- Ciclo I (5 módulos)
(1, 'COIDS0104', 'Desarrollo de Lógica de Programación',                          4, 1),
(1, 'COIDS0204', 'Diseño de Bases de Datos',                                      4, 1),
(1, 'COIDS0304', 'Inglés Básico I',                                               4, 1),
(1, 'COIDS0404', 'Matemática I',                                                  4, 1),
(1, 'COIDS0504', 'Dirección del Comportamiento Humano en el Ambiente Laboral',     3, 1),
-- Ciclo II (5 módulos)
(1, 'COIDS0604', 'Desarrollo de Aplicaciones de Escritorio',                       4, 2),
(1, 'COIDS0704', 'Arquitectura de Datos Integral',                                4, 2),
(1, 'COIDS0804', 'Inglés Básico II',                                              4, 2),
(1, 'COIDS0904', 'Física I',                                                      4, 2),
(1, 'COIDS1004', 'Matemática II',                                                 4, 2),
-- Ciclo III (4 módulos)
(1, 'COIDS1104', 'Programación Orientada a Objetos',                               4, 3),
(1, 'COIDS1204', 'Desarrollo de Funciones Avanzadas de Bases de Datos',            4, 3),
(1, 'COIDS1304', 'Inglés Intermedio I',                                            4, 3),
(1, 'COIDS1404', 'Matemática III',                                                4, 3),
-- Ciclo IV (4 módulos)
(1, 'COIDS1504', 'Manejo de Estructuras de Datos',                                4, 4),
(1, 'COIDS1604', 'Gestión de Datos para Inteligencia Artificial y Big Data',       4, 4),
(1, 'COIDS1704', 'Inglés Intermedio II',                                           4, 4),
(1, 'COIDS1804', 'Métodos Numéricos',                                             4, 4),
-- Ciclo V (4 módulos)
(1, 'COIDS1904', 'Tecnologías Web para la Creación de Interfaces Interactivas',    4, 5),
(1, 'COIDS2004', 'Análisis y Diseño de Sistema',                                  4, 5),
(1, 'COIDS2104', 'Inglés Avanzado I',                                             4, 5),
(1, 'COIDS2204', 'Probabilística y Estadística',                                  4, 5),
-- Ciclo VI (5 módulos)
(1, 'COIDS2304', 'Ingeniería Económica Aplicada a la Informática',                 4, 6),
(1, 'COIDS2404', 'Desarrollo de Páginas Web Activas',                             4, 6),
(1, 'COIDS2504', 'Configuración de Redes Informáticas',                           4, 6),
(1, 'COIDS2604', 'Inglés Avanzado II',                                            4, 6),
(1, 'COIDS2704', 'Interconexión de Dispositivos y Objetos Utilizando Internet de las Cosas', 4, 6),
-- Ciclo VII (4 módulos)
(1, 'COIDS2804', 'Aplicación de Técnicas de Ingeniería de Software',               4, 7),
(1, 'COIDS2904', 'Desarrollo Web Usando Software Libre',                          4, 7),
(1, 'COIDS3004', 'Configuración de Servidores para Implementación de Sistemas',    4, 7),
(1, 'COIDS3104', 'Desarrollo de Aplicaciones Móviles Básicas',                    4, 7),
-- Ciclo VIII (5 módulos)
(1, 'COIDS3204', 'Gestión de Recursos Humanos',                                   4, 8),
(1, 'COIDS3304', 'Desarrollo de Aplicaciones Multiplataforma',                    4, 8),
(1, 'COIDS3404', 'Transacciones Comerciales por Medios Electrónicos',             4, 8),
(1, 'COIDS3504', 'Desarrollo de Aplicaciones Móviles Avanzadas',                  4, 8),
(1, 'COIDS3604', 'Legislación y Regulación para la Era Digital',                  4, 8),
-- Ciclo IX (4 módulos)
(1, 'COIDS3704', 'Gestión de Seguridad en Sistemas Informáticos',                 4, 9),
(1, 'COIDS3804', 'Administración de Entornos en la Nube',                         4, 9),
(1, 'COIDS3904', 'Gestión de Calidad de Software',                                4, 9),
(1, 'COIDS4004', 'Formulación y Evaluación de Planes de Negocio',                 4, 9),
-- Ciclo X (4 módulos)
(1, 'COIDS4104', 'Gestión de Servidores Web',                                     4, 10),
(1, 'COIDS4204', 'Simulación de Modelos de Inteligencia Artificial para Predicción de Datos', 4, 10),
(1, 'COIDS4304', 'Gestión de Proyectos Informáticos',                             4, 10),
(1, 'COIDS4404', 'Metodología de Proyectos de Innovación',                        4, 10);

-- =====================
-- 42 Prerrequisitos Reales (Grafo Dirigido Acíclico)
-- Formato: (modulo_que_requiere, modulo_requerido)
-- modulo_id = N° correlativo del pensum (por orden de inserción)
-- =====================
INSERT INTO Prerrequisito (modulo_id, prerrequisito_id) VALUES
-- Ciclo II depende de Ciclo I
( 6,  1),  -- Desarrollo de Aplicaciones de Escritorio ← Desarrollo de Lógica de Programación
( 7,  2),  -- Arquitectura de Datos Integral ← Diseño de Bases de Datos
( 8,  3),  -- Inglés Básico II ← Inglés Básico I
( 9,  4),  -- Física I ← Matemática I
(10,  4),  -- Matemática II ← Matemática I
-- Ciclo III depende de Ciclo II
(11,  6),  -- POO ← Desarrollo de Aplicaciones de Escritorio
(12,  7),  -- Funciones Avanzadas de BD ← Arquitectura de Datos Integral
(13,  8),  -- Inglés Intermedio I ← Inglés Básico II
(14, 10),  -- Matemática III ← Matemática II
-- Ciclo IV depende de Ciclo III
(15, 11),  -- Estructuras de Datos ← POO
(16, 12),  -- Gestión de Datos IA/Big Data ← Funciones Avanzadas de BD
(17, 13),  -- Inglés Intermedio II ← Inglés Intermedio I
(18, 14),  -- Métodos Numéricos ← Matemática III
-- Ciclo V depende de ciclos anteriores
(19, 15),  -- Tecnologías Web Interfaces ← Estructuras de Datos
(20,  6),  -- Análisis y Diseño ← Desarrollo de Aplicaciones de Escritorio
(21, 17),  -- Inglés Avanzado I ← Inglés Intermedio II
(22, 18),  -- Probabilística y Estadística ← Métodos Numéricos
-- Ciclo VI depende de ciclos anteriores
(23, 18),  -- Ing. Económica ← Métodos Numéricos
(24, 19),  -- Páginas Web Activas ← Tecnologías Web Interfaces
(25,  1),  -- Redes Informáticas ← Desarrollo de Lógica de Programación
(26, 21),  -- Inglés Avanzado II ← Inglés Avanzado I
(27, 15),  -- IoT ← Estructuras de Datos
-- Ciclo VII depende de ciclos anteriores
(28, 20),  -- Técnicas de Ing. Software ← Análisis y Diseño
(29, 24),  -- Desarrollo Web Software Libre ← Páginas Web Activas
(30, 25),  -- Servidores ← Redes Informáticas
(31, 24),  -- Apps Móviles Básicas ← Páginas Web Activas
-- Ciclo VIII depende de ciclos anteriores
(32, 28),  -- Gestión RRHH ← Técnicas de Ing. Software
(33, 29),  -- Apps Multiplataforma ← Desarrollo Web Software Libre
(34, 29),  -- Transacciones Electrónicas ← Desarrollo Web Software Libre
(35, 21),  -- Apps Móviles Avanzadas ← Inglés Avanzado I
(36, 32),  -- Legislación Digital ← Gestión RRHH
-- Ciclo IX depende de ciclos anteriores (incluye prerrequisitos múltiples)
(37, 30),  -- Seguridad Sistemas ← Servidores
(37, 33),  -- Seguridad Sistemas ← Apps Multiplataforma
(38, 30),  -- Entornos en la Nube ← Servidores
(38, 34),  -- Entornos en la Nube ← Transacciones Electrónicas
(39, 35),  -- Calidad de Software ← Apps Móviles Avanzadas
(40, 36),  -- Planes de Negocio ← Legislación Digital
-- Ciclo X depende de ciclos anteriores (incluye prerrequisitos múltiples)
(41, 37),  -- Servidores Web ← Seguridad Sistemas
(42, 35),  -- Simulación IA ← Apps Móviles Avanzadas
(43, 39),  -- Gestión Proyectos ← Calidad de Software
(44, 37),  -- Metodología Innovación ← Seguridad Sistemas
(44, 39);  -- Metodología Innovación ← Calidad de Software

-- =====================
-- 200 Estudiantes (60 cohorte 2023, 80 cohorte 2024, 60 cohorte 2025)
-- =====================
DO $$
DECLARE
    v_nombres TEXT[] := ARRAY[
        'Carlos','María','José','Ana','Luis','Carmen','Miguel','Rosa','Pedro','Laura',
        'Diego','Elena','Rafael','Sofía','Fernando','Gabriela','Ricardo','Patricia','Alberto','Claudia'
    ];
    v_apellidos TEXT[] := ARRAY[
        'López','García','Martínez','Hernández','González','Rodríguez','Pérez','Sánchez','Ramírez','Torres',
        'Flores','Rivera','Gómez','Morales','Reyes','Cruz','Ortiz','Gutiérrez','Chávez','Ramos'
    ];
BEGIN
    INSERT INTO Estudiante (carnet, nombre, apellido, carrera_id, cohorte)
    SELECT
        '23' || LPAD(gs::text, 4, '0'),
        v_nombres[((gs - 1) % 20) + 1],
        v_apellidos[((gs * 7 - 1) % 20) + 1],
        1, 2023
    FROM generate_series(1, 60) AS gs;

    INSERT INTO Estudiante (carnet, nombre, apellido, carrera_id, cohorte)
    SELECT
        '24' || LPAD(gs::text, 4, '0'),
        v_nombres[((gs + 3 - 1) % 20) + 1],
        v_apellidos[((gs * 11 - 1) % 20) + 1],
        1, 2024
    FROM generate_series(1, 80) AS gs;

    INSERT INTO Estudiante (carnet, nombre, apellido, carrera_id, cohorte)
    SELECT
        '25' || LPAD(gs::text, 4, '0'),
        v_nombres[((gs + 9 - 1) % 20) + 1],
        v_apellidos[((gs * 13 - 1) % 20) + 1],
        1, 2025
    FROM generate_series(1, 60) AS gs;
END $$;

-- =====================
-- ~1220 Inscripciones + Calificaciones
--
-- Cohorte 2023: ciclo_sugerido 3-8 → ciclos 2024-01 a 2026-02 (7 inscripciones/est)
-- Cohorte 2024: ciclo_sugerido 1-6 → ciclos 2024-01 a 2026-02 (7 inscripciones/est)
-- Cohorte 2025: ciclo_sugerido 1-3 → ciclos 2025-01 a 2026-01 (4 inscripciones/est)
-- Total: 60×7 + 80×7 + 60×4 = 420 + 560 + 240 = 1220
--
-- Módulos difíciles (tasa reprobación ~35%):
--   COIDS0104 (id=1)  - Desarrollo de Lógica de Programación
--   COIDS1104 (id=11) - Programación Orientada a Objetos
--   COIDS1204 (id=12) - Desarrollo de Funciones Avanzadas de BD
--   COIDS1504 (id=15) - Manejo de Estructuras de Datos
-- =====================

CREATE TEMPORARY TABLE cohorte_ciclo_map (
    cohorte INT,
    ciclo_sugerido INT,
    ciclo_codigo VARCHAR(10)
);

INSERT INTO cohorte_ciclo_map VALUES
(2023, 3, '2024-01'), (2023, 4, '2024-02'), (2023, 5, '2025-01'),
(2023, 6, '2025-02'), (2023, 7, '2026-01'), (2023, 8, '2026-02'),
(2024, 1, '2024-01'), (2024, 2, '2024-02'), (2024, 3, '2025-01'),
(2024, 4, '2025-02'), (2024, 5, '2026-01'), (2024, 6, '2026-02'),
(2025, 1, '2025-01'), (2025, 2, '2025-02'), (2025, 3, '2026-01');

DO $$
DECLARE
    v_est RECORD;
    v_mod RECORD;
    v_ciclo_id INT;
    v_fecha_inicio DATE;
    v_nota NUMERIC(4,2);
    v_estado VARCHAR(20);
    v_rand DOUBLE PRECISION;
    v_insc_id INT;
    v_limit INT;
    v_start_cs INT;
    v_end_cs INT;
BEGIN
    FOR v_est IN SELECT estudiante_id, cohorte FROM Estudiante LOOP

        IF v_est.cohorte = 2023 THEN
            v_start_cs := 3; v_end_cs := 8; v_limit := 7;
        ELSIF v_est.cohorte = 2024 THEN
            v_start_cs := 1; v_end_cs := 6; v_limit := 7;
        ELSIF v_est.cohorte = 2025 THEN
            v_start_cs := 1; v_end_cs := 3; v_limit := 4;
        END IF;

        FOR v_mod IN
            SELECT m.modulo_id, m.ciclo_sugerido, m.codigo
            FROM Modulo m
            WHERE m.ciclo_sugerido BETWEEN v_start_cs AND v_end_cs
            ORDER BY random()
            LIMIT v_limit
        LOOP
            SELECT ca.ciclo_id, ca.fecha_inicio
            INTO v_ciclo_id, v_fecha_inicio
            FROM cohorte_ciclo_map ccm
            JOIN CicloAcademico ca ON ca.codigo = ccm.ciclo_codigo
            WHERE ccm.cohorte = v_est.cohorte
              AND ccm.ciclo_sugerido = v_mod.ciclo_sugerido;

            IF v_ciclo_id IS NULL THEN
                CONTINUE;
            END IF;

            INSERT INTO Inscripcion (estudiante_id, modulo_id, ciclo_id, fecha_inscripcion)
            VALUES (v_est.estudiante_id, v_mod.modulo_id, v_ciclo_id,
                    v_fecha_inicio + (random() * 14)::int)
            RETURNING inscripcion_id INTO v_insc_id;

            v_rand := random();

            IF v_mod.modulo_id IN (1, 11, 12, 15) THEN
                -- Módulos difíciles: ~55% APROBADO, ~35% REPROBADO, ~10% RETIRADO
                IF v_rand < 0.10 THEN
                    v_nota := 0.00;
                    v_estado := 'RETIRADO';
                ELSIF v_rand < 0.45 THEN
                    v_nota := round((random() * 5.99 + 1.00)::numeric, 2);
                    v_estado := 'REPROBADO';
                ELSE
                    v_nota := LEAST(round((random() * 3.00 + 7.00)::numeric, 2), 10.00);
                    v_estado := 'APROBADO';
                END IF;
            ELSE
                -- Módulos normales: ~70% APROBADO, ~20% REPROBADO, ~10% RETIRADO
                IF v_rand < 0.10 THEN
                    v_nota := 0.00;
                    v_estado := 'RETIRADO';
                ELSIF v_rand < 0.30 THEN
                    v_nota := round((random() * 5.99 + 1.00)::numeric, 2);
                    v_estado := 'REPROBADO';
                ELSE
                    v_nota := LEAST(round((random() * 3.00 + 7.00)::numeric, 2), 10.00);
                    v_estado := 'APROBADO';
                END IF;
            END IF;

            INSERT INTO Calificacion (inscripcion_id, nota_final, estado_evaluacion)
            VALUES (v_insc_id, v_nota, v_estado);

        END LOOP;
    END LOOP;
END $$;

DROP TABLE cohorte_ciclo_map;

-- =====================
-- 5 Usuarios de Prueba
-- password_hash = SHA256 placeholder (la app ASP.NET Core usa su propio hashing)
-- =====================
INSERT INTO Usuario (estudiante_id, username, password_hash, rol) VALUES
(NULL,  'admin',    encode(sha256('sirar2026'::bytea), 'hex'), 'ADMINISTRADOR'),
(NULL,  'coord1',   encode(sha256('sirar2026'::bytea), 'hex'), 'COORDINADOR'),
(NULL,  'coord2',   encode(sha256('sirar2026'::bytea), 'hex'), 'COORDINADOR'),
(61,    'est_2401',  encode(sha256('sirar2026'::bytea), 'hex'), 'ESTUDIANTE'),
(141,   'est_2501',  encode(sha256('sirar2026'::bytea), 'hex'), 'ESTUDIANTE');

-- ============================================================
-- SIRAR: Datos de Prueba OLTP — Pensum Real IDS
-- Archivo: 04_seed_oltp.sql
-- Ejecutado automáticamente por docker-entrypoint-initdb.d
--
-- Fuente: Pensum oficial Ingeniería en Desarrollo de Software
--         ITCA-FEPADE, Guía Estudiantil 2027
--
-- Genera: 1 carrera, 1 plan, 8 ciclos académicos (2023-01 a 2026-02),
--         44 módulos reales, 42 prerrequisitos reales (DAG),
--         200 estudiantes, inscripciones + calificaciones simuladas
--         ciclo por ciclo respetando prerrequisitos, 3 usuarios de personal
-- ============================================================

-- =====================
-- Carrera y Plan
-- =====================
INSERT INTO Carrera (codigo, nombre) VALUES
('IDS', 'Ingeniería en Desarrollo de Software');

INSERT INTO PlanEstudio (carrera_id, anio_inicio, estado) VALUES
(1, 2027, 'ACTIVO');

-- =====================
-- 8 Ciclos Académicos (la cohorte 2023 inicia en 2023-01)
-- =====================
INSERT INTO CicloAcademico (codigo, fecha_inicio, fecha_fin) VALUES
('2023-01', '2023-01-15', '2023-06-15'),
('2023-02', '2023-07-15', '2023-12-15'),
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
-- Carnet: 4 digitos pseudoaleatorios unicos + 2 ultimos digitos del anio de ingreso (066823 -> 2023)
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
        LPAD(((gs * 7919 + 1031) % 10000)::text, 4, '0') || '23',
        v_nombres[((gs - 1) % 20) + 1],
        v_apellidos[((gs * 7 - 1) % 20) + 1],
        1, 2023
    FROM generate_series(1, 60) AS gs;

    INSERT INTO Estudiante (carnet, nombre, apellido, carrera_id, cohorte)
    SELECT
        LPAD(((gs * 7919 + 4271) % 10000)::text, 4, '0') || '24',
        v_nombres[((gs + 3 - 1) % 20) + 1],
        v_apellidos[((gs * 11 - 1) % 20) + 1],
        1, 2024
    FROM generate_series(1, 80) AS gs;

    INSERT INTO Estudiante (carnet, nombre, apellido, carrera_id, cohorte)
    SELECT
        LPAD(((gs * 7919 + 6607) % 10000)::text, 4, '0') || '25',
        v_nombres[((gs + 9 - 1) % 20) + 1],
        v_apellidos[((gs * 13 - 1) % 20) + 1],
        1, 2025
    FROM generate_series(1, 60) AS gs;
END $$;

-- =====================
-- Inscripciones + Calificaciones: trayectoria simulada ciclo por ciclo
--
-- Cada estudiante avanza desde el primer ciclo de su cohorte hasta el ciclo vigente:
--   * Solo inscribe módulos con TODOS sus prerrequisitos aprobados en ciclos anteriores (R1)
--   * Prioriza recursar lo reprobado/retirado y luego el ciclo sugerido más bajo
--   * No adelanta módulos de un ciclo sugerido mayor a su ciclo de carrera
--   * El ciclo vigente (el más reciente) queda en estado CURSANDO, sin nota
--
-- Perfil determinístico por estudiante_id, (estudiante_id * 37) % 100,
-- compartido con mongo/seed_nosql_events.js:
--   < 30  DESTACADO  5 módulos por ciclo, aprueba ~95 %
--   < 75  REGULAR    4-5 módulos por ciclo, aprueba ~85 %
--   resto EN RIESGO  2-3 módulos por ciclo, aprueba ~60 %, a veces posterga recursar
--                    lo reprobado (queda bloqueado: regla R4)
-- Módulos difíciles (COIDS0104, COIDS1104, COIDS1204, COIDS1504): 20 puntos menos
-- de probabilidad de aprobar, para que aparezcan como cuellos de botella.
-- setseed fija la secuencia aleatoria: cada despliegue genera los mismos datos.
-- =====================

SELECT setseed(0.2026);

DO $$
DECLARE
    v_est RECORD;
    v_ciclo RECORD;
    v_mod RECORD;
    v_profile TEXT;
    v_load INT;
    v_semester INT;
    v_current_ciclo INT;
    v_pass DOUBLE PRECISION;
    v_withdraw DOUBLE PRECISION;
    v_approved INT[];
    v_failed INT[];
    v_cycle_approved INT[];
    v_cycle_failed INT[];
    v_insc_id INT;
    v_nota NUMERIC(4,2);
    v_estado VARCHAR(20);
BEGIN
    SELECT ciclo_id INTO v_current_ciclo FROM CicloAcademico ORDER BY fecha_inicio DESC LIMIT 1;

    FOR v_est IN SELECT estudiante_id, cohorte FROM Estudiante ORDER BY estudiante_id LOOP
        v_profile := CASE
            WHEN (v_est.estudiante_id * 37) % 100 < 30 THEN 'DESTACADO'
            WHEN (v_est.estudiante_id * 37) % 100 < 75 THEN 'REGULAR'
            ELSE 'RIESGO'
        END;
        v_approved := '{}';
        v_failed := '{}';
        v_semester := 0;

        FOR v_ciclo IN
            SELECT ciclo_id, fecha_inicio
            FROM CicloAcademico
            WHERE fecha_inicio >= make_date(v_est.cohorte, 1, 1)
            ORDER BY fecha_inicio
        LOOP
            v_semester := v_semester + 1;
            v_load := CASE v_profile
                WHEN 'DESTACADO' THEN 5
                WHEN 'REGULAR' THEN 4 + floor(random() * 2)::int
                ELSE 2 + floor(random() * 2)::int
            END;
            v_cycle_approved := '{}';
            v_cycle_failed := '{}';

            -- enrollable: not approved, every prerequisite approved before this cycle
            FOR v_mod IN
                SELECT m.modulo_id, m.codigo
                FROM Modulo m
                WHERE m.ciclo_sugerido <= v_semester
                  AND NOT (m.modulo_id = ANY (v_approved))
                  AND NOT EXISTS (
                      SELECT 1
                      FROM Prerrequisito p
                      WHERE p.modulo_id = m.modulo_id
                        AND NOT (p.prerrequisito_id = ANY (v_approved)))
                ORDER BY (m.modulo_id = ANY (v_failed) AND (v_profile <> 'RIESGO' OR random() < 0.5)) DESC,
                         m.ciclo_sugerido, random()
                LIMIT v_load
            LOOP
                INSERT INTO Inscripcion (estudiante_id, modulo_id, ciclo_id, fecha_inscripcion)
                VALUES (v_est.estudiante_id, v_mod.modulo_id, v_ciclo.ciclo_id,
                        v_ciclo.fecha_inicio + (random() * 14)::int)
                RETURNING inscripcion_id INTO v_insc_id;

                IF v_ciclo.ciclo_id = v_current_ciclo THEN
                    v_nota := NULL;
                    v_estado := 'CURSANDO';
                ELSE
                    v_pass := CASE v_profile WHEN 'DESTACADO' THEN 0.95 WHEN 'REGULAR' THEN 0.85 ELSE 0.60 END
                        - CASE WHEN v_mod.codigo IN ('COIDS0104', 'COIDS1104', 'COIDS1204', 'COIDS1504') THEN 0.20 ELSE 0 END;
                    v_withdraw := CASE WHEN v_profile = 'RIESGO' THEN 0.08 ELSE 0.03 END;

                    IF random() < v_withdraw THEN
                        v_nota := 0.00;
                        v_estado := 'RETIRADO';
                    ELSIF random() < v_pass THEN
                        v_nota := CASE v_profile
                            WHEN 'DESTACADO' THEN round((8.00 + random() * 2.00)::numeric, 2)
                            ELSE round((7.00 + random() * 3.00)::numeric, 2)
                        END;
                        v_estado := 'APROBADO';
                    ELSE
                        v_nota := round((2.00 + random() * 4.99)::numeric, 2);
                        v_estado := 'REPROBADO';
                    END IF;
                END IF;

                INSERT INTO Calificacion (inscripcion_id, nota_final, estado_evaluacion)
                VALUES (v_insc_id, CASE WHEN v_nota IS NULL THEN NULL ELSE LEAST(v_nota, 10.00) END, v_estado);

                IF v_estado = 'APROBADO' THEN
                    v_cycle_approved := v_cycle_approved || v_mod.modulo_id;
                ELSIF v_estado IN ('REPROBADO', 'RETIRADO') THEN
                    v_cycle_failed := v_cycle_failed || v_mod.modulo_id;
                END IF;
            END LOOP;

            -- results unlock modules only from the next cycle
            v_approved := v_approved || v_cycle_approved;
            v_failed := ARRAY(
                SELECT unnest(v_failed || v_cycle_failed)
                EXCEPT
                SELECT unnest(v_approved));
        END LOOP;
    END LOOP;
END $$;

-- =====================
-- 3 Usuarios de personal
-- password_hash = SHA256 placeholder (la app ASP.NET Core usa su propio hashing)
-- Los estudiantes reciben su usuario al iniciar la app: usuario = carnet, contrasena temporal = carnet
-- =====================
INSERT INTO Usuario (estudiante_id, username, password_hash, rol) VALUES
(NULL,  'admin',    encode(sha256('sirar2026'::bytea), 'hex'), 'ADMINISTRADOR'),
(NULL,  'coord1',   encode(sha256('sirar2026'::bytea), 'hex'), 'COORDINADOR'),
(NULL,  'coord2',   encode(sha256('sirar2026'::bytea), 'hex'), 'COORDINADOR');

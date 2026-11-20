-- ============================================================================
-- SIRAR - App extensions (idempotent)
-- Parameters, alert tracking columns and access audit log
-- ============================================================================

CREATE TABLE IF NOT EXISTS parametro_sistema (
    clave VARCHAR(40) PRIMARY KEY,
    valor NUMERIC(10,2) NOT NULL,
    descripcion VARCHAR(200)
);

INSERT INTO parametro_sistema (clave, valor, descripcion) VALUES
    ('NOTA_MINIMA', 7.00, 'R2: nota minima de aprobacion'),
    ('UMBRAL_BLOQUEO', 3, 'R4: modulos bloqueados (directa o indirectamente) para generar alerta'),
    ('PORCENTAJE_AVANCE', 70, 'R5: porcentaje minimo de modulos esperados para su ciclo'),
    ('UMBRAL_ACTIVIDAD_MIN', 60, 'R6: minutos semanales minimos en el aula virtual'),
    ('SEMANAS_ACTIVIDAD', 4, 'R6: semanas evaluadas'),
    ('RIESGO_MEDIO_REGLAS', 1, 'R7: reglas activas para riesgo medio'),
    ('RIESGO_ALTO_REGLAS', 2, 'R7: reglas activas para riesgo alto')
ON CONFLICT (clave) DO NOTHING;

ALTER TABLE alerta ADD COLUMN IF NOT EXISTS detalle TEXT;
ALTER TABLE alerta ADD COLUMN IF NOT EXISTS reglas_activas INT;
ALTER TABLE alerta ADD COLUMN IF NOT EXISTS fecha_atencion TIMESTAMP;
ALTER TABLE alerta ADD COLUMN IF NOT EXISTS atendida_por INT REFERENCES usuario(usuario_id);
ALTER TABLE alerta ADD COLUMN IF NOT EXISTS observacion TEXT;

CREATE INDEX IF NOT EXISTS ix_alerta_estado ON alerta (estado);
CREATE INDEX IF NOT EXISTS ix_alerta_estudiante ON alerta (estudiante_id);

CREATE TABLE IF NOT EXISTS auditoria_acceso (
    auditoria_id BIGSERIAL PRIMARY KEY,
    usuario VARCHAR(50),
    accion VARCHAR(20) NOT NULL,
    ruta VARCHAR(300) NOT NULL,
    ip VARCHAR(64),
    codigo_estado INT NOT NULL,
    fecha TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS ix_auditoria_fecha ON auditoria_acceso (fecha DESC);

CREATE TABLE IF NOT EXISTS ingesta_historica (
    ingesta_id SERIAL PRIMARY KEY,
    nombre_archivo VARCHAR(200) NOT NULL,
    usuario VARCHAR(50),
    fecha TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    filas_totales INT NOT NULL,
    filas_cargadas INT NOT NULL,
    filas_rechazadas INT NOT NULL,
    hechos_dw INT NOT NULL,
    duracion_ms BIGINT NOT NULL,
    detalle_rechazos TEXT
);

CREATE INDEX IF NOT EXISTS ix_ingesta_fecha ON ingesta_historica (fecha DESC);

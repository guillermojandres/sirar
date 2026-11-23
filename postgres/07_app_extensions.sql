-- app extensions, idempotent

CREATE TABLE IF NOT EXISTS parametro_sistema (
    clave VARCHAR(40) PRIMARY KEY,
    valor NUMERIC(10,2) NOT NULL,
    descripcion VARCHAR(200)
);

INSERT INTO parametro_sistema (clave, valor, descripcion) VALUES
    ('NOTA_MINIMA', 7.00, 'Nota mínima de aprobación'),
    ('UMBRAL_BLOQUEO', 3, 'Módulos bloqueados para generar alerta'),
    ('PORCENTAJE_AVANCE', 70, 'Porcentaje mínimo de avance esperado'),
    ('UMBRAL_ACTIVIDAD_MIN', 60, 'Minutos semanales mínimos en el aula virtual'),
    ('SEMANAS_ACTIVIDAD', 4, 'Semanas de actividad evaluadas'),
    ('RIESGO_MEDIO_REGLAS', 1, 'Criterios activos para riesgo medio'),
    ('RIESGO_ALTO_REGLAS', 2, 'Criterios activos para riesgo alto')
ON CONFLICT (clave) DO UPDATE SET descripcion = EXCLUDED.descripcion;

ALTER TABLE usuario ADD COLUMN IF NOT EXISTS debe_cambiar_contrasena BOOLEAN NOT NULL DEFAULT FALSE;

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

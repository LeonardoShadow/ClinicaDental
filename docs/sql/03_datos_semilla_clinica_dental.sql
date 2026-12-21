-- ============================================================================
-- 03_datos_semilla_clinica_dental.sql
-- Datos Ficticios Semilla 100% Idempotentes para Pruebas Funcionales y Reportes
-- Requiere haber ejecutado:
--   1) schema_clinica_dental(opcion6).sql
--   2) 02_reportes_vistas_clinica_dental.sql
-- ============================================================================

BEGIN;

-- ============================================================================
-- 1. USUARIOS Y ROLES (UUIDs determinísticos para pruebas reproducibles)
--    NOTA: Reemplazar los password_hash con el hash real de tu PasswordHasher/BCrypt en .NET
-- ============================================================================
INSERT INTO seguridad.cuentas_usuario (
    id, email, password_hash, nombre_mostrar, telefono, email_verificado, activo
) VALUES
    ('10000000-0000-4000-8000-000000000001', 'oscar.cavero@clinicadental.bo',   '$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.OSCAR.CAVERO.000001',   'Dr. Oscar Cavero',    '+591 71000001', TRUE, TRUE),
    ('10000000-0000-4000-8000-000000000002', 'noemi.flores@clinicadental.bo',   '$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.NOEMI.FLORES.000002',   'Dra. Noemí Flores',   '+591 71000002', TRUE, TRUE),
    ('10000000-0000-4000-8000-000000000003', 'gabriela.rojas@clinicadental.bo', '$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.GABRIELA.ROJ.000003',   'Dra. Gabriela Rojas', '+591 71000003', TRUE, TRUE),
    ('10000000-0000-4000-8000-000000000004', 'secretaria@clinicadental.bo',     '$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.SECRETARIA.000004',     'Laura Méndez',        '+591 71000004', TRUE, TRUE),
    ('10000000-0000-4000-8000-000000000005', 'maria.lopez@ejemplo.bo',          '$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.MARIA.LOPEZ.000005',    'María López',         '+591 72000005', TRUE, TRUE),
    ('10000000-0000-4000-8000-000000000006', 'jorge.perez@ejemplo.bo',          '$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.JORGE.PEREZ.000006',    'Jorge Pérez',         '+591 72000006', TRUE, TRUE),
    ('10000000-0000-4000-8000-000000000007', 'ana.vargas@ejemplo.bo',           '$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.ANA.VARGAS.000007',     'Ana Vargas',          '+591 72000007', TRUE, TRUE),
    ('10000000-0000-4000-8000-000000000008', 'carlos.rojas@ejemplo.bo',         '$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.CARLOS.ROJAS.000008',   'Carlos Rojas',        '+591 72000008', TRUE, TRUE)
ON CONFLICT (id) DO NOTHING;

-- Dr. Oscar Cavero asume doble rol: ODONTOLOGO + ADMINISTRADOR (Sec. 3 y Sec. 22 Consigna)
INSERT INTO seguridad.usuario_roles (usuario_id, rol_id, asignado_por)
SELECT v.usuario_id, r.id, '10000000-0000-4000-8000-000000000001'::UUID
  FROM (VALUES
      ('10000000-0000-4000-8000-000000000001'::UUID, 'ODONTOLOGO'),
      ('10000000-0000-4000-8000-000000000001'::UUID, 'ADMINISTRADOR'),
      ('10000000-0000-4000-8000-000000000002'::UUID, 'ODONTOLOGO'),
      ('10000000-0000-4000-8000-000000000003'::UUID, 'ODONTOLOGO'),
      ('10000000-0000-4000-8000-000000000004'::UUID, 'SECRETARIA'),
      ('10000000-0000-4000-8000-000000000005'::UUID, 'PACIENTE'),
      ('10000000-0000-4000-8000-000000000006'::UUID, 'PACIENTE'),
      ('10000000-0000-4000-8000-000000000007'::UUID, 'PACIENTE'),
      ('10000000-0000-4000-8000-000000000008'::UUID, 'PACIENTE')
  ) AS v(usuario_id, rol_codigo)
  JOIN seguridad.roles r ON r.codigo = v.rol_codigo
ON CONFLICT DO NOTHING;

-- ============================================================================
-- 2. PORTAL PÚBLICO, ESPECIALIDADES, PERSONAL Y PROFESIONALES
-- ============================================================================
INSERT INTO operacion.contenido_portal (id, clave, titulo, contenido, orden, updated_by) VALUES
    ('15000000-0000-4000-8000-000000000001', 'BIENVENIDA', 'Tu sonrisa en manos expertas',
     'Reserva tu cita odontológica en línea de forma rápida, segura y eligiendo el horario disponible con tu profesional de preferencia.', 1, '10000000-0000-4000-8000-000000000001'),
    ('15000000-0000-4000-8000-000000000002', 'ODONTOPEDIATRIA', 'Especialistas en Odontología Infantil',
     'Contamos con atención especializada para niños y adolescentes con la Dra. Gabriela Rojas. Los padres o tutores pueden registrar a sus hijos y agendar sus controles desde el portal.', 2, '10000000-0000-4000-8000-000000000001')
ON CONFLICT (id) DO NOTHING;

INSERT INTO operacion.especialidades (codigo, nombre, es_pediatrica, descripcion) VALUES
    ('ODONTOLOGIA_GENERAL', 'Odontología General', FALSE, 'Diagnóstico, prevención, limpiezas, restauraciones y extracciones simples para adultos'),
    ('ODONTOPEDIATRIA',     'Odontopediatría',     TRUE,  'Prevención, sellados, fluorización y tratamientos restaurativos especializados para niños')
ON CONFLICT (codigo) DO NOTHING;

INSERT INTO operacion.empleados (
    id, usuario_id, nombres, apellidos, documento_identidad, cargo, telefono, fecha_ingreso, created_by
) VALUES
    ('20000000-0000-4000-8000-000000000001', '10000000-0000-4000-8000-000000000001', 'Oscar',    'Cavero', 'CI-4001001', 'Odontólogo Director / Administrador', '+591 71000001', '2022-01-10', '10000000-0000-4000-8000-000000000001'),
    ('20000000-0000-4000-8000-000000000002', '10000000-0000-4000-8000-000000000002', 'Noemí',    'Flores', 'CI-4001002', 'Odontóloga General',                  '+591 71000002', '2022-06-01', '10000000-0000-4000-8000-000000000001'),
    ('20000000-0000-4000-8000-000000000003', '10000000-0000-4000-8000-000000000003', 'Gabriela', 'Rojas',  'CI-4001003', 'Odontopediatra',                      '+591 71000003', '2023-02-15', '10000000-0000-4000-8000-000000000001'),
    ('20000000-0000-4000-8000-000000000004', '10000000-0000-4000-8000-000000000004', 'Laura',    'Méndez', 'CI-4001004', 'Secretaria / Recepcionista',          '+591 71000004', '2023-03-01', '10000000-0000-4000-8000-000000000001')
ON CONFLICT (id) DO NOTHING;

INSERT INTO operacion.profesionales (
    id, empleado_id, especialidad_principal_id, matricula_profesional, biografia, color_agenda, visible_portal, created_by
)
SELECT
    v.id, v.empleado_id, esp.id, v.matricula, v.bio, v.color, TRUE, '10000000-0000-4000-8000-000000000001'::UUID
  FROM (VALUES
      ('30000000-0000-4000-8000-000000000001'::UUID, '20000000-0000-4000-8000-000000000001'::UUID, 'ODONTOLOGIA_GENERAL', 'MAT-OD-1001', 'Cirujano Dentista con más de 10 años de experiencia en odontología general y estética dental.', '#2563EB'),
      ('30000000-0000-4000-8000-000000000002'::UUID, '20000000-0000-4000-8000-000000000002'::UUID, 'ODONTOLOGIA_GENERAL', 'MAT-OD-1002', 'Especialista en prevención, profilaxis, restauraciones estéticas y salud bucal integral.',        '#0D9488'),
      ('30000000-0000-4000-8000-000000000003'::UUID, '20000000-0000-4000-8000-000000000003'::UUID, 'ODONTOPEDIATRIA',     'MAT-OD-1003', 'Odontopediatra dedicada al cuidado dental infantil preventivo y restaurativo.',                  '#EC4899')
  ) AS v(id, empleado_id, esp_cod, matricula, bio, color)
  JOIN operacion.especialidades esp ON esp.codigo = v.esp_cod
ON CONFLICT (id) DO NOTHING;

INSERT INTO operacion.profesional_especialidades (profesional_id, especialidad_id, created_by)
SELECT pr.id, pr.especialidad_principal_id, '10000000-0000-4000-8000-000000000001'::UUID
  FROM operacion.profesionales pr
ON CONFLICT DO NOTHING;

-- ============================================================================
-- 3. CATÁLOGO DE 10 SERVICIOS OFICIALES (Sección 4.1 Consigna) Y HABILITACIONES
-- ============================================================================
INSERT INTO operacion.servicios_odontologicos (
    id, codigo, nombre, descripcion, area_atencion, duracion_minutos, precio_referencial, requiere_consentimiento, created_by
) VALUES
    ('40000000-0000-4000-8000-000000000001', 'SER-01', 'Consulta odontológica',        'Evaluación inicial, diagnóstico general y plan de tratamiento.',     'GENERAL',  30, 100.00, FALSE, '10000000-0000-4000-8000-000000000001'),
    ('40000000-0000-4000-8000-000000000002', 'SER-02', 'Limpieza dental',              'Profilaxis con ultrasonido y pulido dental completo.',               'GENERAL',  45, 180.00, FALSE, '10000000-0000-4000-8000-000000000001'),
    ('40000000-0000-4000-8000-000000000003', 'SER-03', 'Restauración dental',          'Obturación estética con resina fotocurable por pieza.',              'GENERAL',  45, 250.00, TRUE,  '10000000-0000-4000-8000-000000000001'),
    ('40000000-0000-4000-8000-000000000004', 'SER-04', 'Extracción dental simple',     'Exodoncia simple con anestesia local y control postoperatorio.',     'GENERAL',  45, 220.00, TRUE,  '10000000-0000-4000-8000-000000000001'),
    ('40000000-0000-4000-8000-000000000005', 'SER-05', 'Evaluación de salud bucal',    'Control preventivo periódico y detección temprana de caries.',       'GENERAL',  30,  80.00, FALSE, '10000000-0000-4000-8000-000000000001'),
    ('40000000-0000-4000-8000-000000000006', 'SER-06', 'Blanqueamiento dental',        'Aclaramiento dental clínico en consultorio.',                        'GENERAL',  60, 650.00, TRUE,  '10000000-0000-4000-8000-000000000001'),
    ('40000000-0000-4000-8000-000000000007', 'SER-07', 'Consulta odontopediátrica',    'Evaluación bucodental especializada para pacientes infantiles.',     'INFANTIL', 30, 120.00, TRUE,  '10000000-0000-4000-8000-000000000001'),
    ('40000000-0000-4000-8000-000000000008', 'SER-08', 'Aplicación de flúor infantil', 'Topicación preventiva de flúor en gel/barniz para niños.',           'INFANTIL', 20,  90.00, TRUE,  '10000000-0000-4000-8000-000000000001'),
    ('40000000-0000-4000-8000-000000000009', 'SER-09', 'Sellado de fosas y fisuras',   'Aplicación de sellante protector en molares temporales/permanentes.','INFANTIL', 30, 140.00, TRUE,  '10000000-0000-4000-8000-000000000001'),
    ('40000000-0000-4000-8000-000000000010', 'SER-10', 'Restauración dental infantil', 'Restauración conservadora en piezas temporales o permanentes.',      'INFANTIL', 45, 200.00, TRUE,  '10000000-0000-4000-8000-000000000001')
ON CONFLICT (id) DO NOTHING;

INSERT INTO operacion.profesional_servicios (profesional_id, servicio_id, habilitado, created_by)
SELECT pr.id, s.id, TRUE, '10000000-0000-4000-8000-000000000001'::UUID
  FROM operacion.profesionales pr
  JOIN operacion.especialidades esp ON esp.id = pr.especialidad_principal_id
  JOIN operacion.servicios_odontologicos s
    ON (esp.es_pediatrica = FALSE AND s.area_atencion = 'GENERAL')
    OR (esp.es_pediatrica = TRUE  AND s.area_atencion = 'INFANTIL')
ON CONFLICT DO NOTHING;

-- ============================================================================
-- 4. HORARIOS LABORALES (L-V 08:00-12:00 y 14:00-18:30; Sábados 08:30-12:30)
--    Y BLOQUEOS DE AGENDA (Feriado + Vacaciones)
-- ============================================================================
INSERT INTO operacion.horarios_laborales (
    id, profesional_id, dia_semana, hora_inicio, hora_fin, vigente_desde, created_by
)
SELECT
    ('45000000-0000-4000-8000-' || LPAD((p_idx * 100 + dia * 10 + turno)::TEXT, 12, '0'))::UUID,
    prof_id,
    dia,
    h_ini,
    h_fin,
    DATE '2025-01-01',
    '10000000-0000-4000-8000-000000000001'::UUID
FROM (VALUES
    (1, '30000000-0000-4000-8000-000000000001'::UUID),
    (2, '30000000-0000-4000-8000-000000000002'::UUID),
    (3, '30000000-0000-4000-8000-000000000003'::UUID)
) AS profs(p_idx, prof_id)
CROSS JOIN generate_series(1, 5) AS dia
CROSS JOIN (VALUES
    (1, TIME '08:00', TIME '12:00'),
    (2, TIME '14:00', TIME '18:30')
) AS turnos(turno, h_ini, h_fin)
ON CONFLICT (id) DO NOTHING;

INSERT INTO operacion.horarios_laborales (
    id, profesional_id, dia_semana, hora_inicio, hora_fin, vigente_desde, created_by
) VALUES
    ('45000000-0000-4000-8000-000000000261', '30000000-0000-4000-8000-000000000002', 6, TIME '08:30', TIME '12:30', DATE '2025-01-01', '10000000-0000-4000-8000-000000000001'),
    ('45000000-0000-4000-8000-000000000361', '30000000-0000-4000-8000-000000000003', 6, TIME '08:30', TIME '12:30', DATE '2025-01-01', '10000000-0000-4000-8000-000000000001')
ON CONFLICT (id) DO NOTHING;

INSERT INTO operacion.bloqueos_agenda (
    id, profesional_id, tipo_bloqueo, fecha_hora_inicio, fecha_hora_fin, motivo, created_by
) VALUES
    ('46000000-0000-4000-8000-000000000001', NULL,
     'FERIADO',    '2026-05-01 00:00:00-04', '2026-05-01 23:59:59-04', 'Feriado Nacional - Día del Trabajador',   '10000000-0000-4000-8000-000000000001'),
    ('46000000-0000-4000-8000-000000000002', '30000000-0000-4000-8000-000000000002',
     'VACACIONES', '2026-06-15 08:00:00-04', '2026-06-19 18:30:00-04', 'Vacaciones programadas Dra. Noemí Flores', '10000000-0000-4000-8000-000000000001')
ON CONFLICT (id) DO NOTHING;

-- ============================================================================
-- 5. PACIENTES (ADULTOS Y MENORES) + TUTORES + VÍNCULOS (RN-06)
-- ============================================================================
INSERT INTO operacion.pacientes (
    id, usuario_id, codigo_paciente, nombres, apellidos, documento_identidad,
    fecha_nacimiento, sexo, telefono, email, direccion, es_menor, created_by
) VALUES
    ('50000000-0000-4000-8000-000000000001', '10000000-0000-4000-8000-000000000005', 'PAC-2026-0001', 'María',     'López',   'CI-5001001', '1991-05-12', 'FEMENINO',  '+591 72000005', 'maria.lopez@ejemplo.bo',  'Av. Arce #120',     FALSE, '10000000-0000-4000-8000-000000000004'),
    ('50000000-0000-4000-8000-000000000002', '10000000-0000-4000-8000-000000000006', 'PAC-2026-0002', 'Jorge',     'Pérez',   'CI-5001002', '1988-11-03', 'MASCULINO', '+591 72000006', 'jorge.perez@ejemplo.bo',  'Calle España #45',  FALSE, '10000000-0000-4000-8000-000000000004'),
    ('50000000-0000-4000-8000-000000000003', '10000000-0000-4000-8000-000000000007', 'PAC-2026-0003', 'Ana',       'Vargas',  'CI-5001003', '1995-08-20', 'FEMENINO',  '+591 72000007', 'ana.vargas@ejemplo.bo',   'Zona Sur C/12 #88', FALSE, '10000000-0000-4000-8000-000000000004'),
    ('50000000-0000-4000-8000-000000000004', '10000000-0000-4000-8000-000000000008', 'PAC-2026-0004', 'Carlos',    'Rojas',   'CI-5001004', '1986-02-17', 'MASCULINO', '+591 72000008', 'carlos.rojas@ejemplo.bo', 'Av. América #310',  FALSE, '10000000-0000-4000-8000-000000000004'),
    ('50000000-0000-4000-8000-000000000005', NULL,                                   'PAC-2026-0005', 'Sofía',     'Morales', 'CI-9001005', '2018-03-14', 'FEMENINO',  NULL,            NULL,                      'Av. Arce #120',     TRUE,  '10000000-0000-4000-8000-000000000005'),
    ('50000000-0000-4000-8000-000000000006', NULL,                                   'PAC-2026-0006', 'Mateo',     'Pérez',   NULL,         '2020-07-22', 'MASCULINO', NULL,            NULL,                      'Calle España #45',  TRUE,  '10000000-0000-4000-8000-000000000006'),
    ('50000000-0000-4000-8000-000000000007', NULL,                                   'PAC-2026-0007', 'Valentina', 'Rojas',   NULL,         '2019-09-05', 'FEMENINO',  NULL,            NULL,                      'Av. América #310',  TRUE,  '10000000-0000-4000-8000-000000000008')
ON CONFLICT (id) DO NOTHING;

INSERT INTO operacion.tutores (
    id, usuario_id, paciente_id, nombres, apellidos, documento_identidad, telefono, email, direccion, created_by
) VALUES
    ('55000000-0000-4000-8000-000000000001', '10000000-0000-4000-8000-000000000005', '50000000-0000-4000-8000-000000000001', 'María',  'López', 'CI-5001001', '+591 72000005', 'maria.lopez@ejemplo.bo',  'Av. Arce #120',    '10000000-0000-4000-8000-000000000005'),
    ('55000000-0000-4000-8000-000000000002', '10000000-0000-4000-8000-000000000006', '50000000-0000-4000-8000-000000000002', 'Jorge',  'Pérez', 'CI-5001002', '+591 72000006', 'jorge.perez@ejemplo.bo',  'Calle España #45', '10000000-0000-4000-8000-000000000006'),
    ('55000000-0000-4000-8000-000000000003', '10000000-0000-4000-8000-000000000008', '50000000-0000-4000-8000-000000000004', 'Carlos', 'Rojas', 'CI-5001004', '+591 72000008', 'carlos.rojas@ejemplo.bo', 'Av. América #310', '10000000-0000-4000-8000-000000000008')
ON CONFLICT (id) DO NOTHING;

INSERT INTO operacion.paciente_tutores (
    paciente_id, tutor_id, parentesco, es_principal, autorizado_reservas, autorizado_consentimiento, created_by
) VALUES
    ('50000000-0000-4000-8000-000000000005', '55000000-0000-4000-8000-000000000001', 'MADRE', TRUE, TRUE, TRUE, '10000000-0000-4000-8000-000000000005'),
    ('50000000-0000-4000-8000-000000000006', '55000000-0000-4000-8000-000000000002', 'PADRE', TRUE, TRUE, TRUE, '10000000-0000-4000-8000-000000000006'),
    ('50000000-0000-4000-8000-000000000007', '55000000-0000-4000-8000-000000000003', 'PADRE', TRUE, TRUE, TRUE, '10000000-0000-4000-8000-000000000008')
ON CONFLICT DO NOTHING;

-- ============================================================================
-- 6. CITAS (10 citas en días hábiles, validando triggers RN-01 a RN-06)
-- ============================================================================
INSERT INTO operacion.citas (
    id, codigo_reserva, paciente_id, tutor_id, profesional_id, servicio_id,
    fecha_hora_inicio, fecha_hora_fin, duracion_minutos, precio_acordado,
    canal_reserva, estado, es_atencion_infantil, motivo_consulta_inicial,
    motivo_cancelacion, confirmada_por, confirmada_en, llegada_en, cancelada_en, created_by
) VALUES
    ('60000000-0000-4000-8000-000000000001', 'CIT-2026-0001',
     '50000000-0000-4000-8000-000000000001', NULL,
     '30000000-0000-4000-8000-000000000001', '40000000-0000-4000-8000-000000000001',
     '2026-03-09 09:00:00-04', '2026-03-09 09:30:00-04', 30, 100.00,
     'WEB', 'FINALIZADA', FALSE, 'Sensibilidad en molar superior derecho',
     NULL, '10000000-0000-4000-8000-000000000004', '2026-03-08 15:00:00-04', '2026-03-09 08:50:00-04', NULL,
     '10000000-0000-4000-8000-000000000005'),

    ('60000000-0000-4000-8000-000000000002', 'CIT-2026-0002',
     '50000000-0000-4000-8000-000000000001', NULL,
     '30000000-0000-4000-8000-000000000001', '40000000-0000-4000-8000-000000000002',
     '2026-03-16 09:00:00-04', '2026-03-16 09:45:00-04', 45, 180.00,
     'PRESENCIAL', 'FINALIZADA', FALSE, 'Limpieza dental previa a restauración',
     NULL, '10000000-0000-4000-8000-000000000004', '2026-03-09 09:40:00-04', '2026-03-16 08:55:00-04', NULL,
     '10000000-0000-4000-8000-000000000004'),

    ('60000000-0000-4000-8000-000000000003', 'CIT-2026-0003',
     '50000000-0000-4000-8000-000000000001', NULL,
     '30000000-0000-4000-8000-000000000001', '40000000-0000-4000-8000-000000000003',
     '2026-03-23 15:00:00-04', '2026-03-23 15:45:00-04', 45, 250.00,
     'SEGUIMIENTO', 'FINALIZADA', FALSE, 'Restauración con resina pieza 24',
     NULL, '10000000-0000-4000-8000-000000000004', '2026-03-16 10:00:00-04', '2026-03-23 14:50:00-04', NULL,
     '10000000-0000-4000-8000-000000000001'),

    ('60000000-0000-4000-8000-000000000004', 'CIT-2026-0004',
     '50000000-0000-4000-8000-000000000005', '55000000-0000-4000-8000-000000000001',
     '30000000-0000-4000-8000-000000000003', '40000000-0000-4000-8000-000000000007',
     '2026-03-10 10:00:00-04', '2026-03-10 10:30:00-04', 30, 120.00,
     'WEB', 'FINALIZADA', TRUE, 'Control semestral odontopediátrico',
     NULL, '10000000-0000-4000-8000-000000000004', '2026-03-09 11:00:00-04', '2026-03-10 09:50:00-04', NULL,
     '10000000-0000-4000-8000-000000000005'),

    ('60000000-0000-4000-8000-000000000005', 'CIT-2026-0005',
     '50000000-0000-4000-8000-000000000006', '55000000-0000-4000-8000-000000000002',
     '30000000-0000-4000-8000-000000000003', '40000000-0000-4000-8000-000000000008',
     '2026-04-07 10:00:00-04', '2026-04-07 10:20:00-04', 20, 90.00,
     'WEB', 'FINALIZADA', TRUE, 'Aplicación preventiva de flúor',
     NULL, '10000000-0000-4000-8000-000000000004', '2026-04-06 16:00:00-04', '2026-04-07 09:55:00-04', NULL,
     '10000000-0000-4000-8000-000000000006'),

    ('60000000-0000-4000-8000-000000000006', 'CIT-2026-0006',
     '50000000-0000-4000-8000-000000000003', NULL,
     '30000000-0000-4000-8000-000000000002', '40000000-0000-4000-8000-000000000002',
     '2026-04-08 09:00:00-04', '2026-04-08 09:45:00-04', 45, 180.00,
     'TELEFONICO', 'FINALIZADA', FALSE, 'Limpieza dental semestral',
     NULL, '10000000-0000-4000-8000-000000000004', '2026-04-07 10:00:00-04', '2026-04-08 08:55:00-04', NULL,
     '10000000-0000-4000-8000-000000000004'),

    ('60000000-0000-4000-8000-000000000007', 'CIT-2026-0007',
     '50000000-0000-4000-8000-000000000002', NULL,
     '30000000-0000-4000-8000-000000000002', '40000000-0000-4000-8000-000000000001',
     '2026-04-09 11:00:00-04', '2026-04-09 11:30:00-04', 30, 100.00,
     'WEB', 'CANCELADA', FALSE, 'Revisión general',
     'Viaje laboral imprevisto', NULL, NULL, NULL, '2026-04-08 14:00:00-04',
     '10000000-0000-4000-8000-000000000006'),

    ('60000000-0000-4000-8000-000000000008', 'CIT-2026-0008',
     '50000000-0000-4000-8000-000000000003', NULL,
     '30000000-0000-4000-8000-000000000001', '40000000-0000-4000-8000-000000000005',
     '2026-04-10 16:00:00-04', '2026-04-10 16:30:00-04', 30, 80.00,
     'PRESENCIAL', 'NO_ASISTIO', FALSE, 'Evaluación de control',
     NULL, '10000000-0000-4000-8000-000000000004', '2026-04-09 09:00:00-04', NULL, NULL,
     '10000000-0000-4000-8000-000000000004'),

    ('60000000-0000-4000-8000-000000000009', 'CIT-2026-0009',
     '50000000-0000-4000-8000-000000000007', '55000000-0000-4000-8000-000000000003',
     '30000000-0000-4000-8000-000000000003', '40000000-0000-4000-8000-000000000007',
     '2026-11-09 15:00:00-04', '2026-11-09 15:30:00-04', 30, 120.00,
     'WEB', 'CONFIRMADA', TRUE, 'Primera consulta odontopediátrica',
     NULL, '10000000-0000-4000-8000-000000000004', '2026-11-02 10:00:00-04', NULL, NULL,
     '10000000-0000-4000-8000-000000000008'),

    ('60000000-0000-4000-8000-000000000010', 'CIT-2026-0010',
     '50000000-0000-4000-8000-000000000002', NULL,
     '30000000-0000-4000-8000-000000000001', '40000000-0000-4000-8000-000000000006',
     '2026-11-10 10:00:00-04', '2026-11-10 11:00:00-04', 60, 650.00,
     'WEB', 'PENDIENTE', FALSE, 'Blanqueamiento dental estético',
     NULL, NULL, NULL, NULL, NULL,
     '10000000-0000-4000-8000-000000000006')
ON CONFLICT (id) DO NOTHING;

-- ============================================================================
-- 7. HISTORIA CLÍNICA, AUTORIZACIONES, CONSENTIMIENTOS, ATENCIONES Y EVOLUCIONES
-- ============================================================================
INSERT INTO clinico.expedientes_clinicos (
    id, paciente_id, numero_expediente, grupo_sanguineo, antecedentes_medicos,
    alergias, medicamentos_actuales, antecedentes_odontologicos, created_by
) VALUES
    ('70000000-0000-4000-8000-000000000001', '50000000-0000-4000-8000-000000000001', 'HC-2026-0001', 'O+', 'Sin enfermedades sistémicas declaradas', 'Ninguna conocida',  'Ninguno', 'Limpiezas periódicas anuales',     '10000000-0000-4000-8000-000000000001'),
    ('70000000-0000-4000-8000-000000000002', '50000000-0000-4000-8000-000000000005', 'HC-2026-0002', 'O+', 'Paciente pediátrica sana',               'Penicilina (leve)', 'Ninguno', 'Primera atención en esta clínica', '10000000-0000-4000-8000-000000000003'),
    ('70000000-0000-4000-8000-000000000003', '50000000-0000-4000-8000-000000000006', 'HC-2026-0003', 'A+', 'Sin antecedentes patológicos',           'Ninguna conocida',  'Ninguno', 'Aplicación previa de flúor',       '10000000-0000-4000-8000-000000000003'),
    ('70000000-0000-4000-8000-000000000004', '50000000-0000-4000-8000-000000000003', 'HC-2026-0004', 'B+', 'Sin enfermedades crónicas',              'Ninguna conocida',  'Ninguno', 'Ortodoncia finalizada hace 4 años','10000000-0000-4000-8000-000000000002')
ON CONFLICT (id) DO NOTHING;

INSERT INTO clinico.accesos_clinicos_autorizados (
    id, expediente_id, profesional_id, motivo_autorizacion, autorizado_por
) VALUES
    ('71000000-0000-4000-8000-000000000001', '70000000-0000-4000-8000-000000000001', '30000000-0000-4000-8000-000000000001', 'Odontólogo tratante asignado', '10000000-0000-4000-8000-000000000001'),
    ('71000000-0000-4000-8000-000000000002', '70000000-0000-4000-8000-000000000002', '30000000-0000-4000-8000-000000000003', 'Odontopediatra tratante',      '10000000-0000-4000-8000-000000000003'),
    ('71000000-0000-4000-8000-000000000003', '70000000-0000-4000-8000-000000000003', '30000000-0000-4000-8000-000000000003', 'Odontopediatra tratante',      '10000000-0000-4000-8000-000000000003'),
    ('71000000-0000-4000-8000-000000000004', '70000000-0000-4000-8000-000000000004', '30000000-0000-4000-8000-000000000002', 'Odontóloga tratante asignada', '10000000-0000-4000-8000-000000000002')
ON CONFLICT (id) DO NOTHING;

INSERT INTO clinico.consentimientos_informados (
    id, expediente_id, cita_id, tutor_id, profesional_id,
    tipo_procedimiento, detalle_autorizacion, autorizado, fecha_autorizacion, created_by
) VALUES
    ('72000000-0000-4000-8000-000000000001', '70000000-0000-4000-8000-000000000001', '60000000-0000-4000-8000-000000000003', NULL,
     '30000000-0000-4000-8000-000000000001', 'Restauración dental con anestesia local',
     'La paciente autoriza el procedimiento restaurativo en pieza 24 tras explicación de beneficios y cuidados.',
     TRUE, '2026-03-23 14:55:00-04', '10000000-0000-4000-8000-000000000001'),

    ('72000000-0000-4000-8000-000000000002', '70000000-0000-4000-8000-000000000002', '60000000-0000-4000-8000-000000000004', '55000000-0000-4000-8000-000000000001',
     '30000000-0000-4000-8000-000000000003', 'Atención odontopediátrica preventiva',
     'María López, madre de la menor Sofía Morales, autoriza evaluación clínica y sellado preventivo.',
     TRUE, '2026-03-10 09:55:00-04', '10000000-0000-4000-8000-000000000003'),

    ('72000000-0000-4000-8000-000000000003', '70000000-0000-4000-8000-000000000003', '60000000-0000-4000-8000-000000000005', '55000000-0000-4000-8000-000000000002',
     '30000000-0000-4000-8000-000000000003', 'Aplicación tópica de flúor infantil',
     'Jorge Pérez, padre del menor Mateo Pérez, autoriza fluorización preventiva.',
     TRUE, '2026-04-07 09:58:00-04', '10000000-0000-4000-8000-000000000003')
ON CONFLICT (id) DO NOTHING;

INSERT INTO clinico.atenciones_clinicas (
    id, expediente_id, cita_id, profesional_id, fecha_atencion,
    motivo_consulta, evaluacion_clinica, evolucion_observaciones,
    indicaciones_paciente, fecha_proxima_cita_sugerida, created_by
) VALUES
    ('73000000-0000-4000-8000-000000000001', '70000000-0000-4000-8000-000000000001', '60000000-0000-4000-8000-000000000001', '30000000-0000-4000-8000-000000000001',
     '2026-03-09 09:05:00-04', 'Sensibilidad al frío en cuadrante superior derecho',
     'Caries incipiente en piezas 16 y 36; caries moderada en premolar 24. Acumulación leve de cálculo.',
     'Paciente colaboradora; se planifica profilaxis y posterior restauración en 24.',
     'Uso de pasta desensibilizante y técnica de cepillado Bass.', '2026-03-16', '10000000-0000-4000-8000-000000000001'),

    ('73000000-0000-4000-8000-000000000002', '70000000-0000-4000-8000-000000000001', '60000000-0000-4000-8000-000000000003', '30000000-0000-4000-8000-000000000001',
     '2026-03-23 15:05:00-04', 'Restauración programada pieza 24',
     'Eliminación completa de tejido cariado en pieza 24 y restauración estética con resina compuesta.',
     'Evolución favorable, oclusión verificada sin interferencias.',
     'Evitar alimentos muy duros por 24 horas; control en 6 meses.', '2026-09-23', '10000000-0000-4000-8000-000000000001'),

    ('73000000-0000-4000-8000-000000000003', '70000000-0000-4000-8000-000000000002', '60000000-0000-4000-8000-000000000004', '30000000-0000-4000-8000-000000000003',
     '2026-03-10 10:05:00-04', 'Control odontopediátrico de rutina',
     'Dentición mixta acorde a la edad (8 años). Caries superficial en pieza temporal 55; primer molar permanente 16 sano con surcos profundos.',
     'Excelente adaptación conductual de la paciente.',
     'Cepillado supervisado dos veces al día con pasta fluorada infantil.', '2026-06-10', '10000000-0000-4000-8000-000000000003'),

    ('73000000-0000-4000-8000-000000000004', '70000000-0000-4000-8000-000000000003', '60000000-0000-4000-8000-000000000005', '30000000-0000-4000-8000-000000000003',
     '2026-04-07 10:02:00-04', 'Aplicación de flúor preventivo',
     'Esmalte sano en dentición temporal completa. Se realiza topicación de flúor barniz.',
     'Procedimiento completado sin incidentes.',
     'No ingerir líquidos ni cepillar durante 2 horas.', '2026-10-07', '10000000-0000-4000-8000-000000000003'),

    ('73000000-0000-4000-8000-000000000005', '70000000-0000-4000-8000-000000000004', '60000000-0000-4000-8000-000000000006', '30000000-0000-4000-8000-000000000002',
     '2026-04-08 09:05:00-04', 'Limpieza dental preventiva',
     'Gingivitis marginal leve por placa supragingival; se realiza detartraje ultrasónico y pulido.',
     'Tejido gingival sin sangrado al finalizar.',
     'Uso diario de hilo dental y control en 6 meses.', '2026-10-08', '10000000-0000-4000-8000-000000000002')
ON CONFLICT (id) DO NOTHING;

INSERT INTO clinico.diagnosticos (
    id, atencion_id, profesional_id, codigo_cie, tipo, descripcion, severidad, pieza_dental_fdi, created_by
) VALUES
    ('74000000-0000-4000-8000-000000000001', '73000000-0000-4000-8000-000000000001', '30000000-0000-4000-8000-000000000001', 'K02.1', 'DEFINITIVO', 'Caries de la dentina en premolar superior izquierdo',           'MODERADO', 24,   '10000000-0000-4000-8000-000000000001'),
    ('74000000-0000-4000-8000-000000000002', '73000000-0000-4000-8000-000000000001', '30000000-0000-4000-8000-000000000001', 'K02.0', 'DEFINITIVO', 'Caries limitada al esmalte en molar superior derecho',          'LEVE',     16,   '10000000-0000-4000-8000-000000000001'),
    ('74000000-0000-4000-8000-000000000003', '73000000-0000-4000-8000-000000000003', '30000000-0000-4000-8000-000000000003', 'K02.0', 'DEFINITIVO', 'Caries superficial en segundo molar temporal superior derecho', 'LEVE',     55,   '10000000-0000-4000-8000-000000000003'),
    ('74000000-0000-4000-8000-000000000004', '73000000-0000-4000-8000-000000000005', '30000000-0000-4000-8000-000000000002', 'K05.0', 'DEFINITIVO', 'Gingivitis leve asociada a placa dental',                       'LEVE',     NULL, '10000000-0000-4000-8000-000000000002')
ON CONFLICT (id) DO NOTHING;

INSERT INTO clinico.planes_tratamiento (
    id, expediente_id, atencion_origen_id, profesional_id, titulo, descripcion, estado, fecha_inicio, fecha_fin_estimada, created_by
) VALUES
    ('75000000-0000-4000-8000-000000000001', '70000000-0000-4000-8000-000000000001', '73000000-0000-4000-8000-000000000001',
     '30000000-0000-4000-8000-000000000001', 'Plan Rehabilitación Básica - María López',
     'Consulta inicial, limpieza dental completa y restauración estética de pieza 24.',
     'COMPLETADO', '2026-03-09', '2026-03-23', '10000000-0000-4000-8000-000000000001'),

    ('75000000-0000-4000-8000-000000000002', '70000000-0000-4000-8000-000000000002', '73000000-0000-4000-8000-000000000003',
     '30000000-0000-4000-8000-000000000003', 'Plan Preventivo Infantil - Sofía Morales',
     'Control odontopediátrico, sellado preventivo de pieza 16 y restauración de pieza temporal 55.',
     'EN_PROGRESO', '2026-03-10', '2026-06-10', '10000000-0000-4000-8000-000000000003')
ON CONFLICT (id) DO NOTHING;

INSERT INTO clinico.procedimientos_clinicos (
    id, plan_tratamiento_id, atencion_id, servicio_id, profesional_id,
    pieza_dental_fdi, cantidad, estado, notas_clinicas, fecha_realizacion, created_by
) VALUES
    ('76000000-0000-4000-8000-000000000001', '75000000-0000-4000-8000-000000000001', '73000000-0000-4000-8000-000000000001',
     '40000000-0000-4000-8000-000000000001', '30000000-0000-4000-8000-000000000001', NULL, 1, 'REALIZADO',   'Consulta odontológica inicial',             '2026-03-09 09:25:00-04', '10000000-0000-4000-8000-000000000001'),
    ('76000000-0000-4000-8000-000000000002', '75000000-0000-4000-8000-000000000001', '73000000-0000-4000-8000-000000000001',
     '40000000-0000-4000-8000-000000000002', '30000000-0000-4000-8000-000000000001', NULL, 1, 'REALIZADO',   'Profilaxis ultrasónica completa',           '2026-03-16 09:40:00-04', '10000000-0000-4000-8000-000000000001'),
    ('76000000-0000-4000-8000-000000000003', '75000000-0000-4000-8000-000000000001', '73000000-0000-4000-8000-000000000002',
     '40000000-0000-4000-8000-000000000003', '30000000-0000-4000-8000-000000000001', 24,   1, 'REALIZADO',   'Restauración resina A2 en cara oclusal',    '2026-03-23 15:40:00-04', '10000000-0000-4000-8000-000000000001'),
    ('76000000-0000-4000-8000-000000000004', '75000000-0000-4000-8000-000000000002', '73000000-0000-4000-8000-000000000003',
     '40000000-0000-4000-8000-000000000009', '30000000-0000-4000-8000-000000000003', 16,   1, 'PLANIFICADO', 'Sellante de fosas y fisuras próximo control', NULL,                   '10000000-0000-4000-8000-000000000003')
ON CONFLICT (id) DO NOTHING;

INSERT INTO clinico.evoluciones_clinicas (
    id, expediente_id, atencion_id, profesional_id, fecha_evolucion, nota_evolucion, indicaciones, created_by
) VALUES
    ('77000000-0000-4000-8000-000000000001', '70000000-0000-4000-8000-000000000001', '73000000-0000-4000-8000-000000000002',
     '30000000-0000-4000-8000-000000000001', '2026-03-23 15:45:00-04',
     'Paciente refiere alivio total de sensibilidad tras restauración en pieza 24. Plan completado satisfactoriamente.',
     'Agendar control preventivo semestral en septiembre 2026.', '10000000-0000-4000-8000-000000000001')
ON CONFLICT (id) DO NOTHING;

-- ============================================================================
-- 8. CUENTAS DE COBRO, DETALLES Y PAGOS PARCIALES (RN-10, RN-11)
--    Cuenta 1 reproduce el ejemplo exacto de la Consigna (Pág. 6):
--    Consulta Bs 100 + Limpieza Bs 180 + Restauración Bs 250 = Bs 530
--    Pago parcial Bs 200 -> Saldo pendiente calculado automáticamente = Bs 330
-- ============================================================================
INSERT INTO operacion.cuentas_cobro (
    id, numero_cuenta, paciente_id, cita_id, observaciones, created_by
) VALUES
    ('80000000-0000-4000-8000-000000000001', 'CTA-2026-0001', '50000000-0000-4000-8000-000000000001', '60000000-0000-4000-8000-000000000003',
     'Cuenta consolidada: Consulta + Limpieza + Restauración (Ejemplo Consigna)', '10000000-0000-4000-8000-000000000004'),
    ('80000000-0000-4000-8000-000000000002', 'CTA-2026-0002', '50000000-0000-4000-8000-000000000005', '60000000-0000-4000-8000-000000000004',
     'Consulta odontopediátrica Sofía Morales', '10000000-0000-4000-8000-000000000004'),
    ('80000000-0000-4000-8000-000000000003', 'CTA-2026-0003', '50000000-0000-4000-8000-000000000006', '60000000-0000-4000-8000-000000000005',
     'Aplicación de flúor infantil Mateo Pérez', '10000000-0000-4000-8000-000000000004'),
    ('80000000-0000-4000-8000-000000000004', 'CTA-2026-0004', '50000000-0000-4000-8000-000000000003', '60000000-0000-4000-8000-000000000006',
     'Limpieza dental preventiva con descuento autorizado', '10000000-0000-4000-8000-000000000004')
ON CONFLICT (id) DO NOTHING;

-- Los detalles disparan automáticamente trg_detalles_recalcular_subtotal
INSERT INTO operacion.cuenta_cobro_detalles (
    id, cuenta_cobro_id, servicio_id, procedimiento_clinico_id, descripcion_item,
    cantidad, precio_unitario, descuento_linea, created_by
) VALUES
    ('81000000-0000-4000-8000-000000000001', '80000000-0000-4000-8000-000000000001', '40000000-0000-4000-8000-000000000001', '76000000-0000-4000-8000-000000000001', 'Consulta odontológica',        1, 100.00, 0.00, '10000000-0000-4000-8000-000000000004'),
    ('81000000-0000-4000-8000-000000000002', '80000000-0000-4000-8000-000000000001', '40000000-0000-4000-8000-000000000002', '76000000-0000-4000-8000-000000000002', 'Limpieza dental',              1, 180.00, 0.00, '10000000-0000-4000-8000-000000000004'),
    ('81000000-0000-4000-8000-000000000003', '80000000-0000-4000-8000-000000000001', '40000000-0000-4000-8000-000000000003', '76000000-0000-4000-8000-000000000003', 'Restauración dental (Pza 24)', 1, 250.00, 0.00, '10000000-0000-4000-8000-000000000004'),
    ('81000000-0000-4000-8000-000000000004', '80000000-0000-4000-8000-000000000002', '40000000-0000-4000-8000-000000000007', NULL,                                   'Consulta odontopediátrica',    1, 120.00, 0.00, '10000000-0000-4000-8000-000000000004'),
    ('81000000-0000-4000-8000-000000000005', '80000000-0000-4000-8000-000000000003', '40000000-0000-4000-8000-000000000008', NULL,                                   'Aplicación de flúor infantil', 1,  90.00, 0.00, '10000000-0000-4000-8000-000000000004'),
    ('81000000-0000-4000-8000-000000000006', '80000000-0000-4000-8000-000000000004', '40000000-0000-4000-8000-000000000002', NULL,                                   'Limpieza dental preventiva',   1, 180.00, 0.00, '10000000-0000-4000-8000-000000000004')
ON CONFLICT (id) DO NOTHING;

-- Aplicar descuento autorizado de Bs 20 a Cuenta 4 (180 - 20 = Bs 160 neto)
UPDATE operacion.cuentas_cobro
   SET porcentaje_descuento = 11.11,
       monto_descuento = 20.00,
       motivo_descuento = 'Descuento paciente frecuente autorizado por dirección',
       descuento_autorizado_por = '10000000-0000-4000-8000-000000000001'
 WHERE id = '80000000-0000-4000-8000-000000000004'
   AND monto_descuento = 0.00;

-- Los pagos cubren los 4 métodos (QR, EFECTIVO, TRANSFERENCIA, TARJETA) y actualizan saldos por trigger
INSERT INTO operacion.pagos (
    id, numero_comprobante, cuenta_cobro_id, paciente_id, monto, moneda,
    metodo_pago, referencia_operacion, fecha_pago, observaciones, created_by
) VALUES
    -- Pago parcial Bs 200 de Bs 530 -> Saldo pendiente automático: Bs 330 (PARCIAL)
    ('82000000-0000-4000-8000-000000000001', 'REC-2026-0001', '80000000-0000-4000-8000-000000000001', '50000000-0000-4000-8000-000000000001',
     200.00, 'BOB', 'QR', 'QR-BNB-20260323-01', '2026-03-23 16:00:00-04', 'Anticipo a cuenta por QR', '10000000-0000-4000-8000-000000000004'),
    -- Pago total Bs 120 -> Saldo: Bs 0 (PAGADA)
    ('82000000-0000-4000-8000-000000000002', 'REC-2026-0002', '80000000-0000-4000-8000-000000000002', '50000000-0000-4000-8000-000000000005',
     120.00, 'BOB', 'EFECTIVO', NULL, '2026-03-10 10:40:00-04', 'Pago completo en recepción', '10000000-0000-4000-8000-000000000004'),
    -- Pago total Bs 90 -> Saldo: Bs 0 (PAGADA)
    ('82000000-0000-4000-8000-000000000003', 'REC-2026-0003', '80000000-0000-4000-8000-000000000003', '50000000-0000-4000-8000-000000000006',
     90.00, 'BOB', 'TRANSFERENCIA', 'TRF-20260407-5521', '2026-04-07 10:30:00-04', 'Transferencia bancaria confirmada', '10000000-0000-4000-8000-000000000004'),
    -- Pago parcial Bs 100 de Bs 160 neto -> Saldo pendiente automático: Bs 60 (PARCIAL)
    ('82000000-0000-4000-8000-000000000004', 'REC-2026-0004', '80000000-0000-4000-8000-000000000004', '50000000-0000-4000-8000-000000000003',
     100.00, 'BOB', 'TARJETA', 'POS-VISA-44102', '2026-04-08 09:55:00-04', 'Abono parcial con tarjeta', '10000000-0000-4000-8000-000000000004')
ON CONFLICT (id) DO NOTHING;

-- ============================================================================
-- 9. MÓDULOS SATÉLITE (ODONTOGRAMA FDI, NOTIFICACIONES Y PDFS)
-- ============================================================================
INSERT INTO satelite.odontogramas (
    id, expediente_id, atencion_id, profesional_id, tipo_denticion, fecha_registro, observaciones, created_by
) VALUES
    -- Ejemplo exacto Consigna Sec. 8.2: hallazgos en 16 y 36; tratamiento en 24
    ('90000000-0000-4000-8000-000000000001', '70000000-0000-4000-8000-000000000001', '73000000-0000-4000-8000-000000000002',
     '30000000-0000-4000-8000-000000000001', 'PERMANENTE', '2026-03-23 15:40:00-04',
     'Odontograma permanente actualizado tras restauración de pieza 24.', '10000000-0000-4000-8000-000000000001'),
    -- Odontograma MIXTO para odontopediatría (Sofía Morales, 8 años)
    ('90000000-0000-4000-8000-000000000002', '70000000-0000-4000-8000-000000000002', '73000000-0000-4000-8000-000000000003',
     '30000000-0000-4000-8000-000000000003', 'MIXTA', '2026-03-10 10:25:00-04',
     'Dentición mixta pediátrica: pieza temporal 55 con caries leve y permanente 16 indicada para sellante.', '10000000-0000-4000-8000-000000000003')
ON CONFLICT (id) DO NOTHING;

INSERT INTO satelite.odontograma_piezas (
    id, odontograma_id, pieza_fdi, superficie, hallazgo_codigo, estado_registro, etiqueta, color_hex, notas, created_by
) VALUES
    ('91000000-0000-4000-8000-000000000001', '90000000-0000-4000-8000-000000000001', 16, 'OCLUSAL', 'CARIES',       'HALLAZGO',    'Caries incipiente', '#EF4444', 'Controlar en próxima cita',           '10000000-0000-4000-8000-000000000001'),
    ('91000000-0000-4000-8000-000000000002', '90000000-0000-4000-8000-000000000001', 36, 'OCLUSAL', 'CARIES',       'HALLAZGO',    'Caries esmalte',    '#EF4444', 'Observación preventiva',              '10000000-0000-4000-8000-000000000001'),
    ('91000000-0000-4000-8000-000000000003', '90000000-0000-4000-8000-000000000001', 24, 'OCLUSAL', 'RESTAURACION', 'REALIZADO',   'Resina compuesta',  '#2563EB', 'Restauración completada sin novedad', '10000000-0000-4000-8000-000000000001'),
    ('91000000-0000-4000-8000-000000000004', '90000000-0000-4000-8000-000000000002', 55, 'OCLUSAL', 'CARIES',       'HALLAZGO',    'Caries temporal',   '#EF4444', 'Programar restauración infantil',     '10000000-0000-4000-8000-000000000003'),
    ('91000000-0000-4000-8000-000000000005', '90000000-0000-4000-8000-000000000002', 16, 'OCLUSAL', 'SELLANTE',     'PLANIFICADO', 'Sellante fosas',    '#10B981', 'Sellado preventivo primer molar',     '10000000-0000-4000-8000-000000000003')
ON CONFLICT (id) DO NOTHING;

INSERT INTO satelite.notificaciones_cola (
    id, canal, destinatario_usuario_id, paciente_id, cita_id, destino_contacto,
    tipo_evento, asunto, cuerpo_mensaje, estado, intentos, programada_para, enviada_en
) VALUES
    ('92000000-0000-4000-8000-000000000001', 'EMAIL', '10000000-0000-4000-8000-000000000008', '50000000-0000-4000-8000-000000000007', '60000000-0000-4000-8000-000000000009',
     'carlos.rojas@ejemplo.bo', 'CITA_CONFIRMADA', 'Confirmación de cita odontopediátrica - CIT-2026-0009',
     'Estimado Carlos Rojas, su cita para Valentina Rojas con la Dra. Gabriela Rojas ha sido confirmada para el 09/11/2026 a las 15:00.',
     'ENVIADA', 1, '2026-11-02 10:01:00-04', '2026-11-02 10:01:12-04'),

    ('92000000-0000-4000-8000-000000000002', 'WHATSAPP', '10000000-0000-4000-8000-000000000008', '50000000-0000-4000-8000-000000000007', '60000000-0000-4000-8000-000000000009',
     '+591 72000008', 'RECORDATORIO_CITA', NULL,
     'Recordatorio Clínica Dental: Mañana 09/11/2026 a las 15:00 tiene cita odontopediátrica para Valentina Rojas.',
     'PENDIENTE', 0, '2026-11-08 15:00:00-04', NULL)
ON CONFLICT (id) DO NOTHING;

INSERT INTO satelite.notificacion_intentos (
    id, notificacion_id, intento_en, resultado, respuesta_proveedor
) VALUES
    ('93000000-0000-4000-8000-000000000001', '92000000-0000-4000-8000-000000000001',
     '2026-11-02 10:01:12-04', 'EXITOSO', '250 OK - Message queued')
ON CONFLICT (id) DO NOTHING;

INSERT INTO satelite.documentos_pdf (
    id, tipo_documento, paciente_id, cita_id, pago_id, expediente_id,
    nombre_archivo, ruta_almacenamiento, hash_sha256, tamano_bytes, es_confidencial, generado_por
) VALUES
    ('94000000-0000-4000-8000-000000000001', 'COMPROBANTE_PAGO', '50000000-0000-4000-8000-000000000001', '60000000-0000-4000-8000-000000000003',
     '82000000-0000-4000-8000-000000000001', NULL, 'REC-2026-0001.pdf', 'storage/comprobantes/2026/03/REC-2026-0001.pdf',
     'a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e8f90', 48120, FALSE, '10000000-0000-4000-8000-000000000004'),

    ('94000000-0000-4000-8000-000000000002', 'CONSENTIMIENTO', '50000000-0000-4000-8000-000000000005', '60000000-0000-4000-8000-000000000004',
     NULL, '70000000-0000-4000-8000-000000000002', 'CONS-SOFIA-20260310.pdf', 'storage/clinico/2026/03/CONS-SOFIA-20260310.pdf',
     'f0e1d2c3b4a5968778695a4b3c2d1e0ff0e1d2c3b4a5968778695a4b3c2d1e0f', 62400, TRUE, '10000000-0000-4000-8000-000000000003')
ON CONFLICT (id) DO NOTHING;

-- ============================================================================
-- 10. AUDITORÍA DE MUESTRA (Demuestra RN-13 + Cero Fuga Clínica RN-08)
-- ============================================================================
INSERT INTO seguridad.bitacora_auditoria (
    usuario_id, rol_activo, accion, esquema_origen, entidad, registro_id,
    columnas_modificadas, valores_anteriores, valores_nuevos, correlacion_id, ip_origen, descripcion
)
SELECT
    '10000000-0000-4000-8000-000000000004'::UUID, 'SECRETARIA', 'PAGO', 'operacion', 'pagos',
    '82000000-0000-4000-8000-000000000001', '["monto","metodo_pago"]'::JSONB,
    NULL, '{"numero_comprobante":"REC-2026-0001","monto":200.00,"metodo_pago":"QR"}'::JSONB,
    '99000000-0000-4000-8000-000000000001'::UUID, '127.0.0.1', 'Registro de pago parcial por recepción'
WHERE NOT EXISTS (
    SELECT 1 FROM seguridad.bitacora_auditoria WHERE correlacion_id = '99000000-0000-4000-8000-000000000001'::UUID
);

-- Evento clínico: valores_anteriores y valores_nuevos DEBEN ser NULL (validado por ck_auditoria_sin_fuga_clinica)
INSERT INTO seguridad.bitacora_auditoria (
    usuario_id, rol_activo, accion, esquema_origen, entidad, registro_id,
    columnas_modificadas, valores_anteriores, valores_nuevos, correlacion_id, ip_origen, descripcion
)
SELECT
    '10000000-0000-4000-8000-000000000001'::UUID, 'ODONTOLOGO', 'ACCESO_CLINICO', 'clinico', 'atenciones_clinicas',
    '73000000-0000-4000-8000-000000000002', '["evaluacion_clinica","evolucion_observaciones"]'::JSONB,
    NULL, NULL,
    '99000000-0000-4000-8000-000000000002'::UUID, '127.0.0.1', 'Registro de atención clínica autorizada (metadatos sin datos sensibles)'
WHERE NOT EXISTS (
    SELECT 1 FROM seguridad.bitacora_auditoria WHERE correlacion_id = '99000000-0000-4000-8000-000000000002'::UUID
);

COMMIT;
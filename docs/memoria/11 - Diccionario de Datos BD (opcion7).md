---
title: Diccionario de Datos BD (opcion7)
tags:
  - base-de-datos
  - diccionario-datos
  - postgresql
  - ef-core
  - supabase
aliases:
  - Diccionario BD
  - Estructura Exacta BD
fecha_creacion: 2026-12-18
---

# 📖 Diccionario Completo de Base de Datos (`schema_clinica_dental(opcion7).sql`)

Regresar a [[00 - Inicio - Clinica Dental]] | Resumen BD: [[03 - Base de Datos PostgreSQL y Supabase]] | Plan: [[10 - Plan Maestro 71 Pasos]]

> [!important] Fuente de Verdad 100 % Exacta (Generada desde el catálogo real de PostgreSQL 19)
> Este documento contiene **todas las 39 tablas, columnas, tipos, defaults, columnas generadas, restricciones (`PK`, `FK`, `CHECK`, `UNIQUE`, `EXCLUDE`), índices, triggers, las 10 vistas y las 16 funciones** de `clinica_dental` / Supabase `ClinicaDentalTF` (`sgipcivxnrfdwoontdiy`). El SQL fuente completo también está en `docs/sql/schema_clinica_dental(opcion7).sql` y `docs/sql/03_datos_semilla_clinica_dental.sql`.

## 0. Guía Rápida Crítica para EF Core + Npgsql (`.NET 10`)

1. **Columnas `GENERATED ALWAYS ... STORED`** (mapear con `.HasComputedColumnSql(..., stored: true)` y `ValueGeneratedOnAddOrUpdate()`):
   - `operacion.cuentas_cobro.total_neto`
   - `operacion.cuentas_cobro.saldo_pendiente`
   - `operacion.cuenta_cobro_detalles.subtotal_linea`
   - `satelite.odontograma_piezas.tipo_denticion_pieza`
2. **Columnas mutadas por triggers** (declarar `HasTrigger(...)` en la entidad y hacer `ReloadAsync()` tras `SaveChangesAsync()`):
   - `operacion.citas`: `es_atencion_infantil`, `confirmada_en`, `llegada_en`, `cancelada_en`, `updated_at`
   - `operacion.cuentas_cobro`: `subtotal`, `total_pagado`, `estado`, `anulada_en`, `updated_at`
   - `operacion.pagos`: `anulado_en`, `updated_at`
   - Todas las tablas con `updated_at` tienen `trg_<tabla>_updated_at`.
3. **Concurrencia y códigos `PostgresException.SqlState`:**
   - `operacion.citas.version_concurrencia` → `IsConcurrencyToken()`.
   - `23P01` (`exclusion_violation`) → `HorarioOcupadoException` (`RN-01`/`RN-15`, **no reintentar** en `EnableRetryOnFailure`).
   - `23514` (`check_violation`) → `ReglaNegocioException` (`RN-02`..`RN-10`, `RN-14`).
   - `23001` (`restrict_violation`) → `ReglaNegocioException` (`RN-12` borrado físico prohibido / auditoría inmutable).
   - `23505` (`unique_violation`) → conflicto de clave única.
4. **Borrado lógico (`deleted_at IS NULL`):** las tablas operativas y clínicas usan `deleted_at TIMESTAMPTZ`; filtrar `deleted_at IS NULL` en consultas activas.
5. **Privacidad clínica (`RN-08` y `RN-13`):**
   - `ADMINISTRADOR` jamás puede tener permisos `modulo = 'CLINICO'`.
   - En `seguridad.bitacora_auditoria`, si `esquema_origen = 'clinico'`, **`valores_anteriores` y `valores_nuevos` deben ser `NULL`** (`ck_auditoria_sin_fuga_clinica`).
   - Siempre validar acceso de odontólogo vía `clinico.fn_profesional_tiene_acceso(profesional_id, paciente_id)`.
6. **Esquema `satelite`:** 100 % opcional y desacoplado del MVP; ninguna tabla de `seguridad`, `operacion` o `clinico` depende de `satelite`.

## 1. Esquema `seguridad` (Autenticación, RBAC y Auditoría — 6 tablas)

### `seguridad.bitacora_auditoria`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `bigint` | NOT NULL | GENERATED ALWAYS AS IDENTITY |
| 2 | `usuario_id` | `uuid` | NULL |  |
| 3 | `rol_activo` | `character varying(30)` | NULL |  |
| 4 | `accion` | `character varying(40)` | NOT NULL |  |
| 5 | `esquema_origen` | `character varying(30)` | NOT NULL |  |
| 6 | `entidad` | `character varying(80)` | NOT NULL |  |
| 7 | `registro_id` | `character varying(64)` | NULL |  |
| 8 | `columnas_modificadas` | `jsonb` | NULL |  |
| 9 | `valores_anteriores` | `jsonb` | NULL |  |
| 10 | `valores_nuevos` | `jsonb` | NULL |  |
| 11 | `correlacion_id` | `uuid` | NULL |  |
| 12 | `ip_origen` | `character varying(45)` | NULL |  |
| 13 | `user_agent` | `character varying(300)` | NULL |  |
| 14 | `descripcion` | `character varying(300)` | NULL |  |
| 15 | `ocurrido_en` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **CHECK** `bitacora_auditoria_accion_check`: `CHECK (((accion)::text = ANY ((ARRAY['INSERT'::character varying, 'UPDATE'::character varying, 'SOFT_DELETE'::character varying, 'ANULACION'::character varying, 'CAMBIO_ESTADO'::character varying, 'ACCESO_CLINICO'::character varying, 'LOGIN_OK'::character varying, 'LOGIN_FAIL'::character varying, 'LOGOUT'::character varying, 'PAGO'::character varying, 'EXPORTAR'::character varying, 'OTRO'::character varying])::text[])))`
- **CHECK** `ck_auditoria_sin_fuga_clinica`: `CHECK ((((esquema_origen)::text <> 'clinico'::text) OR ((valores_anteriores IS NULL) AND (valores_nuevos IS NULL))))`
- **FK** `bitacora_auditoria_usuario_id_fkey`: `FOREIGN KEY (usuario_id) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `bitacora_auditoria_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_auditoria_correlacion`: `CREATE INDEX idx_auditoria_correlacion ON seguridad.bitacora_auditoria USING btree (correlacion_id) WHERE (correlacion_id IS NOT NULL)`
- `idx_auditoria_entidad_fecha`: `CREATE INDEX idx_auditoria_entidad_fecha ON seguridad.bitacora_auditoria USING btree (esquema_origen, entidad, ocurrido_en DESC)`
- `idx_auditoria_usuario_fecha`: `CREATE INDEX idx_auditoria_usuario_fecha ON seguridad.bitacora_auditoria USING btree (usuario_id, ocurrido_en DESC)`

**Triggers:**
- `trg_auditoria_inmutable`: `CREATE TRIGGER trg_auditoria_inmutable BEFORE DELETE OR UPDATE ON seguridad.bitacora_auditoria FOR EACH ROW EXECUTE FUNCTION seguridad.fn_auditoria_inmutable()`

### `seguridad.cuentas_usuario`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `email` | `character varying(150)` | NOT NULL |  |
| 3 | `password_hash` | `character varying(500)` | NOT NULL |  |
| 4 | `nombre_mostrar` | `character varying(120)` | NOT NULL |  |
| 5 | `telefono` | `character varying(30)` | NULL |  |
| 6 | `idioma_preferido` | `character varying(10)` | NOT NULL | `'es'::character varying` |
| 7 | `email_verificado` | `boolean` | NOT NULL | `false` |
| 8 | `debe_cambiar_password` | `boolean` | NOT NULL | `false` |
| 9 | `activo` | `boolean` | NOT NULL | `true` |
| 10 | `intentos_fallidos` | `smallint` | NOT NULL | `0` |
| 11 | `bloqueado_hasta` | `timestamp with time zone` | NULL |  |
| 12 | `ultimo_acceso_en` | `timestamp with time zone` | NULL |  |
| 13 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 14 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 15 | `created_by` | `uuid` | NULL |  |
| 16 | `updated_by` | `uuid` | NULL |  |
| 17 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `cuentas_usuario_email_check`: `CHECK ((length(btrim((email)::text)) >= 5))`
- **CHECK** `cuentas_usuario_idioma_preferido_check`: `CHECK (((idioma_preferido)::text ~ '^[a-z]{2}(-[A-Z]{2})?$'::text))`
- **CHECK** `cuentas_usuario_intentos_fallidos_check`: `CHECK ((intentos_fallidos >= 0))`
- **CHECK** `cuentas_usuario_nombre_mostrar_check`: `CHECK ((length(btrim((nombre_mostrar)::text)) > 0))`
- **CHECK** `cuentas_usuario_password_hash_check`: `CHECK ((length((password_hash)::text) > 0))`
- **FK** `cuentas_usuario_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `cuentas_usuario_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `cuentas_usuario_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- [UNIQUE] `uq_cuentas_usuario_email`: `CREATE UNIQUE INDEX uq_cuentas_usuario_email ON seguridad.cuentas_usuario USING btree (lower((email)::text)) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_cuentas_usuario_updated_at`: `CREATE TRIGGER trg_cuentas_usuario_updated_at BEFORE UPDATE ON seguridad.cuentas_usuario FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `seguridad.permisos`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `smallint` | NOT NULL | GENERATED BY DEFAULT AS IDENTITY |
| 2 | `codigo` | `character varying(80)` | NOT NULL |  |
| 3 | `modulo` | `character varying(20)` | NOT NULL |  |
| 4 | `descripcion` | `character varying(200)` | NULL |  |
| 5 | `activo` | `boolean` | NOT NULL | `true` |
| 6 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **CHECK** `ck_permisos_modulo`: `CHECK (((modulo)::text = ANY ((ARRAY['PORTAL'::character varying, 'SEGURIDAD'::character varying, 'OPERACION'::character varying, 'CLINICO'::character varying, 'FINANCIERO'::character varying, 'REPORTES'::character varying])::text[])))`
- **PK** `permisos_pkey`: `PRIMARY KEY (id)`
- **UNIQUE** `permisos_codigo_key`: `UNIQUE (codigo)`

**Índices (no PK):**
- `idx_permisos_modulo`: `CREATE INDEX idx_permisos_modulo ON seguridad.permisos USING btree (modulo) WHERE (activo = true)`
- [UNIQUE] `permisos_codigo_key`: `CREATE UNIQUE INDEX permisos_codigo_key ON seguridad.permisos USING btree (codigo)`

### `seguridad.rol_permisos`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `rol_id` | `smallint` | NOT NULL |  |
| 2 | `permiso_id` | `smallint` | NOT NULL |  |
| 3 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **FK** `rol_permisos_permiso_id_fkey`: `FOREIGN KEY (permiso_id) REFERENCES seguridad.permisos(id) ON DELETE RESTRICT`
- **FK** `rol_permisos_rol_id_fkey`: `FOREIGN KEY (rol_id) REFERENCES seguridad.roles(id) ON DELETE RESTRICT`
- **PK** `rol_permisos_pkey`: `PRIMARY KEY (rol_id, permiso_id)`

**Índices (no PK):**
- `idx_rol_permisos_permiso`: `CREATE INDEX idx_rol_permisos_permiso ON seguridad.rol_permisos USING btree (permiso_id)`

**Triggers:**
- `trg_rol_permisos_sin_clinico_admin`: `CREATE TRIGGER trg_rol_permisos_sin_clinico_admin BEFORE INSERT OR UPDATE ON seguridad.rol_permisos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_bloquear_permiso_clinico_admin()`

### `seguridad.roles`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `smallint` | NOT NULL | GENERATED BY DEFAULT AS IDENTITY |
| 2 | `codigo` | `character varying(30)` | NOT NULL |  |
| 3 | `nombre` | `character varying(60)` | NOT NULL |  |
| 4 | `descripcion` | `character varying(200)` | NULL |  |
| 5 | `permite_acceso_clinico` | `boolean` | NOT NULL | `false` |
| 6 | `activo` | `boolean` | NOT NULL | `true` |
| 7 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 8 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **CHECK** `ck_roles_admin_sin_clinico`: `CHECK ((((codigo)::text <> 'ADMINISTRADOR'::text) OR (permite_acceso_clinico = false)))`
- **CHECK** `ck_roles_codigo`: `CHECK (((codigo)::text = ANY ((ARRAY['PACIENTE'::character varying, 'SECRETARIA'::character varying, 'ODONTOLOGO'::character varying, 'ADMINISTRADOR'::character varying])::text[])))`
- **PK** `roles_pkey`: `PRIMARY KEY (id)`
- **UNIQUE** `roles_codigo_key`: `UNIQUE (codigo)`

**Índices (no PK):**
- [UNIQUE] `roles_codigo_key`: `CREATE UNIQUE INDEX roles_codigo_key ON seguridad.roles USING btree (codigo)`

**Triggers:**
- `trg_roles_updated_at`: `CREATE TRIGGER trg_roles_updated_at BEFORE UPDATE ON seguridad.roles FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `seguridad.usuario_roles`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `usuario_id` | `uuid` | NOT NULL |  |
| 2 | `rol_id` | `smallint` | NOT NULL |  |
| 3 | `asignado_en` | `timestamp with time zone` | NOT NULL | `now()` |
| 4 | `asignado_por` | `uuid` | NULL |  |

**Restricciones:**
- **FK** `usuario_roles_asignado_por_fkey`: `FOREIGN KEY (asignado_por) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `usuario_roles_rol_id_fkey`: `FOREIGN KEY (rol_id) REFERENCES seguridad.roles(id) ON DELETE RESTRICT`
- **FK** `usuario_roles_usuario_id_fkey`: `FOREIGN KEY (usuario_id) REFERENCES seguridad.cuentas_usuario(id) ON DELETE RESTRICT`
- **PK** `usuario_roles_pkey`: `PRIMARY KEY (usuario_id, rol_id)`

**Índices (no PK):**
- `idx_usuario_roles_rol`: `CREATE INDEX idx_usuario_roles_rol ON seguridad.usuario_roles USING btree (rol_id)`

## 2. Esquema `operacion` (Portal, Personal, Agenda, Pacientes, Citas y Finanzas — 18 tablas)

### `operacion.bloqueos_agenda`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `profesional_id` | `uuid` | NULL |  |
| 3 | `tipo_bloqueo` | `character varying(20)` | NOT NULL |  |
| 4 | `fecha_hora_inicio` | `timestamp with time zone` | NOT NULL |  |
| 5 | `fecha_hora_fin` | `timestamp with time zone` | NOT NULL |  |
| 6 | `motivo` | `character varying(250)` | NOT NULL |  |
| 7 | `activo` | `boolean` | NOT NULL | `true` |
| 8 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 9 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 10 | `created_by` | `uuid` | NULL |  |
| 11 | `updated_by` | `uuid` | NULL |  |
| 12 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `bloqueos_agenda_tipo_bloqueo_check`: `CHECK (((tipo_bloqueo)::text = ANY ((ARRAY['FERIADO'::character varying, 'VACACIONES'::character varying, 'AUSENCIA'::character varying, 'CAPACITACION'::character varying, 'BLOQUEO_CLINICA'::character varying])::text[])))`
- **CHECK** `ck_bloqueos_rango`: `CHECK ((fecha_hora_fin > fecha_hora_inicio))`
- **CHECK** `ck_bloqueos_vacaciones_prof`: `CHECK ((((tipo_bloqueo)::text <> 'VACACIONES'::text) OR (profesional_id IS NOT NULL)))`
- **FK** `bloqueos_agenda_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `bloqueos_agenda_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `bloqueos_agenda_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `bloqueos_agenda_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_bloqueos_prof_rango`: `CREATE INDEX idx_bloqueos_prof_rango ON operacion.bloqueos_agenda USING btree (profesional_id, fecha_hora_inicio, fecha_hora_fin) WHERE ((activo = true) AND (deleted_at IS NULL))`
- `idx_bloqueos_rango_gist`: `CREATE INDEX idx_bloqueos_rango_gist ON operacion.bloqueos_agenda USING gist (tstzrange(fecha_hora_inicio, fecha_hora_fin, '[)'::text)) WHERE ((activo = true) AND (deleted_at IS NULL))`

**Triggers:**
- `trg_bloqueos_agenda_updated_at`: `CREATE TRIGGER trg_bloqueos_agenda_updated_at BEFORE UPDATE ON operacion.bloqueos_agenda FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.cita_estado_historial`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `cita_id` | `uuid` | NOT NULL |  |
| 3 | `estado_anterior` | `character varying(20)` | NULL |  |
| 4 | `estado_nuevo` | `character varying(20)` | NOT NULL |  |
| 5 | `observacion` | `character varying(300)` | NULL |  |
| 6 | `cambiado_por` | `uuid` | NULL |  |
| 7 | `cambiado_en` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **CHECK** `cita_estado_historial_estado_nuevo_check`: `CHECK (((estado_nuevo)::text = ANY ((ARRAY['PENDIENTE'::character varying, 'CONFIRMADA'::character varying, 'EN_ESPERA'::character varying, 'EN_ATENCION'::character varying, 'FINALIZADA'::character varying, 'CANCELADA'::character varying, 'NO_ASISTIO'::character varying])::text[])))`
- **FK** `cita_estado_historial_cambiado_por_fkey`: `FOREIGN KEY (cambiado_por) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `cita_estado_historial_cita_id_fkey`: `FOREIGN KEY (cita_id) REFERENCES operacion.citas(id) ON DELETE RESTRICT`
- **PK** `cita_estado_historial_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_cita_historial_cita_fecha`: `CREATE INDEX idx_cita_historial_cita_fecha ON operacion.cita_estado_historial USING btree (cita_id, cambiado_en DESC)`

### `operacion.citas`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `codigo_reserva` | `character varying(24)` | NOT NULL | `('CIT-'::text \|\| upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))` |
| 3 | `paciente_id` | `uuid` | NOT NULL |  |
| 4 | `tutor_id` | `uuid` | NULL |  |
| 5 | `profesional_id` | `uuid` | NOT NULL |  |
| 6 | `servicio_id` | `uuid` | NOT NULL |  |
| 7 | `fecha_hora_inicio` | `timestamp with time zone` | NOT NULL |  |
| 8 | `fecha_hora_fin` | `timestamp with time zone` | NOT NULL |  |
| 9 | `duracion_minutos` | `integer` | NOT NULL |  |
| 10 | `precio_acordado` | `numeric(10,2)` | NOT NULL | `0.00` |
| 11 | `canal_reserva` | `character varying(20)` | NOT NULL | `'WEB'::character varying` |
| 12 | `estado` | `character varying(20)` | NOT NULL | `'PENDIENTE'::character varying` |
| 13 | `es_atencion_infantil` | `boolean` | NOT NULL | `false` |
| 14 | `motivo_consulta_inicial` | `character varying(300)` | NULL |  |
| 15 | `observaciones_recepcion` | `character varying(300)` | NULL |  |
| 16 | `motivo_cancelacion` | `character varying(300)` | NULL |  |
| 17 | `confirmada_por` | `uuid` | NULL |  |
| 18 | `confirmada_en` | `timestamp with time zone` | NULL |  |
| 19 | `llegada_en` | `timestamp with time zone` | NULL |  |
| 20 | `cancelada_en` | `timestamp with time zone` | NULL |  |
| 21 | `cita_reprogramada_de_id` | `uuid` | NULL |  |
| 22 | `version_concurrencia` | `integer` | NOT NULL | `1` |
| 23 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 24 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 25 | `created_by` | `uuid` | NULL |  |
| 26 | `updated_by` | `uuid` | NULL |  |
| 27 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `citas_canal_reserva_check`: `CHECK (((canal_reserva)::text = ANY ((ARRAY['WEB'::character varying, 'PRESENCIAL'::character varying, 'TELEFONICO'::character varying, 'SEGUIMIENTO'::character varying])::text[])))`
- **CHECK** `citas_duracion_minutos_check`: `CHECK ((duracion_minutos > 0))`
- **CHECK** `citas_precio_acordado_check`: `CHECK ((precio_acordado >= (0)::numeric))`
- **CHECK** `citas_version_concurrencia_check`: `CHECK ((version_concurrencia >= 1))`
- **CHECK** `ck_citas_cancelacion`: `CHECK ((((estado)::text <> 'CANCELADA'::text) OR (cancelada_en IS NOT NULL)))`
- **CHECK** `ck_citas_duracion_coherente`: `CHECK ((fecha_hora_fin = (fecha_hora_inicio + ((duracion_minutos)::double precision * '00:01:00'::interval))))`
- **CHECK** `ck_citas_estado`: `CHECK (((estado)::text = ANY ((ARRAY['PENDIENTE'::character varying, 'CONFIRMADA'::character varying, 'EN_ESPERA'::character varying, 'EN_ATENCION'::character varying, 'FINALIZADA'::character varying, 'CANCELADA'::character varying, 'NO_ASISTIO'::character varying])::text[])))`
- **CHECK** `ck_citas_no_autoreprogramada`: `CHECK (((cita_reprogramada_de_id IS NULL) OR (cita_reprogramada_de_id <> id)))`
- **CHECK** `ck_citas_rango`: `CHECK ((fecha_hora_fin > fecha_hora_inicio))`
- **FK** `citas_cita_reprogramada_de_id_fkey`: `FOREIGN KEY (cita_reprogramada_de_id) REFERENCES operacion.citas(id) ON DELETE RESTRICT`
- **FK** `citas_confirmada_por_fkey`: `FOREIGN KEY (confirmada_por) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `citas_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `citas_paciente_id_fkey`: `FOREIGN KEY (paciente_id) REFERENCES operacion.pacientes(id) ON DELETE RESTRICT`
- **FK** `citas_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `citas_servicio_id_fkey`: `FOREIGN KEY (servicio_id) REFERENCES operacion.servicios_odontologicos(id) ON DELETE RESTRICT`
- **FK** `citas_tutor_id_fkey`: `FOREIGN KEY (tutor_id) REFERENCES operacion.tutores(id) ON DELETE RESTRICT`
- **FK** `citas_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `fk_citas_profesional_servicio`: `FOREIGN KEY (profesional_id, servicio_id) REFERENCES operacion.profesional_servicios(profesional_id, servicio_id) ON DELETE RESTRICT`
- **PK** `citas_pkey`: `PRIMARY KEY (id)`
- **EXCLUDE** `excl_citas_paciente_solapamiento`: `EXCLUDE USING gist (paciente_id WITH =, tstzrange(fecha_hora_inicio, fecha_hora_fin, '[)'::text) WITH &&) WHERE ((((estado)::text <> ALL ((ARRAY['CANCELADA'::character varying, 'NO_ASISTIO'::character varying])::text[])) AND (deleted_at IS NULL)))`
- **EXCLUDE** `excl_citas_profesional_solapamiento`: `EXCLUDE USING gist (profesional_id WITH =, tstzrange(fecha_hora_inicio, fecha_hora_fin, '[)'::text) WITH &&) WHERE ((((estado)::text <> ALL ((ARRAY['CANCELADA'::character varying, 'NO_ASISTIO'::character varying])::text[])) AND (deleted_at IS NULL)))`

**Índices (no PK):**
- `excl_citas_paciente_solapamiento`: `CREATE INDEX excl_citas_paciente_solapamiento ON operacion.citas USING gist (paciente_id, tstzrange(fecha_hora_inicio, fecha_hora_fin, '[)'::text)) WHERE (((estado)::text <> ALL ((ARRAY['CANCELADA'::character varying, 'NO_ASISTIO'::character varying])::text[])) AND (deleted_at IS NULL))`
- `excl_citas_profesional_solapamiento`: `CREATE INDEX excl_citas_profesional_solapamiento ON operacion.citas USING gist (profesional_id, tstzrange(fecha_hora_inicio, fecha_hora_fin, '[)'::text)) WHERE (((estado)::text <> ALL ((ARRAY['CANCELADA'::character varying, 'NO_ASISTIO'::character varying])::text[])) AND (deleted_at IS NULL))`
- `idx_citas_canal_fecha`: `CREATE INDEX idx_citas_canal_fecha ON operacion.citas USING btree (canal_reserva, fecha_hora_inicio) WHERE (deleted_at IS NULL)`
- `idx_citas_canceladas_ausentes`: `CREATE INDEX idx_citas_canceladas_ausentes ON operacion.citas USING btree (estado, fecha_hora_inicio) WHERE (((estado)::text = ANY ((ARRAY['CANCELADA'::character varying, 'NO_ASISTIO'::character varying])::text[])) AND (deleted_at IS NULL))`
- `idx_citas_estado_fecha`: `CREATE INDEX idx_citas_estado_fecha ON operacion.citas USING btree (estado, fecha_hora_inicio) WHERE (deleted_at IS NULL)`
- `idx_citas_infantil_fecha`: `CREATE INDEX idx_citas_infantil_fecha ON operacion.citas USING btree (fecha_hora_inicio) WHERE ((es_atencion_infantil = true) AND (deleted_at IS NULL))`
- `idx_citas_paciente_fecha`: `CREATE INDEX idx_citas_paciente_fecha ON operacion.citas USING btree (paciente_id, fecha_hora_inicio DESC) WHERE (deleted_at IS NULL)`
- `idx_citas_prof_fecha_estado`: `CREATE INDEX idx_citas_prof_fecha_estado ON operacion.citas USING btree (profesional_id, fecha_hora_inicio, estado) WHERE (deleted_at IS NULL)`
- `idx_citas_reprogramada_de`: `CREATE INDEX idx_citas_reprogramada_de ON operacion.citas USING btree (cita_reprogramada_de_id) WHERE ((cita_reprogramada_de_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_citas_servicio_fecha`: `CREATE INDEX idx_citas_servicio_fecha ON operacion.citas USING btree (servicio_id, fecha_hora_inicio) WHERE (deleted_at IS NULL)`
- `idx_citas_tutor`: `CREATE INDEX idx_citas_tutor ON operacion.citas USING btree (tutor_id) WHERE ((tutor_id IS NOT NULL) AND (deleted_at IS NULL))`
- [UNIQUE] `uq_citas_codigo_reserva`: `CREATE UNIQUE INDEX uq_citas_codigo_reserva ON operacion.citas USING btree (codigo_reserva) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_citas_historial_estado`: `CREATE TRIGGER trg_citas_historial_estado AFTER INSERT OR UPDATE OF estado ON operacion.citas FOR EACH ROW EXECUTE FUNCTION operacion.fn_registrar_historial_cita()`
- `trg_citas_no_delete`: `CREATE TRIGGER trg_citas_no_delete BEFORE DELETE ON operacion.citas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_citas_transicion_estado`: `CREATE TRIGGER trg_citas_transicion_estado BEFORE UPDATE OF estado ON operacion.citas FOR EACH ROW EXECUTE FUNCTION operacion.fn_validar_transicion_cita()`
- `trg_citas_updated_at`: `CREATE TRIGGER trg_citas_updated_at BEFORE UPDATE ON operacion.citas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`
- `trg_citas_validar_agenda`: `CREATE TRIGGER trg_citas_validar_agenda BEFORE INSERT OR UPDATE ON operacion.citas FOR EACH ROW EXECUTE FUNCTION operacion.fn_validar_cita_agenda()`

### `operacion.configuracion_clinica`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `smallint` | NOT NULL | `1` |
| 2 | `nombre_clinica` | `character varying(120)` | NOT NULL |  |
| 3 | `zona_horaria` | `character varying(80)` | NOT NULL | `'America/La_Paz'::character varying` |
| 4 | `descripcion_institucional` | `text` | NULL |  |
| 5 | `seccion_odontopediatria` | `text` | NULL |  |
| 6 | `direccion` | `character varying(250)` | NULL |  |
| 7 | `telefono_contacto` | `character varying(30)` | NULL |  |
| 8 | `whatsapp_contacto` | `character varying(30)` | NULL |  |
| 9 | `email_contacto` | `character varying(150)` | NULL |  |
| 10 | `horario_atencion_texto` | `character varying(300)` | NULL |  |
| 11 | `politica_cancelacion_horas` | `smallint` | NOT NULL | `12` |
| 12 | `intervalo_slot_minutos` | `smallint` | NOT NULL | `15` |
| 13 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 14 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 15 | `updated_by` | `uuid` | NULL |  |

**Restricciones:**
- **CHECK** `configuracion_clinica_id_check`: `CHECK ((id = 1))`
- **CHECK** `configuracion_clinica_intervalo_slot_minutos_check`: `CHECK ((intervalo_slot_minutos = ANY (ARRAY[5, 10, 15, 20, 30, 60])))`
- **CHECK** `configuracion_clinica_politica_cancelacion_horas_check`: `CHECK ((politica_cancelacion_horas >= 0))`
- **FK** `configuracion_clinica_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `configuracion_clinica_pkey`: `PRIMARY KEY (id)`

**Triggers:**
- `trg_configuracion_clinica_updated_at`: `CREATE TRIGGER trg_configuracion_clinica_updated_at BEFORE UPDATE ON operacion.configuracion_clinica FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.contenido_portal`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `clave` | `character varying(60)` | NOT NULL |  |
| 3 | `titulo` | `character varying(150)` | NOT NULL |  |
| 4 | `contenido` | `text` | NOT NULL |  |
| 5 | `orden` | `smallint` | NOT NULL | `0` |
| 6 | `activo` | `boolean` | NOT NULL | `true` |
| 7 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 8 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 9 | `updated_by` | `uuid` | NULL |  |
| 10 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **FK** `contenido_portal_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `contenido_portal_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- [UNIQUE] `uq_contenido_portal_clave`: `CREATE UNIQUE INDEX uq_contenido_portal_clave ON operacion.contenido_portal USING btree (clave) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_contenido_portal_updated_at`: `CREATE TRIGGER trg_contenido_portal_updated_at BEFORE UPDATE ON operacion.contenido_portal FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.cuenta_cobro_detalles`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `cuenta_cobro_id` | `uuid` | NOT NULL |  |
| 3 | `servicio_id` | `uuid` | NOT NULL |  |
| 4 | `procedimiento_clinico_id` | `uuid` | NULL |  |
| 5 | `descripcion_item` | `character varying(180)` | NOT NULL |  |
| 6 | `cantidad` | `integer` | NOT NULL | `1` |
| 7 | `precio_unitario` | `numeric(10,2)` | NOT NULL |  |
| 8 | `descuento_linea` | `numeric(10,2)` | NOT NULL | `0.00` |
| 9 | `subtotal_linea` | `numeric(10,2)` | NULL | **GENERATED ALWAYS AS** `(((cantidad)::numeric * precio_unitario) - descuento_linea)` **STORED** |
| 10 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 11 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 12 | `created_by` | `uuid` | NULL |  |
| 13 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `ck_detalle_descuento_valido`: `CHECK ((descuento_linea <= ((cantidad)::numeric * precio_unitario)))`
- **CHECK** `cuenta_cobro_detalles_cantidad_check`: `CHECK ((cantidad > 0))`
- **CHECK** `cuenta_cobro_detalles_descuento_linea_check`: `CHECK ((descuento_linea >= (0)::numeric))`
- **CHECK** `cuenta_cobro_detalles_precio_unitario_check`: `CHECK ((precio_unitario >= (0)::numeric))`
- **FK** `cuenta_cobro_detalles_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `cuenta_cobro_detalles_cuenta_cobro_id_fkey`: `FOREIGN KEY (cuenta_cobro_id) REFERENCES operacion.cuentas_cobro(id) ON DELETE RESTRICT`
- **FK** `cuenta_cobro_detalles_procedimiento_clinico_id_fkey`: `FOREIGN KEY (procedimiento_clinico_id) REFERENCES clinico.procedimientos_clinicos(id) ON DELETE RESTRICT`
- **FK** `cuenta_cobro_detalles_servicio_id_fkey`: `FOREIGN KEY (servicio_id) REFERENCES operacion.servicios_odontologicos(id) ON DELETE RESTRICT`
- **PK** `cuenta_cobro_detalles_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_cuenta_detalles_cuenta`: `CREATE INDEX idx_cuenta_detalles_cuenta ON operacion.cuenta_cobro_detalles USING btree (cuenta_cobro_id) WHERE (deleted_at IS NULL)`
- `idx_cuenta_detalles_procedimiento`: `CREATE INDEX idx_cuenta_detalles_procedimiento ON operacion.cuenta_cobro_detalles USING btree (procedimiento_clinico_id) WHERE ((procedimiento_clinico_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_cuenta_detalles_servicio`: `CREATE INDEX idx_cuenta_detalles_servicio ON operacion.cuenta_cobro_detalles USING btree (servicio_id) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_cuenta_cobro_detalles_no_delete`: `CREATE TRIGGER trg_cuenta_cobro_detalles_no_delete BEFORE DELETE ON operacion.cuenta_cobro_detalles FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_cuenta_cobro_detalles_updated_at`: `CREATE TRIGGER trg_cuenta_cobro_detalles_updated_at BEFORE UPDATE ON operacion.cuenta_cobro_detalles FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`
- `trg_detalles_recalcular_subtotal`: `CREATE TRIGGER trg_detalles_recalcular_subtotal AFTER INSERT OR DELETE OR UPDATE ON operacion.cuenta_cobro_detalles FOR EACH ROW EXECUTE FUNCTION operacion.fn_recalcular_subtotal_cuenta()`

### `operacion.cuentas_cobro`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `numero_cuenta` | `character varying(30)` | NOT NULL | `('CTA-'::text \|\| upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))` |
| 3 | `paciente_id` | `uuid` | NOT NULL |  |
| 4 | `cita_id` | `uuid` | NULL |  |
| 5 | `subtotal` | `numeric(10,2)` | NOT NULL | `0.00` |
| 6 | `porcentaje_descuento` | `numeric(5,2)` | NOT NULL | `0.00` |
| 7 | `monto_descuento` | `numeric(10,2)` | NOT NULL | `0.00` |
| 8 | `total_neto` | `numeric(10,2)` | NULL | **GENERATED ALWAYS AS** `(subtotal - monto_descuento)` **STORED** |
| 9 | `total_pagado` | `numeric(10,2)` | NOT NULL | `0.00` |
| 10 | `saldo_pendiente` | `numeric(10,2)` | NULL | **GENERATED ALWAYS AS** `((subtotal - monto_descuento) - total_pagado)` **STORED** |
| 11 | `estado` | `character varying(20)` | NOT NULL | `'PENDIENTE'::character varying` |
| 12 | `motivo_descuento` | `character varying(200)` | NULL |  |
| 13 | `descuento_autorizado_por` | `uuid` | NULL |  |
| 14 | `anulada_en` | `timestamp with time zone` | NULL |  |
| 15 | `motivo_anulacion` | `character varying(250)` | NULL |  |
| 16 | `observaciones` | `character varying(300)` | NULL |  |
| 17 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 18 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 19 | `created_by` | `uuid` | NULL |  |
| 20 | `updated_by` | `uuid` | NULL |  |
| 21 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `ck_cuentas_anulacion`: `CHECK ((((estado)::text <> 'ANULADA'::text) OR (anulada_en IS NOT NULL)))`
- **CHECK** `ck_cuentas_anulacion_sin_pagos`: `CHECK ((((estado)::text <> 'ANULADA'::text) OR (total_pagado = (0)::numeric)))`
- **CHECK** `ck_cuentas_descuento_valido`: `CHECK ((monto_descuento <= subtotal))`
- **CHECK** `ck_cuentas_motivo_descuento`: `CHECK (((monto_descuento = (0)::numeric) OR (motivo_descuento IS NOT NULL)))`
- **CHECK** `ck_cuentas_no_sobrepago`: `CHECK ((total_pagado <= (subtotal - monto_descuento)))`
- **CHECK** `cuentas_cobro_estado_check`: `CHECK (((estado)::text = ANY ((ARRAY['PENDIENTE'::character varying, 'PARCIAL'::character varying, 'PAGADA'::character varying, 'ANULADA'::character varying])::text[])))`
- **CHECK** `cuentas_cobro_monto_descuento_check`: `CHECK ((monto_descuento >= (0)::numeric))`
- **CHECK** `cuentas_cobro_porcentaje_descuento_check`: `CHECK (((porcentaje_descuento >= (0)::numeric) AND (porcentaje_descuento <= (100)::numeric)))`
- **CHECK** `cuentas_cobro_subtotal_check`: `CHECK ((subtotal >= (0)::numeric))`
- **CHECK** `cuentas_cobro_total_pagado_check`: `CHECK ((total_pagado >= (0)::numeric))`
- **FK** `cuentas_cobro_cita_id_fkey`: `FOREIGN KEY (cita_id) REFERENCES operacion.citas(id) ON DELETE RESTRICT`
- **FK** `cuentas_cobro_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `cuentas_cobro_descuento_autorizado_por_fkey`: `FOREIGN KEY (descuento_autorizado_por) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `cuentas_cobro_paciente_id_fkey`: `FOREIGN KEY (paciente_id) REFERENCES operacion.pacientes(id) ON DELETE RESTRICT`
- **FK** `cuentas_cobro_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `cuentas_cobro_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_cuentas_cobro_cita`: `CREATE INDEX idx_cuentas_cobro_cita ON operacion.cuentas_cobro USING btree (cita_id) WHERE ((cita_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_cuentas_cobro_paciente`: `CREATE INDEX idx_cuentas_cobro_paciente ON operacion.cuentas_cobro USING btree (paciente_id, estado) WHERE (deleted_at IS NULL)`
- `idx_cuentas_cobro_saldos_pendientes`: `CREATE INDEX idx_cuentas_cobro_saldos_pendientes ON operacion.cuentas_cobro USING btree (paciente_id, saldo_pendiente) WHERE ((saldo_pendiente > (0)::numeric) AND ((estado)::text <> 'ANULADA'::text) AND (deleted_at IS NULL))`
- [UNIQUE] `uq_cuentas_cobro_numero`: `CREATE UNIQUE INDEX uq_cuentas_cobro_numero ON operacion.cuentas_cobro USING btree (numero_cuenta) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_cuentas_cobro_no_delete`: `CREATE TRIGGER trg_cuentas_cobro_no_delete BEFORE DELETE ON operacion.cuentas_cobro FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_cuentas_cobro_updated_at`: `CREATE TRIGGER trg_cuentas_cobro_updated_at BEFORE UPDATE ON operacion.cuentas_cobro FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`
- `trg_cuentas_validar_descuento`: `CREATE TRIGGER trg_cuentas_validar_descuento BEFORE INSERT OR UPDATE OF subtotal, porcentaje_descuento, monto_descuento, total_pagado, estado ON operacion.cuentas_cobro FOR EACH ROW EXECUTE FUNCTION operacion.fn_validar_descuento_cuenta()`

### `operacion.empleados`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `usuario_id` | `uuid` | NOT NULL |  |
| 3 | `nombres` | `character varying(80)` | NOT NULL |  |
| 4 | `apellidos` | `character varying(80)` | NOT NULL |  |
| 5 | `documento_identidad` | `character varying(30)` | NOT NULL |  |
| 6 | `cargo` | `character varying(60)` | NOT NULL |  |
| 7 | `telefono` | `character varying(30)` | NULL |  |
| 8 | `direccion` | `character varying(250)` | NULL |  |
| 9 | `fecha_ingreso` | `date` | NOT NULL | `CURRENT_DATE` |
| 10 | `fecha_baja` | `date` | NULL |  |
| 11 | `activo` | `boolean` | NOT NULL | `true` |
| 12 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 13 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 14 | `created_by` | `uuid` | NULL |  |
| 15 | `updated_by` | `uuid` | NULL |  |
| 16 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `ck_empleados_baja`: `CHECK (((fecha_baja IS NULL) OR (fecha_baja >= fecha_ingreso)))`
- **FK** `empleados_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `empleados_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `empleados_usuario_id_fkey`: `FOREIGN KEY (usuario_id) REFERENCES seguridad.cuentas_usuario(id) ON DELETE RESTRICT`
- **PK** `empleados_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_empleados_activo`: `CREATE INDEX idx_empleados_activo ON operacion.empleados USING btree (activo) WHERE (deleted_at IS NULL)`
- [UNIQUE] `uq_empleados_doc`: `CREATE UNIQUE INDEX uq_empleados_doc ON operacion.empleados USING btree (documento_identidad) WHERE (deleted_at IS NULL)`
- [UNIQUE] `uq_empleados_usuario`: `CREATE UNIQUE INDEX uq_empleados_usuario ON operacion.empleados USING btree (usuario_id) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_empleados_updated_at`: `CREATE TRIGGER trg_empleados_updated_at BEFORE UPDATE ON operacion.empleados FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.especialidades`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `smallint` | NOT NULL | GENERATED BY DEFAULT AS IDENTITY |
| 2 | `codigo` | `character varying(40)` | NOT NULL |  |
| 3 | `nombre` | `character varying(100)` | NOT NULL |  |
| 4 | `es_pediatrica` | `boolean` | NOT NULL | `false` |
| 5 | `descripcion` | `character varying(250)` | NULL |  |
| 6 | `activo` | `boolean` | NOT NULL | `true` |
| 7 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 8 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **PK** `especialidades_pkey`: `PRIMARY KEY (id)`
- **UNIQUE** `especialidades_codigo_key`: `UNIQUE (codigo)`
- **UNIQUE** `especialidades_nombre_key`: `UNIQUE (nombre)`

**Índices (no PK):**
- [UNIQUE] `especialidades_codigo_key`: `CREATE UNIQUE INDEX especialidades_codigo_key ON operacion.especialidades USING btree (codigo)`
- [UNIQUE] `especialidades_nombre_key`: `CREATE UNIQUE INDEX especialidades_nombre_key ON operacion.especialidades USING btree (nombre)`

**Triggers:**
- `trg_especialidades_updated_at`: `CREATE TRIGGER trg_especialidades_updated_at BEFORE UPDATE ON operacion.especialidades FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.horarios_laborales`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `profesional_id` | `uuid` | NOT NULL |  |
| 3 | `dia_semana` | `smallint` | NOT NULL |  |
| 4 | `hora_inicio` | `time without time zone` | NOT NULL |  |
| 5 | `hora_fin` | `time without time zone` | NOT NULL |  |
| 6 | `vigente_desde` | `date` | NOT NULL | `CURRENT_DATE` |
| 7 | `vigente_hasta` | `date` | NULL |  |
| 8 | `activo` | `boolean` | NOT NULL | `true` |
| 9 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 10 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 11 | `created_by` | `uuid` | NULL |  |
| 12 | `updated_by` | `uuid` | NULL |  |
| 13 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `ck_horarios_rango`: `CHECK ((hora_fin > hora_inicio))`
- **CHECK** `ck_horarios_vigencia`: `CHECK (((vigente_hasta IS NULL) OR (vigente_hasta >= vigente_desde)))`
- **CHECK** `horarios_laborales_dia_semana_check`: `CHECK (((dia_semana >= 1) AND (dia_semana <= 7)))`
- **FK** `horarios_laborales_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `horarios_laborales_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `horarios_laborales_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `horarios_laborales_pkey`: `PRIMARY KEY (id)`
- **EXCLUDE** `ex_horarios_laborales_sin_solape`: `EXCLUDE USING gist (profesional_id WITH =, dia_semana WITH =, daterange(vigente_desde, vigente_hasta, '[]'::text) WITH &&, tsrange(('2000-01-01'::date + hora_inicio), ('2000-01-01'::date + hora_fin), '[)'::text) WITH &&) WHERE (((activo = true) AND (deleted_at IS NULL)))`

**Índices (no PK):**
- `ex_horarios_laborales_sin_solape`: `CREATE INDEX ex_horarios_laborales_sin_solape ON operacion.horarios_laborales USING gist (profesional_id, dia_semana, daterange(vigente_desde, vigente_hasta, '[]'::text), tsrange(('2000-01-01'::date + hora_inicio), ('2000-01-01'::date + hora_fin), '[)'::text)) WHERE ((activo = true) AND (deleted_at IS NULL))`
- `idx_horarios_prof_dia`: `CREATE INDEX idx_horarios_prof_dia ON operacion.horarios_laborales USING btree (profesional_id, dia_semana) WHERE ((activo = true) AND (deleted_at IS NULL))`

**Triggers:**
- `trg_horarios_laborales_updated_at`: `CREATE TRIGGER trg_horarios_laborales_updated_at BEFORE UPDATE ON operacion.horarios_laborales FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.paciente_tutores`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `paciente_id` | `uuid` | NOT NULL |  |
| 2 | `tutor_id` | `uuid` | NOT NULL |  |
| 3 | `parentesco` | `character varying(30)` | NOT NULL |  |
| 4 | `es_principal` | `boolean` | NOT NULL | `true` |
| 5 | `autorizado_reservas` | `boolean` | NOT NULL | `true` |
| 6 | `autorizado_consentimiento` | `boolean` | NOT NULL | `true` |
| 7 | `activo` | `boolean` | NOT NULL | `true` |
| 8 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 9 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 10 | `created_by` | `uuid` | NULL |  |

**Restricciones:**
- **CHECK** `paciente_tutores_parentesco_check`: `CHECK (((parentesco)::text = ANY ((ARRAY['PADRE'::character varying, 'MADRE'::character varying, 'TUTOR_LEGAL'::character varying, 'ABUELO'::character varying, 'OTRO'::character varying])::text[])))`
- **FK** `paciente_tutores_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `paciente_tutores_paciente_id_fkey`: `FOREIGN KEY (paciente_id) REFERENCES operacion.pacientes(id) ON DELETE RESTRICT`
- **FK** `paciente_tutores_tutor_id_fkey`: `FOREIGN KEY (tutor_id) REFERENCES operacion.tutores(id) ON DELETE RESTRICT`
- **PK** `paciente_tutores_pkey`: `PRIMARY KEY (paciente_id, tutor_id)`

**Índices (no PK):**
- `idx_paciente_tutores_tutor`: `CREATE INDEX idx_paciente_tutores_tutor ON operacion.paciente_tutores USING btree (tutor_id) WHERE (activo = true)`

**Triggers:**
- `trg_paciente_tutores_updated_at`: `CREATE TRIGGER trg_paciente_tutores_updated_at BEFORE UPDATE ON operacion.paciente_tutores FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.pacientes`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `usuario_id` | `uuid` | NULL |  |
| 3 | `codigo_paciente` | `character varying(30)` | NOT NULL | `('PAC-'::text \|\| upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))` |
| 4 | `nombres` | `character varying(80)` | NOT NULL |  |
| 5 | `apellidos` | `character varying(80)` | NOT NULL |  |
| 6 | `documento_identidad` | `character varying(30)` | NULL |  |
| 7 | `fecha_nacimiento` | `date` | NOT NULL |  |
| 8 | `sexo` | `character varying(15)` | NULL |  |
| 9 | `telefono` | `character varying(30)` | NULL |  |
| 10 | `email` | `character varying(150)` | NULL |  |
| 11 | `direccion` | `character varying(250)` | NULL |  |
| 12 | `contacto_emergencia_nombre` | `character varying(120)` | NULL |  |
| 13 | `contacto_emergencia_telefono` | `character varying(30)` | NULL |  |
| 14 | `es_menor` | `boolean` | NOT NULL | `false` |
| 15 | `activo` | `boolean` | NOT NULL | `true` |
| 16 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 17 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 18 | `created_by` | `uuid` | NULL |  |
| 19 | `updated_by` | `uuid` | NULL |  |
| 20 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `ck_pacientes_fecha_nac`: `CHECK ((fecha_nacimiento >= '1900-01-01'::date))`
- **CHECK** `pacientes_sexo_check`: `CHECK (((sexo)::text = ANY ((ARRAY['MASCULINO'::character varying, 'FEMENINO'::character varying, 'OTRO'::character varying, 'NO_ESPECIFICA'::character varying])::text[])))`
- **FK** `pacientes_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `pacientes_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `pacientes_usuario_id_fkey`: `FOREIGN KEY (usuario_id) REFERENCES seguridad.cuentas_usuario(id) ON DELETE RESTRICT`
- **PK** `pacientes_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_pacientes_apellidos_nombres`: `CREATE INDEX idx_pacientes_apellidos_nombres ON operacion.pacientes USING btree (apellidos, nombres) WHERE (deleted_at IS NULL)`
- `idx_pacientes_fecha_nac`: `CREATE INDEX idx_pacientes_fecha_nac ON operacion.pacientes USING btree (fecha_nacimiento) WHERE (deleted_at IS NULL)`
- [UNIQUE] `uq_pacientes_codigo`: `CREATE UNIQUE INDEX uq_pacientes_codigo ON operacion.pacientes USING btree (codigo_paciente) WHERE (deleted_at IS NULL)`
- [UNIQUE] `uq_pacientes_doc`: `CREATE UNIQUE INDEX uq_pacientes_doc ON operacion.pacientes USING btree (documento_identidad) WHERE ((documento_identidad IS NOT NULL) AND (deleted_at IS NULL))`
- [UNIQUE] `uq_pacientes_usuario`: `CREATE UNIQUE INDEX uq_pacientes_usuario ON operacion.pacientes USING btree (usuario_id) WHERE ((usuario_id IS NOT NULL) AND (deleted_at IS NULL))`

**Triggers:**
- `trg_pacientes_updated_at`: `CREATE TRIGGER trg_pacientes_updated_at BEFORE UPDATE ON operacion.pacientes FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`
- `trg_pacientes_validar_fecha_nac`: `CREATE TRIGGER trg_pacientes_validar_fecha_nac BEFORE INSERT OR UPDATE OF fecha_nacimiento ON operacion.pacientes FOR EACH ROW EXECUTE FUNCTION operacion.fn_validar_paciente_fecha_nac()`

### `operacion.pagos`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `numero_comprobante` | `character varying(30)` | NOT NULL | `('REC-'::text \|\| upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))` |
| 3 | `cuenta_cobro_id` | `uuid` | NOT NULL |  |
| 4 | `paciente_id` | `uuid` | NOT NULL |  |
| 5 | `monto` | `numeric(10,2)` | NOT NULL |  |
| 6 | `moneda` | `character(3)` | NOT NULL | `'BOB'::bpchar` |
| 7 | `metodo_pago` | `character varying(20)` | NOT NULL |  |
| 8 | `referencia_operacion` | `character varying(100)` | NULL |  |
| 9 | `fecha_pago` | `timestamp with time zone` | NOT NULL | `now()` |
| 10 | `anulado` | `boolean` | NOT NULL | `false` |
| 11 | `anulado_en` | `timestamp with time zone` | NULL |  |
| 12 | `motivo_anulacion` | `character varying(250)` | NULL |  |
| 13 | `observaciones` | `character varying(300)` | NULL |  |
| 14 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 15 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 16 | `created_by` | `uuid` | NULL |  |
| 17 | `updated_by` | `uuid` | NULL |  |
| 18 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `ck_pagos_anulacion`: `CHECK (((NOT anulado) OR (anulado_en IS NOT NULL)))`
- **CHECK** `pagos_metodo_pago_check`: `CHECK (((metodo_pago)::text = ANY ((ARRAY['EFECTIVO'::character varying, 'QR'::character varying, 'TRANSFERENCIA'::character varying, 'TARJETA'::character varying])::text[])))`
- **CHECK** `pagos_moneda_check`: `CHECK ((moneda = 'BOB'::bpchar))`
- **CHECK** `pagos_monto_check`: `CHECK ((monto > (0)::numeric))`
- **FK** `pagos_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `pagos_cuenta_cobro_id_fkey`: `FOREIGN KEY (cuenta_cobro_id) REFERENCES operacion.cuentas_cobro(id) ON DELETE RESTRICT`
- **FK** `pagos_paciente_id_fkey`: `FOREIGN KEY (paciente_id) REFERENCES operacion.pacientes(id) ON DELETE RESTRICT`
- **FK** `pagos_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `pagos_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_pagos_cuenta`: `CREATE INDEX idx_pagos_cuenta ON operacion.pagos USING btree (cuenta_cobro_id) WHERE ((anulado = false) AND (deleted_at IS NULL))`
- `idx_pagos_fecha_ingresos`: `CREATE INDEX idx_pagos_fecha_ingresos ON operacion.pagos USING btree (fecha_pago, metodo_pago) WHERE ((anulado = false) AND (deleted_at IS NULL))`
- `idx_pagos_paciente_fecha`: `CREATE INDEX idx_pagos_paciente_fecha ON operacion.pagos USING btree (paciente_id, fecha_pago DESC) WHERE ((anulado = false) AND (deleted_at IS NULL))`
- [UNIQUE] `uq_pagos_comprobante`: `CREATE UNIQUE INDEX uq_pagos_comprobante ON operacion.pagos USING btree (numero_comprobante) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_pagos_no_delete`: `CREATE TRIGGER trg_pagos_no_delete BEFORE DELETE ON operacion.pagos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_pagos_recalcular_saldo`: `CREATE TRIGGER trg_pagos_recalcular_saldo AFTER INSERT OR DELETE OR UPDATE ON operacion.pagos FOR EACH ROW EXECUTE FUNCTION operacion.fn_recalcular_total_pagado()`
- `trg_pagos_updated_at`: `CREATE TRIGGER trg_pagos_updated_at BEFORE UPDATE ON operacion.pagos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`
- `trg_pagos_validar`: `CREATE TRIGGER trg_pagos_validar BEFORE INSERT OR UPDATE ON operacion.pagos FOR EACH ROW EXECUTE FUNCTION operacion.fn_validar_pago()`

### `operacion.profesional_especialidades`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `profesional_id` | `uuid` | NOT NULL |  |
| 2 | `especialidad_id` | `smallint` | NOT NULL |  |
| 3 | `activo` | `boolean` | NOT NULL | `true` |
| 4 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 5 | `created_by` | `uuid` | NULL |  |

**Restricciones:**
- **FK** `profesional_especialidades_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `profesional_especialidades_especialidad_id_fkey`: `FOREIGN KEY (especialidad_id) REFERENCES operacion.especialidades(id) ON DELETE RESTRICT`
- **FK** `profesional_especialidades_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **PK** `profesional_especialidades_pkey`: `PRIMARY KEY (profesional_id, especialidad_id)`

**Índices (no PK):**
- `idx_prof_esp_especialidad`: `CREATE INDEX idx_prof_esp_especialidad ON operacion.profesional_especialidades USING btree (especialidad_id) WHERE (activo = true)`

### `operacion.profesional_servicios`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `profesional_id` | `uuid` | NOT NULL |  |
| 2 | `servicio_id` | `uuid` | NOT NULL |  |
| 3 | `precio_personalizado` | `numeric(10,2)` | NULL |  |
| 4 | `habilitado` | `boolean` | NOT NULL | `true` |
| 5 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 6 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 7 | `created_by` | `uuid` | NULL |  |

**Restricciones:**
- **CHECK** `profesional_servicios_precio_personalizado_check`: `CHECK (((precio_personalizado IS NULL) OR (precio_personalizado >= (0)::numeric)))`
- **FK** `profesional_servicios_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `profesional_servicios_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `profesional_servicios_servicio_id_fkey`: `FOREIGN KEY (servicio_id) REFERENCES operacion.servicios_odontologicos(id) ON DELETE RESTRICT`
- **PK** `profesional_servicios_pkey`: `PRIMARY KEY (profesional_id, servicio_id)`

**Índices (no PK):**
- `idx_prof_serv_servicio`: `CREATE INDEX idx_prof_serv_servicio ON operacion.profesional_servicios USING btree (servicio_id) WHERE (habilitado = true)`

**Triggers:**
- `trg_profesional_servicios_updated_at`: `CREATE TRIGGER trg_profesional_servicios_updated_at BEFORE UPDATE ON operacion.profesional_servicios FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.profesionales`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `empleado_id` | `uuid` | NOT NULL |  |
| 3 | `especialidad_principal_id` | `smallint` | NOT NULL |  |
| 4 | `matricula_profesional` | `character varying(50)` | NOT NULL |  |
| 5 | `biografia` | `text` | NULL |  |
| 6 | `foto_url` | `character varying(500)` | NULL |  |
| 7 | `color_agenda` | `character(7)` | NULL |  |
| 8 | `visible_portal` | `boolean` | NOT NULL | `true` |
| 9 | `activo` | `boolean` | NOT NULL | `true` |
| 10 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 11 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 12 | `created_by` | `uuid` | NULL |  |
| 13 | `updated_by` | `uuid` | NULL |  |
| 14 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `profesionales_color_agenda_check`: `CHECK (((color_agenda IS NULL) OR (color_agenda ~ '^#[0-9A-Fa-f]{6}$'::text)))`
- **FK** `profesionales_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `profesionales_empleado_id_fkey`: `FOREIGN KEY (empleado_id) REFERENCES operacion.empleados(id) ON DELETE RESTRICT`
- **FK** `profesionales_especialidad_principal_id_fkey`: `FOREIGN KEY (especialidad_principal_id) REFERENCES operacion.especialidades(id) ON DELETE RESTRICT`
- **FK** `profesionales_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `profesionales_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_profesionales_especialidad`: `CREATE INDEX idx_profesionales_especialidad ON operacion.profesionales USING btree (especialidad_principal_id) WHERE ((activo = true) AND (deleted_at IS NULL))`
- [UNIQUE] `uq_profesionales_empleado`: `CREATE UNIQUE INDEX uq_profesionales_empleado ON operacion.profesionales USING btree (empleado_id) WHERE (deleted_at IS NULL)`
- [UNIQUE] `uq_profesionales_matricula`: `CREATE UNIQUE INDEX uq_profesionales_matricula ON operacion.profesionales USING btree (matricula_profesional) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_profesionales_updated_at`: `CREATE TRIGGER trg_profesionales_updated_at BEFORE UPDATE ON operacion.profesionales FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.servicios_odontologicos`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `codigo` | `character varying(20)` | NOT NULL |  |
| 3 | `nombre` | `character varying(120)` | NOT NULL |  |
| 4 | `descripcion` | `text` | NULL |  |
| 5 | `area_atencion` | `character varying(20)` | NOT NULL |  |
| 6 | `duracion_minutos` | `integer` | NOT NULL |  |
| 7 | `precio_referencial` | `numeric(10,2)` | NOT NULL |  |
| 8 | `requiere_consentimiento` | `boolean` | NOT NULL | `false` |
| 9 | `visible_portal` | `boolean` | NOT NULL | `true` |
| 10 | `activo` | `boolean` | NOT NULL | `true` |
| 11 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 12 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 13 | `created_by` | `uuid` | NULL |  |
| 14 | `updated_by` | `uuid` | NULL |  |
| 15 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `servicios_odontologicos_area_atencion_check`: `CHECK (((area_atencion)::text = ANY ((ARRAY['GENERAL'::character varying, 'INFANTIL'::character varying])::text[])))`
- **CHECK** `servicios_odontologicos_duracion_minutos_check`: `CHECK (((duracion_minutos >= 5) AND (duracion_minutos <= 480)))`
- **CHECK** `servicios_odontologicos_precio_referencial_check`: `CHECK ((precio_referencial >= (0)::numeric))`
- **FK** `servicios_odontologicos_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `servicios_odontologicos_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `servicios_odontologicos_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_servicios_area_activo`: `CREATE INDEX idx_servicios_area_activo ON operacion.servicios_odontologicos USING btree (area_atencion) WHERE ((activo = true) AND (deleted_at IS NULL))`
- [UNIQUE] `uq_servicios_codigo`: `CREATE UNIQUE INDEX uq_servicios_codigo ON operacion.servicios_odontologicos USING btree (codigo) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_servicios_odontologicos_updated_at`: `CREATE TRIGGER trg_servicios_odontologicos_updated_at BEFORE UPDATE ON operacion.servicios_odontologicos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `operacion.tutores`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `usuario_id` | `uuid` | NULL |  |
| 3 | `paciente_id` | `uuid` | NULL |  |
| 4 | `nombres` | `character varying(80)` | NOT NULL |  |
| 5 | `apellidos` | `character varying(80)` | NOT NULL |  |
| 6 | `documento_identidad` | `character varying(30)` | NOT NULL |  |
| 7 | `telefono` | `character varying(30)` | NOT NULL |  |
| 8 | `email` | `character varying(150)` | NULL |  |
| 9 | `direccion` | `character varying(250)` | NULL |  |
| 10 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 11 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 12 | `created_by` | `uuid` | NULL |  |
| 13 | `updated_by` | `uuid` | NULL |  |
| 14 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **FK** `tutores_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `tutores_paciente_id_fkey`: `FOREIGN KEY (paciente_id) REFERENCES operacion.pacientes(id) ON DELETE RESTRICT`
- **FK** `tutores_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `tutores_usuario_id_fkey`: `FOREIGN KEY (usuario_id) REFERENCES seguridad.cuentas_usuario(id) ON DELETE RESTRICT`
- **PK** `tutores_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_tutores_paciente`: `CREATE INDEX idx_tutores_paciente ON operacion.tutores USING btree (paciente_id) WHERE ((paciente_id IS NOT NULL) AND (deleted_at IS NULL))`
- [UNIQUE] `uq_tutores_doc`: `CREATE UNIQUE INDEX uq_tutores_doc ON operacion.tutores USING btree (documento_identidad) WHERE (deleted_at IS NULL)`
- [UNIQUE] `uq_tutores_usuario`: `CREATE UNIQUE INDEX uq_tutores_usuario ON operacion.tutores USING btree (usuario_id) WHERE ((usuario_id IS NOT NULL) AND (deleted_at IS NULL))`

**Triggers:**
- `trg_tutores_updated_at`: `CREATE TRIGGER trg_tutores_updated_at BEFORE UPDATE ON operacion.tutores FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

## 3. Esquema `clinico` (Historia Clínica Confidencial RN-08/RN-12 — 8 tablas)

### `clinico.accesos_clinicos_autorizados`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `expediente_id` | `uuid` | NOT NULL |  |
| 3 | `profesional_id` | `uuid` | NOT NULL |  |
| 4 | `motivo_autorizacion` | `character varying(200)` | NOT NULL |  |
| 5 | `vigente_desde` | `timestamp with time zone` | NOT NULL | `now()` |
| 6 | `vigente_hasta` | `timestamp with time zone` | NULL |  |
| 7 | `activo` | `boolean` | NOT NULL | `true` |
| 8 | `autorizado_por` | `uuid` | NULL |  |
| 9 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 10 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **CHECK** `ck_acceso_clinico_vigencia`: `CHECK (((vigente_hasta IS NULL) OR (vigente_hasta > vigente_desde)))`
- **FK** `accesos_clinicos_autorizados_autorizado_por_fkey`: `FOREIGN KEY (autorizado_por) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `accesos_clinicos_autorizados_expediente_id_fkey`: `FOREIGN KEY (expediente_id) REFERENCES clinico.expedientes_clinicos(id) ON DELETE RESTRICT`
- **FK** `accesos_clinicos_autorizados_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **PK** `accesos_clinicos_autorizados_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_accesos_clinicos_exp_prof`: `CREATE INDEX idx_accesos_clinicos_exp_prof ON clinico.accesos_clinicos_autorizados USING btree (expediente_id, profesional_id) WHERE (activo = true)`
- `idx_accesos_clinicos_prof_exp`: `CREATE INDEX idx_accesos_clinicos_prof_exp ON clinico.accesos_clinicos_autorizados USING btree (profesional_id, expediente_id) WHERE (activo = true)`

**Triggers:**
- `trg_accesos_clinicos_autorizados_no_delete`: `CREATE TRIGGER trg_accesos_clinicos_autorizados_no_delete BEFORE DELETE ON clinico.accesos_clinicos_autorizados FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_accesos_clinicos_autorizados_updated_at`: `CREATE TRIGGER trg_accesos_clinicos_autorizados_updated_at BEFORE UPDATE ON clinico.accesos_clinicos_autorizados FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `clinico.atenciones_clinicas`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `expediente_id` | `uuid` | NOT NULL |  |
| 3 | `cita_id` | `uuid` | NULL |  |
| 4 | `profesional_id` | `uuid` | NOT NULL |  |
| 5 | `fecha_atencion` | `timestamp with time zone` | NOT NULL | `now()` |
| 6 | `motivo_consulta` | `text` | NOT NULL |  |
| 7 | `evaluacion_clinica` | `text` | NOT NULL |  |
| 8 | `evolucion_observaciones` | `text` | NULL |  |
| 9 | `indicaciones_paciente` | `text` | NULL |  |
| 10 | `fecha_proxima_cita_sugerida` | `date` | NULL |  |
| 11 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 12 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 13 | `created_by` | `uuid` | NULL |  |
| 14 | `updated_by` | `uuid` | NULL |  |
| 15 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **FK** `atenciones_clinicas_cita_id_fkey`: `FOREIGN KEY (cita_id) REFERENCES operacion.citas(id) ON DELETE RESTRICT`
- **FK** `atenciones_clinicas_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `atenciones_clinicas_expediente_id_fkey`: `FOREIGN KEY (expediente_id) REFERENCES clinico.expedientes_clinicos(id) ON DELETE RESTRICT`
- **FK** `atenciones_clinicas_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `atenciones_clinicas_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `atenciones_clinicas_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_atenciones_exp_fecha`: `CREATE INDEX idx_atenciones_exp_fecha ON clinico.atenciones_clinicas USING btree (expediente_id, fecha_atencion DESC) WHERE (deleted_at IS NULL)`
- `idx_atenciones_prof_fecha`: `CREATE INDEX idx_atenciones_prof_fecha ON clinico.atenciones_clinicas USING btree (profesional_id, fecha_atencion DESC) WHERE (deleted_at IS NULL)`
- [UNIQUE] `uq_atenciones_cita`: `CREATE UNIQUE INDEX uq_atenciones_cita ON clinico.atenciones_clinicas USING btree (cita_id) WHERE ((cita_id IS NOT NULL) AND (deleted_at IS NULL))`

**Triggers:**
- `trg_atenciones_clinicas_no_delete`: `CREATE TRIGGER trg_atenciones_clinicas_no_delete BEFORE DELETE ON clinico.atenciones_clinicas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_atenciones_clinicas_updated_at`: `CREATE TRIGGER trg_atenciones_clinicas_updated_at BEFORE UPDATE ON clinico.atenciones_clinicas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `clinico.consentimientos_informados`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `expediente_id` | `uuid` | NOT NULL |  |
| 3 | `cita_id` | `uuid` | NULL |  |
| 4 | `tutor_id` | `uuid` | NULL |  |
| 5 | `profesional_id` | `uuid` | NOT NULL |  |
| 6 | `tipo_procedimiento` | `character varying(150)` | NOT NULL |  |
| 7 | `detalle_autorizacion` | `text` | NOT NULL |  |
| 8 | `autorizado` | `boolean` | NOT NULL | `true` |
| 9 | `fecha_autorizacion` | `timestamp with time zone` | NOT NULL | `now()` |
| 10 | `revocado_en` | `timestamp with time zone` | NULL |  |
| 11 | `motivo_revocacion` | `character varying(300)` | NULL |  |
| 12 | `observaciones` | `character varying(300)` | NULL |  |
| 13 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 14 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 15 | `created_by` | `uuid` | NULL |  |
| 16 | `updated_by` | `uuid` | NULL |  |
| 17 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `ck_consentimiento_revocacion`: `CHECK (((revocado_en IS NULL) OR (revocado_en >= fecha_autorizacion)))`
- **FK** `consentimientos_informados_cita_id_fkey`: `FOREIGN KEY (cita_id) REFERENCES operacion.citas(id) ON DELETE RESTRICT`
- **FK** `consentimientos_informados_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `consentimientos_informados_expediente_id_fkey`: `FOREIGN KEY (expediente_id) REFERENCES clinico.expedientes_clinicos(id) ON DELETE RESTRICT`
- **FK** `consentimientos_informados_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `consentimientos_informados_tutor_id_fkey`: `FOREIGN KEY (tutor_id) REFERENCES operacion.tutores(id) ON DELETE RESTRICT`
- **FK** `consentimientos_informados_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `consentimientos_informados_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_consentimientos_cita`: `CREATE INDEX idx_consentimientos_cita ON clinico.consentimientos_informados USING btree (cita_id) WHERE ((cita_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_consentimientos_exp`: `CREATE INDEX idx_consentimientos_exp ON clinico.consentimientos_informados USING btree (expediente_id, fecha_autorizacion DESC) WHERE (deleted_at IS NULL)`
- `idx_consentimientos_prof`: `CREATE INDEX idx_consentimientos_prof ON clinico.consentimientos_informados USING btree (profesional_id) WHERE (deleted_at IS NULL)`
- `idx_consentimientos_tutor`: `CREATE INDEX idx_consentimientos_tutor ON clinico.consentimientos_informados USING btree (tutor_id) WHERE ((tutor_id IS NOT NULL) AND (deleted_at IS NULL))`

**Triggers:**
- `trg_consentimientos_informados_no_delete`: `CREATE TRIGGER trg_consentimientos_informados_no_delete BEFORE DELETE ON clinico.consentimientos_informados FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_consentimientos_informados_updated_at`: `CREATE TRIGGER trg_consentimientos_informados_updated_at BEFORE UPDATE ON clinico.consentimientos_informados FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `clinico.diagnosticos`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `atencion_id` | `uuid` | NOT NULL |  |
| 3 | `profesional_id` | `uuid` | NOT NULL |  |
| 4 | `codigo_cie` | `character varying(20)` | NULL |  |
| 5 | `tipo` | `character varying(15)` | NOT NULL | `'DEFINITIVO'::character varying` |
| 6 | `descripcion` | `text` | NOT NULL |  |
| 7 | `severidad` | `character varying(20)` | NULL |  |
| 8 | `pieza_dental_fdi` | `smallint` | NULL |  |
| 9 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 10 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 11 | `created_by` | `uuid` | NULL |  |
| 12 | `updated_by` | `uuid` | NULL |  |
| 13 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `diagnosticos_pieza_dental_fdi_check`: `CHECK (((pieza_dental_fdi IS NULL) OR clinico.es_pieza_fdi(pieza_dental_fdi)))`
- **CHECK** `diagnosticos_severidad_check`: `CHECK (((severidad)::text = ANY ((ARRAY['LEVE'::character varying, 'MODERADO'::character varying, 'GRAVE'::character varying])::text[])))`
- **CHECK** `diagnosticos_tipo_check`: `CHECK (((tipo)::text = ANY ((ARRAY['PRESUNTIVO'::character varying, 'DEFINITIVO'::character varying])::text[])))`
- **FK** `diagnosticos_atencion_id_fkey`: `FOREIGN KEY (atencion_id) REFERENCES clinico.atenciones_clinicas(id) ON DELETE RESTRICT`
- **FK** `diagnosticos_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `diagnosticos_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `diagnosticos_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `diagnosticos_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_diagnosticos_atencion`: `CREATE INDEX idx_diagnosticos_atencion ON clinico.diagnosticos USING btree (atencion_id) WHERE (deleted_at IS NULL)`
- `idx_diagnosticos_prof`: `CREATE INDEX idx_diagnosticos_prof ON clinico.diagnosticos USING btree (profesional_id) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_diagnosticos_no_delete`: `CREATE TRIGGER trg_diagnosticos_no_delete BEFORE DELETE ON clinico.diagnosticos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_diagnosticos_updated_at`: `CREATE TRIGGER trg_diagnosticos_updated_at BEFORE UPDATE ON clinico.diagnosticos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `clinico.evoluciones_clinicas`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `expediente_id` | `uuid` | NOT NULL |  |
| 3 | `atencion_id` | `uuid` | NULL |  |
| 4 | `profesional_id` | `uuid` | NOT NULL |  |
| 5 | `fecha_evolucion` | `timestamp with time zone` | NOT NULL | `now()` |
| 6 | `nota_evolucion` | `text` | NOT NULL |  |
| 7 | `indicaciones` | `text` | NULL |  |
| 8 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 9 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 10 | `created_by` | `uuid` | NULL |  |
| 11 | `updated_by` | `uuid` | NULL |  |
| 12 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **FK** `evoluciones_clinicas_atencion_id_fkey`: `FOREIGN KEY (atencion_id) REFERENCES clinico.atenciones_clinicas(id) ON DELETE RESTRICT`
- **FK** `evoluciones_clinicas_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `evoluciones_clinicas_expediente_id_fkey`: `FOREIGN KEY (expediente_id) REFERENCES clinico.expedientes_clinicos(id) ON DELETE RESTRICT`
- **FK** `evoluciones_clinicas_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `evoluciones_clinicas_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `evoluciones_clinicas_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_evoluciones_atencion`: `CREATE INDEX idx_evoluciones_atencion ON clinico.evoluciones_clinicas USING btree (atencion_id) WHERE ((atencion_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_evoluciones_exp_fecha`: `CREATE INDEX idx_evoluciones_exp_fecha ON clinico.evoluciones_clinicas USING btree (expediente_id, fecha_evolucion DESC) WHERE (deleted_at IS NULL)`
- `idx_evoluciones_prof`: `CREATE INDEX idx_evoluciones_prof ON clinico.evoluciones_clinicas USING btree (profesional_id) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_evoluciones_clinicas_no_delete`: `CREATE TRIGGER trg_evoluciones_clinicas_no_delete BEFORE DELETE ON clinico.evoluciones_clinicas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_evoluciones_clinicas_updated_at`: `CREATE TRIGGER trg_evoluciones_clinicas_updated_at BEFORE UPDATE ON clinico.evoluciones_clinicas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `clinico.expedientes_clinicos`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `paciente_id` | `uuid` | NOT NULL |  |
| 3 | `numero_expediente` | `character varying(30)` | NOT NULL | `('HC-'::text \|\| upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))` |
| 4 | `grupo_sanguineo` | `character varying(5)` | NULL |  |
| 5 | `antecedentes_medicos` | `text` | NULL |  |
| 6 | `alergias` | `text` | NULL |  |
| 7 | `medicamentos_actuales` | `text` | NULL |  |
| 8 | `antecedentes_odontologicos` | `text` | NULL |  |
| 9 | `observaciones_generales` | `text` | NULL |  |
| 10 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 11 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 12 | `created_by` | `uuid` | NULL |  |
| 13 | `updated_by` | `uuid` | NULL |  |
| 14 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `expedientes_clinicos_grupo_sanguineo_check`: `CHECK (((grupo_sanguineo IS NULL) OR ((grupo_sanguineo)::text = ANY ((ARRAY['A+'::character varying, 'A-'::character varying, 'B+'::character varying, 'B-'::character varying, 'AB+'::character varying, 'AB-'::character varying, 'O+'::character varying, 'O-'::character varying])::text[]))))`
- **FK** `expedientes_clinicos_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `expedientes_clinicos_paciente_id_fkey`: `FOREIGN KEY (paciente_id) REFERENCES operacion.pacientes(id) ON DELETE RESTRICT`
- **FK** `expedientes_clinicos_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `expedientes_clinicos_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- [UNIQUE] `uq_expedientes_numero`: `CREATE UNIQUE INDEX uq_expedientes_numero ON clinico.expedientes_clinicos USING btree (numero_expediente) WHERE (deleted_at IS NULL)`
- [UNIQUE] `uq_expedientes_paciente`: `CREATE UNIQUE INDEX uq_expedientes_paciente ON clinico.expedientes_clinicos USING btree (paciente_id) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_expedientes_clinicos_no_delete`: `CREATE TRIGGER trg_expedientes_clinicos_no_delete BEFORE DELETE ON clinico.expedientes_clinicos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_expedientes_clinicos_updated_at`: `CREATE TRIGGER trg_expedientes_clinicos_updated_at BEFORE UPDATE ON clinico.expedientes_clinicos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `clinico.planes_tratamiento`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `expediente_id` | `uuid` | NOT NULL |  |
| 3 | `atencion_origen_id` | `uuid` | NULL |  |
| 4 | `profesional_id` | `uuid` | NOT NULL |  |
| 5 | `titulo` | `character varying(150)` | NOT NULL |  |
| 6 | `descripcion` | `text` | NULL |  |
| 7 | `estado` | `character varying(20)` | NOT NULL | `'PLANIFICADO'::character varying` |
| 8 | `fecha_inicio` | `date` | NOT NULL | `CURRENT_DATE` |
| 9 | `fecha_fin_estimada` | `date` | NULL |  |
| 10 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 11 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 12 | `created_by` | `uuid` | NULL |  |
| 13 | `updated_by` | `uuid` | NULL |  |
| 14 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `ck_planes_fechas`: `CHECK (((fecha_fin_estimada IS NULL) OR (fecha_fin_estimada >= fecha_inicio)))`
- **CHECK** `planes_tratamiento_estado_check`: `CHECK (((estado)::text = ANY ((ARRAY['PLANIFICADO'::character varying, 'EN_PROGRESO'::character varying, 'COMPLETADO'::character varying, 'SUSPENDIDO'::character varying])::text[])))`
- **FK** `planes_tratamiento_atencion_origen_id_fkey`: `FOREIGN KEY (atencion_origen_id) REFERENCES clinico.atenciones_clinicas(id) ON DELETE RESTRICT`
- **FK** `planes_tratamiento_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `planes_tratamiento_expediente_id_fkey`: `FOREIGN KEY (expediente_id) REFERENCES clinico.expedientes_clinicos(id) ON DELETE RESTRICT`
- **FK** `planes_tratamiento_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `planes_tratamiento_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `planes_tratamiento_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_planes_atencion_origen`: `CREATE INDEX idx_planes_atencion_origen ON clinico.planes_tratamiento USING btree (atencion_origen_id) WHERE ((atencion_origen_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_planes_expediente`: `CREATE INDEX idx_planes_expediente ON clinico.planes_tratamiento USING btree (expediente_id, estado) WHERE (deleted_at IS NULL)`
- `idx_planes_prof`: `CREATE INDEX idx_planes_prof ON clinico.planes_tratamiento USING btree (profesional_id, estado) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_planes_tratamiento_no_delete`: `CREATE TRIGGER trg_planes_tratamiento_no_delete BEFORE DELETE ON clinico.planes_tratamiento FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_planes_tratamiento_updated_at`: `CREATE TRIGGER trg_planes_tratamiento_updated_at BEFORE UPDATE ON clinico.planes_tratamiento FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `clinico.procedimientos_clinicos`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `plan_tratamiento_id` | `uuid` | NOT NULL |  |
| 3 | `atencion_id` | `uuid` | NULL |  |
| 4 | `servicio_id` | `uuid` | NOT NULL |  |
| 5 | `profesional_id` | `uuid` | NOT NULL |  |
| 6 | `pieza_dental_fdi` | `smallint` | NULL |  |
| 7 | `cantidad` | `integer` | NOT NULL | `1` |
| 8 | `estado` | `character varying(20)` | NOT NULL | `'PLANIFICADO'::character varying` |
| 9 | `notas_clinicas` | `text` | NULL |  |
| 10 | `fecha_realizacion` | `timestamp with time zone` | NULL |  |
| 11 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 12 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 13 | `created_by` | `uuid` | NULL |  |
| 14 | `updated_by` | `uuid` | NULL |  |
| 15 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `procedimientos_clinicos_cantidad_check`: `CHECK ((cantidad > 0))`
- **CHECK** `procedimientos_clinicos_estado_check`: `CHECK (((estado)::text = ANY ((ARRAY['PLANIFICADO'::character varying, 'REALIZADO'::character varying, 'CANCELADO'::character varying])::text[])))`
- **CHECK** `procedimientos_clinicos_pieza_dental_fdi_check`: `CHECK (((pieza_dental_fdi IS NULL) OR clinico.es_pieza_fdi(pieza_dental_fdi)))`
- **FK** `procedimientos_clinicos_atencion_id_fkey`: `FOREIGN KEY (atencion_id) REFERENCES clinico.atenciones_clinicas(id) ON DELETE RESTRICT`
- **FK** `procedimientos_clinicos_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `procedimientos_clinicos_plan_tratamiento_id_fkey`: `FOREIGN KEY (plan_tratamiento_id) REFERENCES clinico.planes_tratamiento(id) ON DELETE RESTRICT`
- **FK** `procedimientos_clinicos_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `procedimientos_clinicos_servicio_id_fkey`: `FOREIGN KEY (servicio_id) REFERENCES operacion.servicios_odontologicos(id) ON DELETE RESTRICT`
- **FK** `procedimientos_clinicos_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `procedimientos_clinicos_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_procedimientos_atencion`: `CREATE INDEX idx_procedimientos_atencion ON clinico.procedimientos_clinicos USING btree (atencion_id) WHERE ((atencion_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_procedimientos_plan`: `CREATE INDEX idx_procedimientos_plan ON clinico.procedimientos_clinicos USING btree (plan_tratamiento_id, estado) WHERE (deleted_at IS NULL)`
- `idx_procedimientos_prof`: `CREATE INDEX idx_procedimientos_prof ON clinico.procedimientos_clinicos USING btree (profesional_id) WHERE (deleted_at IS NULL)`
- `idx_procedimientos_servicio`: `CREATE INDEX idx_procedimientos_servicio ON clinico.procedimientos_clinicos USING btree (servicio_id) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_procedimientos_clinicos_no_delete`: `CREATE TRIGGER trg_procedimientos_clinicos_no_delete BEFORE DELETE ON clinico.procedimientos_clinicos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_procedimientos_clinicos_updated_at`: `CREATE TRIGGER trg_procedimientos_clinicos_updated_at BEFORE UPDATE ON clinico.procedimientos_clinicos FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

## 4. Esquema `satelite` (Módulos Opcionales Desacoplados — 7 tablas)

### `satelite.documentos_pdf`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `tipo_documento` | `character varying(30)` | NOT NULL |  |
| 3 | `paciente_id` | `uuid` | NULL |  |
| 4 | `cita_id` | `uuid` | NULL |  |
| 5 | `pago_id` | `uuid` | NULL |  |
| 6 | `expediente_id` | `uuid` | NULL |  |
| 7 | `nombre_archivo` | `character varying(200)` | NOT NULL |  |
| 8 | `ruta_almacenamiento` | `character varying(500)` | NOT NULL |  |
| 9 | `mime_type` | `character varying(100)` | NOT NULL | `'application/pdf'::character varying` |
| 10 | `hash_sha256` | `character(64)` | NULL |  |
| 11 | `tamano_bytes` | `bigint` | NULL |  |
| 12 | `es_confidencial` | `boolean` | NOT NULL | `false` |
| 13 | `generado_por` | `uuid` | NULL |  |
| 14 | `generado_en` | `timestamp with time zone` | NOT NULL | `now()` |
| 15 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 16 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `documentos_pdf_tamano_bytes_check`: `CHECK (((tamano_bytes IS NULL) OR (tamano_bytes >= 0)))`
- **CHECK** `documentos_pdf_tipo_documento_check`: `CHECK (((tipo_documento)::text = ANY ((ARRAY['COMPROBANTE_PAGO'::character varying, 'PRESUPUESTO'::character varying, 'CONSENTIMIENTO'::character varying, 'HISTORIA_CLINICA'::character varying, 'RECETA'::character varying, 'REPORTE'::character varying])::text[])))`
- **FK** `documentos_pdf_cita_id_fkey`: `FOREIGN KEY (cita_id) REFERENCES operacion.citas(id) ON DELETE SET NULL`
- **FK** `documentos_pdf_expediente_id_fkey`: `FOREIGN KEY (expediente_id) REFERENCES clinico.expedientes_clinicos(id) ON DELETE SET NULL`
- **FK** `documentos_pdf_generado_por_fkey`: `FOREIGN KEY (generado_por) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `documentos_pdf_paciente_id_fkey`: `FOREIGN KEY (paciente_id) REFERENCES operacion.pacientes(id) ON DELETE SET NULL`
- **FK** `documentos_pdf_pago_id_fkey`: `FOREIGN KEY (pago_id) REFERENCES operacion.pagos(id) ON DELETE SET NULL`
- **PK** `documentos_pdf_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_docs_pdf_cita`: `CREATE INDEX idx_docs_pdf_cita ON satelite.documentos_pdf USING btree (cita_id) WHERE ((cita_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_docs_pdf_expediente`: `CREATE INDEX idx_docs_pdf_expediente ON satelite.documentos_pdf USING btree (expediente_id) WHERE ((expediente_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_docs_pdf_paciente_tipo`: `CREATE INDEX idx_docs_pdf_paciente_tipo ON satelite.documentos_pdf USING btree (paciente_id, tipo_documento) WHERE (deleted_at IS NULL)`
- `idx_docs_pdf_pago`: `CREATE INDEX idx_docs_pdf_pago ON satelite.documentos_pdf USING btree (pago_id) WHERE ((pago_id IS NOT NULL) AND (deleted_at IS NULL))`

**Triggers:**
- `trg_documentos_pdf_updated_at`: `CREATE TRIGGER trg_documentos_pdf_updated_at BEFORE UPDATE ON satelite.documentos_pdf FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `satelite.notificacion_intentos`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `notificacion_id` | `uuid` | NOT NULL |  |
| 3 | `intento_en` | `timestamp with time zone` | NOT NULL | `now()` |
| 4 | `resultado` | `character varying(15)` | NOT NULL |  |
| 5 | `respuesta_proveedor` | `character varying(1000)` | NULL |  |
| 6 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **CHECK** `notificacion_intentos_resultado_check`: `CHECK (((resultado)::text = ANY ((ARRAY['EXITOSO'::character varying, 'FALLIDO'::character varying])::text[])))`
- **FK** `notificacion_intentos_notificacion_id_fkey`: `FOREIGN KEY (notificacion_id) REFERENCES satelite.notificaciones_cola(id) ON DELETE RESTRICT`
- **PK** `notificacion_intentos_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_notif_intentos_notif`: `CREATE INDEX idx_notif_intentos_notif ON satelite.notificacion_intentos USING btree (notificacion_id, intento_en DESC)`

### `satelite.notificaciones_cola`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `canal` | `character varying(15)` | NOT NULL |  |
| 3 | `destinatario_usuario_id` | `uuid` | NULL |  |
| 4 | `paciente_id` | `uuid` | NULL |  |
| 5 | `cita_id` | `uuid` | NULL |  |
| 6 | `destino_contacto` | `character varying(150)` | NOT NULL |  |
| 7 | `tipo_evento` | `character varying(40)` | NOT NULL |  |
| 8 | `asunto` | `character varying(150)` | NULL |  |
| 9 | `cuerpo_mensaje` | `text` | NOT NULL |  |
| 10 | `estado` | `character varying(20)` | NOT NULL | `'PENDIENTE'::character varying` |
| 11 | `intentos` | `smallint` | NOT NULL | `0` |
| 12 | `programada_para` | `timestamp with time zone` | NOT NULL | `now()` |
| 13 | `enviada_en` | `timestamp with time zone` | NULL |  |
| 14 | `ultimo_error` | `text` | NULL |  |
| 15 | `proveedor_externo_id` | `character varying(100)` | NULL |  |
| 16 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 17 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **CHECK** `notificaciones_cola_canal_check`: `CHECK (((canal)::text = ANY ((ARRAY['EMAIL'::character varying, 'WHATSAPP'::character varying])::text[])))`
- **CHECK** `notificaciones_cola_estado_check`: `CHECK (((estado)::text = ANY ((ARRAY['PENDIENTE'::character varying, 'PROCESANDO'::character varying, 'ENVIADA'::character varying, 'FALLIDA'::character varying, 'CANCELADA'::character varying])::text[])))`
- **CHECK** `notificaciones_cola_intentos_check`: `CHECK ((intentos >= 0))`
- **CHECK** `notificaciones_cola_tipo_evento_check`: `CHECK (((tipo_evento)::text = ANY ((ARRAY['RESERVA_SOLICITADA'::character varying, 'CITA_CONFIRMADA'::character varying, 'CITA_REPROGRAMADA'::character varying, 'CITA_CANCELADA'::character varying, 'RECORDATORIO_CITA'::character varying, 'COMPROBANTE_PAGO'::character varying])::text[])))`
- **FK** `notificaciones_cola_cita_id_fkey`: `FOREIGN KEY (cita_id) REFERENCES operacion.citas(id) ON DELETE SET NULL`
- **FK** `notificaciones_cola_destinatario_usuario_id_fkey`: `FOREIGN KEY (destinatario_usuario_id) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `notificaciones_cola_paciente_id_fkey`: `FOREIGN KEY (paciente_id) REFERENCES operacion.pacientes(id) ON DELETE SET NULL`
- **PK** `notificaciones_cola_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_notif_cola_cita`: `CREATE INDEX idx_notif_cola_cita ON satelite.notificaciones_cola USING btree (cita_id) WHERE (cita_id IS NOT NULL)`
- `idx_notif_cola_paciente`: `CREATE INDEX idx_notif_cola_paciente ON satelite.notificaciones_cola USING btree (paciente_id) WHERE (paciente_id IS NOT NULL)`
- `idx_notif_cola_pendientes`: `CREATE INDEX idx_notif_cola_pendientes ON satelite.notificaciones_cola USING btree (programada_para) WHERE ((estado)::text = ANY ((ARRAY['PENDIENTE'::character varying, 'FALLIDA'::character varying])::text[]))`
- `idx_notif_cola_usuario`: `CREATE INDEX idx_notif_cola_usuario ON satelite.notificaciones_cola USING btree (destinatario_usuario_id) WHERE (destinatario_usuario_id IS NOT NULL)`

**Triggers:**
- `trg_notificaciones_cola_updated_at`: `CREATE TRIGGER trg_notificaciones_cola_updated_at BEFORE UPDATE ON satelite.notificaciones_cola FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `satelite.odontograma_piezas`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `odontograma_id` | `uuid` | NOT NULL |  |
| 3 | `pieza_fdi` | `smallint` | NOT NULL |  |
| 4 | `tipo_denticion_pieza` | `character varying(15)` | NULL | **GENERATED ALWAYS AS** `CASE WHEN (pieza_fdi < 50) THEN 'PERMANENTE'::text ELSE 'TEMPORAL'::text END` **STORED** |
| 5 | `superficie` | `character varying(20)` | NOT NULL | `'COMPLETA'::character varying` |
| 6 | `hallazgo_codigo` | `character varying(30)` | NOT NULL |  |
| 7 | `estado_registro` | `character varying(20)` | NOT NULL | `'HALLAZGO'::character varying` |
| 8 | `etiqueta` | `character varying(80)` | NULL |  |
| 9 | `color_hex` | `character(7)` | NULL |  |
| 10 | `notas` | `character varying(250)` | NULL |  |
| 11 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 12 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 13 | `created_by` | `uuid` | NULL |  |
| 14 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `odontograma_piezas_color_hex_check`: `CHECK (((color_hex IS NULL) OR (color_hex ~ '^#[0-9A-Fa-f]{6}$'::text)))`
- **CHECK** `odontograma_piezas_estado_registro_check`: `CHECK (((estado_registro)::text = ANY ((ARRAY['HALLAZGO'::character varying, 'PLANIFICADO'::character varying, 'REALIZADO'::character varying])::text[])))`
- **CHECK** `odontograma_piezas_hallazgo_codigo_check`: `CHECK (((hallazgo_codigo)::text = ANY ((ARRAY['SANO'::character varying, 'CARIES'::character varying, 'RESTAURACION'::character varying, 'EXTRACCION_INDICADA'::character varying, 'AUSENTE'::character varying, 'SELLANTE'::character varying, 'FLUOR'::character varying, 'CORONA'::character varying, 'ENDODONCIA'::character varying, 'FRACTURA'::character varying, 'EN_ERUPCION'::character varying, 'OTRO'::character varying])::text[])))`
- **CHECK** `odontograma_piezas_pieza_fdi_check`: `CHECK (clinico.es_pieza_fdi(pieza_fdi))`
- **CHECK** `odontograma_piezas_superficie_check`: `CHECK (((superficie)::text = ANY ((ARRAY['COMPLETA'::character varying, 'OCLUSAL'::character varying, 'MESIAL'::character varying, 'DISTAL'::character varying, 'VESTIBULAR'::character varying, 'LINGUAL'::character varying, 'PALATINA'::character varying, 'INCISAL'::character varying, 'RAIZ'::character varying])::text[])))`
- **FK** `odontograma_piezas_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `odontograma_piezas_odontograma_id_fkey`: `FOREIGN KEY (odontograma_id) REFERENCES satelite.odontogramas(id) ON DELETE RESTRICT`
- **PK** `odontograma_piezas_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_odontograma_piezas_odo`: `CREATE INDEX idx_odontograma_piezas_odo ON satelite.odontograma_piezas USING btree (odontograma_id, pieza_fdi) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_odontograma_piezas_no_delete`: `CREATE TRIGGER trg_odontograma_piezas_no_delete BEFORE DELETE ON satelite.odontograma_piezas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_odontograma_piezas_updated_at`: `CREATE TRIGGER trg_odontograma_piezas_updated_at BEFORE UPDATE ON satelite.odontograma_piezas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `satelite.odontogramas`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `expediente_id` | `uuid` | NOT NULL |  |
| 3 | `atencion_id` | `uuid` | NULL |  |
| 4 | `profesional_id` | `uuid` | NOT NULL |  |
| 5 | `tipo_denticion` | `character varying(15)` | NOT NULL |  |
| 6 | `fecha_registro` | `timestamp with time zone` | NOT NULL | `now()` |
| 7 | `observaciones` | `text` | NULL |  |
| 8 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 9 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 10 | `created_by` | `uuid` | NULL |  |
| 11 | `updated_by` | `uuid` | NULL |  |
| 12 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `odontogramas_tipo_denticion_check`: `CHECK (((tipo_denticion)::text = ANY ((ARRAY['PERMANENTE'::character varying, 'TEMPORAL'::character varying, 'MIXTA'::character varying])::text[])))`
- **FK** `odontogramas_atencion_id_fkey`: `FOREIGN KEY (atencion_id) REFERENCES clinico.atenciones_clinicas(id) ON DELETE RESTRICT`
- **FK** `odontogramas_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `odontogramas_expediente_id_fkey`: `FOREIGN KEY (expediente_id) REFERENCES clinico.expedientes_clinicos(id) ON DELETE RESTRICT`
- **FK** `odontogramas_profesional_id_fkey`: `FOREIGN KEY (profesional_id) REFERENCES operacion.profesionales(id) ON DELETE RESTRICT`
- **FK** `odontogramas_updated_by_fkey`: `FOREIGN KEY (updated_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **PK** `odontogramas_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_odontogramas_atencion`: `CREATE INDEX idx_odontogramas_atencion ON satelite.odontogramas USING btree (atencion_id) WHERE ((atencion_id IS NOT NULL) AND (deleted_at IS NULL))`
- `idx_odontogramas_exp`: `CREATE INDEX idx_odontogramas_exp ON satelite.odontogramas USING btree (expediente_id, fecha_registro DESC) WHERE (deleted_at IS NULL)`
- `idx_odontogramas_prof`: `CREATE INDEX idx_odontogramas_prof ON satelite.odontogramas USING btree (profesional_id) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_odontogramas_no_delete`: `CREATE TRIGGER trg_odontogramas_no_delete BEFORE DELETE ON satelite.odontogramas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_odontogramas_updated_at`: `CREATE TRIGGER trg_odontogramas_updated_at BEFORE UPDATE ON satelite.odontogramas FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `satelite.pasarela_transacciones`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `cuenta_cobro_id` | `uuid` | NOT NULL |  |
| 3 | `pago_id` | `uuid` | NULL |  |
| 4 | `paciente_id` | `uuid` | NOT NULL |  |
| 5 | `proveedor` | `character varying(30)` | NOT NULL |  |
| 6 | `idempotencia_clave` | `character varying(100)` | NOT NULL |  |
| 7 | `referencia_externa` | `character varying(150)` | NULL |  |
| 8 | `url_pago` | `character varying(500)` | NULL |  |
| 9 | `qr_payload` | `text` | NULL |  |
| 10 | `monto` | `numeric(10,2)` | NOT NULL |  |
| 11 | `moneda` | `character(3)` | NOT NULL | `'BOB'::bpchar` |
| 12 | `estado` | `character varying(20)` | NOT NULL | `'CREADA'::character varying` |
| 13 | `expira_en` | `timestamp with time zone` | NULL |  |
| 14 | `confirmada_en` | `timestamp with time zone` | NULL |  |
| 15 | `codigo_error` | `character varying(60)` | NULL |  |
| 16 | `mensaje_error` | `character varying(300)` | NULL |  |
| 17 | `metadatos_respuesta` | `jsonb` | NULL |  |
| 18 | `created_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 19 | `updated_at` | `timestamp with time zone` | NOT NULL | `now()` |
| 20 | `created_by` | `uuid` | NULL |  |
| 21 | `deleted_at` | `timestamp with time zone` | NULL |  |

**Restricciones:**
- **CHECK** `ck_pasarela_confirmacion`: `CHECK ((((estado)::text <> 'APROBADA'::text) OR (confirmada_en IS NOT NULL)))`
- **CHECK** `pasarela_transacciones_estado_check`: `CHECK (((estado)::text = ANY ((ARRAY['CREADA'::character varying, 'PENDIENTE'::character varying, 'APROBADA'::character varying, 'RECHAZADA'::character varying, 'EXPIRADA'::character varying, 'CANCELADA'::character varying, 'REEMBOLSADA'::character varying])::text[])))`
- **CHECK** `pasarela_transacciones_moneda_check`: `CHECK ((moneda = ANY (ARRAY['BOB'::bpchar, 'USD'::bpchar])))`
- **CHECK** `pasarela_transacciones_monto_check`: `CHECK ((monto > (0)::numeric))`
- **CHECK** `pasarela_transacciones_proveedor_check`: `CHECK (((proveedor)::text = ANY ((ARRAY['STRIPE'::character varying, 'PAYPAL'::character varying, 'LIBELULA'::character varying, 'QR_SIMPLE_BO'::character varying, 'SINTESIS'::character varying, 'SIMULADO'::character varying, 'OTRO'::character varying])::text[])))`
- **FK** `pasarela_transacciones_created_by_fkey`: `FOREIGN KEY (created_by) REFERENCES seguridad.cuentas_usuario(id) ON DELETE SET NULL`
- **FK** `pasarela_transacciones_cuenta_cobro_id_fkey`: `FOREIGN KEY (cuenta_cobro_id) REFERENCES operacion.cuentas_cobro(id) ON DELETE RESTRICT`
- **FK** `pasarela_transacciones_paciente_id_fkey`: `FOREIGN KEY (paciente_id) REFERENCES operacion.pacientes(id) ON DELETE RESTRICT`
- **FK** `pasarela_transacciones_pago_id_fkey`: `FOREIGN KEY (pago_id) REFERENCES operacion.pagos(id) ON DELETE SET NULL`
- **PK** `pasarela_transacciones_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_pasarela_cuenta_estado`: `CREATE INDEX idx_pasarela_cuenta_estado ON satelite.pasarela_transacciones USING btree (cuenta_cobro_id, estado) WHERE (deleted_at IS NULL)`
- `idx_pasarela_paciente_fecha`: `CREATE INDEX idx_pasarela_paciente_fecha ON satelite.pasarela_transacciones USING btree (paciente_id, created_at DESC) WHERE (deleted_at IS NULL)`
- `idx_pasarela_pago`: `CREATE INDEX idx_pasarela_pago ON satelite.pasarela_transacciones USING btree (pago_id) WHERE ((pago_id IS NOT NULL) AND (deleted_at IS NULL))`
- [UNIQUE] `uq_pasarela_idempotencia`: `CREATE UNIQUE INDEX uq_pasarela_idempotencia ON satelite.pasarela_transacciones USING btree (proveedor, idempotencia_clave) WHERE (deleted_at IS NULL)`

**Triggers:**
- `trg_pasarela_transacciones_no_delete`: `CREATE TRIGGER trg_pasarela_transacciones_no_delete BEFORE DELETE ON satelite.pasarela_transacciones FOR EACH ROW EXECUTE FUNCTION seguridad.fn_impedir_eliminacion_fisica()`
- `trg_pasarela_transacciones_updated_at`: `CREATE TRIGGER trg_pasarela_transacciones_updated_at BEFORE UPDATE ON satelite.pasarela_transacciones FOR EACH ROW EXECUTE FUNCTION seguridad.fn_actualizar_updated_at()`

### `satelite.pasarela_webhooks`

| # | Columna | Tipo PostgreSQL | Null | Default / Generada |
|---|---|---|---|---|
| 1 | `id` | `uuid` | NOT NULL | `gen_random_uuid()` |
| 2 | `transaccion_id` | `uuid` | NULL |  |
| 3 | `proveedor` | `character varying(30)` | NOT NULL |  |
| 4 | `evento_externo_id` | `character varying(150)` | NULL |  |
| 5 | `tipo_evento` | `character varying(80)` | NOT NULL |  |
| 6 | `firma_valida` | `boolean` | NOT NULL | `false` |
| 7 | `payload` | `jsonb` | NOT NULL |  |
| 8 | `procesado` | `boolean` | NOT NULL | `false` |
| 9 | `procesado_en` | `timestamp with time zone` | NULL |  |
| 10 | `error_procesamiento` | `character varying(300)` | NULL |  |
| 11 | `recibido_en` | `timestamp with time zone` | NOT NULL | `now()` |

**Restricciones:**
- **CHECK** `pasarela_webhooks_proveedor_check`: `CHECK (((proveedor)::text = ANY ((ARRAY['STRIPE'::character varying, 'PAYPAL'::character varying, 'LIBELULA'::character varying, 'QR_SIMPLE_BO'::character varying, 'SINTESIS'::character varying, 'SIMULADO'::character varying, 'OTRO'::character varying])::text[])))`
- **FK** `pasarela_webhooks_transaccion_id_fkey`: `FOREIGN KEY (transaccion_id) REFERENCES satelite.pasarela_transacciones(id) ON DELETE SET NULL`
- **PK** `pasarela_webhooks_pkey`: `PRIMARY KEY (id)`

**Índices (no PK):**
- `idx_pasarela_webhooks_pendientes`: `CREATE INDEX idx_pasarela_webhooks_pendientes ON satelite.pasarela_webhooks USING btree (recibido_en) WHERE (procesado = false)`
- `idx_pasarela_webhooks_tx`: `CREATE INDEX idx_pasarela_webhooks_tx ON satelite.pasarela_webhooks USING btree (transaccion_id, recibido_en DESC)`
- [UNIQUE] `uq_pasarela_webhooks_evento`: `CREATE UNIQUE INDEX uq_pasarela_webhooks_evento ON satelite.pasarela_webhooks USING btree (proveedor, evento_externo_id) WHERE (evento_externo_id IS NOT NULL)`

## 5. Vistas del Sistema (10 Vistas — `WITH (security_invoker = true)`)

### `clinico.vw_reporte_09_historial_atenciones_paciente`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `atencion_id` | `uuid` |
| 2 | `expediente_id` | `uuid` |
| 3 | `numero_expediente` | `character varying(30)` |
| 4 | `paciente_id` | `uuid` |
| 5 | `paciente` | `text` |
| 6 | `cita_id` | `uuid` |
| 7 | `profesional_id` | `uuid` |
| 8 | `odontologo` | `text` |
| 9 | `fecha_atencion` | `timestamp with time zone` |
| 10 | `motivo_consulta` | `text` |
| 11 | `evaluacion_clinica` | `text` |
| 12 | `evolucion_observaciones` | `text` |
| 13 | `indicaciones_paciente` | `text` |
| 14 | `fecha_proxima_cita_sugerida` | `date` |
| 15 | `diagnosticos_resumen` | `text` |
| 16 | `procedimientos_resumen` | `text` |

### `operacion.vw_dashboard_resumen_mensual`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `periodo_mes` | `date` |
| 2 | `pacientes_registrados_activos` | `bigint` |
| 3 | `citas_programadas` | `bigint` |
| 4 | `atenciones_realizadas` | `bigint` |
| 5 | `ingresos_bob` | `numeric(12,2)` |
| 6 | `saldo_pendiente_total_bob` | `numeric` |

### `operacion.vw_reporte_01_citas_fecha_odontologo`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `fecha_local` | `date` |
| 2 | `profesional_id` | `uuid` |
| 3 | `odontologo` | `text` |
| 4 | `especialidad` | `character varying(100)` |
| 5 | `estado` | `character varying(20)` |
| 6 | `cantidad_citas` | `bigint` |

### `operacion.vw_reporte_02_pacientes_por_profesional`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `profesional_id` | `uuid` |
| 2 | `odontologo` | `text` |
| 3 | `especialidad` | `character varying(100)` |
| 4 | `total_atenciones_realizadas` | `bigint` |
| 5 | `pacientes_unicos_atendidos` | `bigint` |

### `operacion.vw_reporte_03_servicios_mas_solicitados`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `servicio_id` | `uuid` |
| 2 | `codigo` | `character varying(20)` |
| 3 | `servicio` | `character varying(120)` |
| 4 | `area_atencion` | `character varying(20)` |
| 5 | `duracion_minutos` | `integer` |
| 6 | `precio_referencial` | `numeric(10,2)` |
| 7 | `total_solicitudes` | `bigint` |
| 8 | `total_finalizadas` | `bigint` |
| 9 | `total_canceladas` | `bigint` |

### `operacion.vw_reporte_04_ingresos_por_periodo`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `fecha_local` | `date` |
| 2 | `periodo_mes` | `date` |
| 3 | `metodo_pago` | `character varying(20)` |
| 4 | `moneda` | `character(3)` |
| 5 | `cantidad_pagos` | `bigint` |
| 6 | `total_ingresos` | `numeric(12,2)` |

### `operacion.vw_reporte_05_pacientes_saldos_pendientes`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `cuenta_cobro_id` | `uuid` |
| 2 | `numero_cuenta` | `character varying(30)` |
| 3 | `paciente_id` | `uuid` |
| 4 | `codigo_paciente` | `character varying(30)` |
| 5 | `paciente` | `text` |
| 6 | `telefono` | `character varying(30)` |
| 7 | `fecha_emision` | `timestamp with time zone` |
| 8 | `subtotal` | `numeric(10,2)` |
| 9 | `monto_descuento` | `numeric(10,2)` |
| 10 | `total_neto` | `numeric(10,2)` |
| 11 | `total_pagado` | `numeric(10,2)` |
| 12 | `saldo_pendiente` | `numeric(10,2)` |
| 13 | `estado` | `character varying(20)` |

### `operacion.vw_reporte_06_cancelaciones_inasistencias`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `fecha_local` | `date` |
| 2 | `periodo_mes` | `date` |
| 3 | `profesional_id` | `uuid` |
| 4 | `odontologo` | `text` |
| 5 | `estado` | `character varying(20)` |
| 6 | `cantidad` | `bigint` |

### `operacion.vw_reporte_07_pacientes_infantiles_atendidos`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `fecha_local` | `date` |
| 2 | `periodo_mes` | `date` |
| 3 | `profesional_id` | `uuid` |
| 4 | `odontologo` | `text` |
| 5 | `servicio_id` | `uuid` |
| 6 | `servicio` | `character varying(120)` |
| 7 | `atenciones_infantiles` | `bigint` |
| 8 | `pacientes_infantiles_unicos` | `bigint` |

### `operacion.vw_reporte_08_citas_por_canal`

| # | Columna | Tipo PostgreSQL |
|---|---|---|
| 1 | `periodo_mes` | `date` |
| 2 | `canal_reserva` | `character varying(20)` |
| 3 | `total_citas` | `bigint` |
| 4 | `citas_finalizadas` | `bigint` |
| 5 | `citas_canceladas` | `bigint` |

## 6. Funciones del Sistema (16 Funciones — `SET search_path = ''`)

| Esquema | Función | Argumentos | Retorno | Lenguaje | Volatilidad |
|---|---|---|---|---|---|
| `clinico` | `es_pieza_fdi` | `p smallint` | `boolean` | `sql` | `IMMUTABLE` |
| `clinico` | `fn_profesional_tiene_acceso` | `p_profesional_id uuid, p_paciente_id uuid` | `boolean` | `sql` | `STABLE` |
| `operacion` | `fn_obtener_horarios_disponibles` | `p_profesional_id uuid, p_servicio_id uuid, p_fecha date, p_paso_minutos integer DEFAULT NULL::integer` | `TABLE(hora_inicio_local time without time zone, hora_fin_local time without time zone, fecha_hora_inicio timestamp with time zone, fecha_hora_fin timestamp with time zone)` | `plpgsql` | `STABLE` |
| `operacion` | `fn_recalcular_subtotal_cuenta` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `operacion` | `fn_recalcular_total_pagado` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `operacion` | `fn_registrar_historial_cita` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `operacion` | `fn_reporte_10_ocupacion_agenda` | `p_desde date, p_hasta date` | `TABLE(profesional_id uuid, odontologo text, fecha date, minutos_disponibles numeric, minutos_reservados numeric, porcentaje_ocupacion numeric)` | `plpgsql` | `STABLE` |
| `operacion` | `fn_validar_cita_agenda` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `operacion` | `fn_validar_descuento_cuenta` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `operacion` | `fn_validar_paciente_fecha_nac` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `operacion` | `fn_validar_pago` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `operacion` | `fn_validar_transicion_cita` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `seguridad` | `fn_actualizar_updated_at` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `seguridad` | `fn_auditoria_inmutable` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `seguridad` | `fn_bloquear_permiso_clinico_admin` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |
| `seguridad` | `fn_impedir_eliminacion_fisica` | *(sin args)* | `trigger` | `plpgsql` | `VOLATILE` |


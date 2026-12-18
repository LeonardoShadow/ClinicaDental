---
title: Roles, Permisos y Seguridad RBAC
tags:
  - seguridad
  - rbac
  - roles
  - auditoria
  - rn-08
aliases:
  - Matriz de Permisos
  - Seguridad
---

# 🔐 Roles, Permisos y Seguridad (RBAC)

Regresar a [[00 - Inicio - Clinica Dental]]. Ver esquema técnico en [[03 - Base de Datos PostgreSQL y Supabase]].

## 1. Matriz de Permisos (Sección 3.1 Consigna)

| Funcionalidad | Paciente | Secretaria | Odontólogo | Administrador |
|---|---|---|---|---|
| Consultar servicios | Sí | Sí | Sí | Sí |
| Reservar citas | Propia / Menores | Sí | — | — |
| Registrar pacientes | Propio / Menores | Sí | — | — |
| Confirmar citas | — | Sí | — | — |
| Gestionar agenda | Propia | Sí | Propia | Sí |
| Registrar diagnósticos | — | — | Sí | — |
| Historia clínica completa | — | — | Autorizada | — |
| Registrar tratamientos | — | — | Sí | — |
| Registrar pagos | — | Sí | — | Sí |
| Gestionar servicios y horarios | — | — | — | Sí |
| Gestionar usuarios | — | — | — | Sí |
| Reportes administrativos | — | Limitado | Limitado | Sí |

## 2. Regla Crítica de Privacidad Clínica (`RN-08`)
> [!danger] Anti-Privilegio Clínico del Administrador
> El rol `ADMINISTRADOR` **NO tiene acceso automático a información clínica confidencial**.
> - En BD: `CHECK (codigo <> 'ADMINISTRADOR' OR permite_acceso_clinico = FALSE)` en `seguridad.roles` y trigger `trg_rol_permisos_sin_clinico_admin` en `seguridad.rol_permisos` que rechaza cualquier permiso con `modulo = 'CLINICO'`.
> - Si el Dr. Oscar Cavero tiene doble rol (`ODONTOLOGO` + `ADMINISTRADOR`), solo puede acceder a historias clínicas cuando actúa bajo su rol/contexto profesional autorizado, no por ser administrador.
> - **Reporte 9 (`clinico.vw_reporte_09_historial_atenciones_paciente`)** vive en el esquema `clinico`, separado de los reportes administrativos de `operacion`.

## 3. Autorización por Profesional (`clinico.fn_profesional_tiene_acceso`)
Un odontólogo activo puede consultar el expediente de un paciente **únicamente si cumple al menos una** de estas 3 condiciones:
1. Tiene un registro vigente en `clinico.accesos_clinicos_autorizados`.
2. Tiene una cita con el paciente en estado **`CONFIRMADA`, `EN_ESPERA`, `EN_ATENCION` o `FINALIZADA`** (las citas `PENDIENTE`, `CANCELADA` y `NO_ASISTIO` quedan **excluidas** por seguridad tras aplicar [[08 - Bitacora de Decisiones y Pendientes|PosiblesMejoras]]).
3. Ha registrado previamente una atención clínica (`clinico.atenciones_clinicas`) para ese expediente.

## 4. Auditoría Inmutable y Sin Fuga Clínica (`RN-13`)
- `seguridad.bitacora_auditoria` bloquea `UPDATE` y `DELETE` mediante `trg_auditoria_inmutable`.
- `ck_auditoria_sin_fuga_clinica` exige que cuando `esquema_origen = 'clinico'`, las columnas `valores_anteriores` y `valores_nuevos` sean obligatoriamente `NULL` (solo se auditan metadatos y nombres de columnas modificadas).

## 5. Hashing de Contraseñas con Argon2id y Usuarios Semilla
> [!todo] Contraseñas Semilla Reales con Argon2id
> En `03_datos_semilla_clinica_dental.sql`, los `password_hash` actuales son placeholders (`$2a$11$DEMO.HASH...`). Al construir el módulo de autenticación en Blazor, **se usará exclusivamente Argon2id** (formato PHC, compatible con `password_hash VARCHAR(500)`) tanto para el registro de usuarios nuevos como para actualizar los hashes de las cuentas semilla de prueba. Ver especificación completa en [[09 - Seguridad Argon2id y DevSecOps]].

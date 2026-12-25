---
title: Base de Datos PostgreSQL y Supabase
tags:
  - postgresql
  - supabase
  - base-de-datos
  - schema
  - ef-core
aliases:
  - schema_clinica_dental(opcion7)
  - Esquema BD
---

# 🗄️ Base de Datos: PostgreSQL 19 Local y Supabase Cloud

Regresar a [[00 - Inicio - Clinica Dental]]. Relacionado con [[04 - Roles y Seguridad RBAC]], [[05 - Reglas de Negocio RN-01 a RN-15]], [[06 - Modulos Obligatorios y Opcionales]] y diccionario columna por columna en [[11 - Diccionario de Datos BD (opcion7)]].

## 1. Script Definitivo Unificado
- **Archivo maestro:** `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\schema_clinica_dental(opcion7).sql`
- **Archivo de datos ficticios:** `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\03_datos_semilla_clinica_dental.sql`
- **Nombre recomendado BD local:** `clinica_dental`

> [!warning] Orden de Ejecución en pgAdmin 4 / psql
> Con `opcion7` **solo se ejecutan 2 archivos** presionando `F5` una vez por archivo (sin seleccionar texto):
> 1. `schema_clinica_dental(opcion7).sql` (incluye esquema, triggers, índices, catálogo base y las 10 vistas/reportes).
> 2. `03_datos_semilla_clinica_dental.sql` (datos ficticios idempotentes).
>
> **NO ejecutar** `schema_clinica_dental(opcion6).sql`, `02_reportes_vistas_clinica_dental.sql` ni `PosiblesMejoras.sql` (todos quedaron superados e integrados en `opcion7`).

## 2. Arquitectura de 4 Esquemas (39 Tablas, 16 Funciones, 10 Vistas)

```mermaid
erDiagram
    SEGURIDAD_CUENTAS ||--o{ OPERACION_EMPLEADOS : "vincula personal"
    SEGURIDAD_CUENTAS ||--o{ OPERACION_PACIENTES : "vincula cuenta web"
    OPERACION_EMPLEADOS ||--o| OPERACION_PROFESIONALES : "es odontologo"
    OPERACION_PROFESIONALES ||--o{ OPERACION_HORARIOS : "define turnos"
    OPERACION_PROFESIONALES ||--o{ OPERACION_CITAS : "atiende"
    OPERACION_PACIENTES ||--o{ OPERACION_CITAS : "reserva"
    OPERACION_TUTORES ||--o{ OPERACION_CITAS : "autoriza menor"
    OPERACION_PACIENTES ||--|| CLINICO_EXPEDIENTES : "tiene historia"
    CLINICO_EXPEDIENTES ||--o{ CLINICO_ATENCIONES : "registra consultas"
    OPERACION_CITAS ||--o| OPERACION_CUENTAS_COBRO : "genera cobro"
    OPERACION_CUENTAS_COBRO ||--o{ OPERACION_PAGOS : "recibe abonos BOB"
    CLINICO_EXPEDIENTES ||--o{ SATELITE_ODONTOGRAMAS : "opcional desacoplado"
    OPERACION_CUENTAS_COBRO ||--o{ SATELITE_PASARELA : "opcional desacoplado"
```

### Desglose por Esquema
| Esquema | Propósito | Tablas principales |
|---|---|---|
| `seguridad` | Auth, RBAC y auditoría | `roles`, `permisos`, `rol_permisos`, `cuentas_usuario` (con `idioma_preferido` BCP-47), `usuario_roles`, `bitacora_auditoria` |
| `operacion` | Portal, agenda, pacientes y finanzas | `configuracion_clinica`, `contenido_portal`, `especialidades`, `empleados`, `profesionales`, `profesional_especialidades`, `servicios_odontologicos`, `profesional_servicios`, `horarios_laborales`, `bloqueos_agenda`, `pacientes`, `tutores`, `paciente_tutores`, `citas`, `cita_estado_historial`, `cuentas_cobro`, `cuenta_cobro_detalles`, `pagos` |
| `clinico` | Historia clínica confidencial (`RN-08`, `RN-12`) | `expedientes_clinicos`, `accesos_clinicos_autorizados`, `consentimientos_informados`, `atenciones_clinicas`, `diagnosticos`, `planes_tratamiento`, `procedimientos_clinicos`, `evoluciones_clinicas` |
| `satelite` | Opcionales 100 % desacoplados del MVP | `odontogramas`, `odontograma_piezas`, `notificaciones_cola`, `notificacion_intentos`, `documentos_pdf`, `pasarela_transacciones`, `pasarela_webhooks` |

## 3. Características Clave de `opcion7`
1. **Concurrencia real (`RN-01` / `RN-15`):** `EXCLUDE USING gist` con `tstzrange` en `operacion.citas` (por profesional y por paciente) y en `operacion.horarios_laborales`.
2. **Finanzas automáticas (`RN-10` / `RN-11`):** columnas calculadas `GENERATED ALWAYS ... STORED` (`total_neto`, `saldo_pendiente`, `subtotal_linea`) + triggers que bloquean anular una cuenta si tiene `total_pagado > 0`.
3. **Mejoras aplicadas de `PosiblesMejoras.sql` + fixes adicionales:**
   - `ck_pacientes_fecha_nac` ya no usa `CURRENT_DATE` (evita fallos en `pg_dump`/`pg_restore` UTC vs UTC-4); la regla de fecha no futura se valida en `trg_pacientes_validar_fecha_nac` usando la fecha local de la clínica.
   - `fn_validar_transicion_cita` permite reprogramar (`CONFIRMADA → PENDIENTE` solo cuando cambia fecha/hora/profesional) y bloquea editar horarios de citas en estado terminal/en atención.
   - `fn_validar_cita_agenda` sincroniza automáticamente `es_atencion_infantil`.
4. **Funciones Helper listas para EF Core / Npgsql:**
   - `operacion.fn_obtener_horarios_disponibles(profesional_id, servicio_id, fecha, paso_minutos)`
   - `clinico.fn_profesional_tiene_acceso(profesional_id, paciente_id)`
   - `operacion.fn_reporte_10_ocupacion_agenda(desde, hasta)`
5. **Compatibilidad total Supabase Cloud (0 alertas Security Advisor):**
   - `btree_gist` se instala en `extensions` en Supabase y en `public` en local.
   - Todas las **16 funciones** declaran `SET search_path = ''`.
   - Todas las **10 vistas** (Dashboard + Reportes 1–9) declaran `WITH (security_invoker = true)` y usan CTEs eficientes (apto para carga).
   - `REVOKE ALL` sobre esquemas/tablas/secuencias/funciones para `PUBLIC`, `anon` y `authenticated` (acceso exclusivo vía conexión de servidor EF Core + Npgsql, compatible con Supavisor).
   - **70/70 Foreign Keys operativas** cubiertas por índices.

## 4. Estado de Despliegue y Verificación (18/12/2026)
- **PostgreSQL 19 Local (`clinica_dental`):**
  - Corregido el nombre de la BD local (`"clinica_dental "` → `clinica_dental`).
  - [schema_clinica_dental(opcion7).sql](file:///D:/UNIVERSIDAD/MATERIAS/Programacion_4/ProyectoFinal/schema_clinica_dental(opcion7).sql) y [03_datos_semilla_clinica_dental.sql](file:///D:/UNIVERSIDAD/MATERIAS/Programacion_4/ProyectoFinal/03_datos_semilla_clinica_dental.sql) verificados con segunda corrida idempotente (`INSERT 0 0` / `UPDATE 0`).
  - Batería de humo aprobada: 4 esquemas, 39 tablas, 16 funciones, 10 vistas + `fn_reporte_10_ocupacion_agenda`, `CTA-2026-0001` (`saldo_pendiente = 330.00`, `PARCIAL`), `fn_profesional_tiene_acceso` (`t / f / f`) y bloqueos activos para `RN-12` (`23001`), `RN-08` (`23514`) y GiST `RN-01`/`RN-15` (`23P01`).
- **Supabase Cloud (`ClinicaDentalTF` — `sgipcivxnrfdwoontdiy`, `us-east-2`, PostgreSQL 17.12):**
  - Esquema `opcion7` aplicado en 3 migraciones limpias (`schema_opcion7_01_tablas`, `schema_opcion7_02_funciones_triggers_indices`, `schema_opcion7_03_vistas_catalogo_lockdown`) + datos semilla cargados.
  - Paridad 100 % verificada frente a local (39 tablas, 10 vistas, 16 funciones, conteos semilla, `CTA-2026-0001`, `fn_profesional_tiene_acceso`, `fn_obtener_horarios_disponibles` y traps `RN-12`, `RN-08`, GiST `23P01`).
  - **`get_advisors` (`security`):** **0 alertas** (`lints: []`). *(Nota: `list_tables` reporta aviso genérico `rls_disabled` sobre las 39 tablas en esquemas propios, mitigado mediante `REVOKE ALL` sobre `PUBLIC`, `anon` y `authenticated` al acceder exclusivamente vía servidor EF Core + Npgsql).*
  - **`get_advisors` (`performance`):** solo avisos `INFO` esperados (`unindexed_foreign_keys` y `unused_index`, **0 `WARN` / 0 `ERROR`**).
- **Cierre Fase 11 (20/12/2026):**
  - **Argon2id en Supabase Cloud:** **8/8 cuentas semilla** actualizadas a hashes reales `$argon2id$v=19$m=65536,t=3,p=1` (longitud 97) en `ClinicaDentalTF`.
  - **Smoke Cloud + Advisors:** verificadas las **10 vistas**, `fn_reporte_10_ocupacion_agenda`, `fn_profesional_tiene_acceso`, `fn_obtener_horarios_disponibles` y **`get_advisors(security)` = 0 alertas**.
  - **DRP (`pg_dump` → `pg_restore`):** validado ciclo completo (`285,706 bytes` formato custom `--no-owner --no-privileges`) restaurado con `--exit-on-error` en BD limpia (`4` esquemas, `39` tablas, `10` vistas, `16` funciones, `9` cuentas Argon2id, `0` errores) y limpiado tras verificación.

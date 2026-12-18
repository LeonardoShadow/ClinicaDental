---
title: Reglas de Negocio RN-01 a RN-15
tags:
  - reglas-de-negocio
  - validaciones
  - integridad
aliases:
  - RN-01 a RN-15
---

# 📜 Matriz de Reglas de Negocio (`RN-01` a `RN-15`)

Regresar a [[00 - Inicio - Clinica Dental]]. Implementación técnica en [[03 - Base de Datos PostgreSQL y Supabase]] y [[02 - Arquitectura Blazor y Decisiones]].

| Código | Regla de Negocio | Implementación en PostgreSQL (`opcion7`) | Capa Blazor / Aplicación |
|---|---|---|---|
| `RN-01` | No permitir citas en horarios ocupados del mismo profesional | `EXCLUDE USING gist` `excl_citas_profesional_solapamiento` | Filtrado previo con `fn_obtener_horarios_disponibles` + manejo de `23P01` |
| `RN-02` | No permitir reservas fuera del horario laboral ni en bloqueos | Trigger `trg_citas_validar_agenda` (`horarios_laborales` + `bloqueos_agenda`) | Selector de horarios solo ofrece slots dentro de turno activo |
| `RN-03` | La duración depende del servicio seleccionado | `trg_citas_validar_agenda` + `ck_citas_duracion_coherente` | Cálculo automático de `fecha_hora_fin` desde `servicio.duracion_minutos` |
| `RN-04` | El profesional debe estar habilitado para el servicio | FK compuesta `fk_citas_profesional_servicio` + check `habilitado = TRUE` | Filtrar profesionales habilitados al seleccionar servicio |
| `RN-05` | Servicios de odontopediatría solo al profesional correspondiente | `trg_citas_validar_agenda` valida especialidad con `es_pediatrica = TRUE` | En área `INFANTIL` mostrar solo odontopediatras |
| `RN-06` | Asociar menores de edad a un responsable autorizado | `trg_citas_validar_agenda` exige `tutor_id` activo y `autorizado_reservas` | Flujo "Para mi hijo(a) o dependiente" en reserva |
| `RN-07` | Cancelar una cita debe liberar el horario | `excl_citas_profesional_solapamiento` excluye `CANCELADA` y `NO_ASISTIO` | Cambio de estado vía `State` + recarga inmediata de slots |
| `RN-08` | Solo profesionales autorizados registran diagnósticos / ven historia | `ck_roles_admin_sin_clinico`, `trg_rol_permisos_sin_clinico_admin`, `fn_profesional_tiene_acceso` | `[Authorize(Roles = "ODONTOLOGO")]` + validación por paciente |
| `RN-09` | Pacientes solo consultan su info y la de dependientes autorizados | Vínculos en `operacion.paciente_tutores` | Filtro obligatorio por `usuario_id` autenticado en consultas |
| `RN-10` | No permitir montos negativos en pagos | `CHECK (monto > 0)` + `ck_cuentas_no_sobrepago` + `trg_pagos_validar` | Validación `Range` en formulario y servicio `PagoService` |
| `RN-11` | Calcular automáticamente saldos pendientes | Columnas `GENERATED ALWAYS ... STORED` + `trg_pagos_recalcular_saldo` | Mostrar saldo en tiempo real al registrar abonos |
| `RN-12` | No eliminar físicamente historias clínicas con atenciones | Trigger `trg_*_no_delete` en todo `clinico`, `citas`, `cuentas_cobro`, `pagos` | Solo borrado lógico (`deleted_at`) o anulación |
| `RN-13` | Registrar fecha y usuario responsable de operaciones | Columnas `created_by`, `updated_by` + `seguridad.bitacora_auditoria` inmutable | Interceptor/servicio de auditoría registrando usuario, rol e IP |
| `RN-14` | Realizar validaciones también en el servidor | Constraints, triggers (`trg_pacientes_validar_fecha_nac`, etc.) | Validación en capa `Application` antes de persistir |
| `RN-15` | Solicitudes simultáneas no generan reservas duplicadas | Exclusión GiST atómica a nivel motor PostgreSQL | Manejo limpio de excepción de concurrencia informando al usuario |

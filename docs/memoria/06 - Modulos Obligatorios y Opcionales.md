---
title: Módulos Obligatorios y Opcionales
tags:
  - modulos
  - mvp
  - satelite
  - odontopediatria
aliases:
  - Alcance MVP y Satélite
---

# 🧩 Módulos Obligatorios (MVP) y Opcionales (`satelite`)

Regresar a [[00 - Inicio - Clinica Dental]]. Ver requerimientos en [[01 - Consigna y Alcance]].

## 1. Módulos Obligatorios (Foco Inicial en Blazor)
1. **Portal Web Público:** inicio, info clínica (`configuracion_clinica`, `contenido_portal`), catálogo de servicios, perfiles de los 3 profesionales, sección especializada en odontología infantil, horarios, contacto y acceso a reserva/registro/login. **100 % responsive**.
2. **Portal del Paciente:** registro, login, perfil personal, reserva de citas (para sí o dependiente menor), mis citas (pendientes, confirmadas, realizadas), cancelación según `politica_cancelacion_horas`, reprogramación, gestión de dependientes menores e historial de citas.
3. **Reserva de Citas Online:** selección guiada `¿Para quién? → Servicio → Profesional habilitado → Fecha → Horarios disponibles reales` (no formulario de texto libre).
4. **Módulo de Secretaria / Recepción:** gestión de pacientes y tutores, agenda consolidada de los 3 odontólogos, confirmación de citas web, reservas presenciales/telefónicas, reprogramación, cancelación, control de llegada y flujo de estados:
   `PENDIENTE → CONFIRMADA → EN_ESPERA → EN_ATENCION → FINALIZADA` (+ `CANCELADA` / `NO_ASISTIO`).
5. **Módulo del Odontólogo:** agenda propia, pacientes autorizados ([[04 - Roles y Seguridad RBAC]]), expediente clínico (antecedentes médicos/alergias/odontológicos), consulta, diagnósticos, planes de tratamiento, procedimientos, evoluciones clínicas y próxima cita sugerida.
6. **Odontopediatría Integrada:** no es un sistema aparte; se integra en pacientes (`es_menor`), tutores (`paciente_tutores`), reserva, consentimientos informados (`clinico.consentimientos_informados`) y atención infantil.
7. **Módulo de Pagos (BOB):** cuentas de cobro, detalle de servicios realizados, descuentos autorizados, pagos parciales/anticipos, cálculo automático de `saldo_pendiente`, métodos (`EFECTIVO`, `QR`, `TRANSFERENCIA`, `TARJETA`) y comprobante interno.
8. **Módulo de Administración:** usuarios, roles, profesionales, servicios/precios/duraciones, horarios laborales, días no laborables/vacaciones (`bloqueos_agenda`), info del portal y auditoría.
9. **Módulo de Reportes:** Dashboard mensual + al menos 5 reportes (en BD ya están implementados **los 10 reportes** completos + el Dashboard).

## 2. Módulos Opcionales (Esquema `satelite` 100 % Desacoplado)

> [!tip] Cero Fricción si No se Implementan Todavía
> Ninguna tabla de `seguridad`, `operacion` o `clinico` depende de `satelite`. El MVP funciona al 100 % aunque Blazor aún no mapee ni utilice el esquema `satelite`.

| Funcionalidad Opcional | Tablas en `schema_clinica_dental(opcion7).sql` | Estado |
|---|---|---|
| Odontograma interactivo (FDI + temporal) | `satelite.odontogramas`, `satelite.odontograma_piezas` | BD lista / UI futura |
| Notificaciones por correo | `satelite.notificaciones_cola`, `satelite.notificacion_intentos` | BD lista / Worker futuro |
| Recordatorios por WhatsApp | `satelite.notificaciones_cola`, `satelite.notificacion_intentos` | BD lista / Worker futuro |
| Generación de documentos PDF | `satelite.documentos_pdf` | BD lista / Servicio futuro |
| Pasarela de pagos en línea | `satelite.pasarela_transacciones`, `satelite.pasarela_webhooks` | BD lista / Integración futura |
| Publicación en Internet | Despliegue App + Supabase Cloud | Pendiente tras MVP |

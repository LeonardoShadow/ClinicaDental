---
title: Pruebas y Verificación
tags:
  - pruebas
  - testing
  - k6
  - qa
aliases:
  - Casos de Prueba
  - Verificación
---

# 🧪 Pruebas Obligatorias y Estrategia de Verificación

Regresar a [[00 - Inicio - Clinica Dental]]. Ver reglas validadas en [[05 - Reglas de Negocio RN-01 a RN-15]] y matriz técnica en [[09 - Seguridad Argon2id y DevSecOps]].

## 1. Los 15 Casos de Prueba Obligatorios (Sección 17 Consigna)
*(Usar exclusivamente datos ficticios en todas las pruebas).*

| N.º | Prueba | Resultado esperado |
|---|---|---|
| 1 | Registrar paciente nuevo | Registro exitoso |
| 2 | Reservar cita desde portal público | Solicitud registrada (`PENDIENTE`) |
| 3 | Reservar cita para un hijo menor | Cita asociada al menor y tutor autorizado |
| 4 | Reservar horario ocupado | Operación rechazada (`RN-01`) |
| 5 | Seleccionar servicio infantil | Mostrar solo profesionales habilitados (`RN-05`) |
| 6 | Reservar fuera del horario laboral | Operación rechazada (`RN-02`) |
| 7 | Confirmar cita desde recepción | Estado actualizado (`CONFIRMADA`) |
| 8 | Cancelar cita | Horario liberado (`RN-07`) |
| 9 | Registrar atención odontológica | Consulta asociada a historia clínica |
| 10 | Registrar pago parcial | Saldo pendiente actualizado automáticamente (`RN-11`) |
| 11 | Acceder como paciente a funciones administrativas | Acceso denegado |
| 12 | Consultar historia de otro paciente sin autorización | Acceso denegado (`RN-08`) |
| 13 | Generar reporte de ingresos | Información correcta |
| 14 | Visualizar portal desde móvil | Interfaz adaptable (responsive) |
| 15 | Solicitar simultáneamente el mismo horario | Solo una reserva válida (`RN-15` vía GiST) |

## 2. Selección Curada de `Guia_Pruebas_Software_y_Seguridad-v2.md`

> [!info] Criterio de Selección
> La guía general abarca prácticas de sistemas empresariales distribuidos. A continuación se filtra **qué sí aporta valor real** al proyecto Blazor + PostgreSQL/Supabase y **qué se descarta** por estar fuera de escala/stack.

### Nivel 1 — Sí se aplica (MVP + Defensa + Portafolio Sólido)
- **Pruebas Unitarias (`xUnit` + `Moq`/`NSubstitute` + `bUnit`):** reglas de negocio, `State` de citas, cálculos de saldo, hashing **Argon2id** y componentes `.razor`.
- **Pruebas de Integración (`xUnit` + PostgreSQL 19 local):** triggers reales, `EXCLUDE USING gist`, `fn_obtener_horarios_disponibles`, `fn_profesional_tiene_acceso` y vistas de reportes.
- **Pruebas de Integridad de Datos:** verificación directa de `FOREIGN KEY`, `CHECK`, `GENERATED ALWAYS` y bloqueo de borrado físico (`RN-12`).
- **Pruebas E2E (`Playwright .NET`):** automatizar el flujo completo de defensa (Sección 22) en navegador real.
- **Pruebas de Humo (*Smoke*) y Regresión:** batería rápida en cada cambio antes de hacer commit/merge.
- **Pruebas de Aceptación (UAT):** validación manual/asistida de los 15 casos de prueba obligatorios.
- **Pruebas de Autorización (BOLA / IDOR) y Seguridad:** verificar `RN-08` (Admin y otros odontólogos bloqueados) y `RN-09` (pacientes solo ven su familia).
- **Pruebas de Carga y Picos Acotados (`Grafana k6`):** simular ráfagas concurrentes sobre reserva simultánea (`RN-15`), disponibilidad y reportes.
  > [!warning] Regla de Carga con Supabase
  > Ejecutar `k6` **exclusivamente contra PostgreSQL local** (o servidor local dedicado), nunca pruebas destructivas contra el Free Tier de Supabase Cloud.
- **Usabilidad, Accesibilidad y Compatibilidad Responsive:** validar Caso 14 en móvil/tablet/escritorio, contraste, navegación y selector multi-idioma (`.resx`).
- **SAST y SCA:** `SonarQube` / `CodeRabbit` (análisis estático) + `dotnet list package --vulnerable` / `Dependabot` (CVEs en NuGet).
- **Pruebas de Backup y Restore (DRP):** validar `pg_dump` local → `pg_restore` limpio hacia Supabase Cloud.

### Nivel 2 — Post-MVP / Pulido de Portafolio Pro (Si sobra tiempo tras el 22/12 o fase comercial)
- **Observabilidad en Producción (`Sentry.AspNetCore`):** captura de errores y rendimiento en vivo una vez publicado.
- **Pruebas de API / Contrato (`Postman`):** únicamente para endpoints HTTP/REST expuestos (`/api/auth/*`, `/api/horarios`, `/api/webhooks/pasarela`, `/health`) — *no aplica a Blazor Interactive Server por usar SignalR*.
- **Resiliencia básica (`Polly` / `EnableRetryOnFailure`):** tolerancia a cortes breves de red hacia Supabase Cloud.
- **DAST (`OWASP ZAP`):** escaneo dinámico contra `localhost` antes de salir a producción.
- **Pruebas de Migración:** al evolucionar del esquema MVP a módulos `satelite` con datos ya cargados.

### Nivel 3 — Descartadas / No Aplican en este Proyecto
- **Pruebas de Resistencia (*Soak Testing* de días):** innecesario para el alcance actual; se revisa consumo de memoria y pooling con cargas medias de minutos.
- **Pruebas de Escalabilidad Horizontal Multi-Nodo:** Blazor Server requiere *sticky sessions* / Redis backplane (Azure SignalR) para escalar horizontalmente; no forma parte del MVP actual.
- **Fuzzing masivo (millones de inputs):** sobrecosto innecesario; se reemplaza con `[Theory]` de xUnit con entradas límite y maliciosas.
- **Ingeniería del Caos con Chaos Mesh / Kubernetes:** no hay microservicios ni clúster Kubernetes; basta con `Polly`/`EnableRetryOnFailure`.
- **Pruebas A/B y *Canary Releases*:** solo tienen sentido con miles de usuarios diarios en producción.
- **Monitoreo Sintético continuo en plan gratuito:** en Supabase Free Tier los bots periódicos consumen cuota innecesariamente.

## 3. Verificaciones Ya Ejecutadas en Base de Datos (17/12/2026)
- `verify_sql.py` sobre `schema_clinica_dental(opcion7).sql`: **APROBADO** (`4` esquemas propios, `39` tablas, `16` funciones con `SET search_path = ''`, `10` vistas con `security_invoker = true`, `190` sentencias válidas).
- `verify_seed_compat.py` contra `03_datos_semilla_clinica_dental.sql`: **APROBADO** (`100 %` compatible y `70/70` Foreign Keys operativas cubiertas por índices).

## 4. Cierre de Verificación Integral — Fase 10 (20/12/2026 — Tag `v1.0-mvp-local`)
- **Regresión .NET 10 Release (`0 Warnings / 0 Errors / 0 CVEs`):** **209/209 pruebas verdes** (`178 UnitTests/bUnit` + `25 IntegrationTests` PG19 + `6 Playwright E2E` en Chromium real).
- **Carga y Concurrencia `Grafana k6 v2.4.0` (solo PG19 local):**
  - `tests/k6/concurrencia_rn15.js` (50 VUs simultáneos sobre mismo slot — Caso 15): **1 éxito (`201`), 49 rechazos (`409` GiST `23P01`), 0 errores `500`**.
  - `tests/k6/disponibilidad_y_reportes.js` (15 VUs × 15 s): **p95 = 12.97 ms (< 300 ms)**, **0.00 % errores** en 7,592 solicitudes.
- **Evidencias guardadas:** Matriz completa en `docs/evidencias/matriz-15-casos-prueba.md` y 15 capturas reales en `docs/evidencias/e2e/01_*.png` … `15_*.png`.

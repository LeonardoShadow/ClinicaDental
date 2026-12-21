# Matriz de Verificación — 15 Casos de Prueba Obligatorios (Sección 17) y Auditoría QA/DevSecOps

**Fecha de verificación:** 20 de diciembre de 2026  
**Entorno verificado:** `.NET 10.0.402` · Blazor Web App (Interactive Server + HTTP SSR) · PostgreSQL 19 local (`clinica_dental`, esquema `opcion7`)  
**Rama:** `feat/fase-10-qa-e2e-k6-devsecops`

---

## 1. Matriz de los 15 Casos de Prueba Obligatorios

| N.º | Caso de Prueba (Consigna Sec. 17) | Regla(s) | Capa(s) Verificada(s) | Evidencia Automatizada | Estado |
|---|---|---|---|---|---|
| **01** | Registrar paciente nuevo | `RN-06`, `RN-13` | `Application` + `IntegrationTests` + `Web` | `PacienteServiceTests`, `AuthEndpointsAndRn08IntegrationTests` (Argon2id PHC) | **APROBADO** |
| **02** | Reservar cita desde portal público | `RN-01`..`RN-05`, `RN-15` | `UnitTests` + `bUnit` + `IntegrationTests` + `E2ETests` | `FlujoDefensaE2ETests` (`02_reserva_web_confirmada.png`) | **APROBADO** |
| **03** | Reservar cita para un hijo menor | `RN-06` | `UnitTests` + `bUnit` + `IntegrationTests` | `CitaServiceTests`, `PacienteServiceTests`, `ReservarCitaBunitTests` (vínculo `tutores` + `paciente_tutores`) | **APROBADO** |
| **04** | Reservar horario ocupado | `RN-01`, `RN-15` | `Infrastructure` + `Application` + `bUnit` + `k6` | `OperacionYCitasInfrastructureTests`, `ReservarCitaBunitTests` (`HorarioOcupadoException` / GiST `23P01`) | **APROBADO** |
| **05** | Seleccionar servicio infantil | `RN-05` | `Application` + `bUnit` + `E2ETests` | `Caso05_ServicioInfantil_MuestraSoloOdontopediatraHabilitada` (solo Dra. Gabriela Rojas) | **APROBADO** |
| **06** | Reservar fuera del horario laboral | `RN-02` | `Infrastructure` + `Application` | `OperacionYCitasInfrastructureTests`, `CitaServiceTests` (bloqueo laboral/feriados/vacaciones) | **APROBADO** |
| **07** | Confirmar cita desde recepción | `State`, `RN-13` | `UnitTests` + `bUnit` + `E2ETests` | `FlujoDefensaE2ETests` (`03_secretaria_agenda_confirmada.png`: `PENDIENTE → CONFIRMADA`) | **APROBADO** |
| **08** | Cancelar cita | `RN-07`, `State` | `UnitTests` + `Application` + `IntegrationTests` | `CitaServiceTests`, `CitaStateMachineTests` (política de cancelación + liberación inmediata de slot) | **APROBADO** |
| **09** | Registrar atención odontológica | `RN-08`, `FDI` | `UnitTests` + `bUnit` + `E2ETests` | `FlujoDefensaE2ETests` (`04_odontologo_atencion_registrada.png`: CIE `K02.1`, pieza FDI `16`, `FINALIZADA`) | **APROBADO** |
| **10** | Registrar pago parcial | `RN-10`, `RN-11`, `RN-12` | `Infrastructure` + `Application` + `bUnit` + `E2ETests` | `ApplicationServicesIntegrationTests` (`Bs 530 - Bs 200 = Bs 330`) y `FlujoDefensaE2ETests` (`Bs 100 - Bs 40 = Bs 60`, `05_cobros_pago_parcial_bob.png`) | **APROBADO** |
| **11** | Acceder como paciente a funciones administrativas | `RBAC`, `BOLA` | `IntegrationTests` + `E2ETests` | `Caso11_PacienteIntentaAccederARutasInternasYAdmin_Recibe403` (`HTTP 403` en 7 rutas internas/admin, `14_caso11_paciente_admin_403.png`) | **APROBADO** |
| **12** | Consultar historia de otro paciente sin autorización | `RN-08`, `BOLA/IDOR` | `Application` + `IntegrationTests` + `bUnit` + `E2ETests` | `Caso12_OdontologoSinRelacionClinica_BloqueadoEnExpedienteAjenoRn08` (`15_caso12_odontologo_bola_rn08.png`) + bloqueo `HTTP 403` a Dr. Oscar Cavero en modo `ADMINISTRADOR` (`08_admin_rn08_bloqueo_403.png`) | **APROBADO** |
| **13** | Generar reporte de ingresos | `RBAC`, `BI` | `Infrastructure` + `Application` + `bUnit` + `E2ETests` | `FlujoDefensaE2ETests` (`06_admin_dashboard_oscar.png`, `07_admin_reportes_ingresos.png`) + `AdminPagesBunitTests` | **APROBADO** |
| **14** | Visualizar portal desde móvil | `Responsive` | `E2ETests` (`390×844`) | `Caso14_ResponsiveMovil390x844_SinDesbordamientoHorizontal` (`0px` overflow en `/`, `/servicios`, `/odontopediatria`, `/reservar`; `09_movil_portal_390x844.png`, `10_movil_reservar_390x844.png`) | **APROBADO** |
| **15** | Solicitar simultáneamente el mismo horario | `RN-15` (GiST `23P01`) | `IntegrationTests` (25 hilos) + `Grafana k6` (50 VUs) | `tests/k6/concurrencia_rn15.js`: **50 VUs simultáneos → 1 éxito (`201`), 49 rechazos (`409`), 0 errores (`500`)** | **APROBADO** |

---

## 2. Evidencias Adicionales de Fase 10 (QA, Carga y DevSecOps)

### A. Hallazgo Crítico Detectado y Corregido por Playwright E2E
- **Hallazgo:** Al ejecutar por primera vez el navegador real Chromium sobre las páginas de Fase 8 y 9 (`/recepcion/agenda`, `/clinico/agenda`, `/recepcion/cobros`, `/admin/*`) y `ThemeToggle`, se detectó que carecían de la directiva `@rendermode InteractiveServer` (el enrutador usa interactividad por página para mantener `/auth/*` en SSR puro).
- **Corrección inmediata:** Se añadió `@rendermode InteractiveServer` a las 15 páginas interactivas de Fase 8/9 y a `ThemeToggle.razor`, verificando al 100 % la interactividad real en Chromium (6/6 tests E2E verdes).

### B. Resultados de Carga y Concurrencia (`Grafana k6 v2.4.0` contra PostgreSQL 19 local)
1. **`tests/k6/concurrencia_rn15.js` (50 VUs simultáneos sobre mismo slot — Caso 15):**
   - `reservas_exitosas`: **1** (`count==1` ✓)
   - `conflictos_rn15`: **49** (`count==49` ✓, HTTP `409 Conflict` desde `EXCLUDE USING gist` `23P01`)
   - `errores_servidor`: **0** (`count==0` ✓)
   - `checks_succeeded`: **100.00 % (100/100)**
2. **`tests/k6/disponibilidad_y_reportes.js` (15 VUs durante 15 s — `/health`, `/api/horarios`, `/api/reportes/dashboard`, `/api/reportes/ingresos`):**
   - `http_req_duration`: **avg = 4.54 ms · p(90) = 9.35 ms · p(95) = 12.97 ms** (`p(95)<300ms` ✓)
   - `http_req_failed`: **0.00 %** (0 errores en 7,592 solicitudes, ~484 req/s)
   - `checks_succeeded`: **100.00 % (7,588/7,588)**

### C. Seguridad, SCA y Arquitectura (DevSecOps)
- **SCA NuGet (`dotnet list ClinicaDental.sln package --vulnerable --include-transitive`):** **0 CVEs** en los 7 proyectos.
- **Separación Blazor / Capas:** **0** bloques `@code` en `.razor`, **0** referencias a `EntityFrameworkCore`/`AppDbContext`/`IDbContextFactory` en `ClinicaDental.Web`, **0** usos de `MarkupString` sin sanitizar.
- **i18n y Tema Claro/Oscuro (`E2ETests`):** Verificada navegación en vivo `es → en → pt → es` y persistencia anti-FOUC de Modo Oscuro (`localStorage` + `data-theme="dark"` tras recarga).
- **Evidencias visuales capturadas (`docs/evidencias/e2e/`):** `01_portal_publico.png` a `15_caso12_odontologo_bola_rn08.png` (15 capturas PNG).
- **Nota TestMu AI / CodeRabbit:** La revisión SAST de CodeRabbit se activa automáticamente al abrir el Pull Request en GitHub (respetando `protect-main-branch`); el escaneo cloud `TestMu AI (a11y_run_local_scan)` queda disponible bajo demanda si el usuario levanta el túnel local.

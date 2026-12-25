# Informe Técnico Final — Sistema Web de Gestión de Clínica Dental

**Asignatura:** Programación IV  
**Fecha de entrega:** 22 de diciembre de 2026 (cierre técnico: 20 de diciembre de 2026)  
**Repositorio:** `https://github.com/LeonardoShadow/ClinicaDental`  
**Stack:** .NET 10 (`10.0.402`) · Blazor Web App (Interactive Server + HTTP SSR) · Entity Framework Core 10 · Npgsql · PostgreSQL 19 (local) / Supabase Cloud PostgreSQL 17.12 · Bootstrap 5 · `Blazor-ApexCharts` · `Isopoh.Cryptography.Argon2`

---

## 1. Resumen Ejecutivo

Se diseñó, implementó y verificó un **Sistema Web Integral de Gestión de Clínica Dental** que digitaliza tanto la experiencia pública de los pacientes (consulta de catálogo, especialistas, odontopediatría y reserva online en 4 pasos) como la operación interna de la clínica (recepción/secretaría, historia clínica odontológica confidencial, cobros parciales en bolivianos `BOB`, administración RBAC, dashboard ejecutivo y 10 reportes analíticos).

El sistema cumple al **100 %** los 9 módulos obligatorios, las **15 reglas de negocio (`RN-01` a `RN-15`)**, los **10 reportes**, los **15 casos de prueba obligatorios**, el soporte **multi-idioma completo (`es`, `en`, `pt` — 639/639 claves sincronizadas)** y **Modo Claro / Modo Oscuro WCAG AA** con persistencia anti-FOUC.

---

## 2. Alcance, Actores y Catálogo Base

- **Profesionales base:**
  - **Dr. Oscar Cavero** — Odontología General (doble rol `ODONTOLOGO` + `ADMINISTRADOR`, con selector explícito de Rol Activo `active_role`).
  - **Dra. Noemí Flores** — Odontología General (`ODONTOLOGO`).
  - **Dra. Gabriela Rojas** — Odontopediatría (`ODONTOLOGO`, área infantil `RN-05`).
- **Personal administrativo:** 1 Secretaria (`SECRETARIA`).
- **Pacientes y Tutores:** Adultos y menores de edad vinculados obligatoriamente a un tutor autorizado (`RN-06`).
- **Catálogo base:** 10 servicios (`SER-01` a `SER-06` General; `SER-07` a `SER-10` Infantil) con duración y precio configurables en `BOB`.

---

## 3. Diseño UX/UI: Wireframes, Mockups y Capturas Reales

Todo el diseño siguió el flujo **Investigación UX → Sitemap & Tokens Claro/Oscuro → Wireframes aprobados → Assets visuales → Mockups de alta fidelidad → Implementación Blazor**:

- **Referencias UX y Tokens:** `docs/diseno/referencias-ux.md` y `docs/diseno/sitemap-y-tokens.md`.
- **7 Wireframes de baja fidelidad:** `docs/diseno/wireframes/01_*.png` … `07_*.png`.
- **8 Mockups de alta fidelidad (Claro, Móvil y Oscuro):** `docs/diseno/mockups/01_*.png` … `08_*.png`.
- **5 Assets visuales propios:** `src/ClinicaDental.Web/wwwroot/images/` (`hero_clinica.jpg`, `odontopediatria.jpg`, retratos de los 3 profesionales).
- **15 Capturas reales de ejecución en Chromium (Playwright E2E):** `docs/evidencias/e2e/01_portal_publico.png` … `15_caso12_odontologo_bola_rn08.png`.

---

## 4. Seguridad, Criptografía y Cumplimiento OWASP

1. **Hashing de Contraseñas con Argon2id:**
   - Implementado en `Argon2idPasswordHasher` (`Isopoh.Cryptography.Argon2`): formato PHC (`$argon2id$v=19$m=65536,t=3,p=1$...`), salt criptográfico de 16 bytes, hash de 32 bytes, verificación en tiempo constante (`CryptographicOperations.FixedTimeEquals`), soporte de `NeedsRehash` transparente y bloqueo temporal tras 5 intentos fallidos.
   - **8/8 cuentas semilla** actualizadas a Argon2id tanto en PostgreSQL 19 local como en Supabase Cloud (`ClinicaDentalTF`).
2. **Autenticación HTTP SSR y Doble Rol Activo (`RN-08`):**
   - Endpoints `/auth/login`, `/auth/register`, `/auth/logout` y `/auth/switch-role` con Antiforgery obligatorio y cookies `HttpOnly` + `SameSite=Lax`.
   - **Anti-Privilegio Clínico (`RN-08`):** el rol `ADMINISTRADOR` no puede acceder a historias clínicas ni en BD (`CHECK` + trigger `trg_rol_permisos_sin_clinico_admin`) ni en la aplicación (`RequireOdontologoActivo` + `clinico.fn_profesional_tiene_acceso`). Si el Dr. Oscar Cavero cambia su rol activo a `ADMINISTRADOR`, cualquier acceso a `/clinico/*` responde **`HTTP 403 Forbidden`**.
3. **Auditoría Inmutable sin Fuga Clínica (`RN-13`):**
   - `seguridad.bitacora_auditoria` bloquea `UPDATE`/`DELETE` y obliga `valores_anteriores = NULL` y `valores_nuevos = NULL` en operaciones del esquema `clinico`.
4. **Protecciones Adicionales:**
   - Cero concatenación SQL (EF Core + Npgsql parametrizado).
   - Prevención de CSV Formula Injection en exportación de reportes (`CsvExportHelper`).
   - **0 usos de `MarkupString`** sin sanitizar y **0 secretos en Git** (`dotnet user-secrets` en local).

---

## 5. Trazabilidad de Reglas de Negocio (`RN-01` a `RN-15`)

Todas las reglas se aplican en **defensa en profundidad** (Capa `Application` + motor `PostgreSQL`):

| Reglas | Mecanismo en Aplicación (.NET 10) | Mecanismo en PostgreSQL (`opcion7`) |
|---|---|---|
| `RN-01`, `RN-15` | `SlotPicker` + `CitaService` + `PostgresExceptionTranslator` (`23P01` → `HorarioOcupadoException`) | `EXCLUDE USING gist` (`tstzrange`) por profesional y por paciente |
| `RN-02`, `RN-03` | `ISlotAvailabilityStrategy` + cálculo de `fecha_hora_fin` por servicio | Trigger `trg_citas_validar_agenda` + `ck_citas_duracion_coherente` |
| `RN-04`, `RN-05` | `EstandarSlotStrategy` / `OdontopediatriaSlotStrategy` | FK compuesta `fk_citas_profesional_servicio` + especialidad pediátrica |
| `RN-06`, `RN-09` | Flujo "Para mi hijo(a) menor" + filtros estrictos por `usuario_id` | `tutores` + `paciente_tutores` + validación de tutor autorizado |
| `RN-07` | `CitaStateMachine` (Patrón `State`) + política de cancelación | Exclusión GiST omite `CANCELADA` y `NO_ASISTIO` |
| `RN-08` | Políticas por `active_role` + doble barrera en `ClinicoService` | `ck_roles_admin_sin_clinico` + `fn_profesional_tiene_acceso` |
| `RN-10`, `RN-11` | `PagoService` + `IDescuentoStrategy` + validación de rangos | `CHECK (monto > 0)` + columnas `GENERATED ALWAYS ... STORED` + triggers |
| `RN-12` | Anulación y borrado lógico únicamente | Triggers `trg_*_no_delete` (`23001`) en `clinico`, `citas`, `cuentas_cobro`, `pagos` |
| `RN-13`, `RN-14` | `AuditService` + validaciones de servidor en todos los servicios | `bitacora_auditoria` inmutable + constraints y triggers de servidor |

---

## 6. Resultados de Pruebas, Concurrencia y Auditoría DevSecOps

### A. Suite Automatizada (Compilación Release: `0 Warnings / 0 Errors`)

| Proyecto de Pruebas | Tipo | Resultado | Cobertura Clave |
|---|---|---:|---|
| `ClinicaDental.UnitTests` | Unitarias + `bUnit` | **178 / 178** | Dominio, `PiezaFdiValidator`, `Argon2id`, `CitaStateMachine` (7×7), `Strategy`, Servicios, UI Blazor, i18n, CSV seguro |
| `ClinicaDental.IntegrationTests` | Integración real PG19 | **25 / 25** | Triggers, columnas `STORED`, 10 vistas + Reporte 10, `RN-08` HTTP 403, Caso 10 (`Bs 530 - 200 = 330`), Caso 15 (25 hilos concurrentes) |
| `ClinicaDental.E2ETests` | Playwright Chromium | **10 / 10** | Flujo completo de defensa (Sec. 22), Responsive `390×844` (0 px overflow), i18n `es/en/pt`, Modo Oscuro, BOLA/IDOR Casos 11 y 12 |
| **Total** | **Regresión completa** | **213 / 213** | **100 % verde** |

### B. Pruebas de Carga y Concurrencia (`Grafana k6 v2.4.0` contra PostgreSQL 19 local)

1. **Concurrencia de Reserva (`tests/k6/concurrencia_rn15.js` — Caso 15):**
   - **50 usuarios virtuales (VUs) simultáneos** intentando reservar el mismo profesional, fecha y horario.
   - Resultado: **1 éxito (`HTTP 201`)**, **49 rechazos controlados (`HTTP 409 Conflict`, GiST `23P01`)**, **0 errores `500`**.
2. **Disponibilidad y Reportes bajo carga (`tests/k6/disponibilidad_y_reportes.js` — 15 VUs × 15 s):**
   - **7,592 solicitudes** (~484 req/s), **0.00 % de errores**, latencia **p95 = 12.97 ms** (umbral `< 300 ms`).

### C. Auditoría DevSecOps, Cloud y DRP

- **SCA NuGet (`dotnet list package --vulnerable --include-transitive`):** **0 CVEs** en los 7 proyectos.
- **Calidad arquitectónica:** **0** bloques `@code`, **0** referencias a EF Core en `Web`, **0** `MarkupString`, **639/639** claves `.resx` en `es`/`en`/`pt`.
- **Supabase Cloud (`ClinicaDentalTF`):** `get_advisors(security)` = **0 alertas**; 10 vistas, 3 funciones helper y 8 cuentas Argon2id verificadas.
- **DRP (`pg_dump` → `pg_restore`):** ciclo completo validado sobre BD limpia con **0 errores** (`285.7 KB`).

*(Detalle completo de los 15 Casos de Prueba en `docs/evidencias/matriz-15-casos-prueba.md`.)*

---

## 7. Conclusiones

El sistema demuestra que es posible combinar una interfaz moderna, responsiva y multi-idioma en **Blazor Web App (.NET 10)** con controles estrictos de integridad transaccional, privacidad clínica (`RN-08`) y concurrencia real (`RN-15`) respaldados por **PostgreSQL** tanto en entorno local como en **Supabase Cloud**.

# Guion Cronometrado de Defensa (6–8 min) y Estructura de Diapositivas

**Objetivo:** Demostrar de forma fluida y sin interrupciones el **Flujo Obligatorio de Defensa (Sección 22)**, la arquitectura `.NET 10` + PostgreSQL/Supabase, los patrones de diseño, la seguridad (`Argon2id` + `RN-08` + `RN-15`) y la batería de pruebas.  
**Presentación editable en Canva (10 diapositivas):** https://canva.link/1vr4anr0fywbyjo (`ID: DAHeUGy63sU`)

---

## 1. Estructura de Diapositivas (10 Láminas para Presentación)

| # | Título de Lámina | Contenido Clave | Visual Sugerido |
|---:|---|---|---|
| 1 | **Portada** | Sistema Web de Gestión de Clínica Dental — Programación IV | `docs/diseno/assets/hero_clinica.jpg` |
| 2 | **Problema y Alcance** | 1 secretaria, 3 odontólogos (incl. Odontopediatría), 10 servicios BOB, 9 módulos obligatorios + Portal Público | Tabla resumen de actores y servicios |
| 3 | **Arquitectura Blazor + Capas** | Equivalencia MVC (`.razor` / `.razor.cs` / `Application` / `Domain` / `Infrastructure`), `IDbContextFactory`, 0 `@code`, 0 EF Core en `Web` | Diagrama de capas (`01-arquitectura-y-mer.md`) |
| 4 | **Patrones de Diseño** | `Repository / Unit of Work`, `State` (7 estados de cita 1:1 con BD) y `Strategy` (Disponibilidad `RN-04`/`RN-05` + Descuentos `RN-10`) | Diagrama de estados de cita |
| 5 | **Base de Datos `opcion7` + Supabase** | 4 esquemas (`seguridad`, `operacion`, `clinico`, `satelite`), 39 tablas, 10 vistas, 16 funciones, GiST `23P01`, columnas `STORED`, 0 alertas Security Advisor | MER simplificado (`01-arquitectura-y-mer.md`) |
| 6 | **Diseño UX/UI, i18n y Accesibilidad** | Wireframes → Mockups → UI real; Responsive `390×844` (0 px overflow); 3 idiomas (`es`/`en`/`pt`, 639 claves); Modo Claro/Oscuro WCAG AA | Collage `01_portal_publico.png` + `09_movil_portal_390x844.png` + `13_portal_modo_oscuro.png` |
| 7 | **Seguridad Rigurosa (`Argon2id` + `RN-08` + `RN-13`)** | Hashing Argon2id PHC, cookies SSR `HttpOnly`, Doble Rol Activo con bloqueo clínico al `ADMINISTRADOR`, auditoría inmutable sin fuga clínica | Capturas `08_admin_rn08_bloqueo_403.png` y `15_caso12_odontologo_bola_rn08.png` |
| 8 | **Calidad, Pruebas y Concurrencia (`RN-15`)** | 213/213 tests verdes (`178 Unit/bUnit` + `25 Integration PG19` + `10 Playwright E2E`), **k6 50 VUs → 1 éxito + 49 rechazos `409`**, p95 = 12.97 ms, 0 CVEs | Tabla resumen de los 15 Casos de Prueba |
| 9 | **Demostración en Vivo (Sección 22)** | Flujo punta a punta: Reserva Web → Confirmación → Llegada → Atención FDI/CIE → Pago Parcial BOB → Dashboard/Reportes + Bloqueo `RN-08` | Transición a la app en vivo |
| 10 | **Conclusiones y Trabajo Futuro (`satelite`)** | Entregables cumplidos, DRP verificado y extensibilidad desacoplada (`satelite`: PDFs SHA-256, odontograma SVG, pasarela online) | Cierre + enlace a GitHub |

---

## 2. Guion Cronometrado de Demostración en Vivo (6 minutos)

### Minuto 0:00 – 0:45 | Portal Público, i18n, Tema Oscuro y Reserva Web (Paciente)
1. Abrir `/` y mostrar el portal público responsive, alternar idioma (`ES → EN → ES`) y Modo Oscuro/Claro.
2. Ir a `/servicios` y `/odontopediatria` (resaltar filtro `RN-05`).
3. Ir a `/reservar`, elegir `SER-01 Consulta odontológica` → `Dr. Oscar Cavero` → primer slot disponible.
4. Iniciar sesión como **María López** (`maria.lopez@ejemplo.bo`) y confirmar la reserva web (`Estado: PENDIENTE`).

### Minuto 0:45 – 1:45 | Confirmación y Recepción (Secretaria)
1. Cerrar sesión e ingresar como **Secretaria** (`secretaria@clinicadental.bo`).
2. Abrir `/recepcion/agenda` (mostrar agenda consolidada por color de odontólogo).
3. Localizar la cita web de María López → clic en **Confirmar** (`PENDIENTE → CONFIRMADA`, Caso 7).
4. Clic en **Registrar Llegada** (`CONFIRMADA → EN_ESPERA`).

### Minuto 1:45 – 3:15 | Atención Odontológica e Historia Clínica (Odontólogo)
1. Ingresar como **Dr. Oscar Cavero** (`oscar.cavero@clinicadental.bo`, rol activo inicial `ODONTOLOGO`).
2. En `/clinico/agenda`, pulsar **Iniciar Atención** (`EN_ESPERA → EN_ATENCION`).
3. En `/clinico/atencion/{citaId}`, registrar evaluación, diagnóstico CIE (`K02.1`), pieza dental FDI (`16`, mostrando validación en vivo de 52 piezas FDI), evolución y **Finalizar Atención** (`FINALIZADA`, Caso 9).
4. Mostrar brevemente `/clinico/pacientes` (solo pacientes autorizados por `fn_profesional_tiene_acceso`, `RN-08`).

### Minuto 3:15 – 4:15 | Cobro y Pago Parcial BOB (Secretaria)
1. Volver con **Secretaria** a `/recepcion/cobros`.
2. Seleccionar la cuenta generada, registrar un **pago parcial** en `BOB` (ej. `Bs 40` de `Bs 100` → saldo automático `Bs 60`, estado `PARCIAL`, Caso 10).
3. Abrir el **Comprobante Imprimible** (`ComprobanteModal`).

### Minuto 4:15 – 5:30 | Cambio a Rol Administrador, Dashboard, Reportes y Bloqueo `RN-08`
1. Con **Dr. Oscar Cavero**, usar el selector superior **Rol Activo** para cambiar de `ODONTOLOGO` a `ADMINISTRADOR` (`/auth/switch-role`).
2. Abrir `/admin/dashboard` (KPIs + 4 gráficas `Blazor-ApexCharts`) y `/admin/reportes` (Reporte de Ingresos actualizado con el pago recién registrado, Caso 13 + exportación CSV).
3. Demostrar **`RN-08` en vivo:** intentar navegar directamente a `/clinico/agenda` o `/clinico/pacientes` estando en modo `ADMINISTRADOR` → el sistema responde **`HTTP 403 Acceso Denegado`**.
4. Mostrar `/admin/auditoria` evidenciando el registro inmutable `RN-13` con `rol_activo` y cero fuga de datos clínicos.

### Minuto 5:30 – 6:00 | Cierre Técnico (Concurrencia `k6` + Supabase Cloud)
- Mencionar brevemente la evidencia de `k6` (**50 VUs simultáneos → 1 reserva `201` y 49 conflictos `409` por GiST `23P01`**), los **213/213 tests automatizados**, **0 CVEs** y **0 alertas Security Advisor** en Supabase Cloud (`ClinicaDentalTF`).

---

## 3. Checklist Pre-Defensa (5 minutos antes de exponer)
- [ ] PostgreSQL 19 local (`postgresql-x64-19`) en ejecución.
- [ ] `dotnet run --project src/ClinicaDental.Web/ClinicaDental.Web.csproj` levantado y `/health` respondiendo `200 OK`.
- [ ] Ventana de navegador limpia (o perfil incógnito) lista en `https://localhost:<puerto>/`.
- [ ] Tener a mano `docs/evidencias/matriz-15-casos-prueba.md` y la carpeta `docs/evidencias/e2e/` como respaldo visual.

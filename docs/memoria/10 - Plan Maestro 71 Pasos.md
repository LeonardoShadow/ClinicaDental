---
title: Plan Maestro de Ejecución (12 Fases — 71 Pasos)
tags:
  - plan
  - checklist
  - roadmap
  - arquitectura
  - qa
aliases:
  - Plan Maestro 71 Pasos
  - Hoja de Ruta Detallada
fecha_creacion: 2026-12-18
estado: Fase 11 completada (Pasos 67–70 de 71) — Supabase Cloud Argon2id + DRP + Advisors 0 alertas + Entregables Sec. 18 + Canva + rama Remoto (Paso 71 Bonus satelite opcional)
---

# 🗺️ Plan Maestro de Ejecución (12 Fases — 71 Pasos Atómicos)

Regresar a [[00 - Inicio - Clinica Dental]] | Bitácora: [[08 - Bitacora de Decisiones y Pendientes]]

> [!important] Objetivo y Regla de Cero Reescrituras
> Entregar antes del **22 de diciembre de 2026** un sistema de calidad de producción y portafolio que cumpla al 100 % la consigna oficial (`RN-01` a `RN-15`, los 9 módulos obligatorios, los 10 reportes, los 15 casos de prueba y el flujo de defensa punta a punta) con **verificación inmediata** al cierre de cada paso.

---

## 1. Decisiones Cerradas (`/grill-me`) y Repositorios Oficiales

| Dimensión                           | Decisión Aprobada                                                                                                                                                                                                        | Referencia / Verificación                                           |
| ----------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------- |
| **GitHub Oficial**                  | `https://github.com/LeonardoShadow/ClinicaDental` (ramas existentes: `master` y `Antigravity-2.0`)                                                                                                                       | Inspeccionar contenido remoto antes de modificar en Paso 13         |
| **SDK y Solución**                  | Blazor Web App `.NET 10` por **Componentes + Capas** (`Domain`, `Application`, `Infrastructure`, `Web`, `UnitTests`, `IntegrationTests`, `E2ETests`) en `Clinica-Dental-App`                                             | Fijar `global.json` en `10.0.402` (coexiste con `.NET 11.0.101`)    |
| **Sistema de UI**                   | **Design System CSS propio** (variables CSS + Bootstrap 5 limpio) + **`Blazor-ApexCharts`** (NuGet puro, cero Node.js)                                                                                                   | Sin dependencia de `node`/`npm`                                     |
| **Identidad Visual**                | **Clínico Moderno & Sereno** (`#0F766E` Teal + `#2563EB` Azul Confianza + acento cálido Odontopediatría + colores de agenda `#2563EB`, `#0D9488`, `#EC4899`) **con toggle Modo Claro / Modo Oscuro**                     | Tokens `[data-theme="light"]` / `[data-theme="dark"]` desde la base |
| **Flujo de Diseño y Plugins**       | **Mobbin** (inspiración) → **Figma** (Sitemap + Wireframes para aprobación + Mockups PNG; contingencia **Subframe** / **HTML→PNG** si `seat: View` bloquea) + **Nano Banana** (fotos/ilustraciones ficticias del portal) | Imágenes guardadas en `Clinica-Dental-App/docs/diseno/`             |
| **Seguridad y Doble Rol (`RN-08`)** | **Argon2id** (formato PHC, tiempo constante, rehash transparente) + **Selector explícito de Rol Activo** (`active_role` vía endpoint SSR `/auth/switch-role`)                                                            | Auditado en `seguridad.bitacora_auditoria.rol_activo`               |
| **Reserva Pública**                 | Exploración libre (`Servicio → Profesional → Fecha/Slots reales`) + Login/Registro integrado al confirmar conservando el slot + flujo `"Para mí"` o `"Para mi hijo(a) menor"`                                            | Respaldado por `fn_obtener_horarios_disponibles` y GiST `23P01`     |
| **Multi-Idioma (i18n)**             | **3 idiomas al 100 %:** Español (`es`), Inglés (`en`) y Portugués (`pt`) con `IStringLocalizer` + `.resx` + cookie sincronizada a `idioma_preferido`                                                                     | Columna `idioma_preferido` (BCP-47) en `seguridad.cuentas_usuario`  |
| **Base de Datos**                   | PostgreSQL 19 local (`clinica_dental`) + **Supabase Cloud** (`ClinicaDentalTF`, id `sgipcivxnrfdwoontdiy`, `us-east-2`, PG 17.12)                                                                                        | Esquema `opcion7` y semilla ya desplegados en ambos entornos        |
| **Esquema `satelite`**              | MVP obligatorio al 100 % primero; **Fase Bonus desacoplada** al final (Comprobante PDF / Odontograma FDI) solo si sobra tiempo                                                                                           | Cero dependencias entrantes hacia `satelite`                        |
| **Compuertas QA & DevSecOps**       | Analyzers `.NET 10` + `xUnit` (Unit + Integración PG19 + concurrencia) + `bUnit` + `Playwright .NET` + `dotnet vulnerable` + **CodeRabbit MCP** + **TestMu AI** + **`k6` local** (`RN-15`) + **Supabase Advisors**       | `k6` siempre solo contra PostgreSQL local, nunca Free Tier Supabase |

---

## 2. Reglas Técnicas Anti-Reescritura (EF Core + PostgreSQL + Blazor)

1. **Verificación inmediata:** ningún paso avanza sin compilación/test verde (`dotnet build` / `dotnet test`).
2. **Separación Blazor estricta:** toda vista lleva `Nombre.razor` + `Nombre.razor.cs`. Prohibido inyectar `AppDbContext` o `IDbContextFactory` en `ClinicaDental.Web`.
3. **Columnas `GENERATED ALWAYS ... STORED`:** `cuentas_cobro.total_neto`, `cuentas_cobro.saldo_pendiente` y `cuenta_cobro_detalles.subtotal_linea` se mapean con `.HasComputedColumnSql(..., stored: true)` y `ValueGeneratedOnAddOrUpdate()`.
4. **Triggers PostgreSQL:** tablas con triggers (`cuentas_cobro`, `cuenta_cobro_detalles`, `pagos`, `citas`) declaran `HasTrigger(...)` y recargan estado mutado tras guardar (`ReloadAsync()`).
5. **Concurrencia (`RN-01` / `RN-15`):** `citas.version_concurrencia` como `IsConcurrencyToken()` + captura explícita de `PostgresException` con `SqlState == "23P01"` traducida a `HorarioOcupadoException` (no reintentada por `EnableRetryOnFailure`).
6. **Cero secretos en Git ni Obsidian:** usar `dotnet user-secrets` en local y variables de entorno en despliegue.

---

## 3. Checklist Completo por Fases (Pasos 01 al 71)

### Fase 0 — Base de Datos Local PostgreSQL 19 y Datos Semilla (Pasos 01–05)
- [x] **Paso 01:** Verificar servicio `postgresql-x64-19` en ejecución y binarios `psql.exe` / `pg_dump.exe` en `C:\Program Files\PostgreSQL\19\bin\`. *(Compuerta: `psql 19.0` verificado).*
- [x] **Paso 02:** Verificar/corregir BD local `clinica_dental` (`"clinica_dental "` renombrada a `clinica_dental`, UTF-8). *(Compuerta: `length = 14` confirmado).*
- [x] **Paso 03:** Verificar aplicación íntegra de `schema_clinica_dental(opcion7).sql` sobre `clinica_dental`. *(Compuerta: 4 esquemas, 39 tablas, 16 funciones, 10 vistas verificados).*
- [x] **Paso 04:** Ejecutar `03_datos_semilla_clinica_dental.sql` una segunda vez para certificar idempotencia al 100 %. *(Compuerta: `INSERT 0 0` / `UPDATE 0`, 0 errores).*
- [x] **Paso 05:** Ejecutar batería de humo SQL local sobre las 10 vistas + `fn_reporte_10_ocupacion_agenda`, `fn_obtener_horarios_disponibles`, `fn_profesional_tiene_acceso` (excluyendo `PENDIENTE`), y traps `RN-12` (`23001`), `RN-08` (`23514`) y GiST `23P01` (`RN-01`/`RN-15`). *(Compuerta: 100 % aprobado + despliegue inicial adelantado en Supabase Cloud `sgipcivxnrfdwoontdiy` el 18/12/2026).*

### Fase 1 — Diseño UX/UI: Inspiración, Sitemap, Wireframes (Aprobación), Assets y Mockups (Pasos 06–12)
*(Las imágenes finales van en `Clinica-Dental-App/docs/diseno/`, nunca dentro de la bóveda Obsidian).*
- [x] **Paso 06:** Consultar **Mobbin MCP** con búsquedas acotadas por flujo (stepper de reserva de citas, agenda clínica, dashboard financiero limpio) y documentar decisiones en `docs/diseno/referencias-ux.md`. *(Nota: Mobbin MCP requirió plan pago; se documentaron patrones UX clínicos de referencia en `docs/diseno/referencias-ux.md`).*
- [x] **Paso 07:** Definir **Sitemap completo por Rol** (incluyendo selector de Rol Activo para Dr. Oscar Cavero) y **Tokens de Diseño Claro/Oscuro** (`#0F766E`, `#2563EB`, acento cálido Odontopediatría) en `docs/diseno/sitemap-y-tokens.md`, abriendo archivo en **Figma** (o activando contingencia **Subframe** / **HTML→PNG** si `seat: View` bloquea creación). *(Figma reportó `seat: View`; activada contingencia HTML→PNG con Edge headless).*
- [x] **Paso 08:** Crear **7 Wireframes de baja fidelidad** en español limpio y exportarlos a PNG (`docs/diseno/wireframes/01_*.png` … `07_*.png`): (1) Portal Público Desktop + Móvil, (2) Asistente de Reserva 4 pasos (Adulto/Menor), (3) Portal Paciente (Mis Citas + Dependientes), (4) Agenda y Recepción Secretaria, (5) Consulta e Historia Clínica Odontólogo, (6) Cobros y Pagos Parciales BOB, (7) Dashboard y Reportes Admin.
- [x] **Paso 09 — PUNTO DE CONTROL HUMANO:** Presentar al usuario los 7 wireframes, recoger ajustes estructurales y obtener **aprobación formal** antes de pasar a alta fidelidad. *(Aprobado por el usuario el 18/12/2026).*
- [x] **Paso 10:** Generar con **Nano Banana (`image-generator`)** recursos visuales ficticios coherentes con la paleta: hero clínica dental moderna luminosa, visual amigable de odontopediatría y 3 retratos profesionales ficticios (Dr. Oscar Cavero, Dra. Noemí Flores, Dra. Gabriela Rojas) en `docs/diseno/assets/`. *(5 archivos `.jpg` generados en una sola sesión `flash`).*
- [x] **Paso 11:** Diseñar los **8 Mockups de Alta Fidelidad** (los 7 flujos aprobados + vista móvil Portal/Reserva + variante Modo Oscuro) con tokens definitivos y assets de Nano Banana, exportando PNGs en `docs/diseno/mockups/01_*.png` … `08_*.png`.
- [x] **Paso 12 — PUNTO DE CONTROL HUMANO:** Aprobación visual de mockups (contraste WCAG AA en Claro/Oscuro) y registro en Obsidian (`02` y `08`). *(Aprobado por el usuario el 18/12/2026; Fase 1 100 % completada).*

### Fase 2 — Conexión GitHub, Scaffolding `.NET 10`, Analyzers y Secretos (Pasos 13–18)
- [x] **Paso 13:** Conectar `Clinica-Dental-App` con el repositorio existente `https://github.com/LeonardoShadow/ClinicaDental` (inspeccionando primero el contenido de `master` y `Antigravity-2.0` para integrar sin perder nada), configurando `.gitignore` estricto (excluyendo `appsettings.Development.json`, `bin/`, `obj/`, `.env`, dumps) y `.editorconfig`. *(Rama dedicada `feat/fase-1-2-diseno-y-scaffolding`, respetando `protect-main-branch`).*
- [x] **Paso 14:** Crear `global.json` fijando SDK `10.0.402` (`rollForward: "latestFeature"`) y `Directory.Build.props` (`net10.0`, `<Nullable>enable</Nullable>`, `<EnableNETAnalyzers>true</EnableNETAnalyzers>`, `<AnalysisLevel>latest-recommended</AnalysisLevel>`). *(Compuerta: `dotnet --version` = `10.0.402`).*
- [x] **Paso 15:** Crear/validar `ClinicaDental.sln` y los 7 proyectos con dependencias unidireccionales: `Domain`, `Application`, `Infrastructure`, `Web` (Blazor Web App Interactive Server), `UnitTests`, `IntegrationTests` y `E2ETests`. *(Compuerta: `dotnet build` con `0 Warnings, 0 Errors`).*
- [x] **Paso 16:** Instalar paquetes NuGet verificados: `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore`, `Isopoh.Cryptography.Argon2`, `Blazor-ApexCharts`, `xUnit`, `NSubstitute`, `bUnit`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Playwright`. *(Compuerta: `dotnet list package --vulnerable --include-transitive` = **0 CVEs**, `0 Warnings`, `0 Errors` tras fijar banda `10.0.*` y parchear `Microsoft.Extensions.Validation`).*
- [x] **Paso 17:** Configurar `dotnet user-secrets` en `Web` e `IntegrationTests` con la cadena de conexión (`clinica_dental` local y/o pooler Supabase en remoto), manteniendo `appsettings.json` libre de credenciales. *(Compuerta: `user-secrets` inicializado en ambos proyectos, `git status` sin secretos).*
- [x] **Paso 18:** Actualizar `README.md` técnico inicial en `Clinica-Dental-App` y realizar commit + push limpio de la base de solución al repositorio GitHub. *(Subido en rama dedicada `feat/fase-1-2-diseno-y-scaffolding`).*

### Fase 3 — Capa `Domain` Pura (Pasos 19–24)
- [x] **Paso 19:** Definir enums tipados 1:1 con los `CHECK` de `opcion7`: `RolCodigo`, `ModuloPermiso`, `AccionAuditoria`, `AreaAtencion`, `TipoBloqueo`, `SexoPaciente`, `ParentescoTutor`, `CanalReserva`, `EstadoCita`, `TipoDiagnostico`, `SeveridadDiagnostico`, `EstadoPlanTratamiento`, `EstadoProcedimiento`, `EstadoCuentaCobro`, `MetodoPago` + `DomainEnumExtensions` (conversión exacta `UPPER_SNAKE_CASE`).
- [x] **Paso 20:** Definir excepciones semánticas de dominio (`DomainException`, `HorarioOcupadoException`, `ReglaNegocioException`, `TransicionCitaInvalidaException`, `AccesoClinicoDenegadoException`, `RecursoNoEncontradoException`, `ConflictoConcurrenciaException`) y `OperationResult` / `OperationResult<T>`.
- [x] **Paso 21:** Crear entidades de `seguridad`: `Rol`, `Permiso`, `RolPermiso`, `CuentaUsuario`, `UsuarioRol`, `BitacoraAuditoria`.
- [x] **Paso 22:** Crear entidades de `operacion` (Portal, Personal, Catálogos y Agenda): `ConfiguracionClinica`, `ContenidoPortal`, `Especialidad`, `Empleado`, `Profesional`, `ProfesionalEspecialidad`, `ServicioOdontologico`, `ProfesionalServicio`, `HorarioLaboral`, `BloqueoAgenda`.
- [x] **Paso 23:** Crear entidades de `operacion` (Pacientes, Tutores, Citas y Finanzas): `Paciente`, `Tutor`, `PacienteTutor`, `Cita`, `CitaEstadoHistorial`, `CuentaCobro`, `CuentaCobroDetalle`, `Pago`.
- [x] **Paso 24:** Crear entidades de `clinico` (8 tablas), ReadModels keyless para las 10 vistas y 2 funciones helper (`HorarioDisponibleRow`, `Reporte10OcupacionAgendaRow`) y validador puro `PiezaFdiValidator` (permanentes 11–48 y temporales 51–85) con tests unitarios en `UnitTests`. *(Compuerta: `ClinicaDental.sln` = **0 Warnings, 0 Errors**; `UnitTests` = **42/42 verdes** en rama `feat/fase-3-domain`).*

### Fase 4 — Capa `Infrastructure`: EF Core + Npgsql (`IDbContextFactory`), Repositorios y Tests de Integración BD (Pasos 25–32)
- [x] **Paso 25:** Implementar `AppDbContext` y registro `AddDbContextFactory<AppDbContext>` con `UseNpgsql` + `EnableRetryOnFailure` en `Infrastructure/DependencyInjection.cs` (con `UtcDateTimeOffsetConverter` global para `timestamptz`).
- [x] **Paso 26:** Escribir configuraciones Fluent API del esquema `seguridad` (`snake_case`, conversiones enum→string, `jsonb` en auditoría). *(Compuerta: lectura verificada de 4 roles, 16 permisos y 8 cuentas en PG19).*
- [x] **Paso 27:** Escribir configuraciones Fluent API del esquema `operacion` (catálogos, agenda, pacientes, tutores, citas: `IsConcurrencyToken()` en `version_concurrencia`, `HasTrigger`, `HasSentinel(string.Empty)` para códigos generados).
- [x] **Paso 28:** Escribir configuraciones Fluent API de finanzas (`cuentas_cobro`, `cuenta_cobro_detalles`, `pagos`) con `HasComputedColumnSql(..., stored: true)` en `total_neto`, `saldo_pendiente` y `subtotal_linea`. *(Compuerta: test transaccional en PG19 verificó recálculo real por triggers + `ReloadAsync()`).*
- [x] **Paso 29:** Escribir configuraciones Fluent API del esquema `clinico` (8 entidades) y las **10 vistas** (`HasNoKey().ToView(...)`) + 2 ReadModels de funciones (`ToView(null)`).
- [x] **Paso 30:** Implementar `PostgresExceptionTranslator` traduciendo `23P01` → `HorarioOcupadoException`, `23514` (`RN-02`..`RN-14` / transiciones) → `ReglaNegocioException` / `TransicionCitaInvalidaException`, `23001` (`RN-12`) → `ReglaNegocioException`, `23505` → conflicto único y `DbUpdateConcurrencyException` → `ConflictoConcurrenciaException`.
- [x] **Paso 31:** Implementar **Patrón Repository + Unit of Work** (`IUnitOfWork`, `IUnitOfWorkFactory`, `ICitaRepository`, `IPacienteRepository`, `IClinicoRepository`, `IPagoRepository`, `ISeguridadRepository`, `IReporteRepository`) vía `IDbContextFactory` + llamadas parametrizadas seguras a `fn_obtener_horarios_disponibles`, `fn_profesional_tiene_acceso` y `fn_reporte_10_ocupacion_agenda`.
- [x] **Paso 32:** Ejecutar suite completa de `IntegrationTests` de Infraestructura contra PostgreSQL 19 local (`triggers`, GiST `23P01`, `fn_profesional_tiene_acceso`, `RN-08`, `RN-10`, `RN-11`, `RN-12`, `RN-13`, 10 vistas + Reporte 10) + verificación NuGet `0 CVEs`. *(Compuerta: **52/52 UnitTests + 17/17 IntegrationTests verdes**, `0 Warnings / 0 Errors` en Release; CodeRabbit MCP autenticado para PR en `feat/fase-4-infrastructure`).*

### Fase 5 — Núcleo Transversal: `Argon2id`, Auth Cookie SSR, Rol Activo (`RN-08`), Auditoría (`RN-13`), i18n y Design System (Pasos 33–40)
- [x] **Paso 33:** Implementar `IPasswordHashingService` / `Argon2idPasswordHasher` (`Isopoh.Cryptography.Argon2`: `Argon2id`, `m=65536` KiB, `t=3`, `p=1`, salt 16 B, hash 32 B, formato PHC, verificación en tiempo constante y `NeedsRehash`). *(Compuerta: 5/5 unit tests hash/verify/rehash verdes).*
- [x] **Paso 34:** Implementar `DevSeedPasswordUpdater` (solo `Development` / herramienta explícita) que reemplaza los hashes placeholder (`$2a$11$DEMO.HASH...`) de las 8 cuentas semilla por hashes reales **Argon2id** (local verificado; sincronización Supabase Cloud planificada en Paso 67). *(Compuerta: 8/8 cuentas semilla en PG19 local inician con `$argon2id$v=19$`, idempotencia verificada).*
- [x] **Paso 35:** Implementar `IAuditService` / `AuditService` respetando `ck_auditoria_sin_fuga_clinica` (en `clinico`, `valores_anteriores = null` y `valores_nuevos = null`, normalización `jsonb` de `columnas_modificadas`, registrando `usuario_id`, `rol_activo`, IP, User-Agent y `correlacion_id`).
- [x] **Paso 36:** Implementar `IAuthService` / `AuthService` (Argon2id, bloqueo por 5 intentos fallidos, rehash transparente, carga de roles e `idioma_preferido`, validación de `SwitchActiveRole` contra BD, auditoría `LOGIN_OK`/`LOGIN_FAIL`/`LOGOUT`).
- [x] **Paso 37:** Implementar **Endpoints HTTP SSR** (`POST /auth/login`, `POST /auth/register`, `POST /auth/logout`, `POST /auth/switch-role`, `POST /culture/set`) con Antiforgery obligatorio, cookies `HttpOnly` + `SameSite=Lax`, `CascadingAuthenticationState` y políticas basadas en `active_role` (`RequirePacienteActivo`, `RequireSecretariaActiva`, `RequireOdontologoActivo`, `RequireAdminActivo`, `RequireCajaActiva`, `RequirePersonalInterno`). *(Compuerta: `WebApplicationFactory` verificó `HTTP 403` real para Dr. Oscar Cavero en `/clinico/agenda` con `active_role=ADMINISTRADOR`).*
- [x] **Paso 38:** Configurar **i18n (`es`, `en`, `pt`)**: `AddLocalization`, `RequestLocalizationMiddleware`, `CookieRequestCultureProvider`, `SharedResource.es.resx` / `.en.resx` / `.pt.resx` (paridad 100 % verificada) y `LanguageSelector.razor(.cs)` sincronizado con `cuentas_usuario.idioma_preferido`.
- [x] **Paso 39:** Implementar **Design System CSS Claro/Oscuro** (`tokens.css`, `app.css`, Bootstrap 5 limpio, script anti-FOUC `data-theme`, `theme.js`, `ThemeToggle.razor(.cs)`), registrar `AddApexCharts()` y copiar los 5 assets de Nano Banana a `wwwroot/images/`.
- [x] **Paso 40:** Construir `PublicLayout`, `InternalLayout`, `NavMenu` filtrado por `active_role`, `ActiveRoleSwitcher`, `ToastContainer`, `ConfirmModal`, `StatusBadge` y páginas `Auth/Login`, `Auth/Registro` y `Auth/AccesoDenegado` (100 % `.razor` + `.razor.cs`). *(Compuerta: 7/7 tests `bUnit` verifican aislamiento del menú en doble rol `RN-08` y componentes comunes; 76/76 Unit + 20/20 Integration verdes, 0 Warnings, 0 CVEs en rama `feat/fase-5-nucleo-transversal`).*

### Fase 6 — Capa `Application`: Patrones (`State`, `Strategy`) y Servicios de Negocio + Tests (Pasos 41–48)
- [x] **Paso 41:** Implementar **Patrón State** (`ICitaState`, los 7 estados concretos y `CitaStateMachine`) sincronizado con `operacion.fn_validar_transicion_cita` (incluyendo reprogramación `CONFIRMADA → PENDIENTE`). *(Compuerta: unit tests matriz 7×7 — 52/52 verdes).*
- [x] **Paso 42:** Implementar **Patrón Strategy**: `ISlotAvailabilityStrategy` (`EstandarSlotStrategy` + `OdontopediatriaSlotStrategy`) e `IDescuentoStrategy` (`SinDescuento`, `Porcentaje`, `MontoFijo`). *(Compuerta: unit tests casos límite — 8/8 verdes).*
- [x] **Paso 43:** Implementar `PortalPublicoService` y `PacienteService` (registro propio y de dependientes menores con vínculo `tutores` + `paciente_tutores` `RN-06`, blindaje BOLA/IDOR `RN-09`). *(Compuerta: Caso 1 + rechazo BOLA/IDOR verdes).*
- [x] **Paso 44:** Implementar `CitaService` (slots, creación web/presencial/telefónica `RN-01`..`RN-07`/`RN-15`, flujo de recepción, cancelación respetando `politica_cancelacion_horas`, reprogramación y auditoría). *(Compuerta: Casos 2–8 + test concurrente `Task.WhenAll` de 25 reservas sobre mismo slot → 1 éxito y 24 `HorarioOcupadoException`, Caso 15 verde en PG19).*
- [x] **Paso 45:** Implementar `ClinicoService` con doble barrera `RN-08` (`active_role == "ODONTOLOGO"` + `fn_profesional_tiene_acceso`), expedientes, consentimientos (tutor en menores), atenciones, diagnósticos CIE/FDI, planes, procedimientos y evoluciones. *(Compuerta: Casos 9 y 12 + cero fuga clínica `RN-13` verdes).*
- [x] **Paso 46:** Implementar `PagoService` (cuentas de cobro, ítems, descuentos, abonos parciales/totales BOB en 4 métodos, anulación controlada, comprobante interno y recálculo `RN-10`/`RN-11`). *(Compuerta: Caso 10 exacto Bs 530 − Bs 200 = Bs 330 verificado en Unit + PG19).*
- [x] **Paso 47:** Implementar `AdminService` (usuarios/roles sin permiso clínico a Admin, profesionales, servicios, horarios, bloqueos, portal, auditoría + `IAdminRepository`) y `ReporteService` (Dashboard + 10 reportes filtrados por `active_role`). *(Compuerta: Casos 11 y 13 verdes).*
- [x] **Paso 48 — Compuerta Backend:** Corrida completa de `UnitTests` (**157/157**) + `IntegrationTests` (**25/25** contra PG19) + Release build **0 Warnings / 0 Errors / 0 CVEs** en rama `feat/fase-6-application`. *(Nota: CLI local de CodeRabbit no instalado; listo para revisión vía PR en GitHub / CodeRabbit MCP).*

### Fase 7 — UI Blazor: Portal Público + Reserva Online + Portal del Paciente (Pasos 49–53)
- [x] **Paso 49:** Construir páginas públicas responsive: `Home`, `Portal/Servicios` (General/Infantil + búsqueda), `Portal/Profesionales` (retratos Nano Banana) y `Portal/Odontopediatria` (guía `RN-06` + `RN-05`), 100 % desde BD y `.resx` (`es`/`en`/`pt`).
- [x] **Paso 50:** Construir `Common/SlotPicker.razor(.cs)` y asistente `Portal/ReservarCita.razor(.cs)` en 4 pasos (exploración libre + Login/Registro integrado al confirmar conservando el slot en `returnUrl` + `"Para mí"` / `"Para mi hijo(a) menor"` + manejo `23P01`). *(Compuerta: `bUnit` Caso 5 + conflicto `23P01` + anon auth gate verdes).*
- [x] **Paso 51:** Construir `Paciente/MisCitas.razor(.cs)` (propias y dependientes, cancelar con `ConfirmModal` según política, reprogramar con `SlotPicker`).
- [x] **Paso 52:** Construir `Paciente/MisDependientes.razor(.cs)` y `Paciente/Perfil.razor(.cs)` (dependientes menores vinculados `RN-06` + `idioma_preferido` sincronizado).
- [x] **Paso 53 — Compuerta Fase 7:** Auditoría de **0 strings quemados**, **0 `@code`**, **0 EF Core en `Web`**, paridad 100 % `.resx` (`es`/`en`/`pt`), **166/166 `UnitTests`** (incl. 9 nuevos `bUnit` Fase 7) + **25/25 `IntegrationTests`** + Release build **0 Warnings / 0 Errors / 0 CVEs** en rama `feat/fase-7-portal-y-paciente`.

### Fase 8 — UI Blazor Interna: Secretaria + Odontólogo Clínico + Pagos BOB (Pasos 54–58)
- [x] **Paso 54:** Construir `Secretaria/AgendaConsolidada.razor(.cs)` y `RecepcionCitas.razor(.cs)` (agenda 3 odontólogos con colores `#2563EB`/`#0D9488`/`#EC4899`, confirmar web Caso 7, flujo `State` y reserva presencial/telefónica).
- [x] **Paso 55:** Construir `Secretaria/PacientesTutores.razor(.cs)` (alta/edición de adultos, menores y tutores; cero datos clínicos `RN-08`).
- [x] **Paso 56:** Construir `Odontologo/MiAgenda.razor(.cs)` y `ExpedienteClinico.razor(.cs)` (`Iniciar Atención`, antecedentes/alergias, consentimientos, línea de tiempo `vw_reporte_09`, bloqueo por URL directa Caso 12).
- [x] **Paso 57:** Construir `Odontologo/RegistrarAtencion.razor(.cs)` (evaluación, diagnósticos CIE + pieza FDI validada, plan, procedimientos, evoluciones, próxima cita y cierre `FINALIZADA`, Caso 9).
- [x] **Paso 58:** Construir `Secretaria/CobrosPagos.razor(.cs)` y `ComprobanteModal.razor(.cs)` (`SECRETARIA` y `ADMINISTRADOR`: cuentas, descuentos, abonos parciales BOB en 4 métodos Caso 10 y comprobante imprimible `@media print`). *(Compuerta: 0 `@code`, 0 EF Core en `Web`, paridad 100 % `.resx`, **172/172 `UnitTests`** + **25/25 `IntegrationTests`** + Release build **0 Warnings / 0 Errors / 0 CVEs** en rama `feat/fase-8-ui-interna-y-pagos`).*

### Fase 9 — UI Blazor: Administración + Dashboard y 10 Reportes `Blazor-ApexCharts` (Pasos 59–61)
- [x] **Paso 59:** Construir `Admin/UsuariosRoles`, `ProfesionalesServicios`, `HorariosBloqueos`, `ConfiguracionPortal` y `Auditoria` (sin fuga clínica `RN-13` y bloqueo RBAC `RN-08`).
- [x] **Paso 60:** Construir `Admin/Dashboard` (KPIs mensuales + 4 gráficas `Blazor-ApexCharts` Claro/Oscuro), `Admin/Reportes` (Reportes 1–8 y 10 con filtros, gráficas y CSV seguro en `/admin/reportes` y `/recepcion/reportes`) y `Odontologo/ReporteHistorialClinico` (Reporte 9 exclusivamente clínico en `/clinico/reporte-historial`). *(Compuerta: Caso 13 + `RN-08` verdes en `bUnit`).*
- [x] **Paso 61 — Compuerta Feature Freeze MVP:** Verificación de paridad 100 % de claves `.resx` (`default`/`es`/`en`/`pt` = 604/604), **0 `@code`**, **0 EF Core en `Web`**, `dotnet build --configuration Release` **0 Warnings / 0 Errors**, **0 CVEs** y **203/203 tests verdes** (`178 UnitTests` + `25 IntegrationTests` PG19) en rama `feat/fase-9-admin-dashboard-reportes`.

### Fase 10 — QA Integral, Playwright E2E, Carga `k6`, Accesibilidad y DevSecOps (Pasos 62–66)
- [x] **Paso 62:** Suite **Playwright .NET** del **Flujo Completo de Defensa (Sección 22)** en Chromium real (reserva web → confirmación secretaria → llegada → atención odontólogo `ODONTOLOGO` → pago parcial → cambio de Dr. Oscar Cavero a `ADMINISTRADOR` verificando reportes y rechazo `RN-08`), guardando 8 capturas en `docs/evidencias/e2e/` (`01_`..`08_`). *(Hallazgo real detectado y corregido: `@rendermode InteractiveServer` añadido a 15 páginas de Fase 8/9 + `ThemeToggle.razor`).*
- [x] **Paso 63:** Suite **Playwright .NET** de **Responsive móvil (Caso 14, `390×844`, 0px overflow)**, cambio de idioma `es → en → pt`, toggle Claro/Oscuro anti-FOUC, Caso 5 infantil y ataques BOLA/IDOR (Casos 11 y 12), guardando 7 capturas adicionales (`09_`..`15_`). *(5/5 verdes).*
- [x] **Paso 64:** Instalado **`Grafana k6 v2.4.0`** en local y ejecutado **exclusivamente contra PostgreSQL 19 local**: `tests/k6/concurrencia_rn15.js` (**50 VUs simultáneos sobre mismo slot → 1 éxito `201`, 49 rechazos `409` GiST `23P01`, 0 errores `500`**, Caso 15) y `tests/k6/disponibilidad_y_reportes.js` (**p95 = 12.97 ms < 300 ms**, **0.00 % errores** en 7,592 requests).
- [x] **Paso 65 — PUNTO DE CONTROL HUMANO:** Auditoría final: `dotnet list package --vulnerable --include-transitive` (**0 CVEs** en los 7 proyectos), auditoría estática (**0 `@code`**, **0 EF Core en `Web`**, **0 `MarkupString`**) y cierre de la matriz de los **15 Casos de Prueba Obligatorios** (`docs/evidencias/matriz-15-casos-prueba.md`). *(CodeRabbit listo en PR GitHub; TestMu AI túnel local opcional).*
- [x] **Paso 66:** Corrección de hallazgos del Paso 62/65 y regresión total en Release (**0 Warnings / 0 Errors / 0 CVEs**, **209/209 tests verdes**: `178 UnitTests + 25 IntegrationTests + 6 E2ETests`), etiquetando `v1.0-mvp-local` en rama `feat/fase-10-qa-e2e-k6-devsecops`.

### Fase 11 — Supabase Cloud, DRP, Entregables de Defensa y Fase Bonus (Pasos 67–71)
- [x] **Paso 67:** Sincronizar los **hashes Argon2id reales** en **Supabase Cloud (`ClinicaDentalTF`, `sgipcivxnrfdwoontdiy`)** (`8/8` cuentas semilla actualizadas a `$argon2id$v=19$m=65536,t=3,p=1`) y validar un ciclo real `pg_dump` local (`285.7 KB`) → `pg_restore --exit-on-error` limpio (DRP: `4` esquemas, `39` tablas, `10` vistas, `16` funciones, `0` errores).
- [x] **Paso 68:** Re-ejecutar **`supabase_mcp:get_advisors`** (`security = 0 lints`, `performance = solo 2 INFO`) sobre `ClinicaDentalTF` + smoke funcional de las 10 vistas, 3 funciones helper y 8 cuentas Argon2id en la nube + `dotnet publish -c Release` limpio de `ClinicaDental.Web`.
- [x] **Paso 69:** Preparar **Entregables de Sección 18** en `docs/entregables/`: MER y arquitectura (`01-arquitectura-y-mer.md`), Informe Técnico Final (`02-informe-tecnico-final.md`), Manual de Usuario por rol (`03-manual-usuario-por-roles.md`), Guion de Defensa (`04-guion-defensa-y-diapositivas.md`) y presentación editable de 10 diapositivas en **Canva MCP**.
- [x] **Paso 70:** Sincronización final de Obsidian (`Clinica-Dental` ↔ `docs/memoria/`), compilación Release (`0 Warnings / 0 Errors / 0 CVEs`), regresión verde (`178/178 UnitTests` + `25/25 IntegrationTests`), y `git push` final a `origin/Remoto` en `LeonardoShadow/ClinicaDental`.
- [ ] **Paso 71 — FASE BONUS DESACOPLADA (solo si sobra tiempo antes del 22/12):** Sobre `satelite` sin alterar el núcleo MVP: descarga de **Comprobante de Pago PDF** (`satelite.documentos_pdf` con SHA-256) y/o **Odontograma FDI Interactivo SVG** (`satelite.odontogramas` + `odontograma_piezas`), con regresión 100 % verde.

---

## 4. Comandos de Verificación Continua

```powershell
dotnet build ClinicaDental.sln --configuration Release
dotnet list ClinicaDental.sln package --vulnerable --include-transitive
dotnet test tests/ClinicaDental.UnitTests/ClinicaDental.UnitTests.csproj --verbosity normal
dotnet test tests/ClinicaDental.IntegrationTests/ClinicaDental.IntegrationTests.csproj --verbosity normal
dotnet test tests/ClinicaDental.E2ETests/ClinicaDental.E2ETests.csproj --verbosity normal
k6 run tests/k6/concurrencia_rn15.js
```

## 5. Criterios de Re-planificación (*Re-plan if*)
- El repositorio remoto `LeonardoShadow/ClinicaDental` contiene código previo que requiera acordar estrategia de fusión o reemplazo antes del Paso 13.
- Figma MCP rechaza `create_new_file` por `seat: View` y se debe activar la contingencia Subframe / HTML→PNG (Paso 07).
- Un paquete NuGet reporta incompatibilidad puntual con `.NET 10.0.402` o CVE sin parche.
- El calendario real alcanza el 21/12 antes de completar Fase 9 (se prioriza 100 % MVP + 15 casos + Supabase + entregables, posponiendo `k6` externo y Fase Bonus).

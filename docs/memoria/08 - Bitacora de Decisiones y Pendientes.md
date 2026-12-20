---
title: Bitácora de Decisiones y Pendientes
tags:
  - bitacora
  - roadmap
  - pendientes
aliases:
  - Estado del Proyecto
  - Próximos Pasos
---

# 📌 Bitácora de Decisiones y Hoja de Ruta

Regresar a [[00 - Inicio - Clinica Dental]].

## Logros Completados (17/12/2026)
- [x] Análisis integral de `Proyecto_Final_Programacion_IV_Clinica_Dental.docx` y acuerdo de arquitectura **Blazor Web App (.NET 10) por Componentes + Capas** ([[02 - Arquitectura Blazor y Decisiones]]).
- [x] Auditoría de los 3 scripts iniciales (`schema_clinica_dental(opcion6).sql`, `02_reportes_vistas_clinica_dental.sql`, `03_datos_semilla_clinica_dental.sql`) y de `PosiblesMejoras.sql`.
- [x] Creación y validación estática/referencial de `schema_clinica_dental(opcion7).sql` ([[03 - Base de Datos PostgreSQL y Supabase]]):
  - Unificación de esquema + Dashboard + 10 reportes en un solo script.
  - Añadidas `satelite.pasarela_transacciones` y `satelite.pasarela_webhooks`.
  - Añadida `idioma_preferido` (BCP-47) en `seguridad.cuentas_usuario` para multi-idioma entre dispositivos.
  - Integrado `PosiblesMejoras.sql` (excluir citas `PENDIENTE` de `fn_profesional_tiene_acceso` + reemplazo de `CURRENT_DATE` en `CHECK` por trigger `trg_pacientes_validar_fecha_nac`).
  - Blindaje completo para **Supabase Cloud** (`SET search_path = ''`, `security_invoker = true`, `btree_gist` dual, `REVOKE` sobre `PUBLIC`/`anon`/`authenticated`).
- [x] Creación de esta bóveda de conocimiento en Obsidian (`Clinica-Dental`), separada del código (**Opción B**).
- [x] Definición de **Argon2id** como estándar obligatorio de hashing de contraseñas y análisis/curación de `Guia_Pruebas_Software_y_Seguridad-v2.md` ([[09 - Seguridad Argon2id y DevSecOps]] y [[07 - Pruebas y Verificacion]]).
- [x] Creación de `AGENTS.md` en `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\Clinica-Dental-App\AGENTS.md` para que todas las futuras conversaciones lean y actualicen esta bóveda automáticamente.
- [x] **18/12/2026 — Fase 1 (Pasos 06–08):** Documentadas referencias UX (`docs/diseno/referencias-ux.md`), Sitemap por rol y Tokens Claro/Oscuro (`docs/diseno/sitemap-y-tokens.md`) y generados los **7 wireframes de baja fidelidad en español** (`docs/diseno/wireframes/01_*.png` … `07_*.png`) vía contingencia HTML→PNG (Figma `seat: View`, Mobbin MCP requiere plan pago).
- [x] **18/12/2026 — Fase 1 (Pasos 09–12):** Wireframes y los **8 mockups de alta fidelidad (Modo Claro + Móvil + Modo Oscuro WCAG AA)** + **5 assets visuales Nano Banana** aprobados por el usuario. Fase 1 100 % completada.
- [x] **18/12/2026 — Fase 2 (Pasos 13–18):** Creada solución `ClinicaDental.sln` con 7 proyectos `.NET 10.0.402` (`Domain`, `Application`, `Infrastructure`, `Web`, `UnitTests`, `IntegrationTests`, `E2ETests`), `Directory.Build.props`, `.editorconfig`, `.gitignore` estricto, paquetes NuGet en banda `10.0.*` con **0 CVEs / 0 Warnings / 0 Errors**, `user-secrets` inicializado y commit en rama dedicada `feat/fase-1-2-diseno-y-scaffolding`.
- [x] **18/12/2026 — Fase 3 (Pasos 19–24):** Implementada capa `ClinicaDental.Domain` pura en rama `feat/fase-3-domain`: 15 enums tipados + `DomainEnumExtensions`, 7 excepciones semánticas + `OperationResult`, 32 entidades (`seguridad`, `operacion`, `clinico`), 12 ReadModels keyless (10 vistas + 2 funciones helper) y `PiezaFdiValidator` (52 piezas FDI). Compilación completa de `ClinicaDental.sln` con **0 Warnings / 0 Errors** y **42/42** pruebas unitarias verdes en `ClinicaDental.UnitTests`.
- [x] **19/12/2026 — Fase 4 (Pasos 25–32):** Implementada capa `ClinicaDental.Infrastructure` en rama `feat/fase-4-infrastructure`: `AppDbContext` + `AddDbContextFactory<AppDbContext>` (`EnableRetryOnFailure`, `UtcDateTimeOffsetConverter` global para `timestamptz`), 44 configuraciones Fluent API (32 tablas + 10 vistas + 2 funciones helper, columnas `STORED`, triggers y `IsConcurrencyToken`), `PostgresExceptionTranslator`, Patrón **Repository + Unit of Work** (`IUnitOfWorkFactory`, `IUnitOfWork` y 6 repositorios) + `dotnet user-secrets` configurado en local. Compilación Release con **0 Warnings / 0 Errors / 0 CVEs**, **52/52 `UnitTests`** y **17/17 `IntegrationTests`** verdes contra PostgreSQL 19 local (`clinica_dental`).
- [x] **19/12/2026 — Fase 5 (Pasos 33–40):** Implementado el **Núcleo Transversal** en rama `feat/fase-5-nucleo-transversal`: `Argon2idPasswordHasher` (`m=65536`, `t=3`, `p=1`, PHC, tiempo constante con `FixedTimeEquals` y `NeedsRehash`), `DevSeedPasswordUpdater` (8/8 cuentas semilla migradas a `$argon2id$v=19$` en PostgreSQL 19 local con idempotencia verificada), `AuditService` (`RN-13` sin fuga clínica + normalización `jsonb` de `columnas_modificadas`), `AuthService` (bloqueo tras 5 intentos fallidos, rehash transparente, cambio de rol validado contra BD, sincronización de `idioma_preferido`), endpoints HTTP SSR (`/auth/login`, `/auth/register`, `/auth/logout`, `/auth/switch-role`, `/culture/set`) con Antiforgery obligatorio, cookies `HttpOnly` + `SameSite=Lax` y políticas basadas exclusivamente en `active_role` (verificado `HTTP 403` real para Dr. Oscar Cavero en `/clinico/agenda` con `active_role=ADMINISTRADOR`), i18n al 100 % (`es`/`en`/`pt`), Design System Claro/Oscuro (`tokens.css`, `app.css`, `theme.js`, anti-FOUC, `AddApexCharts()`, 5 assets Nano Banana en `wwwroot/images/`), Layouts (`PublicLayout`, `InternalLayout`), `NavMenu` aislado por `active_role`, `ActiveRoleSwitcher`, `LanguageSelector`, `ThemeToggle`, `StatusBadge`, `ToastContainer`, `ConfirmModal` y páginas Auth (`.razor` + `.razor.cs`, 0 bloques `@code`, 0 EF Core en `Web`). Compilación Release con **0 Warnings / 0 Errors / 0 CVEs**, **76/76 `UnitTests`** (incluyendo `bUnit` e i18n) y **20/20 `IntegrationTests`** verdes.
- [x] **19/12/2026 — Fase 6 (Pasos 41–48):** Implementada la **Capa `Application`** en rama `feat/fase-6-application`: **Patrón State** (`ICitaState`, 7 estados concretos, `CitaStateMachine` 1:1 con `fn_validar_transicion_cita` incluyendo reprogramación `CONFIRMADA -> PENDIENTE`, matriz 7×7 verificada), **Patrón Strategy** (`ISlotAvailabilityStrategy` Estándar/Odontopediatría `RN-04`/`RN-05` + `IDescuentoStrategy` Ninguno/Porcentaje/MontoFijo), `ActorContexto` y los 7 servicios de negocio (`PortalPublicoService`, `PacienteService` `RN-06`/`RN-09`, `CitaService` `RN-01`..`RN-07`/`RN-15`, `ClinicoService` doble barrera `RN-08` + `PiezaFdiValidator` + cero fuga clínica `RN-13`, `PagoService` `RN-10`/`RN-11`/`RN-12` con comprobante interno BOB, `AdminService` + `IAdminRepository`, `ReporteService` Dashboard + Reportes 1–10 filtrados por `active_role`). Compilación Release **0 Warnings / 0 Errors / 0 CVEs**, **157/157 `UnitTests`** y **25/25 `IntegrationTests`** verdes contra PostgreSQL 19 local (incluyendo **Caso 15** con 25 reservas concurrentes `Task.WhenAll` → 1 éxito y 24 `HorarioOcupadoException`, y **Caso 10** exacto Bs 530 − Bs 200 = Bs 330).
- [x] **19/12/2026 — Fase 7 (Pasos 49–53):** Implementada la **UI Blazor de Portal Público, Reserva Online y Portal del Paciente** en rama `feat/fase-7-portal-y-paciente`: páginas públicas `Home`, `Portal/Servicios` (filtro General/Infantil + búsqueda), `Portal/Profesionales` (retratos Nano Banana + matrícula + servicios habilitados) y `Portal/Odontopediatria` (guía `RN-06` + especialistas pediátricos `RN-05`); componente reutilizable `Common/SlotPicker` + asistente `Portal/ReservarCita` en 4 pasos (exploración libre + Login/Registro integrado con `returnUrl` conservando el slot + flujo `"Para mí"` / `"Para mi hijo(a) menor"` + manejo `23P01` `RN-15`); Portal del Paciente `Paciente/MisCitas` (propias y dependientes, cancelación con `ConfirmModal` y reprogramación con `SlotPicker`), `Paciente/MisDependientes` (alta y listado de menores vinculados `RN-06`) y `Paciente/Perfil` (edición + `idioma_preferido` sincronizado). Auditoría estricta: **0 bloques `@code`**, **0 referencias EF Core en `Web`**, **0 strings UI quemados** y paridad 100 % en `.resx` (`es`/`en`/`pt`). Compilación Release **0 Warnings / 0 Errors / 0 CVEs**, **166/166 `UnitTests`** (incluyendo 9 nuevos tests `bUnit` Fase 7: Caso 5, conflicto `23P01`, login integrado y Portal Paciente) y **25/25 `IntegrationTests`** verdes. **Siguiente: Fase 8 — UI Blazor Interna: Secretaria + Odontólogo Clínico + Pagos BOB (Pasos 54–58).**

## Logros Completados (18/12/2026)
- [x] Cierre completo de decisiones técnicas vía `/grill-me` y creación de [[10 - Plan Maestro 71 Pasos]] (**12 Fases y 71 Pasos** con compuertas de calidad) y [[02 - Arquitectura Blazor y Decisiones]]:
  - **GitHub Oficial:** `https://github.com/LeonardoShadow/ClinicaDental` (ramas existentes: `master` y `Antigravity-2.0`).
  - **SDK:** `.NET 10.0.402` fijado con `global.json` (coexistiendo con `.NET 11.0.101`).
  - **UI:** Design System CSS propio (Claro/Oscuro vía `data-theme`) + Bootstrap 5 + `Blazor-ApexCharts` (cero Node.js).
  - **Diseño:** Mobbin → Figma (o contingencia Subframe/HTML→PNG si `seat: View` bloquea creación) + Nano Banana para recursos visuales del portal.
  - **Seguridad y Doble Rol:** Argon2id + selector explícito de Rol Activo (`active_role` vía endpoint SSR `/auth/switch-role`) auditado en `bitacora_auditoria.rol_activo`.
  - **Reserva e i18n:** Asistente público de exploración libre con Login/Registro integrado al confirmar + **3 idiomas completos (`es`, `en`, `pt`)** vía `.resx`.
  - **Alcance MVP:** 9 módulos obligatorios + 10 reportes + 15 casos de prueba + `k6` local primero; `satelite` en Fase Bonus desacoplada.
- [x] **Fase 0 completada al 100 % en PostgreSQL 19 local (`clinica_dental`):**
  - Corregido nombre `"clinica_dental "` → `clinica_dental`, verificada idempotencia de `03_datos_semilla_clinica_dental.sql` y aprobada batería de humo (10 vistas, `fn_reporte_10`, `RN-08`, `RN-12`, GiST `23P01`).
- [x] **Despliegue y verificación completa en Supabase Cloud (`ClinicaDentalTF` — `sgipcivxnrfdwoontdiy`, `us-east-2`):**
  - Aplicado `schema_clinica_dental(opcion7).sql` en 3 migraciones + `03_datos_semilla_clinica_dental.sql`, verificando paridad total con local y `get_advisors(security)` con **0 alertas**.
- [x] **Skill y regla de protección de rama principal (`protect-main-branch`):**
  - Creada en el repositorio (`.agents/skills/protect-main-branch/SKILL.md`), de forma global (`~/.gemini/config/skills/protect-main-branch/SKILL.md`) y reforzada en `AGENTS.md`: **prohibido** hacer commits directos, `git push` o merges automáticos a `master`/`main`.
  - Enviada mediante rama `chore/protect-main-branch` y **Pull Request #1** (`https://github.com/LeonardoShadow/ClinicaDental/pull/1`) para revisión manual.
- [x] **Skill y regla de prohibición de subagentes sin permiso (`no-unapproved-subagents`):**
  - Creada en el repositorio (`.agents/skills/no-unapproved-subagents/SKILL.md`), de forma global (`~/.gemini/config/skills/no-unapproved-subagents/SKILL.md`) y reforzada en `AGENTS.md`: **prohibido** invocar subagentes (`invoke_subagent`, `define_subagent`, `swarm`, `run_workflow`) sin autorización explícita del usuario.
- [x] **Diccionario completo de BD (`11 - Diccionario de Datos BD (opcion7).md`) + copia SQL en repo (`docs/sql/`):**
  - Generado directamente desde el catálogo real de PostgreSQL 19 (`39` tablas, columnas, tipos, defaults, generadas, `PK`/`FK`/`CHECK`/`EXCLUDE`, índices, triggers, `10` vistas y `16` funciones) y sincronizado en `docs/memoria/` + `docs/sql/` para chats nuevos y Cloud Remote Agents.

## Próximos Pasos Ordenados

> [!todo] Siguiente Fase Inmediata
> 1. **Fase 8 (UI Blazor Interna: Secretaria + Odontólogo Clínico + Pagos BOB — Pasos 54–58):** `AgendaConsolidada`, `RecepcionCitas`, `PacientesTutores`, `MiAgenda`, `ExpedienteClinico`, `RegistrarAtencion`, `CobrosPagos` y `ComprobanteModal`.
> 2. **Fases 9–11 (Admin + ApexCharts, Playwright E2E, `k6` local `RN-15`, CodeRabbit/TestMu AI, Supabase Cloud + Advisors final, Entregables y Fase Bonus).**

## Registro de Decisiones Clave (No Reabrir Sin Motivo)
1. **No usar `opcion6` ni `02_reportes_vistas_clinica_dental.sql` ni `PosiblesMejoras.sql` por separado:** todo está en `opcion7`.
2. **El Administrador nunca ve historias clínicas por defecto (`RN-08`)** — ver [[04 - Roles y Seguridad RBAC]].
3. **Los módulos de `satelite` son opcionales:** no bloquearán el MVP si no tienen UI aún — ver [[06 - Modulos Obligatorios y Opcionales]].
4. **Trabajo remoto entre laptop y universidad:** vía Antigravity Remote Control conectado a la laptop con `.NET 10`.
5. **Organización de carpetas (Opción B):** bóveda de Obsidian (`Clinica-Dental`) separada de la carpeta del proyecto `.NET 10` (`Clinica-Dental-App`) para mantener limpia la Vista Gráfica.
6. **Hashing de contraseñas:** **Argon2id** obligatorio en formato PHC (`$argon2id$...`), compatible con `password_hash VARCHAR(500)`.

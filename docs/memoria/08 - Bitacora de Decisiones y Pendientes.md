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

## Próximos Pasos Ordenados

> [!todo] Siguiente Fase Inmediata (Trabajo Remoto / Universidad)
> 1. **Fase 1 (UX/UI — Pasos 06–12):** consultar Mobbin → Sitemap + Tokens Claro/Oscuro → **7 Wireframes para aprobación** → assets en Nano Banana → **8 Mockups PNG** para diseño e informe.
> 2. **Fase 2 (Scaffolding `.NET 10` — Pasos 13–18):** inicializar Git en `Clinica-Dental-App`, `global.json` (`10.0.402`), solución por capas (`Domain`, `Application`, `Infrastructure`, `Web`, `UnitTests`, `IntegrationTests`, `E2ETests`) y `dotnet user-secrets` (apuntando a local o Supabase Session Pooler según entorno).
> 3. **Fases 3–6 (Dominio, EF Core + Npgsql, Argon2id/Auth/i18n/Design System y Servicios de Negocio + xUnit):** verificar cada regla `RN-01` a `RN-15` y concurrencia antes de maquetar vistas.
> 4. **Fases 7–11 (UI Blazor, Playwright E2E, `k6` local `RN-15`, CodeRabbit/TestMu AI, Supabase Advisors final, Entregables y Fase Bonus).**

## Registro de Decisiones Clave (No Reabrir Sin Motivo)
1. **No usar `opcion6` ni `02_reportes_vistas_clinica_dental.sql` ni `PosiblesMejoras.sql` por separado:** todo está en `opcion7`.
2. **El Administrador nunca ve historias clínicas por defecto (`RN-08`)** — ver [[04 - Roles y Seguridad RBAC]].
3. **Los módulos de `satelite` son opcionales:** no bloquearán el MVP si no tienen UI aún — ver [[06 - Modulos Obligatorios y Opcionales]].
4. **Trabajo remoto entre laptop y universidad:** vía Antigravity Remote Control conectado a la laptop con `.NET 10`.
5. **Organización de carpetas (Opción B):** bóveda de Obsidian (`Clinica-Dental`) separada de la carpeta del proyecto `.NET 10` (`Clinica-Dental-App`) para mantener limpia la Vista Gráfica.
6. **Hashing de contraseñas:** **Argon2id** obligatorio en formato PHC (`$argon2id$...`), compatible con `password_hash VARCHAR(500)`.

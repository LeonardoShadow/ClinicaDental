---
title: Arquitectura Blazor y Decisiones Técnicas
tags:
  - arquitectura
  - blazor
  - i18n
  - patrones
  - remoto
aliases:
  - Arquitectura por Componentes
  - Decisiones de Diseño
---

# 🏗️ Arquitectura Blazor y Decisiones Técnicas

Regresar a [[00 - Inicio - Clinica Dental]].

## 1. Acuerdo de Arquitectura: Blazor Web App por Componentes + Capas
Aunque [[01 - Consigna y Alcance]] menciona ASP.NET Core MVC, el usuario acordó con la docente usar **Blazor Web App (.NET 10)** con la condición de mantener **todo estrictamente separado y explicable**.

> [!tip] Equivalencia directa con MVC para la defensa
> - `Componente.razor` (solo HTML/Razor) = **Vista**
> - `Componente.razor.cs` (clase `partial` con estado de UI y eventos) = **Controlador de vista / Presenter**
> - `Services + Domain + Infrastructure` = **Modelo y lógica de negocio**

### Reglas Estrictas de Separación en Código
1. **Cero lógica de negocio o consultas EF Core dentro de `.razor` o `.razor.cs`.**
2. **Contenedores vs. Presentacionales:**
   - *Páginas Contenedoras (`@page`, `@attribute [Authorize]`):* coordinan servicios de aplicación.
   - *Componentes Presentacionales:* solo reciben `[Parameter]` y emiten `EventCallback`.
3. **Acceso a datos seguro en Blazor Server/Interactive:** usar **`IDbContextFactory<AppDbContext>`** en los servicios para evitar errores de concurrencia de EF Core sobre circuitos SignalR; mantener **Login/Logout en SSR (HTTP endpoints)** para gestionar cookies de autenticación limpiamente y hashing de contraseñas con **Argon2id** ([[09 - Seguridad Argon2id y DevSecOps]]).

## 1.1 Organización de Carpetas (Opción B: Bóveda y Código Separados)
- **Bóveda de Obsidian:** `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\Clinica-Dental` (solo documentación `.md` y diagramas).
- **Repositorio de código .NET 10:** `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\Clinica-Dental-App` (solución Visual Studio/GitHub + `AGENTS.md`), evitando que `bin/`, `obj/` o dependencias contaminen la Vista Gráfica de Obsidian.

### Patrones de Diseño Planificados (Mínimo 2 exigidos)
1. **Repository / Unit of Work** (abstracción de persistencia para facilitar pruebas unitarias y de integración).
2. **State Pattern** (gestión explícita de transiciones válidas de `EstadoCita`: `PENDIENTE → CONFIRMADA → EN_ESPERA → EN_ATENCION → FINALIZADA`, `CANCELADA`, `NO_ASISTIO`, sincronizado con [[05 - Reglas de Negocio RN-01 a RN-15]]).
3. **Strategy Pattern** (reglas de cálculo de disponibilidad de slots o cálculo de descuentos/pagos).

## 2. Wireframes y Mockups
- **No es necesario dibujar todas las pantallas desde cero ni cada CRUD/modal.**
- Basta con:
  1. Un **sitemap de navegación por rol** ([[04 - Roles y Seguridad RBAC]]).
  2. Wireframes de flujos críticos (5–7 vistas).
  3. **6 a 8 mockups principales** (incluyendo Portal Público en **escritorio y móvil** para evidenciar diseño responsive, Reserva online, Panel Paciente, Agenda Secretaria, Atención Odontólogo, Pagos y Dashboard Admin).

## 3. Soporte Multi-Idioma (i18n) sin Extensiones del Navegador
El usuario solicitó selector desplegable de idioma (Español, Inglés, Portugués, etc.):
- **Textos de interfaz (menús, botones, etiquetas, validaciones, encabezados):** 100 % en código con localización nativa .NET (`IStringLocalizer<T>`, archivos `.resx` por cultura `es`, `en`, `pt` + `RequestLocalizationMiddleware` + `CookieRequestCultureProvider`).
- **Persistencia entre dispositivos:** se añadió la columna `idioma_preferido` (formato BCP-47, default `'es'`) en `seguridad.cuentas_usuario` dentro de [[03 - Base de Datos PostgreSQL y Supabase]].
- **Datos clínicos:** historias, diagnósticos y evoluciones **no se traducen** por integridad médico-legal. Si luego se quiere traducir catálogo público, se puede añadir una tabla opcional en `satelite`.

## 4. Flujo de Trabajo Remoto desde la Universidad
La PC de la universidad solo tiene `.NET 9`, mientras que la laptop principal tiene `.NET 10`, PostgreSQL 19 y todos los plugins:
- **Solución elegida: Antigravity Remote Control**
  - En la laptop: *Settings → Application → Enable Remote Control* (y desactivar suspensión de Windows con energía conectada).
  - Desde la universidad o móvil: ingresar a `antigravity.google.com` con la misma cuenta Google y seleccionar la instancia de la laptop en el *Instance Switcher*.
- **Alternativa en la nube:** subir el repo a GitHub y conectar BD a Supabase para usar *Remote Agents*.

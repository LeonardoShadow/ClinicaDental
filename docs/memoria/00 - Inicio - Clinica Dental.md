---
title: Inicio - Clínica Dental
tags:
  - moc
  - clinica-dental
  - proyecto-final
  - blazor
  - postgresql
aliases:
  - Hub Central
  - Índice del Proyecto
fecha_creacion: 2026-12-17
estado: MVP 100 % completado (Fases 0–11, Pasos 1–70) — Listo para defensa
---

# 🦷 Sistema Web de Gestión de Clínica Dental

> [!important] Guía de Contexto para Agentes IA
> Esta bóveda contiene la **fuente de verdad del proyecto**. Antes de generar código, migraciones o documentación, lee esta nota índice y las notas enlazadas para mantener 100 % de coherencia con lo aprobado por el docente y el usuario.

## Resumen Ejecutivo
- **Proyecto:** Sistema integral de gestión de clínica dental (Portal público + Módulo interno administrativo y clínico).
- **Asignatura / Entrega:** Programación IV — Entrega y defensa hasta el **22 de diciembre de 2026**.
- **Objetivo adicional:** Proyecto estrella para portafolio en GitHub y producto comercializable con calidad de producción (soporte a pruebas unitarias, integración, carga y multi-idioma).

## Stack Tecnológico Acordado
- **Frontend / UI:** Blazor Web App (.NET 10) con **Arquitectura por Componentes + Capas** (acordado con el docente en lugar de MVC tradicional).
- **Acceso a datos:** Entity Framework Core + `Npgsql` (usando `IDbContextFactory` en componentes interactivos).
- **Base de datos:** PostgreSQL 19 local (`clinica_dental`) + **Supabase Cloud** (`ClinicaDentalTF`, id `sgipcivxnrfdwoontdiy`, `us-east-2`, compatible con Supavisor Session/Transaction Pooler).
- **Código y carpeta raíz del proyecto (Opción B — carpetas separadas):** `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\Clinica-Dental-App` (solución `.NET 10` con `AGENTS.md` de sincronización, **completamente separada** de esta bóveda de Obsidian `Clinica-Dental`).
- **Repositorio GitHub oficial:** https://github.com/LeonardoShadow/ClinicaDental (ramas existentes: `master`, `Antigravity-2.0`).
- **Scripts SQL en carpeta padre:** `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\`.

## Mapa de Conocimiento (MOC)
- [[01 - Consigna y Alcance]] — Requerimientos oficiales, profesionales, catálogo de servicios, entregables y rúbrica.
- [[02 - Arquitectura Blazor y Decisiones]] — Capas, equivalencia MVC, patrones de diseño, wireframes/mockups, multi-idioma (i18n) y trabajo remoto.
- [[03 - Base de Datos PostgreSQL y Supabase]] — Esquema definitivo `opcion7` (4 esquemas, 39 tablas, 16 funciones, 10 vistas, 70 FKs indexadas).
- [[04 - Roles y Seguridad RBAC]] — Matriz 3.1, anti-privilegio clínico para Admin, acceso por profesional, auditoría inmutable y blindaje Supabase.
- [[05 - Reglas de Negocio RN-01 a RN-15]] — Trazabilidad completa de cada regla entre PostgreSQL y la capa de aplicación .NET.
- [[06 - Modulos Obligatorios y Opcionales]] — Módulos 1–12 del MVP y módulos satélite desacoplados (`satelite`).
- [[07 - Pruebas y Verificacion]] — 15 casos de prueba obligatorios, clasificación curada de pruebas QA y validadores SQL ejecutados.
- [[08 - Bitacora de Decisiones y Pendientes]] — Lo completado hasta hoy y hoja de ruta ordenada de ejecución.
- [[09 - Seguridad Argon2id y DevSecOps]] — Hashing **Argon2id**, protección OWASP en Blazor y matriz de herramientas DevSecOps/QA.
- [[10 - Plan Maestro 71 Pasos]] — Checklist detallado paso a paso (12 fases, 71 pasos atómicos con compuertas de calidad).
- [[11 - Diccionario de Datos BD (opcion7)]] — Referencia exacta columna por columna de las 39 tablas, constraints, índices, triggers, 10 vistas y 16 funciones.

## Diagrama de Arquitectura General

```mermaid
flowchart TB
    subgraph Presentacion["Capa de Presentación (Blazor Web App .NET 10)"]
        Razor["Componentes .razor (Solo UI)"]
        CodeBehind["Clases .razor.cs (Estado y eventos de vista)"]
        I18N["IStringLocalizer + .resx + Cookie Culture (i18n)"]
    end

    subgraph Aplicacion["Capa de Aplicación"]
        Services["Servicios de Negocio (CitaService, PagoService, ClinicoService...)"]
        DTOs["DTOs y Validaciones"]
        Patterns["Patrones: State, Strategy, Repository"]
    end

    subgraph Dominio["Capa de Dominio"]
        Entities["Entidades, Enums e Interfaces"]
    end

    subgraph Infraestructura["Capa de Infraestructura (EF Core + Npgsql)"]
        DbFactory["IDbContextFactory / AppDbContext"]
        Seg["Esquema: seguridad"]
        Ope["Esquema: operacion"]
        Cli["Esquema: clinico"]
        Sat["Esquema: satelite (Opcional desacoplado)"]
    end

    Razor --> CodeBehind
    Razor --> I18N
    CodeBehind --> Services
    Services --> DTOs
    Services --> Patterns
    Services --> Entities
    Services --> DbFactory
    DbFactory --> Seg
    DbFactory --> Ope
    DbFactory --> Cli
    DbFactory --> Sat
```

> [!success] Estado Actual (20/12/2026 — Fase 11 completada: Pasos 67–70)
> Sistema **100 % completo y listo para defensa**: MVP obligatorio (`RN-01` a `RN-15`, 9 módulos, 10 reportes, 3 idiomas `es`/`en`/`pt`, Modo Claro/Oscuro, Argon2id PHC en local y **Supabase Cloud `ClinicaDentalTF`** con **0 alertas Security Advisor**), ciclo DRP `pg_dump`/`pg_restore` verificado, **213/213 tests verdes** (`178 Unit/bUnit` + `25 Integration PG19` + `10 Playwright E2E`), **Grafana k6** (`50 VUs → 1 éxito / 49 conflictos 409`, `p95 = 12.97 ms`), **0 CVEs**, **Entregables de Sección 18** generados en `docs/entregables/` y cambios subidos a la rama `Remoto`. *(Solo queda disponible el Paso 71 opcional Bonus `satelite` si se desea antes del 22/12).*

# Sitemap por Rol y Tokens de Diseño Claro/Oscuro (Paso 07)

> **Herramienta de Wireframes/Mockups:** Figma `whoami` reportó licencia `seat: View` (tier `starter`), por lo que se activa la **contingencia planificada HTML → PNG** con renderizado fiel en navegador headless, garantizando textos 100 % en español, consistencia exacta con los tokens CSS de Blazor y exportación directa a `docs/diseno/wireframes/` y `docs/diseno/mockups/`.

---

## 1. Sitemap Completo por Rol (`active_role`)

```mermaid
flowchart LR
    PUB["Portal Público (Sin Login)<br/>/ · /servicios · /profesionales · /odontopediatria · /reservar"]
    AUTH["Autenticación SSR<br/>/auth/login · /auth/registro · /auth/acceso-denegado"]

    PAC["Rol Activo: PACIENTE<br/>/paciente/citas · /paciente/dependientes · /paciente/perfil"]
    SEC["Rol Activo: SECRETARIA<br/>/recepcion/agenda · /recepcion/pacientes · /recepcion/cobros · /recepcion/reportes"]
    ODO["Rol Activo: ODONTÓLOGO<br/>/clinico/agenda · /clinico/pacientes · /clinico/expediente/{id} · /clinico/consulta/{citaId} · /clinico/reporte-historial"]
    ADM["Rol Activo: ADMINISTRADOR (Sin acceso clínico RN-08)<br/>/admin/dashboard · /admin/reportes · /admin/usuarios · /admin/profesionales · /admin/servicios · /admin/horarios · /admin/bloqueos · /admin/portal · /admin/auditoria · /admin/cobros"]

    SWITCH["Selector Explícito de Rol Activo<br/>POST /auth/switch-role (Dr. Oscar Cavero: ODONTÓLOGO ⇄ ADMINISTRADOR)"]

    PUB --> AUTH
    AUTH --> PAC
    AUTH --> SEC
    AUTH --> ODO
    AUTH --> ADM
    ODO <--> SWITCH
    ADM <--> SWITCH
```

### Matriz de Navegación Visible por `active_role`
| Sección / Ruta | Público | `PACIENTE` | `SECRETARIA` | `ODONTÓLOGO` | `ADMINISTRADOR` |
|---|:---:|:---:|:---:|:---:|:---:|
| Portal Público (`/`, `/servicios`, `/profesionales`, `/odontopediatria`) | Sí | Sí | Sí | Sí | Sí |
| Asistente de Reserva (`/reservar`) | Explora + Login al confirmar | Sí (Propia/Menor) | Sí (Presencial/Tel.) | — | — |
| Mis Citas y Dependientes (`/paciente/*`) | — | Sí | — | — | — |
| Agenda Consolidada 3 Doctores (`/recepcion/agenda`) | — | — | Sí | Solo propia | Solo consulta/config |
| Gestión Pacientes y Tutores (`/recepcion/pacientes`) | — | Propio/Menores | Sí | Autorizados | Solo administrativo |
| Historia Clínica y Consulta (`/clinico/*`) | — | — | — | **Sí (Autorizada `RN-08`)** | **Bloqueado (`403`)** |
| Cobros y Pagos Parciales BOB (`/cobros/*`) | — | — | Sí | — | Sí |
| Dashboard y Reportes 1–8, 10 (`/admin/dashboard`, `/admin/reportes`) | — | — | Limitado | Limitado | Sí |
| Reporte 9 — Historial Clínico (`/clinico/reporte-historial`) | — | — | — | **Sí** | **Bloqueado (`403`)** |
| Configuración, Horarios, Bloqueos, Usuarios y Auditoría (`/admin/*`) | — | — | — | — | Sí |

---

## 2. Tokens de Diseño — Identidad "Clínico Moderno & Sereno"

### Paleta Semántica (Modo Claro `[data-theme="light"]` y Modo Oscuro `[data-theme="dark"]`)
| Token CSS | Modo Claro | Modo Oscuro | Uso |
|---|---|---|---|
| `--color-primary` | `#0F766E` | `#14B8A6` | Marca principal (Teal clínico), CTAs primarios, enlaces activos |
| `--color-primary-hover` | `#115E59` | `#2DD4BF` | Hover de acciones primarias |
| `--color-secondary` | `#2563EB` | `#60A5FA` | Azul confianza, acciones secundarias, Dr. Oscar Cavero |
| `--color-pediatric` | `#D97706` | `#FBBF24` | Acento cálido Odontopediatría (badges infantiles, sección niños) |
| `--color-pediatric-soft` | `#FEF3C7` | `#451A03` | Fondo suave tarjetas de odontología infantil |
| `--bg-canvas` | `#F8FAFC` | `#0B1120` | Fondo general de aplicación |
| `--bg-surface` | `#FFFFFF` | `#111827` | Tarjetas, modales, paneles y tablas |
| `--bg-surface-alt` | `#F1F5F9` | `#1E293B` | Encabezados de tabla, inputs secundarios, sidebar |
| `--text-primary` | `#0F172A` | `#F8FAFC` | Títulos y texto principal (contraste WCAG AAA) |
| `--text-secondary` | `#475569` | `#94A3B8` | Subtítulos, metadatos, etiquetas |
| `--border-subtle` | `#E2E8F0` | `#334155` | Bordes de tarjetas, divisores e inputs |
| `--status-success` | `#15803D` | `#4ADE80` | `CONFIRMADA`, `FINALIZADA`, `PAGADA` |
| `--status-warning` | `#B45309` | `#FBBF24` | `PENDIENTE`, `EN_ESPERA`, `PARCIAL` |
| `--status-info` | `#1D4ED8` | `#60A5FA` | `EN_ATENCION` |
| `--status-danger` | `#B91C1C` | `#F87171` | `CANCELADA`, `NO_ASISTIO`, alertas de alergias |

### Colores de Agenda por Profesional
- **Dr. Oscar Cavero** (Odontología General / Director): `#2563EB`
- **Dra. Noemí Flores** (Ortodoncia y Estética): `#0D9488`
- **Dra. Gabriela Rojas** (Odontopediatría): `#EC4899`

### Tipografía, Espaciado y Radios
- **Fuente UI:** `'Inter', 'Segoe UI', system-ui, -apple-system, sans-serif`
- **Números tabulares:** `font-variant-numeric: tabular-nums` para precios en `Bs`, horas de slots y KPIs.
- **Radios:** `--radius-sm: 6px`, `--radius-md: 10px`, `--radius-lg: 16px`, `--radius-pill: 9999px`.
- **Controles globales en barra superior:** Selector de **Idioma (`ES` / `EN` / `PT`)**, toggle **Modo Claro / Oscuro** y, en usuarios con doble rol, **Selector de Rol Activo (`ODONTÓLOGO` ⇄ `ADMINISTRADOR`)**.

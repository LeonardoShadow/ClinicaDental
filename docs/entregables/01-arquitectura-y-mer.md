# Arquitectura del Sistema y Modelo Entidad-Relación (MER) — Clínica Dental

**Asignatura:** Programación IV — Proyecto Final  
**Stack:** Blazor Web App (.NET 10.0.402) + Entity Framework Core 10 + Npgsql + PostgreSQL 19 (local) / Supabase Cloud PostgreSQL 17.12 (`ClinicaDentalTF`)  
**Fecha:** 20 de diciembre de 2026

---

## 1. Arquitectura de Software: Componentes + Capas Limpias

El sistema adopta **Blazor Web App (.NET 10)** bajo una arquitectura estricta de **Componentes + Capas**, con equivalencia directa respecto a ASP.NET Core MVC:

| Concepto MVC | Equivalente en `ClinicaDental` | Responsabilidad |
|---|---|---|
| **Vista** | `Componente.razor` | Exclusivamente marcado HTML/Razor e i18n (`IStringLocalizer`). **0 bloques `@code`** y **0 lógica de negocio**. |
| **Controlador de Vista / Presenter** | `Componente.razor.cs` (`partial class`) | Estado de presentación, validación de formularios y delegación a servicios de aplicación. **0 referencias a EF Core**. |
| **Modelo y Lógica de Negocio** | `ClinicaDental.Domain` + `ClinicaDental.Application` | Entidades puras, enums 1:1 con PostgreSQL, patrones `State` y `Strategy`, y servicios de casos de uso. |
| **Acceso a Datos** | `ClinicaDental.Infrastructure` | `IDbContextFactory<AppDbContext>`, configuraciones Fluent API, traductor de errores PostgreSQL y Patrón `Repository / Unit of Work`. |

### Diagrama de Capas y Dependencias

```mermaid
flowchart TB
    subgraph Web["ClinicaDental.Web (Presentación Blazor .NET 10)"]
        SSR["Endpoints HTTP SSR\n/auth/login, /auth/register, /auth/logout\n/auth/switch-role, /culture/set\n/health, /api/*"]
        Razor["Componentes .razor\n(Solo UI + IStringLocalizer es/en/pt)"]
        CodeBehind["Code-Behind .razor.cs\n(Estado de vista + Eventos)"]
        Design["Design System CSS Claro/Oscuro\nBootstrap 5 + Blazor-ApexCharts"]
    end

    subgraph App["ClinicaDental.Application (Lógica de Negocio)"]
        Services["Servicios: Auth, PortalPublico, Paciente,\nCita, Clinico, Pago, Admin, Reporte, Audit"]
        Patterns["Patrones de Diseño:\n• State (CitaStateMachine 7 estados)\n• Strategy (Disponibilidad + Descuentos)"]
        DTOs["DTOs + ActorContexto"]
    end

    subgraph Dom["ClinicaDental.Domain (Núcleo Puro — 0 dependencias)"]
        Entities["32 Entidades + 12 ReadModels Keyless"]
        Enums["15 Enums 1:1 con CHECK de BD"]
        Rules["Excepciones Semánticas + PiezaFdiValidator (52 piezas)"]
    end

    subgraph Infra["ClinicaDental.Infrastructure (Persistencia y Seguridad)"]
        UoW["Patrón Repository / Unit of Work\n(IUnitOfWorkFactory + 7 Repositorios)"]
        DbFactory["IDbContextFactory<AppDbContext>\nEF Core 10 + Npgsql + EnableRetryOnFailure"]
        Translator["PostgresExceptionTranslator\n(23P01, 23514, 23001, 23505)"]
        Argon["Argon2idPasswordHasher\n(PHC m=65536, t=3, p=1)"]
    end

    subgraph DB["PostgreSQL 19 Local / Supabase Cloud PG 17.12 (opcion7)"]
        Seg["seguridad (6 tablas)"]
        Ope["operacion (18 tablas + 9 vistas + 14 fn)"]
        Cli["clinico (8 tablas + 1 vista + 2 fn)"]
        Sat["satelite (7 tablas — 100 % desacoplado)"]
    end

    Razor --> CodeBehind
    CodeBehind --> Services
    SSR --> Services
    Services --> Patterns
    Services --> DTOs
    Services --> Entities
    Services --> UoW
    Services --> Argon
    UoW --> DbFactory
    UoW --> Translator
    DbFactory --> Seg
    DbFactory --> Ope
    DbFactory --> Cli
    DbFactory -.-> Sat
```

---

## 2. Patrones de Diseño Implementados

1. **Repository & Unit of Work (`ClinicaDental.Infrastructure`):**
   - `IUnitOfWorkFactory` crea instancias cortas de `AppDbContext` mediante `IDbContextFactory<AppDbContext>`, evitando errores de concurrencia en circuitos Blazor Interactive Server (SignalR).
   - Agrupa 7 repositorios especializados (`ISeguridadRepository`, `IPacienteRepository`, `ICitaRepository`, `IClinicoRepository`, `IPagoRepository`, `IAdminRepository`, `IReporteRepository`) y transacciones atómicas explícitas.
2. **State Pattern (`ClinicaDental.Application/Patterns/CitaStates/`):**
   - `ICitaState`, 7 estados concretos (`Pendiente`, `Confirmada`, `EnEspera`, `EnAtencion`, `Finalizada`, `Cancelada`, `NoAsistio`) y `CitaStateMachine`.
   - Sincronizado 1:1 con la función PostgreSQL `operacion.fn_validar_transicion_cita`, incluyendo la reprogramación controlada `CONFIRMADA → PENDIENTE`.
3. **Strategy Pattern (`ClinicaDental.Application/Patterns/Strategies/`):**
   - **Disponibilidad de Horarios (`ISlotAvailabilityStrategy`):** `EstandarSlotStrategy` (`RN-04`) vs. `OdontopediatriaSlotStrategy` (`RN-05`, restringida a odontopediatras habilitados).
   - **Cálculo de Descuentos (`IDescuentoStrategy`):** `SinDescuentoStrategy`, `PorcentajeDescuentoStrategy` y `MontoFijoDescuentoStrategy`, garantizando montos no negativos (`RN-10`).

---

## 3. Modelo Entidad-Relación (MER — Esquema Definitivo `opcion7`)

El esquema `schema_clinica_dental(opcion7).sql` organiza **39 tablas**, **10 vistas**, **16 funciones**, **70 FKs indexadas** y **triggers de integridad** en 4 esquemas con responsabilidades aisladas:

```mermaid
erDiagram
    CUENTAS_USUARIO ||--o{ USUARIO_ROLES : "asigna"
    ROLES ||--o{ USUARIO_ROLES : "pertenece"
    ROLES ||--o{ ROL_PERMISOS : "posee"
    PERMISOS ||--o{ ROL_PERMISOS : "otorga"
    CUENTAS_USUARIO ||--o{ BITACORA_AUDITORIA : "registra_RN13"

    CUENTAS_USUARIO ||--o| EMPLEADOS : "vincula_personal"
    CUENTAS_USUARIO ||--o| PACIENTES : "cuenta_portal"
    EMPLEADOS ||--o| PROFESIONALES : "es_odontologo"
    PROFESIONALES ||--o{ PROFESIONAL_ESPECIALIDADES : "tiene"
    ESPECIALIDADES ||--o{ PROFESIONAL_ESPECIALIDADES : "clasifica"
    PROFESIONALES ||--o{ PROFESIONAL_SERVICIOS : "habilitado_RN04"
    SERVICIOS_ODONTOLOGICOS ||--o{ PROFESIONAL_SERVICIOS : "ofrece"
    PROFESIONALES ||--o{ HORARIOS_LABORALES : "define_RN02"
    PROFESIONALES ||--o{ BLOQUEOS_AGENDA : "bloquea_RN02"

    PACIENTES ||--o{ PACIENTE_TUTORES : "menor_RN06"
    TUTORES ||--o{ PACIENTE_TUTORES : "representa"

    PROFESIONALES ||--o{ CITAS : "atiende_RN01_RN15"
    SERVICIOS_ODONTOLOGICOS ||--o{ CITAS : "duracion_RN03"
    PACIENTES ||--o{ CITAS : "reserva"
    TUTORES ||--o{ CITAS : "autoriza_menor"
    CITAS ||--o{ CITA_ESTADO_HISTORIAL : "trazabilidad_State"

    CITAS ||--o| CUENTAS_COBRO : "genera_cobro"
    CUENTAS_COBRO ||--o{ CUENTA_COBRO_DETALLES : "detalla"
    CUENTAS_COBRO ||--o{ PAGOS : "abona_BOB_RN10_RN11"

    PACIENTES ||--|| EXPEDIENTES_CLINICOS : "historia_RN08_RN12"
    EXPEDIENTES_CLINICOS ||--o{ ACCESOS_CLINICOS_AUTORIZADOS : "autoriza"
    EXPEDIENTES_CLINICOS ||--o{ CONSENTIMIENTOS_INFORMADOS : "firma_RN06"
    EXPEDIENTES_CLINICOS ||--o{ ATENCIONES_CLINICAS : "registra"
    CITAS ||--o| ATENCIONES_CLINICAS : "origina"
    ATENCIONES_CLINICAS ||--o{ DIAGNOSTICOS : "CIE_FDI"
    EXPEDIENTES_CLINICOS ||--o{ PLANES_TRATAMIENTO : "planifica"
    PLANES_TRATAMIENTO ||--o{ PROCEDIMIENTOS_CLINICOS : "ejecuta"
    ATENCIONES_CLINICAS ||--o{ EVOLUCIONES_CLINICAS : "evoluciona"

    EXPEDIENTES_CLINICOS ||--o{ SATELITE_ODONTOGRAMAS : "desacoplado"
    CUENTAS_COBRO ||--o{ SATELITE_PASARELA : "desacoplado"
```

### Resumen de Objetos por Esquema

| Esquema | Tablas | Vistas | Funciones | Propósito Principal |
|---|---:|---:|---:|---|
| `seguridad` | 6 | 0 | 2 | RBAC, bloqueo `RN-08` para `ADMINISTRADOR`, `idioma_preferido` (BCP-47), auditoría inmutable sin fuga clínica (`RN-13`). |
| `operacion` | 18 | 9 | 12 | Portal, profesionales, catálogo BOB, agenda GiST (`RN-01`/`RN-15`), pacientes/tutores (`RN-06`), finanzas `STORED` (`RN-10`/`RN-11`), Dashboard y Reportes 1–8 + 10. |
| `clinico` | 8 | 1 | 2 | Expedientes confidenciales, `fn_profesional_tiene_acceso`, consentimientos, atenciones, diagnósticos CIE/FDI, planes, evoluciones y Reporte 9 (solo `ODONTOLOGO`). |
| `satelite` | 7 | 0 | 0 | Módulos opcionales 100 % desacoplados (odontograma, cola de notificaciones, PDFs, pasarela online). |
| **Total** | **39** | **10** | **16** | **Paridad 100 % verificada entre PostgreSQL 19 local y Supabase Cloud PG 17.12.** |

---

## 4. Despliegue en Nube (Supabase Cloud) y Plan de Recuperación ante Desastres (DRP)

- **Entorno Cloud activo:** Supabase (`ClinicaDentalTF`, `id: sgipcivxnrfdwoontdiy`, región `us-east-2`, PostgreSQL `17.12`).
- **Seguridad Cloud verificada:**
  - `REVOKE ALL` sobre `PUBLIC`, `anon` y `authenticated` (acceso exclusivo desde el backend .NET vía Supavisor / conexión segura).
  - Todas las vistas declaran `WITH (security_invoker = true)` y todas las funciones declaran `SET search_path = ''`.
  - **`supabase_mcp:get_advisors(security)`:** **0 alertas**.
  - **8/8 cuentas semilla** sincronizadas con hashes reales **Argon2id** (`$argon2id$v=19$m=65536,t=3,p=1$...`).
- **Configuración segura de despliegue (sin secretos en Git):**
  ```powershell
  # En producción / nube, inyectar mediante variable de entorno (nunca en appsettings.json):
  $env:ConnectionStrings__DefaultConnection = "Host=<pooler-host>;Port=5432;Database=postgres;Username=<user>;Password=<secret>;SSL Mode=Require"
  ```
- **Procedimiento DRP verificado (`pg_dump` → `pg_restore`):**
  1. Respaldo lógico binario: `pg_dump --format=custom --no-owner --no-privileges -d clinica_dental -f backup.dump`.
  2. Restauración limpia: `pg_restore --no-owner --no-privileges --exit-on-error -d clinica_dental_restored backup.dump`.
  3. Verificado el 20/12/2026: **285.7 KB** respaldados y restaurados con **0 errores** (`4` esquemas, `39` tablas, `10` vistas, `16` funciones y cuentas Argon2id intactas).

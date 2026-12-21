# 🦷 Clínica Dental — Sistema Web Integral (.NET 10 / Blazor + PostgreSQL)

Sistema web de gestión clínica, administrativa y portal público para clínica dental (Odontología General, Ortodoncia y Odontopediatría), desarrollado con **Blazor Web App (.NET 10)** bajo **Arquitectura por Componentes + Capas** y respaldado por **PostgreSQL / Supabase Cloud**.

---

## Arquitectura de la Solución

```text
Clinica-Dental-App/
├── ClinicaDental.sln
├── global.json                        # SDK fijado en .NET 10.0.402
├── Directory.Build.props              # Nullable, .NET Analyzers (latest-recommended)
├── src/
│   ├── ClinicaDental.Domain/          # Entidades, enums, excepciones de dominio, validadores puros
│   ├── ClinicaDental.Application/     # Servicios de negocio, DTOs, patrones State y Strategy
│   ├── ClinicaDental.Infrastructure/  # EF Core + Npgsql (IDbContextFactory), Repositorios, Argon2id
│   └── ClinicaDental.Web/             # Blazor Web App (Interactive Server), SSR Auth, i18n (.resx), CSS Claro/Oscuro
├── tests/
│   ├── ClinicaDental.UnitTests/       # xUnit + NSubstitute + bUnit
│   ├── ClinicaDental.IntegrationTests/# xUnit + WebApplicationFactory + PostgreSQL 19 local
│   └── ClinicaDental.E2ETests/        # xUnit + Microsoft.Playwright
└── docs/
    ├── diseno/                        # Referencias UX, Sitemap/Tokens, 7 Wireframes, 5 Assets, 8 Mockups
    └── memoria/                       # Espejo sincronizado de documentación técnica del proyecto
```

### Principios de Diseño y Seguridad
- **Separación estricta Blazor:** cada componente separa marcado (`.razor`) de code-behind (`.razor.cs`), sin lógica de negocio ni consultas EF Core en la capa de presentación.
- **Privacidad Clínica (`RN-08`):** el rol `ADMINISTRADOR` no tiene acceso automático a historias clínicas ni al Reporte 9; usuarios con doble rol operan con selector explícito de rol activo (`active_role` vía endpoint SSR `/auth/switch-role`).
- **Criptografía:** contraseñas con **Argon2id** en formato PHC (`$argon2id$v=19$...`).
- **Concurrencia (`RN-15`):** control de solapamientos de agenda respaldado por índice de exclusión GiST en PostgreSQL (`23P01`) + token de concurrencia.
- **Multi-idioma (i18n):** Español (`es`), Inglés (`en`) y Portugués (`pt`) mediante `IStringLocalizer` + `.resx` + `idioma_preferido` en BD.
- **Cero secretos en el repositorio:** las cadenas de conexión se configuran con `dotnet user-secrets` en local o variables de entorno en despliegue.

---

## Puesta en Marcha Local

### Requisitos
- **.NET 10 SDK** (`10.0.402` o superior en banda `10.0.x`)
- **PostgreSQL 19** local con base de datos `clinica_dental` (`schema_clinica_dental(opcion7).sql` + `03_datos_semilla_clinica_dental.sql`)

### Configurar `user-secrets` (sin subir credenciales a Git)
```powershell
dotnet user-secrets --project src/ClinicaDental.Web set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=clinica_dental;Username=postgres;Password=TU_PASSWORD"
dotnet user-secrets --project tests/ClinicaDental.IntegrationTests set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=clinica_dental;Username=postgres;Password=TU_PASSWORD"
```

### Compilar y ejecutar pruebas
```powershell
dotnet build ClinicaDental.sln
dotnet test ClinicaDental.sln
dotnet run --project src/ClinicaDental.Web
```

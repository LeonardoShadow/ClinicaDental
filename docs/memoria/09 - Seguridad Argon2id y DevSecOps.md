---
title: Seguridad Argon2id y DevSecOps
tags:
  - seguridad
  - argon2id
  - devsecops
  - owasp
  - pruebas
aliases:
  - Hashing Argon2id
  - DevSecOps
---

# 🛡️ Seguridad Argon2id y Matriz DevSecOps

Regresar a [[00 - Inicio - Clinica Dental]]. Complementa a [[04 - Roles y Seguridad RBAC]], [[03 - Base de Datos PostgreSQL y Supabase]] y [[07 - Pruebas y Verificacion]].

## 1. Estándar de Contraseñas: Argon2id (Requisito Explícito)

> [!important] Decisión Arquitectónica de Criptografía
> Todas las contraseñas del sistema (registro de pacientes, personal, actualización de usuarios semilla y cambio de clave) usarán **Argon2id** en formato estándar PHC (`$argon2id$v=19$m=...,t=...,p=...$salt$hash`).

### Compatibilidad con la Base de Datos (`opcion7`)
- La columna `seguridad.cuentas_usuario.password_hash` ya es `VARCHAR(500) NOT NULL`, lo que soporta holgadamente un hash PHC de Argon2id (~95–120 caracteres) **sin modificar nada en el esquema**.
- La fecha del cambio se registra en `updated_at` y la auditoría (`LOGIN_OK`, `LOGIN_FAIL`) nunca registra contraseñas ni hashes.

### Parámetros Recomendados y Librería en .NET 10
- **Librería recomendada:** `Isopoh.Cryptography.Argon2` o `Konscious.Security.Cryptography.Argon2` (encapsulada detrás de una interfaz `IPasswordHashingService` en `Application`/`Infrastructure` siguiendo [[02 - Arquitectura Blazor y Decisiones]]).
- **Parámetros base (OWASP Password Storage Cheat Sheet):**
  - **Tipo:** `Argon2id` (resistente tanto a ataques GPU/ASIC como a ataques de canal lateral).
  - **Memoria (`m`):** `65536` KiB (64 MiB) — *en pruebas de carga k6 sobre login se valida que no sature la RAM del servidor; si es necesario escalar concurrencia en servidor pequeño, ajustar conforme a OWASP (`19 MiB` con `t=2` o `46 MiB` con `t=1`)*.
  - **Iteraciones (`t`):** `3` (con 64 MiB) o según perfil de hardware medido.
  - **Paralelismo (`p`):** `1` hilo por verificación.
  - **Salt:** `16` bytes aleatorios criptográficos (`RandomNumberGenerator.GetBytes(16)`).
  - **Hash:** `32` bytes.
- **Buenas prácticas obligatorias:**
  1. Verificación en **tiempo constante** (`CryptographicOperations.FixedTimeEquals`).
  2. **Rehash transparente:** si en el futuro se suben los parámetros (`m`/`t`), al hacer login exitoso se re-hashea automáticamente con la nueva configuración.
  3. **Bloqueo por fuerza bruta:** usar `intentos_fallidos` y `bloqueado_hasta` ya existentes en `seguridad.cuentas_usuario`.

## 2. Seguridad Web Específica para Blazor Web App (.NET 10)
- **BOLA / IDOR (`RN-08` y `RN-09`):** nunca confiar en el `pacienteId`, `citaId` o `expedienteId` enviado desde la UI o ruta; validar siempre en el servicio de aplicación contra el `usuario_id` y rol del `ClaimsPrincipal`, más `clinico.fn_profesional_tiene_acceso`.
- **Antiforgery / CSRF:** obligatorio en formularios y endpoints HTTP SSR de Login/Logout (`UseAntiforgery()`).
- **Inyección SQL:** 100 % consultas parametrizadas vía EF Core + `Npgsql` (prohibido concatenar SQL crudo).
- **XSS:** Razor codifica por defecto; prohibido usar `@((MarkupString)...)` con entradas de usuario.
- **Secretos:** nunca subir `appsettings.Development.json`, cadenas de conexión de Supabase ni claves al repositorio Git (usar `dotnet user-secrets` en local y variables de entorno en la nube).

## 3. Matriz de Herramientas DevSecOps y Calidad (Curada de `Guia_Pruebas_Software_y_Seguridad-v2.md`)

| Herramienta | Categoría | Cómo aplica en este proyecto |
|---|---|---|
| **xUnit + Moq/NSubstitute + bUnit** | Unitarias y Componentes | Reglas de negocio, `State` de citas, `Argon2id` y renderizado/eventos de componentes `.razor`. |
| **xUnit + PostgreSQL 19 local** | Integración y Datos | Validar triggers reales, `EXCLUDE USING gist`, `fn_obtener_horarios_disponibles` y `fn_profesional_tiene_acceso`. |
| **Playwright (.NET)** | E2E y Responsive | Flujo completo de defensa (Sección 22) en escritorio y móvil (Caso 14). |
| **Grafana k6** | Carga y Concurrencia (`RN-15`) | **Solo contra PostgreSQL local** (nunca ráfagas destructivas contra Supabase Free Tier). |
| **SonarQube + CodeRabbit** | SAST (Análisis estático) | Detectar code smells, bugs de concurrencia, secretos quemados o huecos de seguridad antes de cada commit/PR. |
| **`dotnet list package --vulnerable` + Dependabot** | SCA (Dependencias) | Vigilar CVEs en paquetes NuGet (incluyendo librería Argon2, Npgsql y EF Core). |
| **Postman** | API / Contratos HTTP | **Solo** sobre endpoints HTTP/REST expuestos (`/api/auth/*`, `/api/horarios`, `/api/webhooks/pasarela`, `/health`) y pruebas BOLA/IDOR; *no aplica al tráfico SignalR de Blazor Interactive Server*. |
| **OWASP ZAP** | DAST (Post-MVP / Local) | Escaneo pasivo/activo contra `https://localhost` antes de publicar en Internet. |
| **Polly / `EnableRetryOnFailure`** | Resiliencia básica | Reintentos transitorios ante microcortes hacia Supabase Cloud. |
| **`pg_dump` / `pg_restore`** | Backup y DRP | Prueba real de respaldo en local y restauración limpia en Supabase (ya validada la compatibilidad de `ck_pacientes_fecha_nac`). |
| **Sentry (`Sentry.AspNetCore`)** | Observabilidad (Post-MVP) | Captura de excepciones y trazas en producción cuando el sistema esté desplegado. |

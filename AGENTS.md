# Reglas y Memoria Compartida — Clínica Dental (.NET 10 / Blazor + PostgreSQL)

Este archivo se carga automáticamente en todas las conversaciones dentro de `Clinica-Dental-App` para garantizar continuidad total del proyecto entre distintos chats.

---

## 1. Protocolo Obligatorio de Memoria Compartida (Obsidian)

1. **Al iniciar cualquier conversación o tarea:**
   - Resuelve la carpeta de memoria en este orden (soporte total para laptop principal con Obsidian, PC remota con carpeta hermana y **Cloud Remote Agents** en la nube con la laptop apagada):
     1. Carpeta hermana relativa: `../Clinica-Dental/`
     2. Espejo dentro del repositorio: `docs/memoria/`
     3. Ruta fija local: `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\Clinica-Dental\`
   - Lee obligatoriamente:
     - `00 - Inicio - Clinica Dental.md`
     - `08 - Bitacora de Decisiones y Pendientes.md`
     - `10 - Plan Maestro 71 Pasos.md`
   - Lee además las notas temáticas relacionadas con tu tarea:
     - Arquitectura / UI / i18n: `02 - Arquitectura Blazor y Decisiones.md`
     - Base de datos / EF Core / Repositorios: `03 - Base de Datos PostgreSQL y Supabase.md` y **`11 - Diccionario de Datos BD (opcion7).md`** *(estructura 100 % exacta columna por columna + SQL fuente en `docs/sql/`)*
     - Autenticación / Roles / Permisos: `04 - Roles y Seguridad RBAC.md` y `09 - Seguridad Argon2id y DevSecOps.md`
     - Reglas de negocio / Módulos: `05 - Reglas de Negocio RN-01 a RN-15.md` y `06 - Modulos Obligatorios y Opcionales.md`
     - QA / Tests / Carga: `07 - Pruebas y Verificacion.md` y `09 - Seguridad Argon2id y DevSecOps.md`
2. **Al finalizar cualquier avance, decisión técnica o bloque de código verificado:**
   - Actualiza `08 - Bitacora de Decisiones y Pendientes.md`, `10 - Plan Maestro 71 Pasos.md` (marcando `[x]` los pasos completados) y la nota temática correspondiente.
   - **Si estás trabajando como Cloud Remote Agent (o `../Clinica-Dental/` no existe):** actualiza directamente los `.md` en `docs/memoria/` y haz `commit` junto con tu código para que se sincronicen al hacer `git pull` en la laptop principal.
   - **Si estás en la laptop principal (`../Clinica-Dental/` existe):** mantén sincronizada también la copia en `docs/memoria/` cuando hagas `commit`/`push`.

---

## 2. Rutas Oficiales del Proyecto (Opción B — Carpetas Separadas)

- **Código fuente (.NET 10 + GitHub):** `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\Clinica-Dental-App` (o la carpeta raíz clonada de `https://github.com/LeonardoShadow/ClinicaDental`)
- **Bóveda de Obsidian / Memoria (solo `.md`):** carpeta hermana `../Clinica-Dental` (laptop principal) y espejo sincronizado en `docs/memoria/` dentro del repo (para **Cloud Remote Agents**) *(no crear binarios ni código aquí)*
- **Base de Datos en la Nube (activa):** Supabase Cloud proyecto **`ClinicaDentalTF`** (`id: sgipcivxnrfdwoontdiy`, región `us-east-2`, PostgreSQL `17.12`) con `schema_clinica_dental(opcion7).sql` + semilla cargados. *(Jamás guardar contraseñas en el repo; usar `dotnet user-secrets` en local o variables de entorno en la nube).*
- **Scripts SQL definitivos (también copiados en `docs/sql/` dentro del repo para Cloud Remote Agents):**
  - `docs/sql/schema_clinica_dental(opcion7).sql` (local padre: `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\schema_clinica_dental(opcion7).sql`)
  - `docs/sql/03_datos_semilla_clinica_dental.sql` (local padre: `D:\UNIVERSIDAD\MATERIAS\Programacion_4\ProyectoFinal\03_datos_semilla_clinica_dental.sql`)
  - *(No usar `opcion6`, `02_reportes_vistas_clinica_dental.sql` ni `PosiblesMejoras.sql`; ya están integrados en `opcion7`.)*

---

## 3. Decisiones Arquitectónicas y Restricciones Inmutables

1. **Stack y Separación de Capas:**
   - **Blazor Web App (.NET 10)** con **Arquitectura por Componentes + Capas** (`Domain`, `Application`, `Infrastructure`, `Web` + `Tests`), acordada con la docente en sustitución de MVC tradicional.
   - Toda vista Blazor debe separar marcado (`Componente.razor`) de su code-behind (`Componente.razor.cs`). **Prohibido** poner lógica de negocio o consultas EF Core dentro de `.razor` o `.razor.cs`.
   - Usar **`IDbContextFactory<AppDbContext>`** en los servicios para evitar errores de concurrencia sobre circuitos SignalR; mantener **Login/Logout en endpoints HTTP SSR** para cookies.
   - Aplicar y justificar al menos 2 patrones de diseño (planificados: **Repository/Unit of Work**, **State** para `EstadoCita`, **Strategy** para disponibilidad/pagos).
2. **Seguridad y Criptografía:**
   - Hashing obligatorio con **Argon2id** en formato PHC (`$argon2id$v=19$...`), compatible con `seguridad.cuentas_usuario.password_hash VARCHAR(500)`.
   - Al implementar el Login, reemplazar los hashes placeholder de `03_datos_semilla_clinica_dental.sql` por hashes reales de Argon2id.
   - Cumplir estrictamente **`RN-08`**: el rol `ADMINISTRADOR` **jamás** tiene acceso automático a historias clínicas; validar siempre BOLA/IDOR (`RN-08`, `RN-09`) en el servidor y usar `clinico.fn_profesional_tiene_acceso`.
3. **Reglas de Negocio y Módulos:**
   - Respetar `RN-01` a `RN-15`, especialmente `RN-12` (cero borrado físico en `clinico`, `citas`, `cuentas_cobro`, `pagos`) y `RN-15` (manejar excepción de exclusión GiST `23P01` en reservas concurrentes).
   - El esquema `satelite` (odontograma, cola correo/WhatsApp, PDFs, pasarela online) está **100 % desacoplado**: no debe bloquear el MVP si aún no se implementa UI para esos módulos.
4. **Multi-idioma (i18n):**
   - Toda la UI debe usar `IStringLocalizer` + archivos `.resx` (`es`, `en`, `pt`, etc.) + cookie de cultura, sincronizado entre dispositivos mediante `seguridad.cuentas_usuario.idioma_preferido` (BCP-47).
5. **Pruebas y Supabase:**
   - Ejecutar **Grafana k6** (carga/concurrencia) **únicamente contra PostgreSQL 19 local (`clinica_dental`)**, nunca contra el Free Tier de Supabase Cloud.
   - Nunca subir secretos, cadenas de conexión ni credenciales al repositorio Git (usar `dotnet user-secrets` en local).
6. **Control de Versiones y Rama Principal Protegida (INMUTABLE):**
   - Está **estrictamente prohibido** hacer commits directos, `git push` (normal o `--force`) o merges automáticos sobre la rama principal (`master`, `main` o `origin/HEAD`).
   - Antes de cualquier operación Git/GitHub de escritura (`commit`, `push`, `merge`, `rebase`, `gh pr`), se debe leer y cumplir obligatoriamente la skill `.agents/skills/protect-main-branch/SKILL.md`: trabajar siempre en una rama dedicada (`feat/*`, `fix/*`, `docs/*`, `chore/*` o `Antigravity-2.0`), subir solo a esa rama y abrir un **Pull Request** para que el usuario revise y fusione manualmente.
7. **Prohibición de Subagentes sin Permiso (INMUTABLE):**
   - Está **estrictamente prohibido** invocar, definir o lanzar subagentes (`invoke_subagent`, `define_subagent`, `swarm`, `run_workflow`) sin autorización explícita previa del usuario (`.agents/skills/no-unapproved-subagents/SKILL.md`). Si se necesita delegar a un subagente, preguntar primero y esperar confirmación.

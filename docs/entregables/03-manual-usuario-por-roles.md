# Manual de Usuario por Roles — Clínica Dental

**Versión:** 1.0 (MVP Completo)  
**Idiomas disponibles en la interfaz:** Español (`es`), English (`en`), Português (`pt`)  
**Temas visuales:** Modo Claro y Modo Oscuro (persistente entre sesiones)

---

## 1. Controles Globales de la Interfaz

En la barra superior (portal público e interno) todo usuario dispone de:
- **Selector de Idioma (`🌐 Español / English / Português`):** cambia inmediatamente los textos de la interfaz y, si el usuario está autenticado, guarda la preferencia en `seguridad.cuentas_usuario.idioma_preferido`.
- **Selector de Tema (`Claro / Oscuro`):** alterna entre paleta clara y modo oscuro WCAG AA sin parpadeo al recargar.
- **Selector de Rol Activo (`ActiveRoleSwitcher`):** visible únicamente para usuarios con múltiples roles (ej. Dr. Oscar Cavero: `ODONTOLOGO` ↔ `ADMINISTRADOR`). Cambiar de rol recarga el menú y las políticas de seguridad en el servidor.

---

## 2. Cuentas de Prueba de Desarrollo (Datos Semilla)

> **Nota:** En entorno de desarrollo local y Supabase Cloud demo, las 8 cuentas semilla utilizan la contraseña de desarrollo configurada (`Security:DevSeedPassword`, almacenada exclusivamente como hash **Argon2id**).

| Rol(es) | Correo Electrónico | Nombre |
|---|---|---|
| `ODONTOLOGO` + `ADMINISTRADOR` | `oscar.cavero@clinicadental.bo` | Dr. Oscar Cavero |
| `ODONTOLOGO` | `noemi.flores@clinicadental.bo` | Dra. Noemí Flores |
| `ODONTOLOGO` (Odontopediatría) | `gabriela.rojas@clinicadental.bo` | Dra. Gabriela Rojas |
| `SECRETARIA` | `secretaria@clinicadental.bo` | Lic. Carla Méndez (Secretaría) |
| `PACIENTE` | `maria.lopez@ejemplo.bo` | María López |
| `PACIENTE` | `jorge.perez@ejemplo.bo` | Jorge Pérez |
| `PACIENTE` | `ana.vargas@ejemplo.bo` | Ana Vargas |
| `PACIENTE` | `carlos.rojas@ejemplo.bo` | Carlos Rojas |

---

## 3. Guía por Rol

### 3.1 Visitante (Portal Público sin Inicio de Sesión)
1. **Inicio (`/`):** información institucional, horarios, ubicación, servicios destacados y acceso rápido a reserva.
2. **Servicios (`/servicios`):** catálogo completo con buscador, filtro por área (**General** / **Infantil**), duración y precio en `BOB`.
3. **Profesionales (`/profesionales`):** ficha de cada odontólogo, matrícula, especialidad y servicios habilitados.
4. **Odontopediatría (`/odontopediatria`):** guía para padres/tutores (`RN-06`) y acceso directo a la especialista pediátrica (`Dra. Gabriela Rojas`).
5. **Reservar Cita (`/reservar` — Exploración libre):**
   - **Paso 1:** Seleccionar servicio (si es infantil, solo se muestran odontopediatras habilitados `RN-05`).
   - **Paso 2:** Seleccionar profesional habilitado (`RN-04`).
   - **Paso 3:** Elegir fecha y horario real disponible (`SlotPicker`).
   - **Paso 4:** Confirmar reserva. Si aún no inició sesión, puede iniciar sesión o registrarse conservando el horario elegido; además puede elegir **"Para mí"** o **"Para mi hijo(a) menor"** (`RN-06`).

### 3.2 Paciente / Tutor (`active_role = PACIENTE`)
- **Mis Citas (`/paciente/mis-citas`):** consulta de citas propias y de dependientes menores (`RN-09`), reprogramación con `SlotPicker` y cancelación con confirmación respetando la política de cancelación (`RN-07`).
- **Mis Dependientes (`/paciente/dependientes`):** registro y consulta de hijos/menores a cargo vinculados como tutor autorizado (`RN-06`).
- **Mi Perfil (`/paciente/perfil`):** actualización de datos de contacto e idioma preferido.
- **Restricción de seguridad:** cualquier intento de ingresar a `/admin/*`, `/recepcion/*` o `/clinico/*` es bloqueado con `HTTP 403 Acceso Denegado` (Caso 11).

### 3.3 Secretaria (`active_role = SECRETARIA`)
- **Agenda Consolidada (`/recepcion/agenda`):** vista unificada de los 3 odontólogos con código de color por profesional (`#2563EB`, `#0D9488`, `#EC4899`), filtros por fecha/profesional/estado, confirmación de citas web (`PENDIENTE → CONFIRMADA`), registro de llegada (`EN_ESPERA`), reprogramación y cancelación.
- **Recepción y Citas (`/recepcion/citas`):** creación de citas presenciales o telefónicas y atención de la cola de reservas web pendientes.
- **Pacientes y Tutores (`/recepcion/pacientes`):** alta y edición de pacientes adultos, menores y tutores (`RN-06`), sin acceso a información clínica confidencial (`RN-08`).
- **Cobros y Pagos (`/recepcion/cobros`):** generación de cuentas de cobro, aplicación de descuentos (`Strategy`), registro de pagos totales o parciales en `BOB` (Efectivo, QR, Transferencia, Tarjeta — `RN-10`/`RN-11`), anulación controlada (`RN-12`) e impresión de comprobante (`@media print`).
- **Reportes Operativos (`/recepcion/reportes`):** reportes administrativos permitidos (excluyendo historial clínico `RN-08`).

### 3.4 Odontólogo (`active_role = ODONTOLOGO`)
- **Mi Agenda (`/clinico/agenda`):** citas del día asignadas exclusivamente al profesional autenticado, con botón **Iniciar Atención** (`EN_ESPERA → EN_ATENCION`).
- **Expedientes Clínicos (`/clinico/pacientes`):** listado y búsqueda filtrados estrictamente a los pacientes sobre los cuales el odontólogo tiene autorización clínica vigente (`clinico.fn_profesional_tiene_acceso`, `RN-08`).
- **Expediente del Paciente (`/clinico/expediente/{pacienteId}`):** alerta destacada de alergias, antecedentes médicos, consentimientos informados (con firma de tutor en menores `RN-06`) y línea de tiempo clínica. Si intenta abrir un expediente ajeno por URL directa, el servidor rechaza el acceso (`RN-08`, Caso 12).
- **Registrar Atención (`/clinico/atencion/{citaId}`):** registro de evaluación, diagnósticos CIE con validación en vivo de pieza dental FDI (52 piezas permanentes y temporales), plan de tratamiento, procedimientos, evolución y cierre `FINALIZADA`.
- **Reporte 09 — Historial Clínico (`/clinico/reporte-historial`):** reporte clínico resumido e imprimible disponible únicamente para odontólogos autorizados.

### 3.5 Administrador (`active_role = ADMINISTRADOR`)
- **Dashboard (`/admin/dashboard`):** KPIs mensuales y 4 gráficas interactivas (`Blazor-ApexCharts`) adaptadas a Modo Claro/Oscuro.
- **Reportes (`/admin/reportes`):** acceso a Reportes 1–8 y 10 con filtros por rango de fechas, gráficas y exportación CSV protegida contra inyección de fórmulas. El Reporte 9 (clínico) permanece bloqueado por `RN-08`.
- **Usuarios y Roles (`/admin/usuarios`):** gestión de cuentas, asignación de múltiples roles, activación/desactivación y visualización de la matriz RBAC con bloqueo `RN-08`.
- **Profesionales y Servicios (`/admin/profesionales-servicios`):** configuración de precios en `BOB`, duraciones y matriz de habilitación Profesional ↔ Servicio (`RN-04`/`RN-05`).
- **Horarios y Bloqueos (`/admin/horarios-bloqueos`):** gestión de jornadas laborales semanales, feriados y vacaciones (`RN-02`).
- **Configuración del Portal (`/admin/configuracion-portal`):** datos institucionales y bloques de contenido público.
- **Cobros (`/admin/cobros`):** supervisión y registro de pagos en caja.
- **Auditoría (`/admin/auditoria`):** consulta de `seguridad.bitacora_auditoria` inmutable (`RN-13`), mostrando metadatos y columnas modificadas sin exponer datos clínicos sensibles.
- **Nota de Doble Rol (Dr. Oscar Cavero):** estando en rol `ADMINISTRADOR`, las rutas `/clinico/*` están bloqueadas (`HTTP 403`). Para atender pacientes, debe cambiar explícitamente su rol activo a `ODONTOLOGO` en el selector superior.

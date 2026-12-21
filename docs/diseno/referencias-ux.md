# Referencias UX y Decisiones de Diseño (Paso 06)

> **Nota sobre Mobbin MCP:** Al intentar consultar Mobbin MCP, el servicio requirió un plan de pago (`Mobbin MCP requires a paid plan`). Se documentan patrones UX de referencia estándar de la industria clínica/SaaS (tipo Zocdoc, Doctolib, Calendly y dashboards financieros modernos) adaptados a la consigna de la **Clínica Dental** y sus reglas `RN-01` a `RN-15`.

---

## 1. Flujo de Reserva Online (Stepper Guiado)
- **Patrón elegido:** *Stepper* progresivo de **4 pasos** con resumen lateral persistente (en móvil, barra inferior fija con paso actual y botón principal).
  1. **¿Para quién es la cita?** (`Para mí` vs `Para mi hijo(a) menor` con selector/alta rápida de dependiente y vínculo de tutor `RN-06`).
  2. **Servicio y Área:** tarjetas con filtro `Odontología General` / `Odontología Infantil`, precio en `BOB` y duración real en minutos.
  3. **Profesional y Horario real:** muestra únicamente profesionales habilitados para el servicio (`operacion.profesional_servicios`) y slots calculados en vivo (`operacion.fn_obtener_horarios_disponibles`).
  4. **Confirmación / Acceso:** si el visitante aún no inició sesión, ofrece *Iniciar sesión* o *Crear cuenta* sin perder el slot seleccionado; al confirmar maneja explícitamente conflictos de concurrencia (`RN-15` / `23P01`) sugiriendo el siguiente horario libre.
- **Justificación:** evita formularios de texto libre (prohibidos por consigna), reduce abandono y previene errores de emparejamiento servicio-profesional.

## 2. Agenda Consolidada y Recepción (Secretaria)
- **Patrón elegido:** Vista **Calendario de 3 columnas por profesional** (Dr. Oscar Cavero, Dra. Noemí Flores, Dra. Gabriela Rojas) con código de color por doctor (`#2563EB`, `#0D9488`, `#EC4899`), vista día/semana y panel lateral rápido para detalles y transiciones de estado.
- **Acciones en un clic:** botones contextuales según el **Patrón State** (`PENDIENTE → CONFIRMADA → EN_ESPERA → EN_ATENCION → FINALIZADA`, además de `REPROGRAMAR`, `CANCELAR` y `NO_ASISTIO`).
- **Reserva rápida presencial/telefónica:** botón primario `+ Nueva Cita` que reutiliza el mismo motor de disponibilidad con canal `PRESENCIAL` o `TELEFONICA`.

## 3. Consulta e Historia Clínica (Odontólogo)
- **Patrón elegido:** **Espacio clínico de 2 paneles**:
  - Izquierda: cabecera del paciente (alerta destacada de **alergias**, badge `MENOR + Tutor` si aplica, consentimiento informado) y pestañas limpias (*Antecedentes*, *Consulta Actual*, *Diagnósticos / Pieza FDI*, *Plan de Tratamiento*, *Evoluciones*).
  - Derecha: línea de tiempo cronológica de atenciones previas (solo lectura para auditoría) y botón de *Próxima cita sugerida*.
- **Privacidad (`RN-08`):** Banner superior indicando claramente el rol activo (`ODONTÓLOGO`). Si el usuario tiene doble rol (Dr. Oscar Cavero) y cambia a `ADMINISTRADOR`, estas vistas quedan bloqueadas (`403`).

## 4. Cobros y Pagos Parciales (BOB)
- **Patrón elegido:** Layout **Factura + Panel de Abono**:
  - Resumen superior con 3 KPIs de la cuenta: **Total Neto (Bs)**, **Pagado (Bs)** y **Saldo Pendiente (Bs)** (calculados por PostgreSQL `GENERATED ALWAYS`).
  - Tabla de servicios/procedimientos con soporte de descuento autorizado (`RN-10`) e historial de abonos con método (`EFECTIVO`, `QR`, `TRANSFERENCIA`, `TARJETA`), número de recibo y anulación controlada (`RN-11`).

## 5. Dashboard y Reportes Administrativos
- **Patrón elegido:** **4 tarjetas KPI mensuales** en la fila superior + **2 gráficos interactivos (`Blazor-ApexCharts`)** (Citas por estado/profesional e Ingresos mensuales BOB) + tabla de acceso rápido a los **10 reportes** con filtros de fecha y exportación.
- **Separación estricta (`RN-08`):** el Reporte 9 (*Historial clínico de atenciones*) solo aparece bajo el rol activo `ODONTÓLOGO`, nunca bajo `ADMINISTRADOR`.

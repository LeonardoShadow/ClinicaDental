namespace ClinicaDental.Domain.ReadModels;

public sealed class DashboardResumenMensualRow
{
    public DateOnly? PeriodoMes { get; set; }
    public long PacientesRegistradosActivos { get; set; }
    public long CitasProgramadas { get; set; }
    public long AtencionesRealizadas { get; set; }
    public decimal IngresosBob { get; set; }
    public decimal SaldoPendienteTotalBob { get; set; }
}

public sealed class Reporte01CitasFechaOdontologoRow
{
    public DateOnly FechaLocal { get; set; }
    public Guid ProfesionalId { get; set; }
    public string Odontologo { get; set; } = string.Empty;
    public string Especialidad { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public long CantidadCitas { get; set; }
}

public sealed class Reporte02PacientesProfesionalRow
{
    public Guid ProfesionalId { get; set; }
    public string Odontologo { get; set; } = string.Empty;
    public string Especialidad { get; set; } = string.Empty;
    public long TotalAtencionesRealizadas { get; set; }
    public long PacientesUnicosAtendidos { get; set; }
}

public sealed class Reporte03ServiciosSolicitadosRow
{
    public Guid ServicioId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Servicio { get; set; } = string.Empty;
    public string AreaAtencion { get; set; } = string.Empty;
    public int DuracionMinutos { get; set; }
    public decimal PrecioReferencial { get; set; }
    public long TotalSolicitudes { get; set; }
    public long TotalFinalizadas { get; set; }
    public long TotalCanceladas { get; set; }
}

public sealed class Reporte04IngresosPeriodoRow
{
    public DateOnly FechaLocal { get; set; }
    public DateOnly PeriodoMes { get; set; }
    public string MetodoPago { get; set; } = string.Empty;
    public string Moneda { get; set; } = string.Empty;
    public long CantidadPagos { get; set; }
    public decimal TotalIngresos { get; set; }
}

public sealed class Reporte05SaldosPendientesRow
{
    public Guid CuentaCobroId { get; set; }
    public string NumeroCuenta { get; set; } = string.Empty;
    public Guid PacienteId { get; set; }
    public string CodigoPaciente { get; set; } = string.Empty;
    public string Paciente { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public DateTimeOffset FechaEmision { get; set; }
    public decimal Subtotal { get; set; }
    public decimal MontoDescuento { get; set; }
    public decimal TotalNeto { get; set; }
    public decimal TotalPagado { get; set; }
    public decimal SaldoPendiente { get; set; }
    public string Estado { get; set; } = string.Empty;
}

public sealed class Reporte06CancelacionesInasistenciasRow
{
    public DateOnly FechaLocal { get; set; }
    public DateOnly PeriodoMes { get; set; }
    public Guid ProfesionalId { get; set; }
    public string Odontologo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public long Cantidad { get; set; }
}

public sealed class Reporte07PacientesInfantilesRow
{
    public DateOnly FechaLocal { get; set; }
    public DateOnly PeriodoMes { get; set; }
    public Guid ProfesionalId { get; set; }
    public string Odontologo { get; set; } = string.Empty;
    public Guid ServicioId { get; set; }
    public string Servicio { get; set; } = string.Empty;
    public long AtencionesInfantiles { get; set; }
    public long PacientesInfantilesUnicos { get; set; }
}

public sealed class Reporte08CitasCanalRow
{
    public DateOnly PeriodoMes { get; set; }
    public string CanalReserva { get; set; } = string.Empty;
    public long TotalCitas { get; set; }
    public long CitasFinalizadas { get; set; }
    public long CitasCanceladas { get; set; }
}

public sealed class Reporte09HistorialAtencionRow
{
    public Guid AtencionId { get; set; }
    public Guid ExpedienteId { get; set; }
    public string NumeroExpediente { get; set; } = string.Empty;
    public Guid PacienteId { get; set; }
    public string Paciente { get; set; } = string.Empty;
    public Guid? CitaId { get; set; }
    public Guid ProfesionalId { get; set; }
    public string Odontologo { get; set; } = string.Empty;
    public DateTimeOffset FechaAtencion { get; set; }
    public string MotivoConsulta { get; set; } = string.Empty;
    public string EvaluacionClinica { get; set; } = string.Empty;
    public string? EvolucionObservaciones { get; set; }
    public string? IndicacionesPaciente { get; set; }
    public DateOnly? FechaProximaCitaSugerida { get; set; }
    public string DiagnosticosResumen { get; set; } = string.Empty;
    public string ProcedimientosResumen { get; set; } = string.Empty;
}

public sealed class Reporte10OcupacionAgendaRow
{
    public Guid ProfesionalId { get; set; }
    public string Odontologo { get; set; } = string.Empty;
    public DateOnly Fecha { get; set; }
    public decimal MinutosDisponibles { get; set; }
    public decimal MinutosReservados { get; set; }
    public decimal PorcentajeOcupacion { get; set; }
}

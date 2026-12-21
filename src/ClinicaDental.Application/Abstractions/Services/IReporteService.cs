using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Application.Abstractions.Services;

public interface IReporteService
{
    Task<IReadOnlyList<DashboardResumenMensualRow>> ObtenerDashboardMensualAsync(
        DateOnly? periodoMes,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte01CitasFechaOdontologoRow>> ObtenerReporte01Async(
        DateOnly? desde,
        DateOnly? hasta,
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte02PacientesProfesionalRow>> ObtenerReporte02Async(
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte03ServiciosSolicitadosRow>> ObtenerReporte03Async(
        AreaAtencion? area,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte04IngresosPeriodoRow>> ObtenerReporte04IngresosAsync(
        DateOnly? desde,
        DateOnly? hasta,
        MetodoPago? metodoPago,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte05SaldosPendientesRow>> ObtenerReporte05SaldosAsync(
        Guid? pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte06CancelacionesInasistenciasRow>> ObtenerReporte06Async(
        DateOnly? desde,
        DateOnly? hasta,
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte07PacientesInfantilesRow>> ObtenerReporte07InfantilesAsync(
        DateOnly? desde,
        DateOnly? hasta,
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte08CitasCanalRow>> ObtenerReporte08CanalAsync(
        DateOnly? periodoMes,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reporte 9 exclusivamente clínico: valida RN-08 (active_role == ODONTOLOGO y fn_profesional_tiene_acceso).
    /// </summary>
    Task<IReadOnlyList<Reporte09HistorialAtencionRow>> ObtenerReporte09HistorialClinicoAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte10OcupacionAgendaRow>> ObtenerReporte10OcupacionAsync(
        DateOnly desde,
        DateOnly hasta,
        ActorContexto actor,
        CancellationToken cancellationToken = default);
}

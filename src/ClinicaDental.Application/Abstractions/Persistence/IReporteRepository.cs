using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Application.Abstractions.Persistence;

public interface IReporteRepository
{
    Task<IReadOnlyList<DashboardResumenMensualRow>> GetDashboardResumenMensualAsync(
        DateOnly? periodoMes = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte01CitasFechaOdontologoRow>> GetReporte01CitasFechaOdontologoAsync(
        DateOnly? desde = null,
        DateOnly? hasta = null,
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte02PacientesProfesionalRow>> GetReporte02PacientesProfesionalAsync(
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte03ServiciosSolicitadosRow>> GetReporte03ServiciosSolicitadosAsync(
        AreaAtencion? area = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte04IngresosPeriodoRow>> GetReporte04IngresosPeriodoAsync(
        DateOnly? desde = null,
        DateOnly? hasta = null,
        MetodoPago? metodoPago = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte05SaldosPendientesRow>> GetReporte05SaldosPendientesAsync(
        Guid? pacienteId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte06CancelacionesInasistenciasRow>> GetReporte06CancelacionesInasistenciasAsync(
        DateOnly? desde = null,
        DateOnly? hasta = null,
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte07PacientesInfantilesRow>> GetReporte07PacientesInfantilesAsync(
        DateOnly? desde = null,
        DateOnly? hasta = null,
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte08CitasCanalRow>> GetReporte08CitasCanalAsync(
        DateOnly? periodoMes = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reporte 9 exclusivamente clínico. El servicio llamador DEBE validar RN-08 (rol activo ODONTOLOGO y acceso autorizado) antes de invocarlo.
    /// </summary>
    Task<IReadOnlyList<Reporte09HistorialAtencionRow>> GetReporte09HistorialAtencionesPacienteAsync(
        Guid pacienteId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Reporte10OcupacionAgendaRow>> GetReporte10OcupacionAgendaAsync(
        DateOnly desde,
        DateOnly hasta,
        CancellationToken cancellationToken = default);
}

using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.ReadModels;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Persistence.Repositories;

internal sealed class ReporteRepository : RepositoryBase, IReporteRepository
{
    public ReporteRepository(IDbContextFactory<AppDbContext> contextFactory)
        : base(contextFactory)
    {
    }

    internal ReporteRepository(AppDbContext sharedContext)
        : base(sharedContext)
    {
    }

    public Task<IReadOnlyList<DashboardResumenMensualRow>> GetDashboardResumenMensualAsync(
        DateOnly? periodoMes = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<DashboardResumenMensualRow>>(async context =>
        {
            IQueryable<DashboardResumenMensualRow> query = context.DashboardResumenMensual.AsNoTracking();

            if (periodoMes.HasValue)
            {
                DateOnly mes = new(periodoMes.Value.Year, periodoMes.Value.Month, 1);
                query = query.Where(r => r.PeriodoMes == mes);
            }

            return await query
                .OrderByDescending(r => r.PeriodoMes)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Reporte01CitasFechaOdontologoRow>> GetReporte01CitasFechaOdontologoAsync(
        DateOnly? desde = null,
        DateOnly? hasta = null,
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte01CitasFechaOdontologoRow>>(async context =>
        {
            IQueryable<Reporte01CitasFechaOdontologoRow> query = context.Reporte01CitasFechaOdontologo.AsNoTracking();

            if (desde.HasValue)
            {
                DateOnly d = desde.Value;
                query = query.Where(r => r.FechaLocal >= d);
            }

            if (hasta.HasValue)
            {
                DateOnly h = hasta.Value;
                query = query.Where(r => r.FechaLocal <= h);
            }

            if (profesionalId.HasValue)
            {
                Guid p = profesionalId.Value;
                query = query.Where(r => r.ProfesionalId == p);
            }

            return await query
                .OrderByDescending(r => r.FechaLocal)
                .ThenBy(r => r.Odontologo)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Reporte02PacientesProfesionalRow>> GetReporte02PacientesProfesionalAsync(
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte02PacientesProfesionalRow>>(async context =>
        {
            IQueryable<Reporte02PacientesProfesionalRow> query = context.Reporte02PacientesProfesional.AsNoTracking();

            if (profesionalId.HasValue)
            {
                Guid p = profesionalId.Value;
                query = query.Where(r => r.ProfesionalId == p);
            }

            return await query
                .OrderByDescending(r => r.TotalAtencionesRealizadas)
                .ThenBy(r => r.Odontologo)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Reporte03ServiciosSolicitadosRow>> GetReporte03ServiciosSolicitadosAsync(
        AreaAtencion? area = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte03ServiciosSolicitadosRow>>(async context =>
        {
            IQueryable<Reporte03ServiciosSolicitadosRow> query = context.Reporte03ServiciosSolicitados.AsNoTracking();

            if (area.HasValue)
            {
                string areaDb = area.Value.ToDbValue();
                query = query.Where(r => r.AreaAtencion == areaDb);
            }

            return await query
                .OrderByDescending(r => r.TotalSolicitudes)
                .ThenBy(r => r.Servicio)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Reporte04IngresosPeriodoRow>> GetReporte04IngresosPeriodoAsync(
        DateOnly? desde = null,
        DateOnly? hasta = null,
        MetodoPago? metodoPago = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte04IngresosPeriodoRow>>(async context =>
        {
            IQueryable<Reporte04IngresosPeriodoRow> query = context.Reporte04IngresosPeriodo.AsNoTracking();

            if (desde.HasValue)
            {
                DateOnly d = desde.Value;
                query = query.Where(r => r.FechaLocal >= d);
            }

            if (hasta.HasValue)
            {
                DateOnly h = hasta.Value;
                query = query.Where(r => r.FechaLocal <= h);
            }

            if (metodoPago.HasValue)
            {
                string metodoDb = metodoPago.Value.ToDbValue();
                query = query.Where(r => r.MetodoPago == metodoDb);
            }

            return await query
                .OrderByDescending(r => r.FechaLocal)
                .ThenBy(r => r.MetodoPago)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Reporte05SaldosPendientesRow>> GetReporte05SaldosPendientesAsync(
        Guid? pacienteId = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte05SaldosPendientesRow>>(async context =>
        {
            IQueryable<Reporte05SaldosPendientesRow> query = context.Reporte05SaldosPendientes.AsNoTracking();

            if (pacienteId.HasValue)
            {
                Guid p = pacienteId.Value;
                query = query.Where(r => r.PacienteId == p);
            }

            return await query
                .OrderByDescending(r => r.SaldoPendiente)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Reporte06CancelacionesInasistenciasRow>> GetReporte06CancelacionesInasistenciasAsync(
        DateOnly? desde = null,
        DateOnly? hasta = null,
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte06CancelacionesInasistenciasRow>>(async context =>
        {
            IQueryable<Reporte06CancelacionesInasistenciasRow> query = context.Reporte06CancelacionesInasistencias.AsNoTracking();

            if (desde.HasValue)
            {
                DateOnly d = desde.Value;
                query = query.Where(r => r.FechaLocal >= d);
            }

            if (hasta.HasValue)
            {
                DateOnly h = hasta.Value;
                query = query.Where(r => r.FechaLocal <= h);
            }

            if (profesionalId.HasValue)
            {
                Guid p = profesionalId.Value;
                query = query.Where(r => r.ProfesionalId == p);
            }

            return await query
                .OrderByDescending(r => r.FechaLocal)
                .ThenBy(r => r.Odontologo)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Reporte07PacientesInfantilesRow>> GetReporte07PacientesInfantilesAsync(
        DateOnly? desde = null,
        DateOnly? hasta = null,
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte07PacientesInfantilesRow>>(async context =>
        {
            IQueryable<Reporte07PacientesInfantilesRow> query = context.Reporte07PacientesInfantiles.AsNoTracking();

            if (desde.HasValue)
            {
                DateOnly d = desde.Value;
                query = query.Where(r => r.FechaLocal >= d);
            }

            if (hasta.HasValue)
            {
                DateOnly h = hasta.Value;
                query = query.Where(r => r.FechaLocal <= h);
            }

            if (profesionalId.HasValue)
            {
                Guid p = profesionalId.Value;
                query = query.Where(r => r.ProfesionalId == p);
            }

            return await query
                .OrderByDescending(r => r.FechaLocal)
                .ThenBy(r => r.Odontologo)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Reporte08CitasCanalRow>> GetReporte08CitasCanalAsync(
        DateOnly? periodoMes = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte08CitasCanalRow>>(async context =>
        {
            IQueryable<Reporte08CitasCanalRow> query = context.Reporte08CitasCanal.AsNoTracking();

            if (periodoMes.HasValue)
            {
                DateOnly mes = new(periodoMes.Value.Year, periodoMes.Value.Month, 1);
                query = query.Where(r => r.PeriodoMes == mes);
            }

            return await query
                .OrderByDescending(r => r.PeriodoMes)
                .ThenBy(r => r.CanalReserva)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Reporte09HistorialAtencionRow>> GetReporte09HistorialAtencionesPacienteAsync(
        Guid pacienteId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte09HistorialAtencionRow>>(async context =>
            await context.Reporte09HistorialAtenciones
                .AsNoTracking()
                .Where(r => r.PacienteId == pacienteId)
                .OrderByDescending(r => r.FechaAtencion)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<Reporte10OcupacionAgendaRow>> GetReporte10OcupacionAgendaAsync(
        DateOnly desde,
        DateOnly hasta,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Reporte10OcupacionAgendaRow>>(async context =>
            await context.Reporte10OcupacionAgendaQuery
                .FromSqlInterpolated(
                    $"SELECT profesional_id, odontologo, fecha, minutos_disponibles, minutos_reservados, porcentaje_ocupacion FROM operacion.fn_reporte_10_ocupacion_agenda({desde}, {hasta})")
                .AsNoTracking()
                .ToListAsync(cancellationToken), cancellationToken);
}

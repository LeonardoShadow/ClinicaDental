using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Domain.Entities.Clinico;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Persistence.Repositories;

internal sealed class ClinicoRepository : RepositoryBase, IClinicoRepository
{
    public ClinicoRepository(IDbContextFactory<AppDbContext> contextFactory)
        : base(contextFactory)
    {
    }

    internal ClinicoRepository(AppDbContext sharedContext)
        : base(sharedContext)
    {
    }

    public Task<bool> ProfesionalTieneAccesoAsync(
        Guid profesionalId,
        Guid pacienteId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.Database
                .SqlQuery<bool>(
                    $"SELECT clinico.fn_profesional_tiene_acceso({profesionalId}, {pacienteId}) AS \"Value\"")
                .SingleOrDefaultAsync(cancellationToken), cancellationToken);

    public Task<ExpedienteClinico?> GetExpedienteByPacienteIdAsync(
        Guid pacienteId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.ExpedientesClinicos
                .AsNoTracking()
                .Include(e => e.Paciente)
                .FirstOrDefaultAsync(
                    e => e.PacienteId == pacienteId && e.DeletedAt == null,
                    cancellationToken), cancellationToken);

    public Task<ExpedienteClinico?> GetExpedienteByIdAsync(
        Guid expedienteId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.ExpedientesClinicos
                .AsNoTracking()
                .Include(e => e.Paciente)
                .FirstOrDefaultAsync(
                    e => e.Id == expedienteId && e.DeletedAt == null,
                    cancellationToken), cancellationToken);

    public Task<IReadOnlyList<AtencionClinica>> GetAtencionesPorExpedienteAsync(
        Guid expedienteId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<AtencionClinica>>(async context =>
            await context.AtencionesClinicas
                .AsNoTracking()
                .Include(a => a.Profesional)
                    .ThenInclude(p => p!.Empleado)
                .Include(a => a.Diagnosticos.Where(d => d.DeletedAt == null))
                .Include(a => a.Procedimientos.Where(pr => pr.DeletedAt == null))
                    .ThenInclude(pr => pr.Servicio)
                .Include(a => a.Evoluciones.Where(ev => ev.DeletedAt == null))
                .Where(a => a.ExpedienteId == expedienteId && a.DeletedAt == null)
                .OrderByDescending(a => a.FechaAtencion)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<ConsentimientoInformado>> GetConsentimientosPorExpedienteAsync(
        Guid expedienteId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<ConsentimientoInformado>>(async context =>
            await context.ConsentimientosInformados
                .AsNoTracking()
                .Include(c => c.Tutor)
                .Include(c => c.Profesional)
                    .ThenInclude(p => p!.Empleado)
                .Where(c => c.ExpedienteId == expedienteId && c.DeletedAt == null)
                .OrderByDescending(c => c.FechaAutorizacion)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<PlanTratamiento>> GetPlanesPorExpedienteAsync(
        Guid expedienteId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<PlanTratamiento>>(async context =>
            await context.PlanesTratamiento
                .AsNoTracking()
                .Include(p => p.Profesional)
                    .ThenInclude(pr => pr!.Empleado)
                .Include(p => p.Procedimientos.Where(pr => pr.DeletedAt == null))
                    .ThenInclude(pr => pr.Servicio)
                .Where(p => p.ExpedienteId == expedienteId && p.DeletedAt == null)
                .OrderByDescending(p => p.FechaInicio)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<ExpedienteClinico> AddExpedienteAsync(
        ExpedienteClinico expediente,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(expediente);

        return ExecuteAsync(async context =>
        {
            context.ExpedientesClinicos.Add(expediente);
            await context.SaveChangesAsync(cancellationToken);
            return expediente;
        }, cancellationToken);
    }

    public Task UpdateExpedienteAsync(
        ExpedienteClinico expediente,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(expediente);

        return ExecuteAsync(async context =>
        {
            context.ExpedientesClinicos.Update(expediente);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(expediente).ReloadAsync(cancellationToken);
        }, cancellationToken);
    }

    public Task<ConsentimientoInformado> AddConsentimientoAsync(
        ConsentimientoInformado consentimiento,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(consentimiento);

        return ExecuteAsync(async context =>
        {
            context.ConsentimientosInformados.Add(consentimiento);
            await context.SaveChangesAsync(cancellationToken);
            return consentimiento;
        }, cancellationToken);
    }

    public Task<AtencionClinica> AddAtencionAsync(
        AtencionClinica atencion,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(atencion);

        return ExecuteAsync(async context =>
        {
            context.AtencionesClinicas.Add(atencion);
            await context.SaveChangesAsync(cancellationToken);
            return atencion;
        }, cancellationToken);
    }

    public Task<Diagnostico> AddDiagnosticoAsync(
        Diagnostico diagnostico,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(diagnostico);

        return ExecuteAsync(async context =>
        {
            context.Diagnosticos.Add(diagnostico);
            await context.SaveChangesAsync(cancellationToken);
            return diagnostico;
        }, cancellationToken);
    }

    public Task<PlanTratamiento> AddPlanTratamientoAsync(
        PlanTratamiento plan,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);

        return ExecuteAsync(async context =>
        {
            context.PlanesTratamiento.Add(plan);
            await context.SaveChangesAsync(cancellationToken);
            return plan;
        }, cancellationToken);
    }

    public Task<ProcedimientoClinico> AddProcedimientoAsync(
        ProcedimientoClinico procedimiento,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(procedimiento);

        return ExecuteAsync(async context =>
        {
            context.ProcedimientosClinicos.Add(procedimiento);
            await context.SaveChangesAsync(cancellationToken);
            return procedimiento;
        }, cancellationToken);
    }

    public Task<EvolucionClinica> AddEvolucionAsync(
        EvolucionClinica evolucion,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(evolucion);

        return ExecuteAsync(async context =>
        {
            context.EvolucionesClinicas.Add(evolucion);
            await context.SaveChangesAsync(cancellationToken);
            return evolucion;
        }, cancellationToken);
    }

    public Task<AccesoClinicoAutorizado> AddAccesoAutorizadoAsync(
        AccesoClinicoAutorizado acceso,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(acceso);

        return ExecuteAsync(async context =>
        {
            context.AccesosClinicosAutorizados.Add(acceso);
            await context.SaveChangesAsync(cancellationToken);
            return acceso;
        }, cancellationToken);
    }
}

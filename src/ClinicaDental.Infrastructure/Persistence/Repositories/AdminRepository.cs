using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Persistence.Repositories;

internal sealed class AdminRepository : RepositoryBase, IAdminRepository
{
    public AdminRepository(IDbContextFactory<AppDbContext> contextFactory)
        : base(contextFactory)
    {
    }

    internal AdminRepository(AppDbContext sharedContext)
        : base(sharedContext)
    {
    }

    public Task<ServicioOdontologico> UpsertServicioAsync(
        ServicioOdontologico servicio,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(servicio);

        return ExecuteAsync(async context =>
        {
            var exists = servicio.Id != Guid.Empty &&
                await context.ServiciosOdontologicos.AnyAsync(s => s.Id == servicio.Id, cancellationToken);

            if (exists)
            {
                context.ServiciosOdontologicos.Update(servicio);
            }
            else
            {
                context.ServiciosOdontologicos.Add(servicio);
            }

            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(servicio).ReloadAsync(cancellationToken);
            return servicio;
        }, cancellationToken);
    }

    public Task<HorarioLaboral> UpsertHorarioLaboralAsync(
        HorarioLaboral horario,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(horario);

        return ExecuteAsync(async context =>
        {
            var exists = horario.Id != Guid.Empty &&
                await context.HorariosLaborales.AnyAsync(h => h.Id == horario.Id, cancellationToken);

            if (exists)
            {
                context.HorariosLaborales.Update(horario);
            }
            else
            {
                context.HorariosLaborales.Add(horario);
            }

            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(horario).ReloadAsync(cancellationToken);
            return horario;
        }, cancellationToken);
    }

    public Task<BloqueoAgenda> AddBloqueoAgendaAsync(
        BloqueoAgenda bloqueo,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bloqueo);

        return ExecuteAsync(async context =>
        {
            context.BloqueosAgenda.Add(bloqueo);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(bloqueo).ReloadAsync(cancellationToken);
            return bloqueo;
        }, cancellationToken);
    }

    public Task<ConfiguracionClinica> UpdateConfiguracionClinicaAsync(
        ConfiguracionClinica configuracion,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuracion);

        return ExecuteAsync(async context =>
        {
            context.ConfiguracionesClinica.Update(configuracion);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(configuracion).ReloadAsync(cancellationToken);
            return configuracion;
        }, cancellationToken);
    }

    public Task<ContenidoPortal> UpsertContenidoPortalAsync(
        ContenidoPortal contenido,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contenido);

        return ExecuteAsync(async context =>
        {
            var exists = contenido.Id != Guid.Empty &&
                await context.ContenidosPortal.AnyAsync(c => c.Id == contenido.Id, cancellationToken);

            if (exists)
            {
                context.ContenidosPortal.Update(contenido);
            }
            else
            {
                context.ContenidosPortal.Add(contenido);
            }

            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(contenido).ReloadAsync(cancellationToken);
            return contenido;
        }, cancellationToken);
    }

    public Task UpsertProfesionalServicioAsync(
        ProfesionalServicio profesionalServicio,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profesionalServicio);

        return ExecuteAsync(async context =>
        {
            var existing = await context.ProfesionalServicios
                .FirstOrDefaultAsync(
                    ps => ps.ProfesionalId == profesionalServicio.ProfesionalId &&
                          ps.ServicioId == profesionalServicio.ServicioId,
                    cancellationToken);

            if (existing is null)
            {
                context.ProfesionalServicios.Add(profesionalServicio);
            }
            else
            {
                existing.Habilitado = profesionalServicio.Habilitado;
            }

            await context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }
}

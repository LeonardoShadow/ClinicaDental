using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Exceptions;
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

    public Task<IReadOnlyList<Profesional>> GetProfesionalesAdminAsync(
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Profesional>>(async context =>
            await context.Profesionales
                .AsNoTracking()
                .Include(p => p.Empleado)
                .Include(p => p.EspecialidadPrincipal)
                .Include(p => p.ProfesionalServicios)
                .Where(p => p.DeletedAt == null)
                .OrderBy(p => p.Empleado != null ? p.Empleado.Apellidos : p.MatriculaProfesional)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<ServicioOdontologico>> GetServiciosAdminAsync(
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<ServicioOdontologico>>(async context =>
            await context.ServiciosOdontologicos
                .AsNoTracking()
                .Where(s => s.DeletedAt == null)
                .OrderBy(s => s.AreaAtencion)
                .ThenBy(s => s.Nombre)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<HorarioLaboral>> GetHorariosLaboralesAdminAsync(
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<HorarioLaboral>>(async context =>
        {
            IQueryable<HorarioLaboral> query = context.HorariosLaborales
                .AsNoTracking()
                .Include(h => h.Profesional)
                    .ThenInclude(p => p!.Empleado)
                .Where(h => h.DeletedAt == null);

            if (profesionalId.HasValue)
            {
                Guid profId = profesionalId.Value;
                query = query.Where(h => h.ProfesionalId == profId);
            }

            return await query
                .OrderBy(h => h.ProfesionalId)
                .ThenBy(h => h.DiaSemana)
                .ThenBy(h => h.HoraInicio)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<BloqueoAgenda>> GetBloqueosAgendaAdminAsync(
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<BloqueoAgenda>>(async context =>
        {
            IQueryable<BloqueoAgenda> query = context.BloqueosAgenda
                .AsNoTracking()
                .Include(b => b.Profesional)
                    .ThenInclude(p => p!.Empleado)
                .Where(b => b.DeletedAt == null);

            if (profesionalId.HasValue)
            {
                Guid profId = profesionalId.Value;
                query = query.Where(b => b.ProfesionalId == null || b.ProfesionalId == profId);
            }

            return await query
                .OrderByDescending(b => b.FechaHoraInicio)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<BloqueoAgenda> SetBloqueoEstadoAsync(
        Guid bloqueoId,
        bool activo,
        Guid? updatedBy,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
        {
            BloqueoAgenda? tracked = await context.BloqueosAgenda
                .FirstOrDefaultAsync(b => b.Id == bloqueoId && b.DeletedAt == null, cancellationToken);

            if (tracked is null)
            {
                throw new RecursoNoEncontradoException($"No se encontró el bloqueo de agenda '{bloqueoId}'.");
            }

            tracked.Activo = activo;
            tracked.UpdatedBy = updatedBy;
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(tracked).ReloadAsync(cancellationToken);
            return tracked;
        }, cancellationToken);

    public Task<ConfiguracionClinica?> GetConfiguracionClinicaAsync(
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.ConfiguracionesClinica
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<ContenidoPortal>> GetContenidosPortalAdminAsync(
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<ContenidoPortal>>(async context =>
            await context.ContenidosPortal
                .AsNoTracking()
                .Where(c => c.DeletedAt == null)
                .OrderBy(c => c.Orden)
                .ThenBy(c => c.Clave)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<ServicioOdontologico> UpsertServicioAsync(
        ServicioOdontologico servicio,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(servicio);

        return ExecuteAsync(async context =>
        {
            ServicioOdontologico? tracked = servicio.Id != Guid.Empty
                ? await context.ServiciosOdontologicos.FirstOrDefaultAsync(
                    s => s.Id == servicio.Id && s.DeletedAt == null,
                    cancellationToken)
                : null;

            if (tracked is not null)
            {
                tracked.Codigo = servicio.Codigo;
                tracked.Nombre = servicio.Nombre;
                tracked.Descripcion = servicio.Descripcion;
                tracked.AreaAtencion = servicio.AreaAtencion;
                tracked.DuracionMinutos = servicio.DuracionMinutos;
                tracked.PrecioReferencial = servicio.PrecioReferencial;
                tracked.RequiereConsentimiento = servicio.RequiereConsentimiento;
                tracked.VisiblePortal = servicio.VisiblePortal;
                tracked.Activo = servicio.Activo;
                tracked.UpdatedBy = servicio.UpdatedBy;
                await context.SaveChangesAsync(cancellationToken);
                await context.Entry(tracked).ReloadAsync(cancellationToken);
                return tracked;
            }

            context.ServiciosOdontologicos.Add(servicio);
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
            HorarioLaboral? tracked = horario.Id != Guid.Empty
                ? await context.HorariosLaborales.FirstOrDefaultAsync(
                    h => h.Id == horario.Id && h.DeletedAt == null,
                    cancellationToken)
                : null;

            if (tracked is not null)
            {
                tracked.ProfesionalId = horario.ProfesionalId;
                tracked.DiaSemana = horario.DiaSemana;
                tracked.HoraInicio = horario.HoraInicio;
                tracked.HoraFin = horario.HoraFin;
                tracked.Activo = horario.Activo;
                tracked.UpdatedBy = horario.UpdatedBy;
                await context.SaveChangesAsync(cancellationToken);
                await context.Entry(tracked).ReloadAsync(cancellationToken);
                return tracked;
            }

            context.HorariosLaborales.Add(horario);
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
            ConfiguracionClinica? tracked = await context.ConfiguracionesClinica
                .FirstOrDefaultAsync(c => c.Id == configuracion.Id, cancellationToken);

            if (tracked is null)
            {
                throw new RecursoNoEncontradoException($"No se encontró la configuración clínica '{configuracion.Id}'.");
            }

            tracked.NombreClinica = configuracion.NombreClinica;
            tracked.ZonaHoraria = configuracion.ZonaHoraria;
            tracked.DescripcionInstitucional = configuracion.DescripcionInstitucional;
            tracked.SeccionOdontopediatria = configuracion.SeccionOdontopediatria;
            tracked.Direccion = configuracion.Direccion;
            tracked.TelefonoContacto = configuracion.TelefonoContacto;
            tracked.WhatsappContacto = configuracion.WhatsappContacto;
            tracked.EmailContacto = configuracion.EmailContacto;
            tracked.HorarioAtencionTexto = configuracion.HorarioAtencionTexto;
            tracked.PoliticaCancelacionHoras = configuracion.PoliticaCancelacionHoras;
            tracked.IntervaloSlotMinutos = configuracion.IntervaloSlotMinutos;
            tracked.UpdatedBy = configuracion.UpdatedBy;

            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(tracked).ReloadAsync(cancellationToken);
            return tracked;
        }, cancellationToken);
    }

    public Task<ContenidoPortal> UpsertContenidoPortalAsync(
        ContenidoPortal contenido,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contenido);

        return ExecuteAsync(async context =>
        {
            ContenidoPortal? tracked = contenido.Id != Guid.Empty
                ? await context.ContenidosPortal.FirstOrDefaultAsync(
                    c => c.Id == contenido.Id && c.DeletedAt == null,
                    cancellationToken)
                : null;

            if (tracked is not null)
            {
                tracked.Clave = contenido.Clave;
                tracked.Titulo = contenido.Titulo;
                tracked.Contenido = contenido.Contenido;
                tracked.Orden = contenido.Orden;
                tracked.Activo = contenido.Activo;
                tracked.UpdatedBy = contenido.UpdatedBy;
                await context.SaveChangesAsync(cancellationToken);
                await context.Entry(tracked).ReloadAsync(cancellationToken);
                return tracked;
            }

            context.ContenidosPortal.Add(contenido);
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

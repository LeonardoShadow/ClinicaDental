using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.ReadModels;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Persistence.Repositories;

internal sealed class CitaRepository : RepositoryBase, ICitaRepository
{
    public CitaRepository(IDbContextFactory<AppDbContext> contextFactory)
        : base(contextFactory)
    {
    }

    internal CitaRepository(AppDbContext sharedContext)
        : base(sharedContext)
    {
    }

    public Task<Cita?> GetByIdAsync(Guid citaId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.Citas
                .AsNoTracking()
                .Include(c => c.Paciente)
                .Include(c => c.Tutor)
                .Include(c => c.Profesional)
                    .ThenInclude(p => p!.Empleado)
                .Include(c => c.Servicio)
                .Include(c => c.HistorialEstados.OrderByDescending(h => h.CambiadoEn))
                .FirstOrDefaultAsync(
                    c => c.Id == citaId && c.DeletedAt == null,
                    cancellationToken), cancellationToken);

    public Task<Cita?> GetByCodigoReservaAsync(string codigoReserva, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codigoReserva);
        string code = codigoReserva.Trim();

        return ExecuteAsync(async context =>
            await context.Citas
                .AsNoTracking()
                .Include(c => c.Paciente)
                .Include(c => c.Tutor)
                .Include(c => c.Profesional)
                    .ThenInclude(p => p!.Empleado)
                .Include(c => c.Servicio)
                .FirstOrDefaultAsync(
                    c => c.CodigoReserva == code && c.DeletedAt == null,
                    cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyList<Cita>> GetAgendaPorRangoAsync(
        DateTimeOffset desde,
        DateTimeOffset hasta,
        Guid? profesionalId = null,
        EstadoCita? estado = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Cita>>(async context =>
        {
            DateTimeOffset desdeUtc = desde.ToUniversalTime();
            DateTimeOffset hastaUtc = hasta.ToUniversalTime();

            IQueryable<Cita> query = context.Citas
                .AsNoTracking()
                .Include(c => c.Paciente)
                .Include(c => c.Tutor)
                .Include(c => c.Profesional)
                    .ThenInclude(p => p!.Empleado)
                .Include(c => c.Servicio)
                .Where(c =>
                    c.DeletedAt == null
                    && c.FechaHoraInicio < hastaUtc
                    && c.FechaHoraFin > desdeUtc);

            if (profesionalId.HasValue)
            {
                Guid profId = profesionalId.Value;
                query = query.Where(c => c.ProfesionalId == profId);
            }

            if (estado.HasValue)
            {
                EstadoCita est = estado.Value;
                query = query.Where(c => c.Estado == est);
            }

            return await query
                .OrderBy(c => c.FechaHoraInicio)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<Cita>> GetCitasPorPacienteAsync(
        Guid pacienteId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Cita>>(async context =>
            await context.Citas
                .AsNoTracking()
                .Include(c => c.Profesional)
                    .ThenInclude(p => p!.Empleado)
                .Include(c => c.Servicio)
                .Include(c => c.Tutor)
                .Where(c => c.PacienteId == pacienteId && c.DeletedAt == null)
                .OrderByDescending(c => c.FechaHoraInicio)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<HorarioDisponibleRow>> GetHorariosDisponiblesAsync(
        Guid profesionalId,
        Guid servicioId,
        DateOnly fecha,
        int? pasoMinutos = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<HorarioDisponibleRow>>(async context =>
        {
            if (pasoMinutos.HasValue)
            {
                int paso = pasoMinutos.Value;
                return await context.HorariosDisponiblesQuery
                    .FromSqlInterpolated(
                        $"SELECT hora_inicio_local, hora_fin_local, fecha_hora_inicio, fecha_hora_fin FROM operacion.fn_obtener_horarios_disponibles({profesionalId}, {servicioId}, {fecha}, {paso})")
                    .AsNoTracking()
                    .ToListAsync(cancellationToken);
            }

            return await context.HorariosDisponiblesQuery
                .FromSqlInterpolated(
                    $"SELECT hora_inicio_local, hora_fin_local, fecha_hora_inicio, fecha_hora_fin FROM operacion.fn_obtener_horarios_disponibles({profesionalId}, {servicioId}, {fecha})")
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<ConfiguracionClinica?> GetConfiguracionClinicaAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.ConfiguracionesClinica
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == 1, cancellationToken), cancellationToken);

    public Task<IReadOnlyList<ContenidoPortal>> GetContenidosPortalActivosAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<ContenidoPortal>>(async context =>
            await context.ContenidosPortal
                .AsNoTracking()
                .Where(c => c.Activo && c.DeletedAt == null)
                .OrderBy(c => c.Orden)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<Profesional>> GetProfesionalesActivosAsync(
        bool soloVisiblesPortal = false,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Profesional>>(async context =>
        {
            IQueryable<Profesional> query = context.Profesionales
                .AsNoTracking()
                .Include(p => p.Empleado)
                .Include(p => p.EspecialidadPrincipal)
                .Include(p => p.EspecialidadesSecundarias.Where(es => es.Activo))
                    .ThenInclude(es => es.Especialidad)
                .Include(p => p.ProfesionalServicios.Where(ps => ps.Habilitado))
                    .ThenInclude(ps => ps.Servicio)
                .Where(p => p.Activo && p.DeletedAt == null);

            if (soloVisiblesPortal)
            {
                query = query.Where(p => p.VisiblePortal);
            }

            return await query
                .OrderBy(p => p.Empleado!.Apellidos)
                .ThenBy(p => p.Empleado!.Nombres)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<ServicioOdontologico>> GetServiciosActivosAsync(
        AreaAtencion? area = null,
        bool soloVisiblesPortal = false,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<ServicioOdontologico>>(async context =>
        {
            IQueryable<ServicioOdontologico> query = context.ServiciosOdontologicos
                .AsNoTracking()
                .Where(s => s.Activo && s.DeletedAt == null);

            if (area.HasValue)
            {
                AreaAtencion filtroArea = area.Value;
                query = query.Where(s => s.AreaAtencion == filtroArea);
            }

            if (soloVisiblesPortal)
            {
                query = query.Where(s => s.VisiblePortal);
            }

            return await query
                .OrderBy(s => s.AreaAtencion)
                .ThenBy(s => s.Nombre)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<IReadOnlyList<HorarioLaboral>> GetHorariosLaboralesAsync(
        Guid profesionalId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<HorarioLaboral>>(async context =>
            await context.HorariosLaborales
                .AsNoTracking()
                .Where(h => h.ProfesionalId == profesionalId && h.Activo && h.DeletedAt == null)
                .OrderBy(h => h.DiaSemana)
                .ThenBy(h => h.HoraInicio)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<BloqueoAgenda>> GetBloqueosAgendaAsync(
        DateTimeOffset desde,
        DateTimeOffset hasta,
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<BloqueoAgenda>>(async context =>
        {
            DateTimeOffset desdeUtc = desde.ToUniversalTime();
            DateTimeOffset hastaUtc = hasta.ToUniversalTime();

            IQueryable<BloqueoAgenda> query = context.BloqueosAgenda
                .AsNoTracking()
                .Where(b =>
                    b.Activo
                    && b.DeletedAt == null
                    && b.FechaHoraInicio < hastaUtc
                    && b.FechaHoraFin > desdeUtc);

            if (profesionalId.HasValue)
            {
                Guid profId = profesionalId.Value;
                query = query.Where(b => b.ProfesionalId == null || b.ProfesionalId == profId);
            }

            return await query
                .OrderBy(b => b.FechaHoraInicio)
                .ToListAsync(cancellationToken);
        }, cancellationToken);

    public Task<Cita> AddCitaAsync(Cita cita, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cita);

        return ExecuteAsync(async context =>
        {
            context.Citas.Add(cita);
            await context.SaveChangesAsync(cancellationToken);
            // Recarga columnas mutadas por triggers (es_atencion_infantil, codigo_reserva, timestamps)
            await context.Entry(cita).ReloadAsync(cancellationToken);
            return cita;
        }, cancellationToken);
    }

    public Task<Cita> UpdateCitaAsync(Cita cita, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cita);

        return ExecuteAsync(async context =>
        {
            int expectedVersion = cita.VersionConcurrencia;
            cita.VersionConcurrencia = expectedVersion + 1;

            var existingTracked = context.ChangeTracker.Entries<Cita>()
                .FirstOrDefault(e => e.Entity.Id == cita.Id && !ReferenceEquals(e.Entity, cita));
            if (existingTracked is not null)
            {
                existingTracked.State = EntityState.Detached;
            }

            var entry = context.Entry(cita);
            if (entry.State == EntityState.Detached)
            {
                context.Citas.Attach(cita);
                entry.State = EntityState.Modified;
            }

            entry.Property(x => x.VersionConcurrencia).OriginalValue = expectedVersion;

            await context.SaveChangesAsync(cancellationToken);
            await entry.ReloadAsync(cancellationToken);
            return cita;
        }, cancellationToken);
    }
}

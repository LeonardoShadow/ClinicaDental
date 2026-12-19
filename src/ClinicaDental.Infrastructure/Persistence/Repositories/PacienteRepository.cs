using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Persistence.Repositories;

internal sealed class PacienteRepository : RepositoryBase, IPacienteRepository
{
    public PacienteRepository(IDbContextFactory<AppDbContext> contextFactory)
        : base(contextFactory)
    {
    }

    internal PacienteRepository(AppDbContext sharedContext)
        : base(sharedContext)
    {
    }

    public Task<Paciente?> GetByIdAsync(Guid pacienteId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.Pacientes
                .AsNoTracking()
                .Include(p => p.PacienteTutores.Where(pt => pt.Activo))
                    .ThenInclude(pt => pt.Tutor)
                .FirstOrDefaultAsync(
                    p => p.Id == pacienteId && p.DeletedAt == null,
                    cancellationToken), cancellationToken);

    public Task<Paciente?> GetByUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.Pacientes
                .AsNoTracking()
                .Include(p => p.PacienteTutores.Where(pt => pt.Activo))
                    .ThenInclude(pt => pt.Tutor)
                .FirstOrDefaultAsync(
                    p => p.UsuarioId == usuarioId && p.DeletedAt == null,
                    cancellationToken), cancellationToken);

    public Task<IReadOnlyList<Paciente>> SearchAsync(
        string? termino = null,
        bool? soloMenores = null,
        int limite = 50,
        CancellationToken cancellationToken = default)
    {
        int safeLimit = Math.Clamp(limite, 1, 200);

        return ExecuteAsync<IReadOnlyList<Paciente>>(async context =>
        {
            IQueryable<Paciente> query = context.Pacientes
                .AsNoTracking()
                .Where(p => p.DeletedAt == null && p.Activo);

            if (soloMenores.HasValue)
            {
                bool esMenor = soloMenores.Value;
                query = query.Where(p => p.EsMenor == esMenor);
            }

            if (!string.IsNullOrWhiteSpace(termino))
            {
                string pattern = $"%{termino.Trim()}%";
                query = query.Where(p =>
                    EF.Functions.ILike(p.Nombres, pattern)
                    || EF.Functions.ILike(p.Apellidos, pattern)
                    || EF.Functions.ILike(p.CodigoPaciente, pattern)
                    || (p.DocumentoIdentidad != null && EF.Functions.ILike(p.DocumentoIdentidad, pattern)));
            }

            return await query
                .OrderBy(p => p.Apellidos)
                .ThenBy(p => p.Nombres)
                .Take(safeLimit)
                .ToListAsync(cancellationToken);
        }, cancellationToken);
    }

    public Task<IReadOnlyList<Paciente>> GetDependientesPorTutorUsuarioIdAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Paciente>>(async context =>
            await context.PacienteTutores
                .AsNoTracking()
                .Where(pt =>
                    pt.Activo
                    && pt.Tutor != null
                    && pt.Tutor.UsuarioId == usuarioId
                    && pt.Tutor.DeletedAt == null
                    && pt.Paciente != null
                    && pt.Paciente.DeletedAt == null
                    && pt.Paciente.Activo)
                .Select(pt => pt.Paciente!)
                .OrderBy(p => p.Apellidos)
                .ThenBy(p => p.Nombres)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<Tutor?> GetTutorByUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.Tutores
                .AsNoTracking()
                .Include(t => t.PacienteTutores.Where(pt => pt.Activo))
                    .ThenInclude(pt => pt.Paciente)
                .FirstOrDefaultAsync(
                    t => t.UsuarioId == usuarioId && t.DeletedAt == null,
                    cancellationToken), cancellationToken);

    public Task<Tutor?> GetTutorByDocumentoAsync(string documentoIdentidad, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentoIdentidad);
        string doc = documentoIdentidad.Trim();

        return ExecuteAsync(async context =>
            await context.Tutores
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    t => t.DocumentoIdentidad == doc && t.DeletedAt == null,
                    cancellationToken), cancellationToken);
    }

    public Task<Paciente> AddPacienteAsync(Paciente paciente, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paciente);

        return ExecuteAsync(async context =>
        {
            context.Pacientes.Add(paciente);
            await context.SaveChangesAsync(cancellationToken);
            return paciente;
        }, cancellationToken);
    }

    public Task UpdatePacienteAsync(Paciente paciente, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paciente);

        return ExecuteAsync(async context =>
        {
            context.Pacientes.Update(paciente);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(paciente).ReloadAsync(cancellationToken);
        }, cancellationToken);
    }

    public Task<Tutor> AddTutorAsync(Tutor tutor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tutor);

        return ExecuteAsync(async context =>
        {
            context.Tutores.Add(tutor);
            await context.SaveChangesAsync(cancellationToken);
            return tutor;
        }, cancellationToken);
    }

    public Task AddPacienteTutorAsync(PacienteTutor vinculo, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(vinculo);

        return ExecuteAsync(async context =>
        {
            context.PacienteTutores.Add(vinculo);
            await context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }
}
